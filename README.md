# MES_EnginTrace

## intro

汽车动力总成部门是汽车生产主机厂的核心部门。本demo来模拟一个应用于汽车动力总成部门，发动机缸体缸盖铁铸毛坯件来料后，进行通过生产线进行精加工的过程中使用的Mes软件。

## 架构

n-tier大单体后端架构 四层架构 backend/src/ ├── EngineTrace.Api/ → 引用 Application 使用minimal api，未使用user-controller
├── EngineTrace.Application/ → 引用 Persistence、Domain ├── EngineTrace.Persistence/ → 引用 Domain，安装 EF Core └──
EngineTrace.Domain/ → 不引用任何项目

前端用 Blazor（C#），数据库用 PostgreSQL（本地用 Docker Compose 运行，见 docs/ArchitectureDecisions.md）

围绕 API 的其他项目（都只通过 HTTP 调 API，不引用后端项目）：

```
back/
├── src/
│   ├── EngineTrace.Web/                     → Blazor 前端（Interactive Server）：生产概览、工单、缸体、SN 履历、工艺路线（拖动排序发新版本）、刀具（插件）
│   ├── EngineTrace.Mcp/                     → MCP 服务器：AI 助手读取 MES 数据，生成生产报告
│   ├── EngineTrace.Plugins.Abstractions/    → Phase 2 插件契约：插件入口、开工检查 / 完工通知钩子
│   └── EngineTrace.Plugins.ToolManagement/  → 示例插件：刀具寿命管理（主程序不引用，启动时从 back/plugins/ 加载）
└── tools/
    └── EngineTrace.Simulator/               → 设备模拟器：模拟 PLC / CNC 开工、上报测量值、完工
```

## ERP, MES, PLC (CNC)职责界限 -- 依据 ISA 95

### 1，现场设备，工人也算这里

### 2，基本控制层：

    2-1）组成：由PLC等自动控制系统组成；
    2-2）功能：稳定和调整生产过程的参数，对生产设备的基本控制操作

### 3，监控与操作控制层（SCADA和DCS）

    3-1）组成：
    3-2)功能：用于监视和控制生产操作，该层实现生产过程的实时监控和数据收集，给操作员提供生产过程的实时监控和数据反馈，面向一条流水线，一个车间
    3-3）例子：工厂控制时中的SCADA系统，实时监控汽车生产线上各个流程的状态（装配进度，工件数等）

### 4， MES 制造运营管理层

    4-1）
    4-2）功能：负责执行和协调生产任务，主要包括：生产计划执行，质量监控，库存管理，维护管理
    4-3）例子：跟踪每辆车的装配进度，管理车间库存，实时更新生产状态，系统显示订单状态，生产任务的优先级，质量控制数据等

### 5，ERP 企业管理计划

    5-1）
    5-2）功能：供应链管理，财务管理，订单管理，人力资源等

## 数据交换

ERP ──生产订单、物料信息──→ MES ERP ←──完工数量、报废、物料消耗── MES

MES ──这个 SN、用几号程序、工艺参数──→ PLC / CNC MES ←──开始、完成、结果、测量值、报警、换刀── PLC / CNC

外部一律模拟

- ERP：用种子数据或一个"导入工单"接口代替
- PLC/CNC：做一个模拟上报的 API 或脚本，发送开始、完成和测量值

## AI 融入

MCP曾实时总结生成生产报告，包含产量，故障率，等 

实现：`EngineTrace.Mcp`（stdio 传输），只读工具 `get_production_summary`、`list_work_orders`、`list_engine_blocks`、
`get_engine_block_trace`，以及提示词 `production_report`（按固定结构写日报 / 周报）。

## 运行

都在 `back/` 下执行。

```bash
docker compose -f ../docker-compose.yml up -d     # 1. 数据库（PostgreSQL + pgAdmin；第一次先在仓库根目录 cp .env.example .env）
dotnet build                                      # 2. 编译（同时把刀具管理插件复制到 back/plugins/）
dotnet run --project src/EngineTrace.Api          # 3. API：http://localhost:5054，开发环境自动迁移 + 种子数据
dotnet run --project src/EngineTrace.Web          # 4. 前端：http://localhost:5080
```

设备模拟器（API 启动后）：

```bash
dotnet run --project tools/EngineTrace.Simulator -- scenarios              # 跑 4 个验收场景，逐项打印 [通过] / [失败]
dotnet run --project tools/EngineTrace.Simulator -- produce --count 20     # 连续生产 20 块，随机 NG，看产量和合格率
dotnet run --project tools/EngineTrace.Simulator -- help                   # 全部参数
```

AI 生产报告（Claude Code，API 启动后）：

```bash
claude mcp add enginetrace -- dotnet run --project src/EngineTrace.Mcp
```

然后对 Claude 说"用 enginetrace 写今天的生产报告"，或者选提示词 `production_report`。API 地址不是 5054 时设环境变量 `ENGINETRACE_API_URL`。

手动测试接口：`src/EngineTrace.Api/*.http`（FullFlow、QualityGate、SkipOperation 对应验收场景，Routings 是路线版本，ToolManagement 是插件）。

**种子数据改过之后要重建开发库**：种子只在库里没有工艺路线时才写入。例如新加的程序号（`program_number`）、参数规格的顺序（`position`）在旧库里是空的 / 0，履历里的参数顺序会乱：

```bash
docker compose -f ../docker-compose.yml exec postgres psql -U engintrace -d postgres -c "DROP DATABASE engintrace WITH (FORCE)"
# 再启动 API，会重新建表、写种子
```

## Phase 2：插件

插件是一个单独编译的程序集，主程序不引用它，启动时扫描插件目录（开发环境 `back/plugins/`，配置 `Plugins:Directory`）加载。
插件可以：注册自己的服务、建自己的表（独立 schema）、提供接口（挂在 `/plugins/{名称}` 下）、
在开工前拒绝开工（`IOperationStartGuard`，MES 返回 422）、在完工后收到通知（`IOperationCompletedObserver`）。

示例插件"刀具管理"：每台设备上的刀具有寿命，到寿命拒绝开工；完工后计数并记录每块缸体用了哪些刀；换刀清零；
可以按 SN 查用过的刀，按刀号反查加工过的缸体。演示数据里 MC-120 的精镗刀 T120-01 寿命 20 次。

