## Domain Analysis — EngineTrace

### Author: Jie ZHAO
### Updated: 2026-11-29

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

```
工艺（Process）               怎么把毛坯变成成品的整套方法
 └── 工艺路线（Routing）       按顺序排列的一串工序：OP10 → OP20 → … → OP180
      └── 工序（Operation，OP）  在一个工位、一次装夹里连续完成的一组加工
           ├── 工步（Step）      工序里的具体动作：铣顶面、钻 4 个孔、攻丝……
           ├── 工艺参数          转速、进给、温度、扭矩、试漏压力……
           ├── 设备 / 工位        在哪台机器上做
           ├── 工装刀具          用什么夹具、刀具
           └── 检验要求          这道工序做完要测什么、标准是多少
```

| 中文 | English | Français | 代码中的类 |
|---|---|---|---|
| 工艺路线 | Routing | Gamme de fabrication | `Routing` |
| 工序 | Operation | Opération | `RoutingOperation` |
| 工步 | Step | Phase / étape | （Phase 1 不建模） |
| 工艺参数 | Process parameter | Paramètre de procédé | `ProcessParameter` |
| 工位 / 设备 | Workstation / Equipment | Poste / Équipement | `Workstation`、`Equipment` |
| 工装刀具 | Fixture / Tool | Montage / Outil | Phase 2 |
| 检验要求 | Inspection item | Point de contrôle | `InspectionItem` |


<a id="scope"></a>
### 2. 范围划分 Scope
参见README中的 ERP, MES, PLC(CNC)职责界限 -- 依据 ISA 95

<a id="phase1"></a>
#### 2.1 Phase 1 — MVP Minimum Viable Product

一个缸体从 OP10 打码生成 SN，到 OP180 放行，
每道工序在什么设备上做、结果如何、关键数据是多少，
都能按 SN 查出来。工序不合格时，这件缸体会被挂起，
不能流到下一道。

- 产品：仅缸体，1 条工艺路线（OP10–OP180）
- 功能：工单接收（模拟）/ SN 生成与批次绑定 / 工序开工完工 / 测量值判定 / NG 挂起 / 放行 / SN 追溯查询

<a id="phase2"></a>
#### 2.2 Phase 2 — 插件

<a id="roadmap"></a>
#### 2.3 Roadmap


<a id="story"></a>
### 3. 缸体的故事 Story


<a id="use-cases"></a>
### 4. 用例清单 Use cases


<a id="entities-rules"></a>
### 5. 实体与业务规则 Entities & rules

<a id="entities"></a>
#### 5.1 实体清单

<a id="rules"></a>
#### 5.2 业务规则清单


<a id="class-diagram"></a>
### 6. 类图 Class diagram


<a id="references"></a>
### 7. 参考资料 References

- 业务背景（OP 流程、设备物料人员）：见 [机加工线背景 MachiningLine](./MachiningLine.md)

