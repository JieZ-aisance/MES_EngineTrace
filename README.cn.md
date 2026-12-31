<a id="mes-enginetrace"></a>
# MES_EngineTrace🇨🇳

### 作者: 赵婕
### Updated: 2026-12-31

- [MES_EngineTrace](#mes-enginetrace)
   * [Introduction](#introduction)
   * [Démarche de développement avec AI Agents](#developpement)
   * [Déploiement simulé en usine : VM et conteneurs](#deploiement_vm_k8s)
   * [Démarche de déploiement rapide avec Docker](#deploiement_docker)
   * [Intégration de l'IA MCP](#ai-mcp)
   * [Les références et les utiles](#utiles)


<a id="introduction"></a>
## Introduction
MES_EngineTrace 模拟汽车动力总成工厂中，发动机缸体机加工线使用的 MES 软件。
范围从铝合金铸造毛坯上线开始，到缸体加工完成、检验放行、可以送去装配为止。
按照 ISA-95 的分层（第 0 到第 4 层），MES 属于第 3 层，位于 ERP和设备的监控与控制层之间。
它接收 ERP 下达的生产订单和物料信息，向设备下发加工任务和工艺参数，采集加工结果并按 SN 追溯，再把完工、报废等汇总结果报给 ERP。

本项目的技术栈如下
- 数据库：采用PostgreSQL，通过ef core（npgsql）和后端通信。
- 后端： 采用N-tier架构，共分为4层，按照依赖关系从被依赖到依赖分别是domain层，persistence层，application层，以及api层。采用DDD 充血模式建模。
- 前端 ： 采用blazor server。在这个架构下，插件不只加新页面，还能扩展已有页面。
- 发布：依赖框架发布，api 和 front 各构建成一个 Docker 镜像，.NET 运行时在镜像里。
- 部署 ：创建5台虚拟机的集群由ansible管理。一台虚拟机mes-control作为控制节点使用ansible管理其他虚拟机，
一台虚拟机mes-db部署数据库，其余三台虚拟机mes-k8s-1,mes-k8s-2, mes-k8s-3作为k8s的三个控制节点，由 Ansible 把镜像导入三台节点，运行在pod中。
此外，因为linux图形化系统占用内存较多，我们使用本地电脑模仿工厂工位电脑。


本项目的结构如下

```text
.
├── back/
│   ├── src/
│   │   ├── EngineTrace.Api/
│   │   ├── EngineTrace.Application/
│   │   ├── EngineTrace.Domain/
│   │   └── EngineTrace.Persistence/
│   └── tests/
│       ├── EngineTrace.Application.Tests/
│       ├── EngineTrace.Architecture.Tests/
│       ├── EngineTrace.Domain.Tests/
│       └── EngineTrace.Persistence.Tests/
├── deploy/
│   ├── ansible/
│   │   ├── group_vars/
│   │   └── roles/
│   ├── app/
│   ├── db/
│   ├── demo/
│   ├── docker/
│   └── vm/
├── docs/
└── front/
    └── src/
        ├── EngineTrace.UI/
        └── EngineTrace.Web/
```


<a id="developpement"></a>
## Démarche de développement avec AI Agents


### AI Agent角色功能设置及记忆管理待完成
  - Julie-dev
  - Louis-Reviewer
  - Guillaume-Acceptance

### 开发阶段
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
   - mes-k8s-1：k8s控制节点，防火墙，前端，后端api装在容器里。装k8s的轻量发行版k3s。Traefik 由k3s的ingress提供。
   - mes-k8s-2：k8s控制节点，防火墙，前端，后端api装在容器里。装k8s的轻量发行版k3s。Traefik由k3s的ingress提供。
   - mes-k8s-3: k8s控制节点，防火墙，前端，后端api装在容器里。装k8s的轻量发行版k3s。Traefik由k3s的ingress提供。
   - mes-db： 防火墙，数据库直接装在虚拟机上，每日自动备份。
  
### k8s管理下的容器集群概况

> 使用虚拟ip（kube_vip)解决一台vm挂掉后外部请求敲哪个ip的问题
- 使用k3s，它是k8s的轻量发行版
- 部署3个控制节点 controle-plane分别在mes-k8s-1,mes-k8s-2和mes-k8s-3上。
- pod里的内容 api front 的镜像


### 启动步骤
克隆仓库，并进入根目录：
  ```bash
  git clone git@github.com:JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  ```

需要先安装 [Multipass](https://canonical.com/multipass/install) 和 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)和 [Docker Desktop](https://www.docker.com/products/docker-desktop/)，并留出约 8 GB 内存。脚本是 bash 写的，目前只在 macOS（Apple 芯片）上测试过。

#### 部署
1. 创建 5 台 Ubuntu 虚拟机，配置好 SSH 和 Ansible（可以重复执行）

   ```bash
   deploy/vm/create-vms.sh
   ```
   

2. 发布应用程序的一个版本，包括构建api，front镜像和数据库建表

   ```bash
   deploy/app/publish.sh
   ```

3. 在vm集群的控制机上用ansible部署

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml'
   ```
   
#### 演示
打开第 1 步最后显示的虚拟 IP，例如 http://192.168.252.200


4. 写入演示数据（1 张工单、4 块缸体，可以重复执行），然后在页面上查询下面的 SN。

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook demo-data.yaml'
   ```

   | SN       | 状态                                       |
   |----------|--------------------------------------------|
   | `SN-107` | 走完 18 道工序，已放行                     |
   | `SN-201` | OP60 泄漏超差，已报废                      |
   | `SN-202` | OP150 缸孔直径超差，挂起，等待处置         |
   | `SN-301` | 生产中，做完了 OP40                        |

5. 演示部署故障
   - 虚拟ip所在的虚拟机挂了后，虚拟ip换到活着的虚拟机上 此处的mes-k8s-1要根据实际的情况修改vm名称

     ```bash
      multipass stop mes-k8s-1
      ```

   - pod 挂了
     查看有哪些pod,在控制节点上执行，此处是mes-k8s-1,2,3任意
     ```bash
     sudo k3s kubectl get pods -n enginetrace
        ```
     删除pod的命令行：
     ```bash
     sudo k3s kubectl delete pod <podName> -n enginetrace
        ```


<a id="deploiement_docker"></a>
## Démarche de déploiement rapide avec Docker
 ```
  浏览器 → front（Blazor）→ api（.NET）→ db（PostgreSQL）
  ```

我们使用在docker容器中运行各个部分的镜像，
其中，后端api，前端各自打包自己的镜像，
而数据库PostgreSQL用官方镜像。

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

1. 同类参考MES软件 qcadoo: https://github.com/qcadoo/mes
2. 汽车动力总成发动机缸体精加工参考资料：/Users/jie_zhao_2025/MES_EnginTrace/docs/MachiningLine.md



<a id="ai-mcp"></a>
## Intégration de l'IA（第三阶段，计划中）
计划通过 MCP 生成生产报告：产量、合格率、报废原因



