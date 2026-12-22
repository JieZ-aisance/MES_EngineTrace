# MES_EnginTrace

## intro

汽车动力总成部门是汽车生产主机厂的核心部门。本demo来模拟一个应用于汽车动力总成部门，发动机缸体缸盖铁铸毛坯件来料后，进行通过生产线进行精加工的过程中使用的Mes软件。

## 架构

n-tier大单体后端架构 四层架构 backend/src/ ├── EngineTrace.Api/ → 引用 Application 使用minimal api，未使用user-controller
├── EngineTrace.Application/ → 引用 Persistence、Domain ├── EngineTrace.Persistence/ → 引用 Domain，安装 EF Core └──
EngineTrace.Domain/ → 不引用任何项目

前端用 Blazor（C#），数据库用 PostgreSQL（本地用 Docker Compose 运行，见 docs/ArchitectureDecisions.md）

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

## 发布方式
1. 依赖框架发布： 部署到一台linux虚拟机
2. 自包含发布

