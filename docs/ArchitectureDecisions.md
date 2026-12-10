Preparation for the architecture

## 分层架构 N-tier

## 模块化单体，soa

时代的大逼斗 介于微服务和单体之间

## 领域驱动设计（DDD）的基础

## 数据库：PostgreSQL + EF Core（2026-11-29）

**决定**：PostgreSQL 16，通过 EF Core 10（Npgsql 驱动）访问。

**原因**：免费开源，接近真实生产环境；EF Core 对它支持完善，以后要换数据库，改动也只在 Persistence 层。

**本地开发**（2026-12-10 更新：原来用 Homebrew 安装的 PostgreSQL，已改为 Docker Compose）

- PostgreSQL 16 和 pgAdmin 用仓库根目录的 `docker-compose.yml` 运行：
  ```
  cp .env.example .env      # 第一次使用
  docker compose up -d      # 启动；pgAdmin 在 http://localhost:5050，已预配好连接（docker/pgadmin/servers.json）
  docker compose down       # 停止，数据保留
  docker compose down -v    # 停止并删除全部数据
  ```
- 连接字符串在 `back/src/EngineTrace.Api/appsettings.Development.json`：`Host=localhost;Port=5432;Database=engintrace;Username=engintrace;Password=engintrace_dev`（和 `.env.example` 一致）
- **建表和种子数据不用手动执行**：Development 环境下 API 启动时自动执行迁移，再写入种子数据（`DevDataSeeder`：工艺路线和参数规格、设备、人员、一张工单）。已有工艺路线时跳过种子，所以种子数据改了以后要重建开发库：
  ```
  docker compose exec -T postgres psql -U engintrace -d postgres -c "DROP DATABASE engintrace WITH (FORCE)"
  ```
  然后重启 API。正式环境不自动迁移，由部署流程单独执行
- 手动执行迁移（在 `back/` 下）：
  ```
  dotnet tool restore
  dotnet ef database update --project src/EngineTrace.Persistence --startup-project src/EngineTrace.Api
  ```
- 改了映射后新增迁移：
  ```
  dotnet ef migrations add <名称> --project src/EngineTrace.Persistence --startup-project src/EngineTrace.Api --output-dir Migrations
  ```
- 测试连同一个 PostgreSQL，但用各自的库：Persistence 测试用 `engintrace_test`，Application 测试用 `engintrace_app_test`。每次运行都删库重建，不会碰开发库；两个测试项目会并行运行，所以不能共用一个库

**映射约定**

| 约定 | 做法 | 原因 |
|---|---|---|
| 表名、列名 | snake_case（`engine_blocks.serial_number`） | PostgreSQL 惯例，SQL 里不用加引号 |
| 主键 | `uuid`，由领域层生成，数据库不生成 | 对象一创建就有 Id，不依赖数据库 |
| 枚举 | 存字符串（`OnHold`） | 直接查库看得懂；调整枚举顺序不会弄错旧数据 |
| 时间 | `timestamptz`，存之前统一转 UTC | PostgreSQL 只接受 UTC 的 `DateTimeOffset` |
| 数值 | `numeric(18,6)` | 和领域层的 `decimal` 对应，判定不受浮点误差影响 |
| 值对象 `RoutingOperation` | 从属类型，单独一张 `routing_operations` 表，主键（路线, 顺序号） | 没有自己的 Id，随 `Routing` 一起读写 |
| 值对象 `ParameterSpec` | 嵌套在 `RoutingOperation` 下的从属类型，`routing_operation_parameters` 表，主键（路线, 工序顺序号, 名称） | 同上；名称在工序内唯一，和领域规则一致 |
| 聚合加载 | `EngineBlock` 自动带出工序记录和参数 | 聚合要整体加载，防跳序等规则才判断得对 |
| 跨聚合引用 | 只存 Id，但数据库仍加外键（Restrict） | 领域层解耦，数据库层保证不引用不存在的数据 |
| 并发 | `WorkOrder`、`EngineBlock` 用 `xmin` 作行版本 | 同时修改时后保存的一方失败，防止工单超发 SN |
| 唯一约束 | SN、工单号、路线编号、设备编号、工号、（缸体, 工序） | 业务编号不重复；同一工序只记一次（Phase 1 不返修） |


## Application层的设计决策
### 1， 按用例组织，一个用例一个文件夹。写操作是 Command + Handler，读操作是 Query + Handler。不使用 MediatR。

### 2，Handler 只编排，不写业务规则

Handler 的固定步骤：按业务编号加载聚合 → 做需要查库的检查（SN、工单号唯一）→ 调领域方法 → 保存。业务规则（防跳序、判定、挂起、权限）都在 Domain，Handler 不重复判断。

- 现场只知道业务编号（SN、工号、设备编号、路线编号），所以 Command 里都是编号，不是 Guid；按编号查对象统一放在 `Common/LookupExtensions.cs`，查不到抛 `NotFoundException`
- 当前时间通过 `TimeProvider` 注入：设备上报了时间就用设备的，没上报才用服务器时间；测试时可以换成固定时间
- 并发：保存时遇到 `DbUpdateConcurrencyException`（行版本 `xmin` 变了），转成 `ConflictException`，不自动重试，让调用方重新提交

### 3，异常 → HTTP 状态码（Api 层 `ExceptionHandling` 统一转换，返回 ProblemDetails）

| 异常 | 状态码 | 含义 |
|---|---|---|
| `ArgumentException` | 400 | 请求格式不对：空编号、数值和文本都填等 |
| `NotFoundException` | 404 | 编号查不到：SN、工单号、工号、设备编号、路线编号 |
| `ConflictException`、数据库唯一约束冲突 | 409 | 和已有数据冲突，或同时修改 |
| `DomainException` | 422 | 格式没问题，但业务规则不允许（设备据此拒绝加工） |
| `PluginRejectionException` | 422 | 插件不允许，如刀具寿命已到（Phase 2） |
| 其他 | 500 | 程序 bug，不把内部细节返回给调用方 |

JSON 里的枚举按名称读写（`"OnHold"`、`"LeakRate"`），和数据库的存法一致。

## 判定标准由 MES 维护，不由设备上报（2026-12-10）

**决定**：每道工序要上报哪些参数、单位、上下限，作为参数规格（`ParameterSpec`）挂在工艺路线的工序下。设备完工时只报"名称 + 值"，MES 按名称找到规格，用规格的上下限判定。上报值必须和规格一一对上，漏报、多报、名称写错都拒绝（422）。

**原因**：最初的设计是设备连同上下限一起上报，这样判定标准就由被判定的一方决定了。设备程序里的公差配错、换版没同步，甚至只报合格的几颗螺栓，MES 都发现不了，质量门禁形同虚设。真实 MES 里上下限是工艺主数据（检验计划 / 控制计划），由工艺工程师在 MES 中维护。

**历史数据怎么保证不变**：

- `ProcessParameter` 保存判定当时的类型、单位和上下限，以后路线改了也按当时的标准解释
- 工艺路线发布后不原地修改；改工序或公差要发新版本（`EB-HR10-V1` → `EB-HR10-V2`），新工单指向新版本，旧工单的缸体继续走旧版本
- 所以完工时直接读当前路线，不需要在开工时把规格复制到工序记录上

## 开工返回作业指令（MES → PLC，2026-12-10）

**决定**：开工接口除了工序记录 Id，还返回这道工序的程序号（`RoutingOperation.ProgramNumber`，如 `HR10_OP120_V1`）和要上报的参数清单（名称、类型、单位、上下限）。人工判定工序没有程序号。

**原因**：按 ISA-95，MES 告诉设备"这个 SN 用几号程序、要测什么"。设备不用自己维护一份参数清单，路线升版时只改 MES。

## 前端、设备模拟器、MCP 都只是 API 的使用者（2026-12-10）

**决定**：`EngineTrace.Web`（Blazor Interactive Server）、`tools/EngineTrace.Simulator`、`EngineTrace.Mcp` 都只通过 HTTP 调 API，各自定义自己需要的 DTO，不引用 Application / Domain。

**原因**：

- 业务规则只有一份，在后端；前端判报废、模拟器上报、AI 查数据，走的都是和现场设备一样的接口和校验
- 三者可以单独部署、单独升级；API 的 JSON 就是契约，`.http` 文件和模拟器的场景检查一起保证它不被改坏
- 代价是 DTO 要写两遍，对这个规模可以接受

**MCP 服务器**：stdio 传输，由 AI 客户端启动进程，日志写 stderr（stdout 是协议通道）。工具全部只读，工具描述里写清楚字段口径（合格率 = 完工 / (完工 + 报废)，区间左闭右开），让 AI 不用猜。

**生产报告的口径**（`GET /reports/production`）：

- 当前在制：全部缸体按当前状态计数，不受区间影响
- 区间产出：投入 = 第一道工序开工时间落在区间内；完工 = 已放行且最后一道工序完工时间在区间内；报废 = 报废时间在区间内
- 工序 NG 率 = 区间内该工序 NG 次数 / 完工次数

## Phase 2 插件：独立加载的程序集 + 开工 / 完工钩子（2026-12-10）

**决定**：

- 契约放在 `EngineTrace.Plugins.Abstractions`：插件入口 `IEngineTracePlugin`（注册服务、初始化、映射接口），钩子 `IOperationStartGuard`（开工检查）和 `IOperationCompletedObserver`（完工通知）
- 主程序不引用插件项目。启动时扫描插件目录，每个子目录一个插件，用独立的 `AssemblyLoadContext` 加载；主程序已有的程序集（契约、ASP.NET Core、Npgsql）交回默认上下文共用，否则类型对不上
- 开工检查在领域规则通过之后、保存之前调用，拒绝时什么都不保存；完工通知在保存成功之后调用，插件出错只记日志，不撤销完工
- 钩子只传业务编号（SN、工序、设备编号、工号），不传领域对象：插件不依赖 MES 内部模型，MES 改内部结构不会破坏插件
- 插件自己的数据放在同一个数据库的独立 schema（如 `tool_management`），自己建表，不改 MES 的表和迁移
- 插件接口统一挂在 `/plugins/{RouteName}` 下面，不和 MES 接口冲突

**原因**：不同工厂、不同产线要的附加功能不同（刀具管理、能耗、SPC…）。做成插件，核心 MES 不用为每个需求改代码和发版。

**没做的**：插件热加载 / 卸载（要重启 API）、插件签名校验、插件间依赖。完工通知不在同一个事务里：插件计数失败时，完工依然有效，可能少计一次。

