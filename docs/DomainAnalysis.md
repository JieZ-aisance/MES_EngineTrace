## Domain Analysis — EngineTrace

### Author: Jie ZHAO

### Updated: 2026-12-10

- [1. 术语表 Glossary](#glossary)
- [2. 范围划分 Scope](#scope)
    * [2.1 Phase 1 — MVP](#phase1)
    * [2.2 Phase 2 — 插件](#phase2)
    * [2.3 Roadmap](#roadmap)
- [3. 缸体的故事 Story](#story)
- [4. 用例清单 Use cases](#use-cases)
- [5. 实体与业务规则 Entities & rules](#entities-rules)
    * [5.1 实体清单](#entities)
    * [5.2 业务规则清单](#rules)
- [6. 类图 Class diagram](#class-diagram)
- [7. 参考资料 References](#references)

<a id="glossary"></a>

### 1. 术语表 Glossary

#### 1.1 Domain层建模类名术语表

**类 Classes**

| 中文         | English            | Français                       | 代码中的类         | 建模类型          | 说明                                                                                                       |
|--------------|--------------------|--------------------------------|--------------------|-------------------|------------------------------------------------------------------------------------------------------------|
| 实体基类     | Entity             | Entité                         | `Entity`           | 抽象基类          | 所有实体的父类：提供 `Guid Id`，按"类型 + Id"判断相等                                                      |
| 工单         | Work order         | Ordre de fabrication           | `WorkOrder`        | 实体 · 聚合根     | 工单号、型号、计划数量、工艺路线；缸体只能通过工单生成，生成的 SN 不超过计划数量（F1）                     |
| 缸体         | Engine block       | Bloc-moteur / Carter-cylindres | `EngineBlock`      | 实体 · 聚合根     | 以 SN 唯一标识，从 OP10 到 OP180；毛坯批次号作为属性；持有工序履历，负责开工、完工、挂起、报废、放行的规则 |
| 工序记录     | Operation record   | Enregistrement d'opération     | `OperationRecord`  | 实体（属于缸体）  | 一块缸体在一道工序上的一次执行：设备、人员、开工 / 完工时间、参数、结果；只能通过 `EngineBlock` 创建       |
| 工艺参数     | Process parameter  | Paramètre de procédé           | `ProcessParameter` | 实体（属于工序记录） | 完工时记下的一个参数：名称、类型、值、单位、上下限、结果。类型、单位、上下限按名称从 `ParameterSpec` 复制（记录判定当时的标准，路线换版不影响历史）；有上下限时自动判定 OK / NG。具体类型见 `ParameterType` |
| 工艺路线     | Routing            | Gamme de fabrication           | `Routing`          | 实体 · 聚合根     | 一种型号要依次经过的工序及每道工序的参数规格；工序是数据不是代码；用于防跳序、完工判定和放行前检查。发布后不修改，改动发新版本（`EB-HR10-V1` → `V2`） |
| 路线工序     | Routing operation  | Opération de gamme             | `RoutingOperation` | 值对象（record）  | 路线里的一道工序定义：顺序号、工序编号、名称、记录方式（见 `RecordingMode`）、参数规格列表；不继承 `Entity` |
| 参数规格     | Parameter spec     | Spécification de paramètre     | `ParameterSpec`    | 值对象（record，属于路线工序） | 一道工序要上报的一个参数：名称、类型、单位、可选上下限。工艺主数据，由工艺工程师维护，不由设备上报；有上下限的要判定，没有的只记录 |
| 上报值       | Reported value     | Valeur remontée                | `ReportedValue`    | 值对象（record，领域输入） | 设备完工时上报的一个值：只有名称 + 数值或文本值。不持久化，完工时和 `ParameterSpec` 按名称匹配后生成 `ProcessParameter` |
| 加工设备     | Equipment          | Équipement                     | `Equipment`        | 实体 · 聚合根     | 设备编号、名称、类型；包括 CNC、清洗机、试漏机、拧紧机、测量站等，具体类型见 `EquipmentType`               |
| 人员         | Employee           | Employé / Opérateur            | `Employee`         | 实体 · 聚合根     | 工号、姓名、角色；Phase 1 只填工号不登录。具体角色见 `EmployeeRole`                                        |

**聚合与引用关系**

```
WorkOrder (聚合根) ── RoutingId ──► Routing (聚合根)
  │  CreateEngineBlock()             └── RoutingOperation (值对象)
  ▼                                        │  └── ParameterSpec (值对象)
  │ WorkOrderId                            │ RoutingId / OperationCode
EngineBlock (聚合根) ──────────────────────┘
  └── OperationRecord (实体)
        ├── EquipmentId ──► Equipment (聚合根)
        ├── EmployeeId  ──► Employee (聚合根)
        └── ProcessParameter (实体)  ◄── 完工时由 ReportedValue + ParameterSpec 生成
```

- 聚合内部持有对象：`EngineBlock` → `OperationRecord` → `ProcessParameter`
- 跨聚合只存 Id：`WorkOrderId`、`RoutingId`、`EquipmentId`、`EmployeeId`
- 缸体只能由 `WorkOrder.CreateEngineBlock` 生成，`RoutingId` 从工单复制
- 判定标准在路线里：设备只报"名称 + 值"，类型、单位、上下限都取自 `ParameterSpec`，设备改不了判定标准

**缸体状态 `EngineBlockStatus`（enum）**

| 中文       | English            | Français               | 枚举值             | 何时进入                       |
|------------|--------------------|------------------------|--------------------|--------------------------------|
| 生产中     | In production      | En production          | `InProduction`     | OP10 生成 SN                   |
| 挂起       | On hold            | En attente / Bloqué    | `OnHold`           | 任一工序结果 NG（自动）        |
| 报废       | Scrapped           | Rebuté                 | `Scrapped`         | 质检员处置挂起件               |
| 可交付装配 | Ready for assembly | Prêt pour l'assemblage | `ReadyForAssembly` | 全部工序合格，OP180 放行       |

状态流转：`InProduction → OnHold → Scrapped`，`InProduction → ReadyForAssembly`

**设备类型 `EquipmentType`（enum）**

| 中文             | English            | Français               | 枚举值              | 工序                |
|------------------|--------------------|------------------------|---------------------|---------------------|
| 加工中心         | Machining center   | Centre d'usinage       | `MachiningCenter`   | OP10–40、OP100–120  |
| 清洗机           | Washer             | Machine à laver        | `Washer`            | OP50、OP140         |
| 试漏机           | Leak tester        | Testeur d'étanchéité   | `LeakTester`        | OP60、OP160         |
| 拧紧机           | Tightening machine | Visseuse multibroche   | `TighteningMachine` | OP70                |
| 缸孔粗化专机     | Roughening machine | Machine de rugosage    | `RougheningMachine` | OP80                |
| 喷涂设备         | Coating machine    | Installation de projection | `CoatingMachine` | OP90                |
| 珩磨机           | Honing machine     | Rodeuse                | `HoningMachine`     | OP130               |
| 测量站           | Measuring station  | Poste de mesure        | `MeasuringStation`  | OP150               |
| 检验台           | Inspection station | Poste de contrôle      | `InspectionStation` | OP170               |
| 扫码站           | Scan station       | Poste de scan          | `ScanStation`       | OP180               |

Phase 1 每道工序只算一台主设备：OP10（CNC + 打码）归为加工中心，OP160（压装 + 试漏）归为试漏机。

**人员角色 `EmployeeRole`（enum）**

| 中文       | English          | Français                      | 枚举值            | Phase 1 的权限 |
|------------|------------------|-------------------------------|-------------------|----------------|
| 操作工     | Operator         | Opérateur                     | `Operator`        | 普通工序开工 / 完工、生成 SN、放行 |
| 质检员     | Inspector        | Contrôleur qualité            | `Inspector`       | 操作工的全部权限；**另外只有质检员能**开工人工判定工序（OP170）、判定挂起件报废（F7） |
| 巡检员     | Patrol inspector | Contrôleur en patrouille      | `PatrolInspector` | 同操作工 |
| 工艺工程师 | Process engineer | Ingénieur procédés / méthodes | `ProcessEngineer` | 同操作工（维护工艺路线和参数规格的界面在 Roadmap） |

**参数类型 `ParameterType`（enum）**

| 中文             | English     | Français          | 枚举值        | 常用单位 |
|------------------|-------------|-------------------|---------------|----------|
| 温度             | Temperature | Température       | `Temperature` | °C       |
| 压力             | Pressure    | Pression          | `Pressure`    | bar      |
| 时间（持续时长） | Duration    | Durée             | `Duration`    | s / min  |
| 螺栓扭矩         | Bolt torque | Couple de serrage | `BoltTorque`  | N·m      |
| 螺栓角度         | Bolt angle  | Angle de serrage  | `BoltAngle`   | °        |
| 尺寸             | Dimension   | Cote / Dimension  | `Dimension`   | mm       |
| 清洁度           | Cleanliness | Propreté          | `Cleanliness` | mg       |
| 泄漏值           | Leak rate   | Taux de fuite     | `LeakRate`    | cc/min   |
| 缸孔等级         | Bore grade  | Classe d'alésage  | `BoreGrade`   | 无（字母 A / B / C，文本值，只记录） |

**记录方式 `RecordingMode`（enum）**：属于 `RoutingOperation`，决定完工时必须上报什么

| 中文         | English             | Français                | 枚举值               | 参数规格（配置路线时检查）       | 完工要求                                         | 工序                                         |
|--------------|---------------------|-------------------------|----------------------|----------------------------------|--------------------------------------------------|----------------------------------------------|
| 只记履历     | History only        | Historique seul         | `HistoryOnly`        | 没有                             | 不接收参数                                       | OP10–40、OP80、OP100–120、OP140、OP180       |
| 测量值判定   | Measurement         | Mesure avec tolérance   | `Measurement`        | 至少一个，每个都有上限或下限     | 报全规格里的每一项，按规格的上下限判定           | OP60、OP70、OP150、OP160                     |
| 工艺参数     | Parameter recording | Enregistrement de paramètres | `ParameterRecording` | 至少一个，都没有上下限      | 报全规格里的每一项，只记录不判定                 | OP50、OP90、OP130                            |
| 人工判定     | Manual judgment     | Jugement manuel         | `ManualJudgment`     | 没有                             | 只能由质检员开工；完工时必须填写 OK / NG         | OP170                                        |

**检验结果 `InspectionResult`（enum）**

| 中文   | English       | Français     | 枚举值 |
|--------|---------------|--------------|--------|
| 合格   | OK            | Conforme     | `OK`   |
| 不合格 | NG (Not Good) | Non conforme | `NG`   |



<a id="scope"></a>
### 2. 范围划分 Scope

参见README中的 ERP, MES, PLC (CNC)职责界限 -- 依据 ISA 95

<a id="phase1"></a>
#### 2.1 Phase 1 — MVP Minimum Viable Product

**目标**

> 一个缸体从 OP10 打码生成 SN，到 OP180 放行，每道工序在什么设备上做、结果如何、关键数据是多少，都能按 SN
> 查出来。工序不合格时，这件缸体会被挂起，不能流到下一道。

Phase 1 只证明一件事： **单件追溯 + 质量门禁** 这个闭环能跑通。

**① 范围内 In scope**

- 产品：仅缸体，1 种型号，1 条工艺路线（OP10–OP180，见 [MachiningLine](./MachiningLine.md)）
- 产线：每道工序 1 个工位、1 台设备，不考虑并行设备
- 功能：

| #  | 功能                       | 触发者            | 说明                                          |
|----|----------------------------|-------------------|-----------------------------------------------|
| F1 | 接收工单                   | ERP（模拟）       | 工单 = 型号 + 计划数量 + 工艺路线             |
| F2 | 生成 SN，绑定毛坯批次      | 操作工 @ OP10     | 追溯起点，一个 SN 对应一件缸体                |
| F3 | 工序开工                   | 操作工 / PLC      | 校验：SN 状态正常，且上一道工序已合格完成     |
| F4 | 工序完工，上报结果和测量值 | PLC / CNC（模拟） | 记录设备、操作工、开始和结束时间、测量值      |
| F5 | 测量值判定                 | MES 自动          | 对比检验项的上下限，得出 OK / NG              |
| F6 | NG 挂起                    | MES 自动          | 任一检验项 NG → SN 状态变为挂起（Hold）       |
| F7 | 挂起处置                   | 质检员            | Phase 1 只支持判定报废（Scrap）               |
| F8 | 放行                       | 操作工 @ OP180    | 全部工序合格 → 状态变为可交付装配，记录料架号 |
| F9 | 按 SN 查询履历             | 任何人            | 列出每道工序的设备、人员、时间、测量值、结果  |
| F10 | 作业指令下发              | MES → 设备        | 开工时返回程序号和要上报的参数清单（含上下限） |
| F11 | 工单进度回报              | MES → ERP（模拟） | 每张工单已生成 SN、生产中、挂起、报废、完工数量 |
| F12 | 缸体列表、生产概览        | 任何人 / AI       | 按状态 / 工单筛选缸体；区间内投入、完工、报废、合格率、各工序 NG 率 |
| F13 | 调整工序顺序（发新版本）  | 工艺工程师        | 前端拖动工序排序，另存为新版本路线；原路线和在制缸体不受影响 |

**② 18 道工序怎么覆盖**

工艺路线是 **数据**，不是代码：18 道工序全部配置在 `Routing` 里，代码只区分下面几种记录方式。

| 记录方式            | 工序                                                  | Phase 1 的处理                              |
|---------------------|-------------------------------------------------------|---------------------------------------------|
| 只记履历            | OP20–40、OP80、OP100–120、OP140                       | 设备、操作工、时间                          |
| 测量值 + 上下限判定 | OP60、OP150、OP160                                    | 泄漏值、关键尺寸，超差即 NG；上下限由路线的参数规格定义 |
| 多个测量值          | OP70（每颗螺栓的扭矩和角度）、OP130（每个缸孔的等级） | 当作多个检验项记录；OP70 判定，OP130 只记录 |
| 工艺参数            | OP50、OP90                                            | 只记录，不判定                              |
| 人工判定            | OP170                                                 | 质检员直接填 OK / NG                        |
| SN 生成 / 放行      | OP10、OP180                                           | 生成 SN（F2）在 OP10 开工之前；放行（F8）在 OP180 完工之后。OP10、OP180 本身也要开工、完工（只记履历） |

**③ 范围外 Out of scope**

| 不做                                   | 去向    |
|----------------------------------------|---------|
| 工步（Step）建模                       | 不计划  |
| 工装刀具、刀具寿命、刀具补偿           | Phase 2 |
| 返修、让步放行                         | Phase 2 |
| 多台并行设备、多型号、缸盖线           | Roadmap |
| 排产、设备维护、库存、物料消耗回传 ERP | Roadmap |
| 登录与权限（Phase 1 中操作工只填工号） | Roadmap |
| 真实设备通讯（OPC UA 等）              | Roadmap |
| AI 生产报告（MCP）                     | 已提前完成（`EngineTrace.Mcp`，只读） |

**④ 外部系统假设**

按 ISA-95，EngineTrace 只做 Level 3（MES）：

- **ERP（Level 4）**：不对接。工单通过种子数据或"导入工单"接口进入系统。
- **PLC / CNC（Level 1–2）**：不对接。用设备模拟器（`tools/EngineTrace.Simulator`）代替设备上报开工、完工和测量值；它按开工返回的参数清单生成测量值。
- **操作工终端**：先用 API 调用代替；前端（Blazor）做生产概览、工单、缸体列表（含质检员判报废）、SN 履历查询。

**⑤ 验收场景 Demo**

Phase 1 完成的标准是下面四个场景都能跑通：

1. **正常流转**：SN-001 依次完成 OP10–OP170，全部合格 → OP180 放行，状态为"可交付装配"
2. **质量门禁**：SN-002 在 OP60 泄漏值超差 → 自动挂起 → 尝试开工 OP70 被拒绝 → 质检员判定报废
3. **防跳序**：SN-003 完成 OP40 后直接开工 OP60（跳过 OP50）→ 被拒绝
4. **追溯查询**：查询 SN-001 → 看到 18 道工序的完整履历，包括 OP70 每颗螺栓的扭矩

四个场景可以用 `.http` 文件手动跑，也可以用模拟器一次跑完：`dotnet run --project tools/EngineTrace.Simulator -- scenarios`

<a id="phase2"></a>
#### 2.2 Phase 2 — 插件

Phase 2 以运行时 dll 插件的方式扩展，第一个插件是刀具管理。插件机制的设计见 ArchitectureDecisions「Phase 2 插件」。

**插件能接入的地方**

| 接入点 | 时机 | 能做什么 |
|---|---|---|
| `IOperationStartGuard` | 开工：MES 规则都通过之后、保存之前 | 拒绝开工（422），什么都不保存 |
| `IOperationCompletedObserver` | 完工：保存成功之后 | 记录、计数；出错不影响完工 |
| `MapEndpoints` | 启动 | 自己的接口，挂在 `/plugins/{名称}` |
| `InitializeAsync` | 启动 | 在独立 schema 里建表、写演示数据 |

**刀具管理插件**

| # | 规则 / 功能 | 说明 |
|---|---|---|
| T1 | 每把刀属于一台设备，有寿命（可加工次数）和已用次数 | 演示数据：MC-20 面铣刀、钻头，MC-100 丝锥，MC-120 精镗刀（寿命 20） |
| T2 | 开工前：设备上任何一把刀到寿命（已用 ≥ 寿命）→ 拒绝开工 | 提示到寿命的刀号和次数，"请先换刀再开工" |
| T3 | 完工后：设备上每把刀已用次数 +1，记录这块缸体用了哪些刀 | OK、NG 都计数：NG 件同样用了刀 |
| T4 | 换刀：已用次数清零，记录换刀人、换刀前次数 | |
| T5 | 追溯：按 SN 查用过的刀；按刀号反查加工过的缸体 | 刀具崩刃时找出要复检的缸体 |

不做：刀具补偿值下发、按加工时间算寿命、一台设备多个刀位的位置管理。

<a id="roadmap"></a>
#### 2.3 Roadmap

1，先完成2.1中的基本功能，按照已经定好的四层架构来写； 2，确定2.2将使用运行时动态加载dll插件的做法，具体加载哪些插件需要在写phase1的同时逐步思考完善记录

现状（2026-12-10）：Phase 1 的 F1–F9 和 4 个验收场景完成；F10–F12、前端、设备模拟器、MCP 生产报告、插件机制和刀具管理插件完成。

接下来可以做：返修 / 让步放行、多台并行设备、登录与权限、真实设备通讯（OPC UA）、更多插件（能耗、SPC）。

<a id="story"></a>
### 3. 缸体的故事 Story

<a id="use-cases"></a>
### 4. 用例清单 Use cases

<a id="entities-rules"></a>
### 5. 实体与业务规则 Entities & rules

<a id="entities"></a>
#### 5.1 实体清单

    1, 缸体毛坯件
    2, OP20设备
    3，操作工
    4，清洗参数，压力温度
    5，泄漏值
    6，每棵螺栓的扭矩和角度
    7，工艺参数
    8，喷涂温度，时间

缸体，加工设备，人员（操作工，检验员，巡检，工艺工程师），参数（温度，压力，时间，螺栓扭矩，螺栓角度，尺寸，清洁度），状态enum（OK，NG）,

<a id="rules"></a>

#### 5.2 业务规则清单

违反规则时：参数格式错误返回 400，业务规则不允许返回 422（`DomainException`）。

| # | 规则 | 功能 | 检查位置 |
|---|------|------|----------|
| R1 | 工单生成的 SN 数不超过计划数量；报废件也计入，不退回名额 | F2 | `WorkOrder.CreateEngineBlock` |
| R2 | SN 全厂唯一；工单号全厂唯一 | F1、F2 | Application 查库 + 数据库唯一约束 |
| R3 | 只有生产中（`InProduction`）的缸体能开工、完工、放行；只有挂起（`OnHold`）的缸体能报废 | F3–F8 | `EngineBlock` |
| R4 | 工序必须在缸体的工艺路线里 | F3 | `EngineBlock.StartOperation` |
| R5 | 同一时间只能有一道工序在做：上一道没完工，不能开工新工序 | F3 | `EngineBlock.StartOperation` |
| R6 | 防跳序：上一道工序必须合格完成才能开工 | F3 | `EngineBlock.StartOperation` |
| R7 | 同一道工序只能做一次（Phase 1 不返修） | F3 | `EngineBlock.StartOperation` + 数据库唯一约束 |
| R8 | 人工判定工序（OP170）只能由质检员开工；开工人即判定人 | F3 | `EngineBlock.StartOperation` |
| R9 | 完工时上报值必须和参数规格一一对上：漏报、多报（含名称写错）、重复、数值 / 文本类型不符都拒绝 | F4 | `OperationRecord.Complete` |
| R10 | 判定标准（类型、单位、上下限）只取自路线的参数规格，不接受设备上报 | F4、F5 | `OperationRecord.Complete` |
| R11 | 有上下限的参数按闭区间 [下限, 上限] 判定，等于边界值算合格；任一参数 NG 或人工判定 NG → 工序 NG | F5 | `ProcessParameter`、`OperationRecord` |
| R12 | 人工判定工序完工时必须填 OK / NG；其他工序不能填 | F4 | `OperationRecord.Complete` |
| R13 | 工序 NG → 缸体自动挂起，不能再开工任何工序 | F6 | `EngineBlock.CompleteOperation` |
| R14 | 只有质检员能判定报废；记录判定人和时间 | F7 | `EngineBlock.Scrap` |
| R15 | 路线上全部工序（含 OP180）都合格完成才能放行；放行时记录料架号 | F8 | `EngineBlock.Release` |
| R16 | 参数规格必须和记录方式匹配（见 `RecordingMode` 表），同一道工序内参数名称不重复；配错了在写入路线时就报错 | 主数据 | `RoutingOperation` 构造函数 |
| R17 | 工艺路线发布后不修改；改工序或公差要发新版本，新工单指向新版本 | 主数据 | 约定；调整工序顺序只能通过"发新版本"（R18） |
| R18 | 调整工序顺序 = 发新版本：新顺序必须正好包含原路线的全部工序；第一道（生成 SN、打码）和最后一道（放行前检查）不能移动；顺序没变不发；新编号唯一。工序的名称、记录方式、参数规格、程序号原样带过去，顺序号重新编为 10、20… | 主数据 | `Routing.CreateVersion` + Application 查编号唯一 |

<a id="class-diagram"></a>

### 6. 类图 Class diagram

<a id="references"></a>

### 7. 参考资料 References

- 业务背景（OP 流程、设备物料人员）：见 [机加工线背景 MachiningLine](./MachiningLine.md)

