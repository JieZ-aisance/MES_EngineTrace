Preparation for the architecture

## 分层架构 N-tier

### n-tier的依赖关系整理
1. Domain是最基层，只知道自己的存在，不依赖任何其他层
2. Persistence层负责读写数据库，依赖domain层，是代码C#通过框架EF core 和npgsql（驱动）和postgreSQL通信的层
3. Application层是user case，依赖Persistence层和Domain层
4. Api层依赖Application层
5. 问题：1）为什么Domain层不是被Application层依赖，在后端c#代码层面对业务进行处理，是因为我们需要通过Persistence层传入数据库的参数么？
6. 答案：存进数据库的是领域对象的数据，因为对象活在内存里，数据库存不了对象，只能存值。
7. 再帮我简单复习一下驱动的概念:通用接口在上，具体协议在下，驱动负责翻译。



## 模块化单体，soa

时代的大逼斗 介于微服务和单体之间

## 领域驱动设计（DDD）的基础(2026/12/11学习笔记)
### 0, Domain Primitive
1，定义：在特定领域，拥有精确定义，可以自我验证，拥有行为的对象，可以认为是领域的最小组成部分。
2，三原则：1）让隐性的概念显化；2）让隐性的上下文显化；3）封装对对象行为
3，DP和entity都是充血模型，但是DP是无状态，entity是有状态。
### 1， 代码耦合和解决方法
1，代码耦合度过高可能是面向数据库编程和面向RPC编程引起的。可以通过领域服务，或者面向抽象接口解决。
2，可拓展性：由内部逻辑的变化所导致的内部系统的改造程度；简单来说，就是业务逻辑发生变化后，代码改动越大，系统的可拓展性相对越低；反之亦然。

### 2，聚合根 Agregate
1，聚合是对存在引用关系的一组对象的封装；
2，目的：屏蔽掉内部对象之间复杂的关系，只对外暴露统一接口；
3，根对象：唯一能被外部引用的对象；
4，边界：哪些对象可以放入聚合的依据。


## 数据库：PostgreSQL + EF Core（2026-11-29）

**决定**：PostgreSQL 16，通过 EF Core 10（Npgsql 驱动）访问。

**原因**：免费开源，接近真实生产环境；EF Core 对它支持完善，以后要换数据库，改动也只在 Persistence 层。

**本地开发**（2026-12-10 更新：原来用 Homebrew 安装的 PostgreSQL，已改为 Docker Compose）

- PostgreSQL 16 和 pgAdmin 用仓库根目录的 `docker-compose.yml` 运行：
  ```
  cp .env.example .env      # 第一次使用
  docker compose up -d      # 启动；pgAdmin 在 http://localhost:5050，已预配好连接（见 docker-compose.yml 末尾的 configs），不用输密码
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
| `ValidationException` | 400 | 请求格式不对：空编号、超长（长度常量定义在各实体里，如 `EngineBlock.SerialNumberMaxLength`，和数据库列长度一致）、数值和文本都填、上报时间晚于服务器时间等 |
| `NotFoundException` | 404 | 编号查不到：SN、工单号、工号、设备编号、路线编号 |
| `ConflictException` | 409 | 和已有数据冲突，或同时修改。数据库唯一约束冲突由 Handler 用 `IsUniqueViolation()` 判断后转成它，Api 不认识数据库错误码 |
| `DomainException` | 422 | 格式没问题，但业务规则不允许（设备据此拒绝加工） |
| 其他（包括 `ArgumentException`） | 500 | 程序 bug 或主数据配置错误，不把内部细节返回给调用方 |

400 只映射自定义的 `ValidationException`，不映射 `ArgumentException`：框架和 LINQ 内部（如 `ToDictionary` 遇到重复键）也会抛 `ArgumentException`，映射成 400 会让程序 bug 伪装成"请求参数不合法"，日志里也不记成 500。

JSON 里的枚举按名称读写（`"OnHold"`、`"LeakRate"`），和数据库的存法一致。

## 判定标准由 MES 维护，不由设备上报（2026-12-10）

**决定**：每道工序要上报哪些参数、单位、上下限，作为参数规格（`ParameterSpec`）挂在工艺路线的工序下。设备完工时只报"名称 + 值"，MES 按名称找到规格，用规格的上下限判定。上报值必须和规格一一对上，漏报、多报、名称写错都拒绝（422）。

**原因**：最初的设计是设备连同上下限一起上报，这样判定标准就由被判定的一方决定了。设备程序里的公差配错、换版没同步，甚至只报合格的几颗螺栓，MES 都发现不了，质量门禁形同虚设。真实 MES 里上下限是工艺主数据（检验计划 / 控制计划），由工艺工程师在 MES 中维护。

**历史数据怎么保证不变**：

- `ProcessParameter` 保存判定当时的类型、单位和上下限，以后路线改了也按当时的标准解释
- 工艺路线发布后不原地修改；改工序或公差要发新版本（`EB-HR10-V1` → `EB-HR10-V2`），新工单指向新版本，旧工单的缸体继续走旧版本
- 所以完工时直接读当前路线，不需要在开工时把规格复制到工序记录上

