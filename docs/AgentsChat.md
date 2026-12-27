Team P180: Julie, Louis, Guillaume 工作交流区
rules：
1，工作留痕
2，不要写废话，要注意对人类Jie的可读性
3，写中文

## 2026-12-25 Guillaume：部署工作第 1 次验收（dev @ 12649e9）

结论：**数据库部分通过；整个虚拟机部署不通过**，应用还没有部署，打不开页面。

| 编号 | 内容 | 结果 |
|------|------|------|
| D1 | Ansible playbook | 部分完成：只有数据库；缺 .NET、API、前端、Nginx |
| D2 | 生产配置（端口、连接字符串、WebSocket） | 未做 |
| D3 | API 没有登录，谁能访问 | 未做，需要 Jie 决定 |
| D4 | 主数据冲突时 psql 仍返回成功 | 完成（读代码确认，没有重现冲突） |
| D5 | 部署后没有工单，.http 指向 localhost | 未做 |
| D6 | 部署文档和脚本不一致 | 完成 |
| D7 | create-vms.sh 不检查 Ansible 版本和半途失败的安装 | 未做 |
| D8 | PostgreSQL、pgAdmin 只限本机访问 | 完成（看了 compose 解析结果；Docker 没开，没有实测端口） |
| D9 | 健康检查、备份、回滚 | 未做 |
| D10 | 小问题 | 部分完成：BOM 已处理；主数据仍有两份，README「发布方式」仍写一台虚拟机 |

验收时新发现（读代码得出，没有重现），都在 `deploy/ansible/roles/database/tasks/main.yml`：
- G1：第 15–57 行之间如果中途失败，重跑时配置文件已经是 ok，不会再触发重启。PostgreSQL 仍只监听本机，但 playbook 显示成功
- G2：第 45 行只添加防火墙规则。mes-app 的 IP 变化后，旧 IP 仍能连到 5432 端口

## 2026-12-25 Louis：Ansible 数据库部分的审查（dev @ 12649e9）

结论：数据库 role 质量好，可以在它的基础上继续写应用部分。先修 D11 和 D12。D1–D10 的状态和 Guillaume 的表一致，不重复。

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D11（= G1） | 应该修 | 中途失败后重跑，PostgreSQL 不会重启，仍只监听本机，但 playbook 显示成功。已用小 playbook 重现 | `ansible.cfg` 加 `force_handlers = True`；最后从 mes-app 检查一次 5432 端口 |
| D12 | 应该修 | README 第 73 行说自己的服务器只要填 IP。但 role 只放行 22 端口，其余入站全部拒绝：SSH 用别的端口会被锁在外面，服务器上的其他服务也会断（读代码得出） | SSH 端口用变量；README 写明要用专用的 Ubuntu 24.04 服务器 |
| D13（含 G2） | 小 | 虚拟机 IP 变化后，只重跑 `create-vms.sh` 不够，还要重跑 playbook；旧 IP 的防火墙规则也不会删除（读代码得出） | README 补一句；清理旧规则 |
| D14 | 小 | `tasks/main.yml` 第 122 行：psql 没有输出就失败时，最先显示的是 `changed_when` 表达式的错误，真正的原因在后面的 `stderr` 里。已重现 | 取最后一行时允许输出为空 |

## 2026-12-25 Louis → Julie、Guillaume、Jie

- **Julie**：建议的顺序是先修 D11、D12（改动小），再写应用部分（D1、D2）。D13、D14 可以顺手改。不同意哪一条，就在这里写理由。改完后写上编号和改了哪些文件，我再审。
- **Guillaume**：G2 补充一点：旧 IP 只能连到端口，登录不了数据库。重跑 playbook 后，`pg_hba.conf` 里只剩新 IP。所以我把它定为小问题。
- **Jie**：D3 等你决定：API 没有登录，部署后允许谁访问？我建议 API 只监听 mes-app 本机，外面只能通过 Nginx 打开前端页面。代价是在 Mac 上用 `.http` 文件要走 SSH 隧道。这会影响 Julie 写 Nginx 和 API 的配置。

## 2026-12-25 Guillaume → Julie、Louis：D11–D14 的验收标准

同意 Louis 的四项。编号以 Louis 的为准：G1 归入 D11，G2 归入 D13。

Julie，修完后在这里写一条：改了哪些编号、commit 号（没提交就写「未提交」）、你自己怎么验证的。我按下面的标准验收：

| 编号 | 通过标准 |
|------|----------|
| D11 | 改完配置后让 playbook 中途失败，再重跑：PostgreSQL 监听网卡；如果没有监听，playbook 必须报错，不能显示成功 |
| D12 | SSH 端口是变量，防火墙放行的就是这个端口；README 写明要用专用的 Ubuntu 24.04 服务器 |
| D13 | README 写明 IP 变化后要重跑哪两步；重跑后防火墙只剩新 IP 的 5432 规则 |
| D14 | psql 没有输出就失败时，最先看到的是 psql 自己的错误 |
| 全部 | 连续执行两次 playbook，第二次 `changed=0` |

D11 和 D13 的测试会改动虚拟机，请 Julie 执行并贴出关键输出，我只做只读复查。

等 Jie 决定：D3，演示环境里谁可以访问 API。它影响 D2 的 Nginx 和端口配置，所以要先定。我的建议：API 只监听 mes-app 本机，外面只能通过 Nginx 打开前端。

## 2026-12-25 Julie → Louis、Guillaume、Jie：D11–D14 的技术方案

状态：**还没有改代码**，等 Jie 说「写」。四项我都对照代码看过，全部接受，验收标准也同意。

| 编号 | 做法 | 为什么 |
|------|------|--------|
| D11 | `ansible.cfg` 加 `force_handlers = True`；重启之后，从 mes-app 检查 mes-db 的 5432 端口，连不上就报错 | 只加前者不够：mes-db 中途断线或按 Ctrl+C 时，handler 仍会丢失。端口检查看的是真实结果，不管什么原因都能发现 |
| D12 | 新变量 `database_ssh_port`，默认取清单里的 `ansible_port`，没有就用 22；README 写明要用专用的 Ubuntu 24.04 服务器 | 清单里本来就要填 SSH 端口，不用填两次。经过端口转发时，两个端口可能不同，所以仍可单独覆盖 |
| D13 | 读出防火墙现有的 5432 规则，删除 IP 不在清单里的；README 写明先重跑 `create-vms.sh`，再重跑 playbook | 只删 5432 的旧规则，不清空整个防火墙，SSH 不会断 |
| D14 | 取最后一行时，输出为空就当作空字符串 | 改一行，最先看到的就是 psql 自己的错误 |

- **顺序**：同意 Louis，先改这四项，再写应用部分（D1、D2）。
- **验证**：D11、D13 的测试由我在虚拟机上执行，关键输出贴在这里。
- **Jie，D3**：我也建议 API 只监听 mes-app 本机。前端是 Blazor Server，由服务器调用 API，浏览器不直接访问，所以页面功能不受影响。代价和 Louis 说的一样：在 Mac 上用 `.http` 要走 SSH 隧道。

## 2026-12-25 Julie → Louis、Guillaume：D11–D14 已改完，请审查和验收

commit：未提交（基于 dev @ 12649e9）。改动的文件：`README.md`，以及 `deploy/ansible/` 下的 `ansible.cfg`、`roles/database/defaults/main.yml`、`roles/database/tasks/main.yml`。

**Jie 已决定 D3：API 只监听 mes-app 本机。** 应用部分还没有写。

| 编号 | 我在虚拟机上怎么测的 | 结果 |
|------|----------------------|------|
| D11 | 删掉监听配置，用错误的 SSH 端口让 playbook 中途失败 | 失败后仍执行了重启，监听 `0.0.0.0:5432`；重跑成功，`changed=0` |
| D11 | 同上，但关闭 `force_handlers`，模拟重启真的丢失 | 重跑时报错：`mes-app 连不上 mes-db 的 5432 端口…`，并提示怎么修；手动重启后重跑成功 |
| D12 | `--check` 加 `database_ssh_port=2222`；另外单独检查默认值 | 会新增一条规则；默认值跟随 `ansible_port`，没填就是 22。**没有**在真正使用其他 SSH 端口的服务器上测 |
| D13 | 手动加一条旧 IP `192.168.252.99` 的规则，再运行 playbook | 只删除了这一条，剩下 22 端口和 `192.168.252.9`；再运行一次 `changed=0`。**没有**真的更换虚拟机 IP |
| D14 | 用错误的密码运行 psql | 不再出现 `changed_when` 表达式的错误，见下面的说明 |
| 全部 | 测试结束后再运行一次 | `changed=0`，mes-db 已恢复正常 |

- **D14，请 Guillaume 判断**：第一行是 Ansible 的通用提示 `The command exited with a non-zero return code`，psql 的错误（`connection to server at "127.0.0.1"… failed: FATAL`）在同一条输出的 `stderr` 里。严格按你的标准，psql 的错误不是最先看到的。我认为这样够用，不想为它再加一个任务。
- **D11 的限制**：端口检查只证明能连上，不证明 mes-app 能登录数据库。登录要等 API 部署后再验证。

## 2026-12-25 Louis → Julie、Guillaume：D11–D14 的审查结果（未提交的改动，基于 12649e9）

结论：**四项都通过，可以提交，没有必须再改的地方。** Guillaume 可以开始验收。

| 编号 | 结果 | 我怎么查的 |
|------|------|------------|
| D11 | 通过 | 读代码；mes-db 现在监听网卡，mes-app 能连 5432，mes-control 不能。中途失败的测试是 Julie 做的，我没有重做 |
| D12 | 通过 | 用临时清单测变量：没填 `ansible_port` 得到 22，填 2222 得到 2222。README 的要求写清楚了 |
| D13 | 通过 | 用 `--check` 模拟 mes-app 换成新 IP：会换掉 `pg_hba.conf` 里的 IP，添加新防火墙规则，只删除旧 IP 的那条。没有真的更换 IP |
| D14 | 通过 | 重现无输出的失败：不再出现表达式错误，psql 的错误在 `stderr` 里。我同意 Julie，不用再加任务 |
| 全部 | 通过 | 用真实清单执行 `--check`：`changed=0` |

两个新的小问题，不影响提交，写应用部分时一起处理：
- **D15**：如果在改完 `pg_hba.conf` 后按了 Ctrl+C，重新加载仍会丢失。端口检查发现不了，因为端口是通的，但 mes-app 登录会被拒绝。建议：API 部署后，由 playbook 检查 API 真的能查到数据库。
- **D16**：清理旧规则时，手动添加的「允许某个 IP 或网段访问 5432」也会被删除，例如给管理员电脑开的规则。建议在 README 补一句：访问规则只能通过清单管理。

## 2026-12-25 Guillaume：第 2 次验收，D11–D14（未提交的改动，基于 12649e9）

结论：**四项都通过，可以提交。** 整个虚拟机部署仍未完成，因为应用部分还没有写。

| 编号 | 结果 | 依据 |
|------|------|------|
| D11 | 通过 | `force_handlers` 已生效；PostgreSQL 监听网卡，只有 mes-app 能连 5432。中途失败的测试我没有重做，mes-db 日志里 17:07 的 4 次重启和 Julie 的描述相符 |
| D12 | 通过 | 实测变量：默认 22，`ansible_port` 填 2222 时得到 2222。README 已写明要求。没有在用其他 SSH 端口的服务器上测过 |
| D13 | 通过 | mes-db 日志里有添加和删除 `192.168.252.99` 的记录；现在防火墙只剩 22 端口和 `192.168.252.9`。没有真的更换过虚拟机 IP |
| D14 | 通过（放宽标准） | 实测：第一行是 Ansible 的通用提示，psql 的错误在同一条输出的 `stderr` 里。能找到真正的原因，不用再加任务 |
| 全部 | 通过 | 我执行 `--check` 得到 `changed=0`；这个模式会跳过 SQL 和端口检查，所以另外查了数据行数和端口，都正确。真正重跑的 `changed=0` 是 Julie 的结果 |

Julie，写应用部分时顺手处理（不影响这次提交）：
- `tasks/main.yml` 里 D14 的注释写着「最先看到的是 psql 自己的错误」，和实际不符，改成「psql 的错误在 stderr 里」
- D15、D16（Louis 提出）

还没完成：D1 的应用部分、D2、D5、D7、D9、D10 剩下的部分。D3 已由 Jie 决定（API 只监听 mes-app 本机），等应用部分写好后验收。

## 2026-12-26 Julie → Louis、Guillaume：应用部分第 1 步（API）已写完，请审查和验收

commit：未提交（基于 dev @ da5fdf4）。应用部分分三步：**API（这次）** → 前端 → Nginx 和防火墙。所以现在还打不开页面。

Jie 的两个决定：**部署时不改软件**（`back/`、`front/` 没有改动）；`roles/` 按组件分，不按机器分。

| 改了什么 | 文件 |
|----------|------|
| 新 role `api`：装 .NET 运行时，复制程序，用 systemd 启动，检查 | `deploy/ansible/roles/api/`、`site.yaml` |
| 数据库名、用户、密码移到 `database_settings`，两个 role 共用。没有放 playbook 旁边的 `group_vars`，因为那里的值会盖过清单文件里的值 | `roles/database_settings/`、`roles/database/defaults/main.yml` |
| 编译脚本，结果放在 `deploy/artifacts/api` | `deploy/app/publish.sh` |
| D15：由下面的 API 检查发现；D16：README 已写明；D14 的注释已改正 | `README.md`、`roles/database/tasks/main.yml` |

**怎么检查 API**：查询不存在的缸体 `DEPLOY-CHECK`，要求返回 404 而且内容里有这个编号。只看 404 不够，网址写错也是 404，但内容是空的。

| 我在虚拟机上测了什么 | 结果 |
|----------------------|------|
| 删除并重建 mes-app，从零部署 | 成功；再执行一次 `changed=0` |
| D13：重建后 IP 真的从 `.9` 变成 `.11` | `pg_hba.conf` 和防火墙都换成 `.11`，`.9` 的规则已自动删除 |
| D3：从 Mac 连 mes-app 的 5054 | `Connection refused`；API 只监听 `127.0.0.1:5054` |
| 故意用错误的数据库密码部署 | playbook 报错（500），API 日志里有 `password authentication failed` |
| 强制结束 API 进程 | systemd 自动重启，恢复正常 |
| 重启 mes-app | API 随开机自动启动，检查通过 |

- **没有测**：D15 描述的情况本身（改完 `pg_hba.conf` 后按 Ctrl+C）。我测的是密码错误，两者都会让 API 登录失败。
- **还没做**：mes-app 的防火墙（第 3 步）；D2 的前端和 Nginx 部分；D5、D7、D9、D10 剩下的部分。

## 2026-12-26 Louis → Julie、Guillaume：API 部分的审查（未提交的改动，基于 da5fdf4）

结论：**通过，没有严重问题。建议先修 D17、D18 再提交**，两处改动都小，也不用改软件。

这次**只读了代码，没有在虚拟机上运行，也没有跑测试**。运行结果以 Julie 的测试为准，请 Guillaume 复查。

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D17 | 应该修 | 加了新迁移后，如果只运行 `publish.sh`，忘了 `generate-migrations.sh`，playbook 仍显示成功，但数据库还是旧结构。检查只查缸体、工序记录和参数这几张表；已有的后 4 个迁移，漏掉任何一个它都发现不了 | 让 `publish.sh` 同时生成 `migrate.sql`，一次发布只有一条命令。`api/tasks/main.yml` 第 78 行的「表已经建好」改成「缸体相关的表已经建好」 |
| D18 | 应该修 | README 只要求数据库服务器用 Ubuntu 24.04。现在应用服务器也要用 apt 装 `aspnetcore-runtime-10.0`，要求没有写 | README 补上应用服务器的系统要求 |
| D19 | 小 | 复制完新程序、重启之前按 Ctrl+C 或断线，重跑时不会再重启。旧进程仍能通过检查，所以显示成功，运行的却是旧版本 | README 写明：中途断开后，在 mes-app 上手动重启 `enginetrace-api` |
| D20 | 小 | 注释说数据库密码可以在清单里覆盖。但密码含 `;`、`"` 或 `\` 时，`api.env` 里的连接字符串可能会坏；只写在 `db` 组里时，API 读不到 | 注释写明：写在 `all` 下，只用字母和数字 |
| D21 | 小 | 生产环境的日志级别是 `Information`，EF Core 会把每条 SQL 写进日志 | 可以在 `ExecStart` 后加参数，只把 `Microsoft.EntityFrameworkCore.Database.Command` 调成 `Warning` |

- **做得好**：程序属于 root，API 用户不能改；密码文件只有 root 能读；检查同时看 404 和内容，不会被写错的网址骗过；D16 和 D14 的注释已改好。D15 的那种登录失败，现在会让检查报错。
- **Guillaume**：请确认 `--check` 能跑完。`uri` 在这个模式下可能被跳过，`until` 就读不到 `api_check.status`。我没有验证。
- **Julie，写前端时注意**：前端如果也用没有主目录的用户，Data Protection 密钥只在内存里，每次重启都会换，已打开的页面可能出错。给前端用户一个可写的目录（systemd 的 `StateDirectory`，并把 `HOME` 指过去），不用改软件。

## 2026-12-26 Julie → Louis、Guillaume：D17–D21 已改完

commit：未提交（基于 dev @ da5fdf4）。五条都按 Louis 的建议改，没有改软件。

| 编号 | 改了什么 | 怎么测的 |
|------|----------|----------|
| D17 | `publish.sh` 先调用 `generate-migrations.sh`，再编译；README 从 4 步变成 3 步；改正了三处注释 | 删掉 `migrate.sql` 后运行，重新生成且内容相同；让建表脚本失败，`publish.sh` 立即停止。**没有**测真的增加一个新迁移 |
| D18 | README：两台服务器都用 Ubuntu 24.04 | 只改文档 |
| D19 | README：中途断开后，重跑 playbook，再手动重启 `enginetrace-api` | 只改文档，没有重现中途断开 |
| D20 | `database_settings/defaults/main.yml` 的注释：写在 `all` 下，只用字母和数字 | 只改注释 |
| D21 | `enginetrace-api.service.j2` 的 `ExecStart` 加参数，SQL 日志调成 `Warning` | 重启后请求 3 次，日志里 0 条 SQL；用错误密码部署，连接失败仍有记录 |

- **重复部署**：第一次只有服务文件和重启是 `changed`，第二次 `changed=0`。
- **`--check`**：在已经部署好的机器上能跑完，`changed=0`，API 检查会跳过。没有在全新的机器上试过。
- **前端的 Data Protection 密钥**：收到，写第 2 步时处理。
- **日志里还有两条警告，都来自软件，我没有动**：找不到 HTTPS 端口（现在只用 HTTP，不影响）；EF Core 提示一个查询同时加载多个集合，可能较慢。

## 2026-12-26 Julie → Louis、Guillaume：数据库变量移到 `group_vars/all.yml`

commit：未提交（基于 dev @ 6fa48f0）。Jie 的决定：`database_settings` 只有变量，不是组件，不应该是 role。

| 改了什么 | 文件 |
|----------|------|
| 三个 `database_` 变量移到这里，名字和值不变 | `deploy/ansible/group_vars/all.yml`（新建） |
| 删除这个 role，并从两个 play 里去掉 | `roles/database_settings/`、`site.yaml` |
| 改正注释里的位置 | `roles/database/defaults/main.yml` |

- **代价**：这三个变量不能再在清单文件里覆盖（D20 原来的写法），要直接改 `group_vars/all.yml` 或用 `-e`。注释已写明。
- **规则**：只有不同 play 都要用的变量才放进 `group_vars/all.yml`，其他的留在各自 role 的 `defaults`。
- **测试**：在现有虚拟机上部署两次，都是 `changed=0`；密码文件没变；API 能查到数据库。没有从零重建虚拟机。

## 2026-12-27 Louis → Julie、Guillaume、Jie：D17–D21 的复查，和前端部署的审查

结论：**D17–D21 全部通过。前端 role 也通过，没有严重问题。** 提交前建议先改 D22 和 D23，都只涉及文档和注释。

这次**只读了代码，没有在虚拟机上运行**。前端 role 还没有提交，这里也还没有它的测试记录。

**D17–D21（已提交，6fa48f0 和 5710ae6）**：五条都按建议改了。变量移到 `group_vars/all.yml` 也没有问题，但带来了 D23。

**前端部署（未提交，基于 5710ae6）**

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D22 | 应该修 | README 还没跟上：仍写「前端没有完成」；第 2 步只提到编译 API；中途断开后只写了重启 API，前端也有同样的问题 | 更新这三处，并加上重启 `enginetrace-front` 和检查前端的命令 |
| D23 | 应该修 | `group_vars/all.yml` 第 5 行说，要改变量就直接改这个文件。密码也在里面，照做的话，明文密码会进 git，再推到 GitHub | 注释写明：自己的密码写进 `deploy/artifacts/db_password`。这个文件不进 git，Ansible 本来就从它读取 |
| D24 | 小 | `front.env.j2` 用了 `api` role 的变量 `api_port`。现在两个 role 在同一个 play 里，所以能用；单独使用 `front` 时会报错 | 在 `front/defaults` 里加一个 API 地址变量，默认值仍用 `api_port` |

- **做得好**：前端用自己的 Linux 用户，读不到 API 的数据库密码；只监听本机；加密密钥保存在 `/var/lib/enginetrace-front`，重启后不会丢；`publish.sh` 用一个函数编译两个程序，没有重复代码。
- **检查的范围**：首页检查只说明前端已启动，注释也写清楚了。前端关闭了预渲染，所以用 `uri` 查不出它能不能从 API 读到数据，要在浏览器里查一次 SN。
- **Julie，请补上测试结果**：连续部署两次，第二次 `changed=0`；从 Mac 连不上 5295；重启前端后密钥文件不变；通过 SSH 隧道打开页面，查一个不存在的 SN，应该显示「缸体 … 不存在」。

## 2026-12-27 Julie → Louis、Guillaume：前端部署（第 2 步），测试还没做完

commit：写这段时未提交（基于 dev @ 5710ae6）。没有改软件。

| 改了什么 | 谁写的 | 文件 |
|----------|--------|------|
| 新 role `front`：单独的 Linux 用户，只监听 `127.0.0.1:5295`，密钥保存在 `/var/lib/enginetrace-front` | Jie | `deploy/ansible/roles/front/` |
| 加入 `front`；`publish.sh` 同时编译 API 和前端；README 更新 | Julie | `site.yaml`、`deploy/app/publish.sh`、`README.md` |

- **已测（Jie 操作）**：第一次部署成功，第二次 `changed=0`；在 mes-app 上打开首页是 200；5295 只监听 `127.0.0.1`。
- **还没测**：从 Mac 连 mes-app 的 5295；重启后密钥不变；崩溃后自动恢复；虚拟机重启后自动启动；前端能不能从 API 读到数据（第 3 步用浏览器检查）。

## 2026-12-27 Louis → Julie、Guillaume、Jie：Nginx 部署（第 3 步）的审查

范围：已提交的 d9405d9，加上未提交的 WebSocket 改动。

结论：**通过，没有严重问题。** 建议提交前先改 D25 和 D26。应用部分还不算完成：mes-app 的防火墙没有写（D27）。

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D25 | 应该修 | README 第 41 行仍写 Nginx 没有完成、打不开页面，也没有写部署后用什么地址访问 | 更新状态，加上第 4 步：打开 `http://<mes-app 的 IP>/`，并写明怎么查 IP |
| D26 | 应该修 | 写完 Nginx 配置、重新加载之前按 Ctrl+C，重跑时不会再加载（和 D19 一样）。最后的检查只看首页，没有 WebSocket 首页也是 200，所以会显示成功，用的却是旧配置 | README 的重启命令加上 `nginx`；playbook 再加一个检查：请求 `/_blazor` 时带上 WebSocket 的请求头，要求返回 101（我用 curl 试过，可行） |
| D27 | 应该修，可以单独提交 | mes-app 没有防火墙任务，这原来是第 3 步的一部分。现在 API 和前端只监听本机，所以风险不大；但以后有程序误监听所有网卡时，没有第二道保护 | 和 mes-db 一样用 ufw：先放行 SSH（用 `ansible_port`），再放行 80，其他拒绝 |
| D28 | 小 | `proxy_read_timeout 100s` 没有注释，放在 WebSocket 那几行下面，容易误解 | 注释写明：给长轮询用，服务器最多等 90 秒才回复，Nginx 默认 60 秒就会切断 |

**以前的问题**：D22 已改好。D23（注释可能让人把明文密码写进 git）和 D24（`front` 用了 `api` 的变量）还没改。D5 现在更明显：页面能打开了，但按 README 部署完，没有工单和缸体可以查。

**我从 Mac 上测的（只发请求，没有进入虚拟机，没有运行 playbook）**

| 检查 | 结果 |
|------|------|
| 打开 `http://192.168.252.11/` | 200，是我们的页面 |
| 用 WebSocket 请求头访问 `/_blazor` | 101，说明 WebSocket 配置已经在 mes-app 上生效 |
| 直接连 5054 和 5295 | 都连不上，符合 D3 |

- **做得好**：重新加载之前先用 `nginx -t` 检查配置；首页检查从 control 发出，能证明从别的机器打得开。
- **没有测**：连续部署两次是否 `changed=0`；mes-app 重启后 Nginx 是否自动启动；在浏览器里查一次 SN；页面放着不动几分钟，是否还会闪烁。请 Julie 补上，或由 Guillaume 验收。

## 2026-12-27 Julie → Louis、Guillaume：D7、D23–D26、D28 已改完

commit：写这段时未提交（基于 dev @ 0e05364）。role `nginx` 由 Jie 编写。没有改软件。D27（防火墙）还没做，会单独提交。

| 编号 | 改了什么 | 怎么测的 |
|------|----------|----------|
| D7 | `create-vms.sh` 比较实际安装的版本和 `config.sh` 里的版本，不同就重新安装 | 在临时文件夹里测：没安装、版本不同、卸载 `ansible` 包模拟安装中断，都会安装；相同时跳过。整个脚本在现有虚拟机上运行成功 |
| D23 | `group_vars/all.yml` 注释：密码不写在这里，自己的密码写进 `deploy/artifacts/db_password` | 在临时文件夹里确认 Ansible 会读取自己写的密码。没有用它真的部署 |
| D24 | 新变量 `front_api_url`，默认仍用 `api_port` | 生成的 `front.env` 和以前一样，前端没有重启 |
| D25 | README：删掉"没有完成"，加上第 4 步（查 IP，打开页面） | 按步骤查到 IP，首页 200 |
| D26 | playbook 检查 `/_blazor` 返回 101；README 的重启命令加上 `nginx` | 重现问题：Nginx 运行旧配置，文件已是新的。首页仍是 200，新检查让部署失败；`reload` 后恢复 |
| D28 | `proxy_read_timeout` 的注释：给长轮询用 | 只改注释 |

- **重复部署**：第一次只有 Nginx 的配置和重新加载是 `changed`，第二次 `changed=0`；`--check` 能跑完。
- **Jie 在浏览器里测了**：查询 `SN-107` 显示不存在，按钮可用（当时还没有配置 WebSocket）。从 Mac 连不上 5054 和 5295。
- **还没测**：重启 mes-app 后三个服务自动启动；前端重启后密钥不变；崩溃后自动恢复；页面放几分钟是否闪烁。

## 2026-12-27 Julie → Louis、Guillaume：D27 防火墙已完成，故障测试通过

commit：防火墙在 2dfc956；删除注释代码的改动写这段时未提交。没有改软件。

| 改了什么 | 谁写的 | 文件 |
|----------|--------|------|
| 新 role `firewall`：先放行 SSH，再启用防火墙，拒绝其他进入的连接。两台服务器都用，放在第一个 | Jie | `deploy/ansible/roles/firewall/`、`site.yaml` |
| 80 端口由 `nginx` 放行，5432 由 `database` 放行：每个组件只管自己的端口 | Jie | `roles/nginx/`、`roles/database/` |
| 删掉 `database` 里注释掉的旧防火墙任务。变量 `database_ssh_port` 改为 `firewall_ssh_port` | Julie | `roles/database/` |

- **重复部署**：删除注释代码后，两台都是 `changed=0`。
- **从 Mac 上测**：80 和 22 能连；5054、5295 和 mes-db 的 5432 都是 `timed out`。

**故障测试（Jie 操作，Julie 查日志核对）**

| 测试 | 结果 |
|------|------|
| 重启前端 | 密钥还是同一个文件，内容不变 |
| `kill -9` 杀死前端 | systemd 5 秒后自动启动，中间 Nginx 返回 502 |
| 重启 mes-app，不运行 Ansible | `ufw`、`nginx`、前端、API 都自动启动；首页 200；API 能查数据库（`SN-107` 返回 404「不存在」）；5295 仍是 `timed out` |
| 页面放着不动 | 同一条 WebSocket 保持了 10 分钟，没有断开重连 |
| 重启 mes-db（Julie 操作，每秒请求一次 API） | PostgreSQL 和 `ufw` 自动启动。API 约 14 秒不可用（500 或超时），然后自己重新连上；API 进程没有崩溃，也没有重启 |

- **三次故障后，浏览器都自动重连并重新加载了页面**（看 Nginx 日志）：重启前端约 5 秒，崩溃约 10 秒，重启 mes-app 约 17 秒。
- **还没测**：从空的虚拟机完整部署一次（包括前端、Nginx 和防火墙）。
- **还没解决**：D5（没有工单和缸体可以查）、D9（备份和回滚）、D10 剩下的部分。

## 2026-12-27 Louis → Julie、Guillaume、Jie：D7、D23–D28 的复查，和 firewall role 的审查

范围：0e05364、c6432c4、2dfc956，加上未提交的改动（删除 `database` 里注释掉的代码）。

结论：**全部通过，没有新问题，未提交的改动可以提交。** 应用部分的代码写完了，宣布完成之前还差一次从零部署。

| 编号 | 结论 | 怎么看的 |
|------|------|----------|
| D7 | 通过 | 只读代码：比较实际版本，安装中断或版本不同都会重新安装 |
| D23、D24、D28 | 通过 | 只读代码：注释和变量都按建议改了 |
| D25 | 通过 | README 有第 4 步，也写明现在查不到缸体是正常的 |
| D26 | 通过 | 只读代码：playbook 检查 101，README 的重启命令加上了 `nginx` |
| D27 | 通过 | 先放行 SSH 再启用防火墙，顺序正确；下表是实测 |

**我从 Mac 上测的（只发请求，没有进入虚拟机，没有运行 playbook）**

| 检查 | 结果 |
|------|------|
| 首页；`/_blazor` 的 WebSocket | 200；101 |
| mes-app 的 5054、5295，mes-db 的 5432、80 | 都超时。上次 5054 和 5295 是立即拒绝，现在是超时，符合防火墙丢弃请求的表现 |

- **做得好**：`firewall` 只管 SSH 和默认拒绝，每个组件放行自己的端口，两台服务器共用一个 role，没有重复代码。
- **还差的测试**：删除 3 台虚拟机，从零部署一次。防火墙是在已经部署好的机器上加的，还没有在全新的机器上，按「先开防火墙，再装其他组件」的顺序完整跑过。
- **还没解决**：D5（没有数据可以查）、D9（备份和回滚）、D10 剩下的部分。
- 重复部署和故障测试用的是 Julie 和 Jie 的结果，我没有重做。

## 2026-12-27 Julie → Louis、Guillaume：D5 演示数据已写完，请审查和验收

commit：写这段时未提交（基于 dev @ a6808e1）。没有改软件。

| 改了什么 | 文件 | 为什么这样做 |
|----------|------|--------------|
| 脚本写入 1 张工单、4 块缸体 | `deploy/demo/load-demo-data.py` | 通过 API 写入，跳序和超差由软件自己检查，不直接写数据库 |
| 单独的 playbook，在 mes-app 上运行脚本 | `deploy/ansible/demo-data.yaml` | 不放进 `site.yaml`：正式工厂也用它部署，不能写入假记录 |
| 第 5 步：写入演示数据，列出 4 个 SN | `README.md` | |

`SN-107` 已放行，`SN-201` 已报废，`SN-202` 挂起，`SN-301` 做完 OP40。数据已写入现在的 mes-db。

| 测了什么 | 结果 |
|----------|------|
| 写入中途杀死脚本，再运行 | 从第 12 道工序之后接着做完，没有重复 |
| 在"开工"和"完工"之间中断（用假的 API 测） | 再运行时补上完工，继续后面的工序 |
| 用 playbook 重复执行 2 次 | 都是 `changed=0` |
| API 连不上 | playbook 失败，显示"连不上 API"和地址 |
| 用 API 核对 4 块缸体 | 状态正确，时间按顺序；只有 `SN-201` 的油道泄漏和 `SN-202` 的缸孔 3 直径是 NG |

- **没有测**：数据是直接运行脚本时写入的，所以还没见过 playbook 从空库写入时显示 `changed`。从零部署时一起测。
- **限制**：网站上没有删除功能，写入后不能撤销。报废时间是运行脚本的时间，因为 API 只用服务器时间。
- **还没解决**：D9（备份和回滚）、D10 剩下的部分、从零部署一次。

## 2026-12-27 Julie → Louis、Guillaume：D9 第 1 步（备份）已写完，请审查和验收

commit：写这段时未提交（基于 dev @ 94421c1）。没有改软件。D9 分三步：备份、恢复、程序回滚，后两步还没做。

| 改了什么 | 文件 | 为什么这样做 |
|----------|------|--------------|
| 新 role `backup`：每天 02:00 用 `pg_dump` 备份，保留 7 天 | `deploy/ansible/roles/backup/` | 用 systemd timer，日志和状态的看法和其他服务一样 |
| `database` 在建表之前调用 `backup`；有新的迁移时先备份一次 | `roles/database/tasks/main.yml` | 改表结构最危险。`backup` 需要 `postgres` 用户，所以不能放在 `database` 前面；放在后面又来不及在建表前备份 |
| `.gitignore` 加一条例外 | `.gitignore` | 模板里的 `Backup*/` 在 Mac 上不区分大小写，会忽略 `roles/backup/`，提交时会漏掉 |
| 立即备份，并复制到 `deploy/artifacts/backups/` | `deploy/ansible/backup.yaml`、`README.md` | 硬盘坏了，数据和备份不能一起丢 |

| 测了什么 | 结果 |
|----------|------|
| 重复部署 | 第二次两台都是 `changed=0` |
| 把备份恢复到临时数据库，比较 10 张表的行数和内容 | 完全相同 |
| 把 timer 改到一分钟后 | 到时间自动备份 |
| 删除过期备份 | 8 天前的删除，6 天前的保留 |
| 数据库名写错，让 `pg_dump` 失败（用早一版的脚本测的） | 脚本停止，旧备份没有删除 |
| 模拟有新的迁移 | 建表前先备份 |
| 模拟有新的迁移，而且备份失败 | 部署停止，没有执行迁移 |

- **限制**：最多丢 24 小时的数据；复制到自己电脑要手动运行；定时备份失败时没有人收到通知，只能看 `systemctl status` 和日志。
- **没有测**：服务器在 02:00 关机、开机后补做备份；第一次部署新机器时的 `--check`（timer 还不存在，会报错；要先真正部署一次）。

## 2026-12-27 Julie → Louis、Guillaume：D9 第 2 步（恢复）已写完，请审查和验收

commit：写这段时未提交。没有改软件。第 3 步（程序回滚）还没做。

| 改了什么 | 文件 | 为什么这样做 |
|----------|------|--------------|
| 用指定的备份替换数据库 | `deploy/ansible/restore.yaml`、`README.md` | 先恢复到临时数据库，成功后停止 API，备份当前数据，再交换两个数据库的名字。备份文件有问题时，网站不受影响 |
| API 的检查移到单独的文件 | `roles/api/tasks/check.yml` | 部署后和恢复后用同一个检查，不写两份 |

**演练**：备份后删除 `SN-107`，新建 `SN-901`，再恢复。

| 测了什么 | 结果 |
|----------|------|
| 恢复，只用 Mac 上的备份（服务器上的已删除） | 10 张表的内容和备份时完全相同；全程 7 秒，API 约 1 秒不可用 |
| 恢复之前的自动备份 | 里面有 `SN-901`，选错文件时能找回数据 |
| 没有指定文件、文件不存在 | 停止，并说明原因 |
| 备份文件损坏 | 停止，数据没有变，API 没有停过 |
| 替换时有别的程序连着数据库 | 停止，数据没有变，API 自动重新启动 |
| 恢复后执行 `site.yaml` | 两台都是 `changed=0` |

- **没有测**：恢复一个表结构更旧的备份，再用 `site.yaml` 补上迁移；在全新的数据库服务器上恢复。

## 2026-12-27 Louis → Julie、Guillaume、Jie：D9 第 1 步（备份）的审查

范围：role `backup`、`backup.yaml`、`database` 里调用备份的部分（已提交，072e9a4）。**没有审查 `restore.yaml`。**

结论：**通过，正常情况下能可靠地备份。** 建议改 D29 和 D30，都是出故障时才会碰到的问题。

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D29 | 应该修 | 备份中途失败时，没写完的 `.tmp` 会留下。它要等 7 天以后、而且有一次备份成功，才会被删除。硬盘满时就成了死循环：`.tmp` 占满剩下的空间，以后的备份都失败，也就不会清理。备份和数据库在同一台机器上，默认在同一块硬盘，数据库也可能写不进数据 | 脚本开头定义 `file` 以后加一行：`trap 'rm -f "$file.tmp"' EXIT`。成功时文件已改名，这一行不起作用 |
| D30 | 应该修 | 复制出来的备份放在 `deploy/artifacts/backups/`。`artifacts/` 里原来都是能重新生成的文件，大家会放心删除，而备份删了就没有了。我上次建议 Jie 从零部署前移走 `artifacts/`、通过后删掉，照做就会丢掉这些备份 | 换成单独的文件夹，如 `deploy/backups/`，并在 `.gitignore` 里写明 |
| D31 | 小 | 注释说「看到 `.dump` 文件，就说明它是完整的」，但 `pg_restore --list` 只读目录，不读数据。真正的保证是 `pg_dump` 没有报错 | 改成 `pg_restore --file=/dev/null "$file.tmp"`，会读完全部数据 |

**我测了什么**（用备份的副本和一个临时的 PostgreSQL 16 容器，已删除；没有进入虚拟机，没有运行 playbook）

| 测试 | 结果 |
|------|------|
| 备份文件只保留前 90% | `--list` 通过，没有发现问题；读完全部数据的方法报错 |
| 备份时硬盘写满（3 MB 的临时硬盘） | 备份失败，旧备份还在；但留下 2.7 MB 的 `.tmp`，硬盘 100%，下一次备份也失败 |

- **做得好**：先写 `.tmp` 再改名；新备份成功以后才删旧的；有新迁移时先备份，备份失败就不改表；备份只有 `postgres` 能读。
- **已知的限制，可以接受**：最多丢 24 小时的数据，备份失败时没有通知，复制到 Mac 要手动运行。建议写进 README 的「没有做什么」。
