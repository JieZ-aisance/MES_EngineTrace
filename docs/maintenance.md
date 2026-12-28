<`a id="maintenance"></a>
## Maintenance 日常维护
> 命令都在自己`电脑的仓库根目录执行。下面说的「第 2 步」「第 3 步」指上面部署里的步骤。

| 遇到的情况                 | 看哪一节                                             |
|----------------------------|------------------------------------------------------|
| 想知道运行是否正常         | [检查是否正常](#check)                               |
| 网站打不开，或者显示错误   | [查看日志](#logs)，找到原因后再[重启服务](#restart)  |
| 代码改了，要更新           | [发布新版本](#release)                               |
| 新版本有问题               | [回滚到旧版本](#rollback)：换程序，不换数据          |
| 数据被误删，或数据库损坏   | [恢复备份](#restore)：换数据，不换程序               |

<a id="check"></a>
### 检查是否正常

1. 服务是否在运行。每一行都应该是 `active`：

   ```bash
   multipass exec mes-app -- systemctl is-active nginx enginetrace-front enginetrace-api
   multipass exec mes-db -- systemctl is-active postgresql@16-main enginetrace-backup.timer
   ```

2. 首页能不能打开。应该显示 `200`；显示 `502` 说明 Nginx 正常，但它后面的前端停了：

   ```bash
   multipass exec mes-app -- curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1/
   ```

3. API 能不能查到数据库。应该显示"缸体 TEST 不存在"。API 只监听 `mes-app` 本机，所以要在 `mes-app` 上检查：

   ```bash
   multipass exec mes-app -- curl -s http://127.0.0.1:5054/engine-blocks/TEST/trace
   ```

4. 磁盘还剩多少。磁盘满了，数据库就不能写入，备份也会失败：

   ```bash
   multipass exec mes-app -- df -h /
   multipass exec mes-db -- df -h /
   multipass exec mes-control -- df -h /
   ```

<a id="logs"></a>
### 查看日志

先看日志，再重启：重启后可能暂时好了，但不知道原因，下次还会发生。

```bash
multipass exec mes-app -- sudo journalctl -u enginetrace-api -n 50 --no-pager      # API
multipass exec mes-app -- sudo journalctl -u enginetrace-front -n 50 --no-pager    # 前端
multipass exec mes-app -- sudo tail -n 50 /var/log/nginx/error.log                 # Nginx
multipass exec mes-db -- sudo tail -n 50 /var/log/postgresql/postgresql-16-main.log   # 数据库
```

`-n 50` 是只看最后 50 行。API 日志里的 `Failed to determine the https port for redirect` 是正常的，因为内网里只用 HTTP

<a id="restart"></a>
### 重启服务

程序崩溃或虚拟机重启后，服务会自动启动。程序还在运行但没有反应时，才需要手动重启：

```bash
multipass exec mes-app -- sudo systemctl restart enginetrace-api enginetrace-front nginx
```

- **部署中途断开**（例如按了 `Ctrl+C` 或断网）：先重新执行第 3 步，再用上面的命令重启一次。否则新程序或新配置可能已经复制过去，运行的却还是旧版本
- **虚拟机的 IP 变了**：按顺序重新执行第 1 步和第 3 步

<a id="release"></a>
### 发布新版本

先提交代码，再重新执行第 2 步和第 3 步。只改了 `deploy/ansible/` 里的配置时，只执行第 3 步

```bash
deploy/app/publish.sh
multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml'
```

新版本要改数据库的表结构时，会先自动备份一次；备份失败就停止部署

<a id="rollback"></a>
### 回滚到旧版本

先查看有哪些版本，再指定文件夹的名字。以后再执行第 3 步，仍然部署这个旧版本，直到重新运行 `publish.sh`，或者用 `-e release=` 指定别的版本

```bash
ls deploy/artifacts/releases
multipass exec mes-app -- cat /opt/enginetrace/release   # 最近一次部署成功的版本
multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml -e release=<版本>'
```

回滚只换 API 和前端，不会把数据库的表结构改回去。新版本只是增加了表或列时，旧程序一般还能用。新版本改名或删除了旧程序要用的列时，要做三步：

1. 用上面的命令回滚。API 检查会失败，部署停在这里，前端还是新版本，这是正常的
2. 恢复升级之前的备份（见下面）：部署新版本时，改表结构之前自动备份了一次。**升级之后写入的数据会丢失**
3. 再执行一次 `site.yaml`（不用再写 `-e release=`），把前端也换成旧版本

<a id="backup"></a>
### 备份

数据库每天 02:00 自动备份到 `mes-db` 的 `/var/backups/enginetrace`，保留 7 天。查看下次备份的时间和最近的结果：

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

<a id="restore"></a>
### 恢复备份

先列出有哪些备份，再指定文件名。**备份之后写入的数据会从网站上消失**，所以替换之前会自动再备份一次当前数据，选错了还能恢复回来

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

### 没有包含的

监控和报警、HTTPS、登录与权限。服务停止或备份失败时，不会有人收到通知，要自己检查

## 其他部署说明

### 数据库密码

自动生成，保存在 `deploy/artifacts/db_password`，不进 git

### 删除虚拟机

永久删除这 3 台虚拟机，**数据库和两台机器上的备份都会删除，无法恢复**：

```bash
deploy/vm/delete-vms.sh
```

### 部署到自己的服务器

已经有自己的服务器时，不需要第 1 步：在一台装了 Ansible 的电脑上，自己写一份清单（格式见 `deploy/vm/create-vms.sh` 里「生成 Ansible 清单」一段），执行 playbook 时用 `-i` 指定。要求：

- 应用服务器和数据库服务器都用 Ubuntu 24.04：PostgreSQL 16 和 .NET 10 运行时都从它的官方软件源安装
- 两台服务器都**专门给 EngineTrace 使用**：playbook 会启用防火墙，同一台服务器上的其他服务会断开。应用服务器只放行 SSH 和 80 端口；数据库服务器只放行 SSH 和来自应用服务器的 5432 端口
- 清单里的 `backup` 组是存放备份副本的机器，目前要和运行 Ansible 的是同一台。不写这一组，备份就只在数据库服务器上
- SSH 不是 22 端口时，在清单里填 `ansible_port`，防火墙会放行这个端口



