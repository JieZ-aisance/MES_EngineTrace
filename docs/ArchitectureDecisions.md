Preparation for the architecture

## 分层架构 N-tier

## 模块化单体，soa

时代的大逼斗 介于微服务和单体之间

## 领域驱动设计（DDD）的基础

## 数据库：PostgreSQL + EF Core（2026-11-29）

**决定**：PostgreSQL 16，通过 EF Core 10（Npgsql 驱动）访问。

**原因**：免费开源，接近真实生产环境；EF Core 对它支持完善，以后要换数据库，改动也只在 Persistence 层。

**本地开发**

- 本机用 Homebrew 安装的 PostgreSQL 16，当前系统用户免密连接
- 连接字符串在 `back/src/EngineTrace.Api/appsettings.Development.json`：`Host=localhost;Port=5432;Database=engintrace`
- 建库 / 升级表结构（在 `back/` 下）：
  ```
  dotnet tool restore
  dotnet ef database update --project src/EngineTrace.Persistence --startup-project src/EngineTrace.Api
  ```
- 改了映射后新增迁移：
  ```
  dotnet ef migrations add <名称> --project src/EngineTrace.Persistence --startup-project src/EngineTrace.Api --output-dir Migrations
  ```
- 持久化测试会自动删除并重建 `engintrace_test` 库，不会碰开发库

**映射约定**

| 约定 | 做法 | 原因 |
|---|---|---|
| 表名、列名 | snake_case（`engine_blocks.serial_number`） | PostgreSQL 惯例，SQL 里不用加引号 |
| 主键 | `uuid`，由领域层生成，数据库不生成 | 对象一创建就有 Id，不依赖数据库 |
| 枚举 | 存字符串（`OnHold`） | 直接查库看得懂；调整枚举顺序不会弄错旧数据 |
| 时间 | `timestamptz`，存之前统一转 UTC | PostgreSQL 只接受 UTC 的 `DateTimeOffset` |
| 数值 | `numeric(18,6)` | 和领域层的 `decimal` 对应，判定不受浮点误差影响 |
| 值对象 `RoutingOperation` | 从属类型，单独一张 `routing_operations` 表 | 没有自己的 Id，随 `Routing` 一起读写 |
| 聚合加载 | `EngineBlock` 自动带出工序记录和参数 | 聚合要整体加载，防跳序等规则才判断得对 |
| 跨聚合引用 | 只存 Id，但数据库仍加外键（Restrict） | 领域层解耦，数据库层保证不引用不存在的数据 |
| 并发 | `WorkOrder`、`EngineBlock` 用 `xmin` 作行版本 | 同时修改时后保存的一方失败，防止工单超发 SN |
| 唯一约束 | SN、工单号、路线编号、设备编号、工号、（缸体, 工序） | 业务编号不重复；同一工序只记一次（Phase 1 不返修） |


## Application层的设计决策
### 1， 按用例组织，一个用例一个文件夹。写操作是 Command + Handler，读操作是 Query + Handler。不使用 MediatR。
