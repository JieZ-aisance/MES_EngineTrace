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
### 每道工序的设备、工装刀具、物料与人员


#### 全线通用

**通用设备**
- 上下料：桁架机械手（gantry loader）或机器人，工序之间的辊道输送线、缓冲区
- 切屑与冷却液：排屑机、中央冷却液过滤系统
- 刀具管理：刀具预调仪（如 Zoller）、刀具室（刀柄、刀片库存、重磨）
- 公用设施：压缩空气、电力、产线 PLC / 线控系统、工位终端（扫码枪、操作屏）

**通用人员角色**
| 角色 | 主要职责 |
|---|---|
| 操作工 | 上下料、扫码开工完工、首件确认、日常点检 |
| 班组长 | 排班、派工、处理异常、产量跟踪 |
| 刀具调整工 | 换刀、对刀、刀具预调、刀具寿命管理 |
| 设备维修工（机械 / 电气） | 故障维修、预防性保养 |
| 工艺工程师 | 工艺路线、加工程序、工艺参数 |
| 质量检验员 / 计量技术员 | 首件检验、巡检、三坐标测量、不合格品处理 |
| 物流员 | 毛坯上线、成品下线、料架周转 |

**通用耗材**
- 切削液（乳化液）或微量润滑油（MQL）
- 压缩空气、清洗剂、防锈剂

---

#### OP10 定基准 + 粗铣底面和止推面，生成 SN 并激光打码
- **设备**：卧式加工中心（四轴，带托盘交换，如 Heller、Grob、Makino）；激光打码机（光纤激光）；DMC 读码相机
- **工装 / 刀具**：OP10 专用定位夹具（以毛坯铸造定位点定位，液压夹紧）；可转位刀片面铣刀；刀柄（HSK 接口）
- **物料**：毛坯缸体（铝合金，带浇铸批次号）；切削液
- **人员**：操作工（上料、录入或扫描浇铸批次、确认打码可读）、刀具调整工

#### OP20 粗加工前端面、顶面，粗镗缸孔
- **设备**：卧式加工中心
- **工装 / 刀具**：一面两销定位夹具（以 OP10 加工面为基准）；面铣刀；粗镗刀（可转位刀片，铝合金用 PCD 刀片）
- **物料**：OP10 完成的缸体；切削液
- **人员**：操作工、刀具调整工

#### OP30 粗加工后端面和水道
- **设备**：卧式加工中心
- **工装 / 刀具**：一面两销夹具；面铣刀、立铣刀、钻头
- **物料**：上道工序缸体；切削液
- **人员**：操作工、刀具调整工

#### OP40 钻孔攻丝：轴承盖螺栓孔、油道孔，水泵孔半精加工
- **设备**：卧式加工中心（主轴中心出水，高压内冷）
- **工装 / 刀具**：一面两销夹具；麻花钻、深孔钻（枪钻，用于长油道孔）、丝锥或挤压丝锥；PCD 台阶镗刀（水泵孔）
- **物料**：上道工序缸体；切削液（高压内冷）
- **人员**：操作工、刀具调整工（丝锥、深孔钻磨损快，换刀频繁）

#### OP50 中间清洗
- **设备**：清洗机（喷淋 / 定点喷射，如 Dürr Ecoclean），吹干装置
- **工装 / 配件**：清洗托架、喷嘴、过滤器
- **物料**：清洗剂、水、防锈剂、压缩空气
- **人员**：操作工（监控清洗液浓度和温度）

#### OP60 中间试漏（油道、曲轴箱、水套）
- **设备**：试漏机（压降法或流量法，如 ATEQ）
- **工装 / 配件**：密封夹具（按油道、曲轴箱、水套分回路封堵）、密封圈；泄漏标准件（用于每班校验）
- **物料**：干燥压缩空气
- **人员**：操作工；质量技术员（试漏机校验、不合格件判定）

#### OP70 装主轴承盖，多轴拧紧
- **设备**：多轴拧紧机（扭矩 + 角度监控，如 Atlas Copco）；螺栓送料器；机器人或人工放置轴承盖
- **工装 / 配件**：轴承盖定位工装；防错检测（轴承盖方向、位置）
- **物料**：主轴承盖（成套配对）、轴承盖螺栓
- **人员**：操作工、质量技术员（拧紧曲线异常判定）

#### OP80 缸孔粗化
- **设备**：缸孔粗化专机或加工中心（机械粗化）
- **工装 / 刀具**：缸孔粗化刀具
- **物料**：上道工序缸体；切削液或干式
- **人员**：操作工、刀具调整工

#### OP90 预热 → 缸孔喷涂 → 冷却
- **设备**：预热炉；缸孔喷涂设备（旋转喷枪伸入缸孔，如 Oerlikon Metco）；冷却通道；烟尘抽排系统
- **工装 / 配件**：遮蔽工装（保护非喷涂区域）、喷枪耗件（喷嘴、电极）
- **物料**：喷涂丝材或粉末（钢基涂层材料）、雾化气体（压缩空气或氮气）
- **人员**：操作工、涂层工艺技术员（喷涂参数、涂层厚度抽检）

#### OP100 精铣顶面，缸孔上沿倒角
- **设备**：卧式加工中心
- **工装 / 刀具**：一面两销夹具；PCD 精铣面铣刀（密封面，要求平面度、无毛刺）；倒角刀
- **物料**：上道工序缸体；MQL 或干式
- **人员**：操作工、刀具调整工

#### OP110 精加工曲轴孔、油封孔、止推面，精铣定位销孔和端面
- **设备**：卧式加工中心或镗孔专机
- **工装 / 刀具**：一面两销夹具；精密镗杆（带支承，保证各轴承档同轴度）；铰刀（定位销孔）；面铣刀
- **物料**：上道工序缸体；切削液
- **人员**：操作工、刀具调整工

#### OP120 精镗缸孔
- **设备**：精镗专机或卧式加工中心（带刀具补偿功能）
- **工装 / 刀具**：精镗刀（微调刀夹，可自动补偿）；在线气动量仪（可选）
- **物料**：上道工序缸体；切削液
- **人员**：操作工、刀具调整工（记录补偿值）

#### OP130 珩磨 + 分级
- **设备**：立式多轴珩磨机（如 Nagel、Gehring）；在线气动测量；分级标记装置（打码或刻印）
- **工装 / 刀具**：珩磨头、金刚石珩磨油石
- **物料**：上道工序缸体；珩磨油
- **人员**：操作工、刀具调整工（油石更换）

#### OP140 最终清洗
- **设备**：高压清洗机（含高压去毛刺喷射）、真空干燥机
- **工装 / 配件**：清洗托架、喷嘴、过滤器；清洁度检测设备（实验室抽检：冲洗过滤 + 显微镜颗粒分析）
- **物料**：清洗剂、水、防锈剂
- **人员**：操作工；质量技术员（清洁度抽检）

#### OP150 测量：曲轴孔、缸孔、缸孔气孔
- **设备**：自动测量站（气动量仪测孔径、圆度）；缸孔气孔检测设备（视觉或内窥镜）；恒温计量室三坐标测量机（抽检，如 Zeiss）
- **工装 / 配件**：测量夹具、标准件（量仪校准用）
- **物料**：无
- **人员**：操作工；计量技术员（三坐标编程与抽检）

#### OP160 装堵塞 + 最终试漏
- **设备**：堵塞压装机；螺纹堵塞拧紧装置；涂胶装置；试漏机
- **工装 / 配件**：压装工装、试漏密封夹具、泄漏标准件
- **物料**：碗形堵塞、螺纹堵塞、密封胶、干燥压缩空气
- **人员**：操作工；质量技术员

#### OP170 裂纹检测 + 最终目视检查
- **设备**：裂纹检测设备（涡流或视觉检测）；目视检查台（专用照明）
- **工装 / 配件**：检查工装、不合格标签
- **物料**：无
- **人员**：质量检验员（最终判定合格或不合格）

#### OP180 放行，交付装配
- **设备**：最终扫码站；标签打印机（法国汽车行业常用 Galia 标签）；叉车或 AGV
- **工装 / 配件**：周转料架（每个料架固定数量的缸体）
- **物料**：防锈剂（防锈喷涂）、包装保护件
- **人员**：操作工或物流员（扫码装架、打印标签、送往装配或缓冲区）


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