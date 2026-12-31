<a id="maintenance"></a>
## Maintenance 日常维护
> 命令都在自己电脑的仓库根目录执行。下面说的「第 1 步」「第 2 步」「第 3 步」指 README 部署里的步骤：创建虚拟机、准备发布、部署。
>
> 三台 K8s 节点完全相同，下面的 `mes-k8s-1` 可以换成任何一台正常的节点。

| 遇到的情况                 | 看哪一节                                             |
|----------------------------|------------------------------------------------------|
| 想知道运行是否正常         | [检查是否正常](#check)                               |
| 网站打不开，或者显示错误   | [查看日志](#logs)，找到原因后再[重启服务](#restart)  |
| 代码改了，要更新           | [发布新版本](#release)                               |
| 新版本有问题               | [回滚到旧版本](#rollback)：换程序，不换数据          |
| 数据被误删，或数据库损坏   | [恢复备份](#restore)：换数据，不换程序               |
| 一台虚拟机坏了             | [故障手册](#failures)                                |

<a id="check"></a>
### 检查是否正常

1. 三台节点都应该是 `Ready`；pod 都应该是 `Running`，安装时用过的 `helm-install` 是 `Completed`：

   ```bash
   multipass exec mes-k8s-1 -- sudo k3s kubectl get nodes
   multipass exec mes-k8s-1 -- sudo k3s kubectl get pods -A -o wide
   ```

   数据库和每天的备份，每一行都应该是 `active`：

   ```bash
   multipass exec mes-db -- systemctl is-active postgresql@16-main enginetrace-backup.timer
   ```

2. 首页能不能打开。先看虚拟 IP 是多少，再访问它。应该显示 `200`；显示 `502` 或 `503` 说明 Traefik 正常，但它后面的前端停了；没有回答说明虚拟 IP 或 Traefik 有问题：

   ```bash
   grep virtual_ip deploy/artifacts/inventory.yaml
   curl -s -o /dev/null -w '%{http_code}\n' http://<虚拟 IP>/
   ```

3. API 能不能查到数据库。应该显示"缸体 TEST 不存在"。API 只在集群内部能访问，所以要在节点上检查：

   ```bash
   multipass exec mes-k8s-1 -- bash -c 'curl -s http://$(sudo k3s kubectl -n enginetrace get service api -o jsonpath={.spec.clusterIP}):8080/engine-blocks/TEST/trace'
   ```

4. 磁盘还剩多少。磁盘满了，数据库就不能写入，备份也会失败：

   ```bash
   for vm in mes-db mes-control mes-k8s-1 mes-k8s-2 mes-k8s-3; do echo "$vm"; multipass exec "$vm" -- df -h /; done
   ```

<a id="logs"></a>
### 查看日志

先看日志，再重启：重启后可能暂时好了，但不知道原因，下次还会发生。

```bash
multipass exec mes-k8s-1 -- sudo k3s kubectl -n enginetrace logs -l app=api --prefix --tail=50     # API，三个 pod 一起看
multipass exec mes-k8s-1 -- sudo k3s kubectl -n enginetrace logs -l app=front --prefix --tail=50   # 前端
multipass exec mes-k8s-1 -- sudo k3s kubectl -n kube-system logs deployment/traefik --tail=50      # 网站的入口
multipass exec mes-k8s-1 -- sudo k3s kubectl -n kube-system logs -l app=kube-vip --prefix --tail=50   # 虚拟 IP
multipass exec mes-k8s-1 -- sudo journalctl -u k3s -n 50 --no-pager                                # 这台节点的 K8s
multipass exec mes-db -- sudo tail -n 50 /var/log/postgresql/postgresql-16-main.log                # 数据库
```

`--tail=50` 是每个 pod 只看最后 50 行。pod 一直重启时，加上 `--previous` 看崩溃之前的日志。pod 没有启动时没有日志，用 `sudo k3s kubectl -n enginetrace describe pod <pod 的名字>` 看原因

API 日志里的 `Failed to determine the https port for redirect` 是正常的，因为内网里只用 HTTP

<a id="restart"></a>
### 重启服务

程序崩溃或虚拟机重启后，会自动启动。程序还在运行但没有反应时，才需要手动重启。K8s 一个一个地换，网站不会中断：

```bash
multipass exec mes-k8s-1 -- sudo k3s kubectl -n enginetrace rollout restart deployment/api deployment/front
```

- **部署中途断开**（例如按了 `Ctrl+C` 或断网）：重新执行第 3 步。如果断开时正在改 k3s 的设置，新设置可能还没有生效，再到每台节点上执行 `sudo systemctl restart k3s`，一台恢复 `Ready` 以后再做下一台
- **`mes-db` 的 IP 变了**：按顺序重新执行第 1 步和第 3 步
- **K8s 节点的 IP 变了**：集群记住了每台节点的 IP，重新执行部署可能不够（没有测试过）。只有一台变了时，按[更换一台节点](#replace-node)处理

<a id="release"></a>
### 发布新版本

先提交代码，打开 Docker，再重新执行第 2 步和第 3 步。只改了 `deploy/ansible/` 里的配置时，只执行第 3 步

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
cat deploy/artifacts/releases/deployed   # 最近一次部署成功的版本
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

永久删除全部 5 台虚拟机，**数据库和两台机器上的备份都会删除，无法恢复**：

```bash
deploy/vm/delete-vms.sh
```

### 针对预想故障的技术选择


> 使用虚拟ip解决一台vm挂掉后外部请求敲哪个ip的问题


<a id="failures"></a>
### 故障手册

| 坏了什么 | 网站 | 要做什么 |
|----------|------|----------|
| 一个 `api` 或 `front` 的 pod | 其他副本继续工作 | 不用处理，K8s 会自动重启或补一个。一直重启时[看日志](#logs) |
| 一台 K8s 节点 | 中断约 20 秒，约 40 秒后完全恢复；最坏大约一分钟 | [重新启动它](#node-off)；不能修复时[更换](#replace-node) |
| 两台 K8s 节点 | 虚拟 IP 消失，网站打不开；集群不能做决定 | 先让其中一台启动，集群会自动恢复 |
| `mes-db` | 能打开，但查不到数据 | 启动它。不能修复时：删除这台虚拟机，执行第 1 步和第 3 步，再[恢复备份](#restore) |
| `mes-control` | 没有影响，但是不能部署 | 启动它。不能修复时：删除这台虚拟机，执行第 1 步和第 3 步。它上面的备份副本会丢失 |

<a id="node-off"></a>
#### 一台 K8s 节点关机了

启动它就可以，它会自动回到集群：

```bash
multipass start mes-k8s-2
multipass exec mes-k8s-1 -- sudo k3s kubectl get nodes
```

- **虚拟 IP 不会搬回来**，留在接管的那台上，这是正常的：搬回来只会再中断一次
- **关机超过约 5 分钟**：K8s 会在其他节点上补 pod，它们以后也不会自己搬回来。等这台变成 `Ready`，用[重启服务](#restart)里的命令重新分配

<a id="deploy-without-node"></a>
#### 节点还没有修好，但是必须部署或回滚

有一台节点关着时，`site.yaml` 和 `restore.yaml` 会停止。要先把它从集群和清单里去掉。例如 `mes-k8s-2` 坏了：

```bash
multipass exec mes-k8s-1 -- sudo k3s kubectl delete node mes-k8s-2
K8S_VMS="mes-k8s-1 mes-k8s-3" deploy/vm/create-vms.sh
```

然后执行第 3 步。**这时只剩两台，不能再坏一台**，所以要尽快修好。

修好以后不能直接启动使用：集群已经永久删除了它，不再接受它的旧数据。要先清空它的集群数据，再加入：

```bash
multipass start mes-k8s-2
multipass exec mes-k8s-2 -- sudo k3s-killall.sh
multipass exec mes-k8s-2 -- sudo rm -rf /var/lib/rancher/k3s/server/db
K8S_VMS="mes-k8s-1 mes-k8s-3 mes-k8s-2" deploy/vm/create-vms.sh
```

再执行第 3 步，最后用[重启服务](#restart)里的命令，让 pod 重新分配到三台上。`rm` 只能在**已经从集群里删除的那一台**上执行。

<a id="replace-node"></a>
#### 更换一台节点

**正常的节点必须写在 `K8S_VMS` 的第一位，新的写在最后**：第一台负责建立集群，如果它是空的，就会建立一个新集群。`site.yaml` 发现这种情况会停止，不会改动 k3s。

例如 `mes-k8s-1` 不能修复了：

1. 从集群里删除它，等命令结束（大约 20 秒）：

   ```bash
   multipass exec mes-k8s-2 -- sudo k3s kubectl delete node mes-k8s-1
   ```

2. 删除这台虚拟机：

   ```bash
   multipass delete --purge mes-k8s-1
   ```

3. 在 `deploy/vm/config.sh` 里把顺序改成下面这样，以后也保持这个顺序：

   ```bash
   K8S_VMS="${K8S_VMS:-mes-k8s-2 mes-k8s-3 mes-k8s-1}"
   ```

4. 执行第 1 步和第 3 步。

5. 用[重启服务](#restart)里的命令，让 pod 分配到新的节点上。它们不会自己搬过去。

#### 最后的办法：没有多数节点，也不能让它们恢复

例如只有 `mes-k8s-1` 的数据还好。应用和设置都还在：

1. 进入它（`multipass shell mes-k8s-1`），删除 `/etc/rancher/k3s/config.yaml` 里 `server:` 那一行（第一台没有这一行），再让它单独成为一个集群：

   ```bash
   sudo systemctl stop k3s
   sudo k3s server --cluster-reset
   sudo systemctl start k3s
   ```

2. 还是在这一台上，删除另外两台的登记。**不能跳过**：它们还在名单里，但是没有运行，第 3 步会一直等它们：

   ```bash
   sudo k3s kubectl delete node mes-k8s-2 mes-k8s-3
   ```

3. 另外两台能启动时，按[上面的方法](#deploy-without-node)清空集群数据（`k3s-killall.sh` 和 `rm`）；不能启动时，用 `multipass delete --purge` 删除，第 1 步会重新创建。

4. 数据还好的这一台写在 `K8S_VMS` 的第一位，再执行第 1 步和第 3 步。

5. 用[重启服务](#restart)里的命令，让 pod 重新分配到三台上。
