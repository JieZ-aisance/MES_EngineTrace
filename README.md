# MES_EngineTrace

### 作者: 赵婕
### Updated: 2026-12-28

- [MES_EngineTrace](#project-gitlet)
   * [Introduction](#introduction)
   * [Démarche de développement](#developpement)
   * [Démarche de déploiement](#deploiement)
   * [Maintenace](#maintenance)
   * [Démarrage rapide](#demarrage)
   * [Les références et les utiles](#utiles)


<a id="introduction"></a>
## Introduction
MES_EngineTrace 模拟汽车动力总成工厂中，发动机缸体机加工线使用的 MES 软件。
范围从铝合金铸造毛坯上线开始，到缸体加工完成、检验放行、可以送去装配为止。
按照 ISA-95 的分层（第 0 到第 4 层），MES 属于第 3 层，位于 ERP和设备的监控与控制层之间。
它接收 ERP 下达的生产订单和物料信息，向设备下发加工任务和工艺参数，采集加工结果并按 SN 追溯，再把完工、报废等汇总结果报给 ERP。

本项目的技术栈如下
- 数据库：采用postgreSQL，通过ef core（npgsql）和后端通信。
- 后端： 采用N-tier架构，共分为4层，按照依赖关系从被依赖到依赖分别是domain层，persistecen层，application层，以及api层。采用DDD 充血模式建模。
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
> 这里写每一阶段做了什么工作，不用写怎么做的。

- 第一阶段: 完成mes最小功能，一个缸体从 OP10 打码生成 SN，到 OP180 放行，每道工序在什么设备上做、结果如何、关键数据是多少，都能按 SN查出来。工序不合格时，这件缸体会被挂起，不能流到下一道。

- 第二阶段: 插件，例如刀具库管理等，动态加载到运行时。

- 第三阶段: AI Agent功能融入后端。MCP辅助生成生产报告，提供优化建议，做智慧产线。
- 

<a id="deploiement"></a>
## Démarche de déploiement(模拟工厂内网)
> 用自己创建虚拟机的方式模拟工厂部署

### 虚拟机集群概况
- 操作系统Linux Ubuntu 24.04 
- 共三台虚拟机：
   - mes-control： 安装ansible管部署，备份存储。
   - mes-app：安装firmwall，前端，Nginx，后端api。
   - mes-db： 防火墙，数据库，每日自动备份。

### 启动步骤
克隆仓库，并进入根目录：
  ```bash
  git clone git@github.com:JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  ```

需要先安装 [Multipass](https://canonical.com/multipass/install) 和 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，并留出约 3 GB 内存。脚本是 bash 写的，目前只在 macOS（Apple 芯片）上测试过。

#### 部署
1. 创建 3 台 Ubuntu 虚拟机，配置好 SSH 和 Ansible（可以重复执行）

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


<a id="maintenance"></a>
## Maintenance 


API 只监听 `mes-app` 本机，从外面连不到。检查它是否正常（应该显示"缸体 TEST 不存在"，说明 API 查过数据库了）：

```bash
multipass exec mes-app -- curl -s http://127.0.0.1:5054/engine-blocks/TEST/trace
```

前端也只监听 `mes-app` 本机。检查首页能不能打开（应该显示 `200`）：

```bash
multipass exec mes-app -- curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5295/
```

部署中途断开（例如按了 `Ctrl+C` 或断网）时，先重新执行第 3 步，再手动重启一次 API、前端和 Nginx。否则新程序或新配置可能已经复制过去，运行的却还是旧版本：

```bash
multipass exec mes-app -- sudo systemctl restart enginetrace-api enginetrace-front nginx
```

新版本有问题时，回滚到旧版本：先查看有哪些版本，再指定文件夹的名字。以后再执行第 3 步，仍然部署这个旧版本，直到重新运行 `publish.sh`，或者用 `-e release=` 指定别的版本

```bash
ls deploy/artifacts/releases
multipass exec mes-app -- cat /opt/enginetrace/release   # 最近一次部署成功的版本
multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml -e release=<版本>'
```

回滚只换 API 和前端，不会把数据库的表结构改回去。新版本只是增加了表或列时，旧程序一般还能用。新版本改名或删除了旧程序要用的列时，要做三步：

1. 用上面的命令回滚。API 检查会失败，部署停在这里，前端还是新版本，这是正常的
2. 恢复升级之前的备份（见下面）：部署新版本时，改表结构之前自动备份了一次。**升级之后写入的数据会丢失**
3. 再执行一次 `site.yaml`（不用再写 `-e release=`），把前端也换成旧版本

数据库每天 02:00 自动备份到 `mes-db` 的 `/var/backups/enginetrace`，保留 7 天。部署的新版本要改表结构时，会先备份一次；备份失败就停止部署。查看下次备份的时间和最近的结果：

```bash
multipass exec mes-db -- systemctl list-timers enginetrace-backup --no-pager
multipass exec mes-db -- sudo journalctl -u enginetrace-backup -n 20 --no-pager
```

立即备份一次（例如做危险的操作之前）：

```bash
multipass exec mes-db -- sudo systemctl start enginetrace-backup
```

备份会自动复制到 `mes-control` 的同一个文件夹，保留 30 天，这样 `mes-db` 坏了还有一份：`mes-control` 开机 5 分钟后复制一次，之后每小时一次。虚拟机不用一直开着：02:00 时关着，下次开机会补做备份。查看复制的结果：

```bash
multipass exec mes-control -- sudo journalctl -u enginetrace-backup-copy -n 20 --no-pager
multipass exec mes-control -- ls -l /var/backups/enginetrace
```

两台虚拟机都在同一台电脑上，所以电脑的硬盘坏了，或者运行了 `delete-vms.sh`，两份都会丢。正式工厂要复制到专门的备份服务器

恢复备份：先列出有哪些备份，再指定文件名。**备份之后写入的数据会从网站上消失**，所以替换之前会自动再备份一次当前数据，选错了还能恢复回来

```bash
multipass exec mes-db -- sudo ls -l /var/backups/enginetrace
multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook restore.yaml -e backup_file=<文件名>.dump'
```

- `mes-db` 上没有这个文件时，会用 `mes-control` 上的副本；也没有时，用自己放进 `deploy/backups/`（不进 git）的文件
- **当前的数据库已经损坏**：替换前的那次备份会失败，恢复也会停止，这时网站继续用原来的数据库。确认已经损坏后，在命令里加上 `-e restore_skip_backup=true` 再执行一次。损坏的数据库会改名保留（`engintrace_broken_<时间>`），不会删除
- **最后的 API 检查失败**：这时网站已经在用恢复的数据，原来的数据在 `/var/backups/enginetrace` 里时间最新的那个文件里（跳过备份时没有）
    - 备份比当前程序旧：继续执行第 3 步，补上新的表结构
    - 选错了备份：用时间最新的那个文件再恢复一次
- **中途断开**（例如按了 `Ctrl+C`）：API 可能一直停着。执行第 3 步，它会启动 API；然后重新恢复
- 数据库服务器是新的，或者数据库已经不存在：先执行第 3 步（`site.yaml`），再恢复
- 备份比当前程序旧（之后改过表结构）：恢复以后再执行一次第 3 步，补上新的表结构。如果是为了配合回滚的旧程序，看上面回滚的三步

数据库密码自动生成，保存在 `deploy/artifacts/db_password`，不进 git。

用完后永久删除这 3 台虚拟机：`deploy/vm/delete-vms.sh`

| 虚拟机        | 作用                          |
|---------------|-------------------------------|
| `mes-control` | 运行 Ansible，存放备份的副本  |
| `mes-app`     | Nginx + 前端 + API            |
| `mes-db`      | PostgreSQL                    |

已经有自己的服务器时，不需要第 1 步：在一台装了 Ansible 的电脑上，自己写一份清单（格式见 `deploy/vm/create-vms.sh` 里「生成 Ansible 清单」一段），执行 playbook 时用 `-i` 指定。要求：

- 应用服务器和数据库服务器都用 Ubuntu 24.04：PostgreSQL 16 和 .NET 10 运行时都从它的官方软件源安装
- 两台服务器都**专门给 EngineTrace 使用**：playbook 会启用防火墙，同一台服务器上的其他服务会断开。应用服务器只放行 SSH 和 80 端口；数据库服务器只放行 SSH 和来自应用服务器的 5432 端口
- 清单里的 `backup` 组是存放备份副本的机器，目前要和运行 Ansible 的是同一台。不写这一组，备份就只在数据库服务器上
- SSH 不是 22 端口时，在清单里填 `ansible_port`，防火墙会放行这个端口








<a id="demarrage"></a>
## Démarrage rapide

### 在自己的电脑上试用
1. 克隆仓库，并进入根目录：
  ```bash
  git clone git@github.com:JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  ```

2. 在仓库根目录打开终端，复制下面整段，粘贴后按回车：

```bash
  (
    set -e
    trap 'kill 0' INT EXIT
    [ -f .env ] || cp .env.example .env
    docker compose up -d --wait
    dotnet build back/src/EngineTrace.Api
    dotnet build front/src/EngineTrace.Web
    dotnet run --no-build --project back/src/EngineTrace.Api --launch-profile http &
    curl -s -o /dev/null --retry 60 --retry-delay 1 --retry-connrefused http://localhost:5054
    python3 deploy/demo/load-demo-data.py
    dotnet run --no-build --project front/src/EngineTrace.Web --launch-profile http
  )
  ```

需要先安装：[Docker](https://docs.docker.com/get-started/get-docker/)（Docker Compose 2.23.1 或更新的版本，用 `docker compose version` 查看）、[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。下面的命令都在仓库根目录执行。

1. 启动数据库

   ```bash
   cp .env.example .env
   docker compose up -d
   ```

2. 启动后端 API（终端 1）。第一次启动会自动建表，并写入演示用的工艺路线、设备、人员和工单

   ```bash
   dotnet run --project back/src/EngineTrace.Api --launch-profile http
   ```

3. 启动前端（终端 2）

   ```bash
   dotnet run --project front/src/EngineTrace.Web --launch-profile http
   ```

4. 生成一块演示缸体：刚建好的数据库里没有缸体。用 Rider、Visual Studio 或 VS Code（安装 REST Client 插件）打开
   `back/src/EngineTrace.Api/FullFlow.http`，按顺序执行全部请求，缸体 `SN-107` 会走完 OP10–OP180 并放行

5. 在浏览器打开 http://localhost:5295 ，查询 `SN-107`

停止：在两个终端里按 `Ctrl+C`，再执行 `docker compose down`（数据会保留）。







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

