## MES demo pour CNC phrase  🇫🇷

### Author: Jie ZHAO, recherche active un CDI/CDD.
### Updated: 2026-11-29

- [MES demo](#project-gitlet)
    * [backgroud](#bg)
    * [CNC intro](#cnc)
    * [OP](#op)
    * [Démarrage rapide](#materials_workers)
    * [les références et les utiles](#utiles)



<a id="bg"></a>
### MES应用阶段：选择毛坯件进cnc中心后和缸体缸盖组装前的阶段

<a id="cnc"></a>
### CNC流程：包含整条机加工线：CNC 加工之后还有清洗、试漏、三坐标测量、终检，这些设备不是 CNC，但都在机加工线上，缸体做完它们才算真正"可以去装配"



<a id="op"></a>
### 工序

| OP | 工序 | 类型 | 主要来源 | MES 在这一步记录什么 |
|---|---|---|---|---|
| **OP10** | 定基准 + 粗铣底面和止推面，**生成 SN 并激光打码** | CNC + 打码 | 旧 PDF、雷诺日产 OP10、打码是我们的设计 | 毛坯浇铸批次 → SN 绑定，追溯起点 |
| OP20 | 粗加工前端面、顶面，粗镗缸孔 | CNC | 雷诺日产 OP20、MAPAL 缸孔预加工 | 设备、刀具、操作工 |
| OP30 | 粗加工后端面和水道 | CNC | 雷诺日产 OP30 | 同上 |
| OP40 | 钻孔攻丝：轴承盖螺栓孔、油道孔，水泵孔半精加工 | CNC | 雷诺日产 OP40、MAPAL 水泵孔 | 同上 |
| OP50 | 中间清洗 | 清洗 | 雷诺日产 OP50 | 清洗参数（压力、温度） |
| OP60 | 中间试漏（油道、曲轴箱、水套） | 试漏 | 雷诺日产 OP60 | **逐件泄漏值**，不合格挂起 |
| OP70 | 装主轴承盖，多轴拧紧 | 装配 | 雷诺日产 OP70、旧 PDF 第 8 步 | **每颗螺栓的扭矩和角度** |
| OP80 | 缸孔粗化 | 表面处理 | 雷诺日产 OP80 | 工艺参数 |
| OP90 | 预热 → 缸孔喷涂 → 冷却 | 涂层 | 雷诺日产 OP90–110 | 温度、时间（预热 117°C 保持 15 分钟） |
| OP100 | 精铣顶面，缸孔上沿倒角 | CNC | 雷诺日产 OP120、MAPAL 密封面 | 设备、刀具 |
| OP110 | 精加工曲轴孔、油封孔、止推面，精铣定位销孔和端面 | CNC | 雷诺日产 OP140–150、MAPAL 曲轴轴承孔 | 设备、刀具 |
| OP120 | 精镗缸孔 | CNC | 雷诺日产 OP160、MAPAL 缸孔精加工 | 刀具补偿值 |
| OP130 | 珩磨 + 分级 | 珩磨 | 雷诺日产 OP170、旧 PDF 第 16 步 | **每个缸孔的等级** |
| OP140 | 最终清洗 | 清洗 | 雷诺日产 OP180 | 清洁度 |
| OP150 | 测量：曲轴孔、缸孔、缸孔气孔 | 测量 | 雷诺日产 OP190–210 | **关键尺寸测量值** |
| OP160 | 装堵塞 + 最终试漏 | 装配 + 试漏 | 雷诺日产 OP220–230 | 泄漏值 |
| OP170 | 裂纹检测 + 最终目视检查 | 检验 | 雷诺日产 OP240–250 | 检验结果、检验员 |
| **OP180** | **放行，交付装配** | MES 动作 | 我们的范围定义 | SN 状态变为"可交付装配"，记录料架号 |


<a id="materials_workers"></a>
### 每一步工序用到的机器也原材料以及参加生产的工人



<a id="utiles"></a>
### 参考资料
#### 主要参考（OP 流程表中引用）

1. **雷诺日产**：Hisariya, A. K. & Khan, S. (2022). *Investigation on Process Capability of Cylinder Head and Cylinder Block of HR10 Engine with Suitable Rectification Techniques*. Hindustan Institute of Technology & Science, Chennai. 研究对象：Renault Nissan Automotive India（RNAIPL）Oragadam 工厂，缸体线 OP10–OP250、缸盖线 OP10–OP140。[PDF](https://hindustanuniv.ac.in/assets/naac/CA/1_3_4/1444_Shehzad_Khan.pdf)

2. **MAPAL**：MAPAL. *Combustion Engine*（刀具与加工方案手册，V1.0.0）。缸体部分：缸孔、水泵孔、曲轴轴承孔、密封面的加工步骤与公差要求。[PDF](https://mapal.com/medias/sys_master/root/h02/h6e/10702246051870/MAPAL_Combustion-Engine_EN__v1-0-0/MAPAL-Combustion-Engine-EN-v1-0-0.pdf) · [网页版](https://mapal.com/en/cylinder.crankcase)

3. **旧 PDF**：*Trends in Engine Components' Machining*（第 3 章，作者与出处不详，最早见于 2012 年）。缸体机加工线 16 步工序框架，仅作参考。[PDF](https://drishtikona.com/wp-content/uploads/2012/08/ch3.pdf) · [Scribd 转载](https://www.scribd.com/doc/72021077/ch3-1)

#### 补充阅读

4. Li, F., Du, S. & Zhao, C. (2026). *State space modeling of variation propagation in multistage machining systems with generalized fixture layouts: A case study from an engine manufacturing enterprise*. Proceedings of the Institution of Mechanical Engineers, Part B: Journal of Engineering Manufacture. DOI: [10.1177/09544054261434877](https://doi.org/10.1177/09544054261434877)。四缸缸体 OP10–OP60 的定位基准与三坐标测量。[PDF](https://me.sjtu.edu.cn/upload/ueditor/file/20260326/1774508915849755.pdf)

5. US Patent 6,438,835. *Method and system for manufacturing a cylinder head*. 缸盖 CNC 加工、清洗、试漏、压装的 OP 顺序。[PDF](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/6438835)

6. mtu Solutions (Rolls-Royce Power Systems) (2025). *How do we make... a crankcase?* 从铸件毛坯到可装配缸体的四个生产阶段。[链接](https://mtu-solutions.com/na/en/stories/technology/fabrication-assembly/how-do-we-make-a-crankcase.html)

7. HELLER. *Production System Combines Core Competency with Complementary Technologies*. 交钥匙缸体线：加工中心与珩磨、清洗、测量测试设备的集成。[链接](https://mfgnewsweb.com/archives/4/54338/Applying-Technology-may19/Production-System-Combines-Core-Competency-with-Complementary-Technologies.aspx)

8. SW Machines. *HAL expands new production line with SW equipment*. 年产 60 万件、六种变型的汽车缸体线，按单元冗余布置。[链接](https://sw-machines.com/us/blog/hal-expands-new-production-line-with-sw-equipment/)