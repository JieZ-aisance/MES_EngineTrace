# MES_EngineTrace

### 作者: 赵婕
### Updated: 2026-12-28

- [MES_EngineTrace](#project-gitlet)
   * [Introduction](#introduction)
   * [Démarche de développement](#developpement)
   * [Déploiement simulé en usine : VM et conteneurs](#deploiement_vm_k8s)
   * [Démarche de déploiement rapide avec Docker](#deploiement_docker)
   * [Les références et les utiles](#utiles)


<a id="introduction"></a>
## Introduction
MES_EngineTrace 模拟汽车动力总成工厂中，发动机缸体机加工线使用的 MES 软件。
范围从铝合金铸造毛坯上线开始，到缸体加工完成、检验放行、可以送去装配为止。
按照 ISA-95 的分层（第 0 到第 4 层），MES 属于第 3 层，位于 ERP和设备的监控与控制层之间。
它接收 ERP 下达的生产订单和物料信息，向设备下发加工任务和工艺参数，采集加工结果并按 SN 追溯，再把完工、报废等汇总结果报给 ERP。

本项目的技术栈如下
- 数据库：采用postgreSQL，通过ef core（npgsql）和后端通信。
- 后端： 采用N-tier架构，共分为4层，按照依赖关系从被依赖到依赖分别是domain层，persistence层，application层，以及api层。采用DDD 充血模式建模。
- 前端 ： 采用blazor server。在这个架构下，插件不只加新页面，还能扩展已有页面。
- 发布：依赖框架发布，运行时ASP.NET Core Runtime 10由ansible单独安装在相关虚拟机上。跨平台可用。
- 部署 ： ansible部署到装有linux系统的虚拟机集群，一台虚拟机mes-db部署数据库，一台虚拟机mes-app部署前后端，还有一台虚拟机mes- control作为控制节点。
此外，因为linux图形化系统占用内存较多，我们使用本地电脑模仿工厂工位电脑。


本项目的结构如下

```
.
├── back/                                 
│   ├── src/
│   │   ├── EngineTrace.Api/              
│   │   ├── EngineTrace.Application/     
│   │   ├── EngineTrace.Persistence/      
│   │   └── EngineTrace.Domain/           
│   └── tests/
│       ├── EngineTrace.Architecture.Tests/   
│       ├── EngineTrace.Application.Tests/
│       ├── EngineTrace.Domain.Tests/
│       └── EngineTrace.Persistence.Tests/
├── front/                                
│   └── src/
│       ├── EngineTrace.Web/              
│       └── EngineTrace.UI/               
├── deploy/                              
│   ├── ansible/                          
│   ├── app/                              
│   ├── db/                            
│   ├── demo/                      
│   └── vm/                             
└── docs/                                 
```


<a id="developpement"></a>
## Démarche de développement

- 第一阶段: 完成mes最小功能，一个缸体从 OP10 打码生成 SN，到 OP180 放行，每道工序在什么设备上做、结果如何、关键数据是多少，都能按 SN查出来。工序不合格时，这件缸体会被挂起，不能流到下一道。

- 第二阶段: 插件，例如刀具库管理等，动态加载到运行时。

- 第三阶段: AI Agent功能融入后端。MCP辅助生成生产报告，提供优化建议，做智慧产线。



<a id="deploiement_vm_k8s"></a>
## Déploiement simulé en usine : VM et conteneurs


### 虚拟机集群概况
- 操作系统Linux Ubuntu 24.04
- 因为我的个人电脑是macbook ARM芯片，不支持proxmox，因此使用multipass快速创建管理虚拟机。
- 共5台虚拟机：
   - mes-control：防火墙，安装ansible管部署，备份存储数据库备份文件的副本。
   - mes-k8s-1：k8s控制节点，防火墙，前端，后端api装在容器里。装k8s的轻量发行版k3s。nginx由k3s的ingress提供。
   - mes-k8s-2：k8s控制节点，防火墙，前端，后端api装在容器里。装k8s的轻量发行版k3s。nginx由k3s的ingress提供。
   - mes-k8s-3: k8s控制节点，防火墙，前端，后端api装在容器里。装k8s的轻量发行版k3s。nginx由k3s的ingress提供。
   - mes-db： 防火墙，数据库直接装在虚拟机上，每日自动备份。
  
### k8s管理下的容器集群概况
> 这里写k8s集群的概况，不按照虚拟机划分
> 使用虚拟ip（kube_vip)解决一台vm挂掉后外部请求敲哪个ip的问题
- 使用k3s，它是k8s的轻量发行版
- 部署一个控制节点 controle-plane在mes-k8s-1上，以及一个工作节点在mes-k8s-2上。
- pod里的内容 api front 的镜像


### 启动步骤
克隆仓库，并进入根目录：
  ```bash
  git clone git@github.com:JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  ```

需要先安装 [Multipass](https://canonical.com/multipass/install) 和 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，并留出约 3 GB 内存。脚本是 bash 写的，目前只在 macOS（Apple 芯片）上测试过。

#### 部署
1. 创建 4 台 Ubuntu 虚拟机，配置好 SSH 和 Ansible（可以重复执行）

   ```bash
   deploy/vm/create-vms.sh
   ```
   







2. 准备发布：编译好文件给服务器（mes-app）运行

   ```bash
   deploy/app/publish.sh
   ```

3. 一键部署

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml'
   ```
   
#### 查看效果
4. 查看虚拟机的IP，本机扮演工厂工位电脑，本机浏览器打开mes-app所在的IP地址，
   ```bash
   multipass list
   ```

5. 写入演示数据（1 张工单、4 块缸体，可以重复执行），然后在页面上查询下面的 SN。

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook demo-data.yaml'
   ```

   | SN       | 状态                                       |
   |----------|--------------------------------------------|
   | `SN-107` | 走完 18 道工序，已放行                     |
   | `SN-201` | OP60 泄漏超差，已报废                      |
   | `SN-202` | OP150 缸孔直径超差，挂起，等待处置         |
   | `SN-301` | 生产中，做完了 OP40                        |

   不执行这一步，查询任何 SN 都会显示"不存在"，这是正常的

虚拟机的 IP 变化后（例如重建了虚拟机），要按顺序重跑第 1 步和第 3 步



<a id="deploiement_docker"></a>
## Démarche de déploiement rapide avec Docker
 ```
  浏览器 → front（Blazor）→ api（.NET）→ db（PostgreSQL）
  ```

我们使用在docker容器中运行各个部分的镜像，
其中，后端api，前端各自打包自己的镜像，
而数据库postegreSQL用官方镜像。

只需要安装 [Docker Desktop](https://www.docker.com/products/docker-desktop/)，不需要 .NET、Python 或 PostgreSQL。

快速启动命令
  ```bash
  git clone https://github.com/JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  docker compose -f deploy/docker/compose.yaml up --build
  ```

第一次要下载镜像，需要等几分钟。看到 `changes: 92` 后，打开 http://localhost:8080 ，查询下面的 SN：

| SN | 状态 |
  |----|------|
| `SN-107` | 可交付装配 |
| `SN-201` | 报废 |
| `SN-202` | 挂起 |
| `SN-301` | 生产中 |

按 `Ctrl+C` 停止。删除容器和全部演示数据：

  ```bash
  docker compose -f deploy/docker/compose.yaml down -v
  ```




<a id="utiles"></a>
## Les références et les utiles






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

## 可观测性软件
Grafana， otel， splunk

## AI 融入

MCP曾实时总结生成生产报告，包含产量，故障率，等 

## 发布方式
1. 依赖框架发布： 部署到一台linux虚拟机
2. 自包含发布


## agent 记忆管理

cd /Users/jie_zhao_2025/MES_EnginTrace/back
claude --resume julie-dev

另外两个窗口用 claude --resume louis-reviewer 和 claude --resume guillaume-acceptance。
