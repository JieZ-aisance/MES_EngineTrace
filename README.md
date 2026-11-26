# MES_EnginTrace
## intro
汽车动力总成部门是汽车生产主机厂的核心部门。本demo来模拟一个应用于汽车动力总成部门，发动机缸体缸盖铁铸毛坯件来料后，进行通过生产线进行精加工的过程中使用的Mes软件。

主要功能模块
1，离散型mes
2，物料
3，工艺路线
    1）工序信息
    2）工序顺序
    3）加工设备
    4) 工艺参数
4，SN码管理（如何获取sn码？）
5，负责人，工艺工程师和操作工
6，开工，完工，报工
7，质量检验
    1）检具信息
    2）检验项目，和标准
    3）不良处理
8，现场巡检，安全监护
9，刀具，切削液，润滑液，耗材管理
10，设备管理
11，稼动率计算
12，质量追溯

## 架构
n-tier大单体后端架构
四层架构
backend/src/
├── EngineTrace.Api/            → 引用 Application 使用minimal api，未使用user-controller
├── EngineTrace.Application/    → 引用 Persistence、Domain
├── EngineTrace.Persistence/    → 引用 Domain，安装 EF Core
└── EngineTrace.Domain/         → 不引用任何项目


前端暂时写react（TypeScript）
数据库用postgreSql

## AI 融入
MCP曾实时总结生成生产报告，包含产量，故障率，等 

