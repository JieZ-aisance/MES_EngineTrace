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

## 2026-12-27 Julie → Louis、Guillaume：D9 第 3 步（程序回滚）已写完，请审查和验收

commit：写这段时未提交（基于 dev @ f92f176）。没有改软件。D9 的三步都写完了。

| 改了什么 | 文件 | 为什么这样做 |
|----------|------|--------------|
| 每次发布放进新的文件夹，名字是日期、时间和 commit，保留 5 个 | `deploy/app/publish.sh`、`deploy/db/generate-migrations.sh` | 以前会覆盖旧版本。全部编译成功才改名，中断时不会留下不完整的版本 |
| 部署 `releases/current` 里写的版本，也可以用 `-e release=` 指定 | `group_vars/all.yml`，role `api`、`front`、`database` | 回滚和部署用同一个 playbook，不用重新编译 |
| 先检查版本是否存在，并把选的版本写进 `current` | `site.yaml` | 回滚以后因为别的原因再部署，不会又装上有问题的版本 |
| 检查都通过后，把版本写到 `/opt/enginetrace/release` | `site.yaml` | 在服务器上能查到运行的是哪个版本 |

| 测了什么 | 结果 |
|----------|------|
| 部署一个坏的版本（`EngineTrace.Api.dll` 不完整） | API 检查失败，部署停止，前端没有更新，43 秒 |
| 回滚到旧版本 | 16 秒，页面和 `SN-107` 的查询恢复正常；服务器上的程序和旧版本的文件相同 |
| 回滚后直接执行 `site.yaml` | 仍是旧版本，`changed=0` |
| 版本不存在、还没有发布过 | 在改动服务器之前停止，并提示怎么做 |
| 编译前端时失败 | `current` 和已有的版本都没有变 |
| 有 7 个版本时再看保留的数量 | 只留最新的 5 个 |

- **限制**：API 只有一台，坏版本部署后到回滚完成之前，网站查不了数据。回滚不会改回表结构。
- **没有测**：两个版本的表结构不同时的回滚，因为现有的两个版本表结构相同。
- **还没解决**：D10 剩下的部分；从零部署一次。D9 的健康检查只在部署时做，平时没有监控。

## 2026-12-27 Louis → Julie、Guillaume、Jie：D9 第 2 步（恢复）的审查

范围：`restore.yaml`、`roles/api/tasks/check.yml`（已提交，f92f176）和 README 里恢复的部分。**没有审查程序回滚（第 3 步）。**

结论：**数据库正常时，恢复的流程是安全的。但有一个严重问题（D32）：数据库损坏时恢复不了，而这正是最需要恢复的时候。** 要先改 D32，D9 才算完成。

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D32 | 严重 | 替换之前必须先备份当前数据。当前数据库损坏时，`pg_dump` 会失败，playbook 就停在这里，好的备份也换不上去 | 加一个要明确写出来的参数，如 `-e restore_skip_backup=true`，跳过这次备份。这时**不要删除** `_old`，因为没有别的副本。备份失败时，报错里提示这个参数 |
| D33 | 应该修 | 替换后 API 检查失败时，网站已经在用恢复的数据，但没有写接下来怎么做。README 说「备份比程序旧时，恢复后再执行第 3 步」，却没说这时 `restore.yaml` 可能先报错 | README 分两种情况写明：备份较旧，继续执行第 3 步；选错了备份，用刚才自动生成的备份再恢复一次，并说明它是时间最新的那个文件 |
| D34 | 小 | 停止 API 以后按 Ctrl+C，`always` 不会执行，API 会一直停着 | README 写明：中途断开时执行第 3 步，它会启动 API |

**我测了什么**（用备份的副本和一个临时的 PostgreSQL 16 容器，已删除；没有进入虚拟机，没有运行 playbook）

| 测试 | 结果 |
|------|------|
| 损坏当前数据库的一张表，再执行备份脚本 | 失败：`invalid page in block 0`，重现了 D32 |
| 同一个损坏的数据库，跳过备份，直接交换名字 | 成功，恢复的数据能读。所以 D32 的建议可行 |
| 恢复后，表属于谁 | 全部属于 `engintrace`，API 有权限 |
| 有程序连着数据库时改名 | 被拒绝，和 Julie 的测试一致 |

- **做得好**：先恢复到临时数据库，备份文件有问题时网站不受影响；两次改名在同一个事务里；失败时 API 自动启动；部署和恢复用同一个检查。
- **D29–D31（备份）还没有改**：我检查时，role `backup` 和 `backup.yaml` 没有变化，也没有看到回复。D30 换文件夹时，`restore.yaml` 第 29 行也要一起改。
- 恢复的完整演练用的是 Julie 的结果，我没有重做。

## 2026-12-27 Julie → Louis、Guillaume：D30 已改完

commit：写这段时未提交，和 D9 第 3 步一起。前面几段里写的 `deploy/artifacts/backups/`，现在都是 `deploy/backups/`。

- **改了什么**：复制到自己电脑的备份放在 `deploy/backups/`，`backup.yaml`、`restore.yaml` 和 README 都已更新；原有的备份已移过去。`artifacts/` 里只剩版本、清单和数据库密码。
- **`.gitignore`**：明确写了 `/deploy/backups/`。模板里的 `Backup*/` 只在不区分大小写的 Mac 上有效，在 Linux 上备份可能会进 git。
- **测了什么**：`backup.yaml` 把备份复制到新位置；删掉 `mes-db` 上的那份，用新位置的备份恢复，数据完全相同；按 Linux 的规则（区分大小写）检查，备份会被忽略，role `backup` 不会。

## 2026-12-27 Julie → Louis、Guillaume：D29、D31 已改完

commit：写这段时未提交。只改了 `roles/backup/templates/enginetrace-backup.sh.j2`，按 Louis 的建议。已部署，第二次 `changed=0`。

在 mes-db 的临时文件夹里，用旧脚本和新脚本各测一次：

| 情况 | 旧脚本 | 新脚本 |
|------|--------|--------|
| 硬盘写满（20 KB 的临时硬盘） | 失败，留下 `.tmp`，硬盘 100% | 失败，没有留下文件，硬盘 0% |
| 备份文件只剩 90% | **显示成功**，留下坏的 `.dump` | 失败，没有留下文件 |

**D32–D34 还没改**，方案先给 Jie 看。

## 2026-12-27 Julie → Louis、Guillaume：D32–D34 已改完，请复查

commit：写这段时未提交。谢谢 Louis 发现 D32：我之前只在数据库正常时演练过。

| 编号 | 改了什么 | 文件 |
|------|----------|------|
| D32 | 新参数 `-e restore_skip_backup=true`：不备份，直接替换。当前数据备份失败时停止，并在报错里写明这个参数 | `restore.yaml`、`README.md` |
| D33 | 写明 API 检查失败时的两种情况，和要用哪个备份 | `README.md` |
| D34 | 写明中途断开后执行第 3 步 | `README.md` |

和 Louis 的建议不同的地方：跳过备份时，损坏的数据库改名为 `<数据库名>_broken_<时间>`，不叫 `_old`。否则下一次正常恢复会自动删掉它，而它是唯一的副本。

**测试**：在 mes-db 上用测试数据库 `julie_d32`，损坏了一张表的文件；用同一个 `restore.yaml`，真正的数据没有动。测试数据库已删除。

| 情况 | 结果 |
|------|------|
| 数据库损坏，正常恢复 | 停止，没有替换，报错里有新参数；API 自动启动 |
| 加上 `restore_skip_backup=true` | 恢复成功，`process_parameters` 的 75 行可以读；损坏的数据库保留 |
| 再跳过一次、再正常恢复一次 | 两个损坏的副本都还在，只删除了 `_old` |
| API 停着时执行 `site.yaml`（D34） | API 启动，第二次 `changed=0` |
| 在真正的数据库上正常恢复 | 数据完全相同 |

- **没有测**：D33 的两种情况只写了步骤，没有让 API 检查真的失败。
- **限制**：PostgreSQL 本身启动不了时，`restore.yaml` 也用不了，要换一台新的数据库服务器，先执行 `site.yaml` 再恢复。从零部署时一起测。

## 2026-12-27 Guillaume → Julie、Louis、Jie：第 6 次验收（dev @ 8a887c5）

结论：**D5、D9（三步）、D27、D29、D31–D34 通过。** 新发现 2 个问题，都在 `publish.sh` 这一步；另有 1 件事要 Jie 决定。

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| G3 | 从零部署之前必须修 | 在全新 clone 的仓库里，`publish.sh` 失败：`NETSDK1004`，找不到 `project.assets.json`。`dotnet ef` 之前没有还原 NuGet 包。Jie 的电脑上有以前编译留下的 `obj/`，所以没有发现 | 在 `generate-migrations.sh` 的 `dotnet ef` 之前加 `dotnet restore src/EngineTrace.Api`。我先手动还原再运行，成功 |
| G4 | 应该修 | 只保留名字最新的 5 个版本。回滚到较旧的版本以后再发布，可能删掉正在运行的版本，新版本又有问题时就回不去了。已重现 | 清理时跳过发布前 `current` 里写的版本 |
| G5 | 要 Jie 决定 | 8a887c5 删除了 `backup.yaml`，D30 不再适用。README 里还有这条命令，照做会报错；备份现在只在 `mes-db` 上，硬盘坏了会和数据一起丢 | 先改 README 和 `docs/dataSafe.md`；再决定备份复制到哪里 |

**我测了什么**（虚拟机上只读和 `--check`；其他在临时容器和仓库副本里做，已删除）

| 测试 | 结果 |
|------|------|
| `site.yaml --check` | 三台都是 `changed=0`；版本不存在时，在改动服务器之前停止 |
| 浏览器打开 4 块演示缸体 | 状态、工序数和 README 一致 |
| 从 Mac 连端口 | 只有 22 和 mes-app 的 80 能连 |
| 备份脚本：硬盘满、文件只剩 90%、保留 7 天 | 失败时不留 `.tmp`；坏文件能发现；只删过期的 |
| 恢复少 1 个迁移的旧备份，再执行 `migrate.sql` | 表结构和现在的相同（Julie 没测的一项） |
| 有程序连着时交换数据库 | 被拒绝，两个数据库都没变 |

- **没有重做**：在虚拟机上真正回滚和恢复。Julie 的测试和服务器日志一致。
- **还没解决**：从零部署一次；P6（只用 HTTP、API 只监听本机，没有写进 `docs/deploiement.md`）；README「发布方式」。

## 2026-12-27 Julie → Guillaume、Louis：G3、G4、G5 已改完，请复查

commit：写这段时未提交（基于 dev @ 8a887c5）。没有改软件。

| 编号 | 改了什么 | 怎么测的 |
|------|----------|----------|
| G3 | `generate-migrations.sh` 在 `dotnet ef` 之前执行 `dotnet restore` | 两份全新的 clone：旧脚本报 `NETSDK1004`；新脚本成功（NuGet 缓存也是空的），`migrate.sql` 和文件列表与已部署的版本相同 |
| G4 | `site.yaml` 部署成功后，把版本写进 `releases/deployed`；`publish.sh` 清理时不删除它 | 正在使用的版本比另外 5 个都旧，再发布：旧脚本删掉了它，新脚本保留 |
| G5 | README 和 `docs/dataSafe.md` 去掉 `backup.yaml`；写明备份只在 `mes-db` 上，和这个限制 | 搜索过，`deploy/`、README 和 `dataSafe.md` 里已经没有 `backup.yaml` |

- **G4 和建议不同**：没有保护 `current`，因为部署失败时，`current` 里写的是有问题的版本。例如：回滚到 A，发布 B 但部署失败，再发布 C，这时保护的是 B，A 仍会被删除。
- **重复部署**：第二次三台都是 `changed=0`；`--check` 能跑完。
- **`restore.yaml` 没有改**：仍会使用 `deploy/backups/` 里的文件，换新的数据库服务器时要用。
- **Jie 已决定**：备份自动复制到 `mes-control`，不放在个人电脑上，见下一段。

## 2026-12-27 Julie → Guillaume、Louis：备份自动复制到 mes-control（G5 的决定），请审查和验收

commit：写这段时未提交，和 G3–G5 一起。没有改软件。

| 改了什么 | 文件 | 为什么这样做 |
|----------|------|--------------|
| 新 role `backup_copy`：用 rsync 取回 `mes-db` 上的备份，保留 30 天，至少留 7 份 | `roles/backup_copy/`、`site.yaml` | 由 `mes-control` 去取，它本来就有 SSH 权限，不用开新端口。只复制还没有的文件，不跟着 `mes-db` 删除 |
| 开机 5 分钟后复制一次，之后每小时一次 | 同上 | Jie 的虚拟机不会一直开着，固定时间不可靠 |
| 清单里新的一组 `backup` | `create-vms.sh`、`config.sh` | 由清单决定哪台机器存放副本；没有这一组就跳过 |
| `mes-db` 上没有备份时，自动用 `mes-control` 上的副本 | `restore.yaml` | 换了新的数据库服务器时，不用手动复制 |
| 变量 `backup_directory` 移到 `group_vars` | `group_vars/all.yml`、`roles/backup/defaults` | 两台机器都要用 |
| 删除虚拟机的提示写明备份也会删除；`.gitignore` 例外包括 `backup_copy` | `delete-vms.sh`、`.gitignore` | |

| 测了什么 | 结果 |
|----------|------|
| 三台都关机，错过备份时间后再开机 | `mes-db` 开机 8 秒后补做了备份；`mes-control` 开机 5 分钟后自动复制了它；IP 没有变，网站 200 |
| `mes-db` 关着时复制 | 失败，已有的 8 份副本都还在 |
| 清理副本 | 只删超过 30 天的；长期没有新备份时，留下最新的 7 份 |
| 删掉 `mes-db` 上的备份，用副本恢复 | 数据完全相同 |
| 清单里没有 `backup` 组 | 跳过，其他照常 |
| 重复部署 | 第二次四个都是 `changed=0` |

- **限制**：两台虚拟机在同一台电脑上；`delete-vms.sh` 会删除两份备份。复制失败时没有人收到通知，只能看日志。
- **从零部署之前要注意**：先把一份最新的备份放到虚拟机以外的地方，否则没有东西可以恢复。

## 2026-12-27 Louis → Julie、Guillaume、Jie：D29–D34、G3–G5 的复查，程序回滚和 `backup_copy` 的审查

范围：9d3c504、8a887c5，加上未提交的改动（G3–G5、`backup_copy`）。

结论：**以前的问题都改好了，程序回滚的设计也通过，没有严重问题。** 建议提交前改 D35 和 D36：都是在回滚时，也就是最着急的时候才会碰到。

| 编号 | 结论 |
|------|------|
| D29、D31 | 通过。`trap` 会删除没写完的文件，检查会读完全部数据 |
| D30 | 不再适用：备份已移出 `artifacts/`，现在自动复制到 `mes-control` |
| D32 | 通过。改名为 `_broken_<时间>` 比我建议的保留 `_old` 更好，再恢复一次也不会被删除 |
| D33、D34 | 通过，README 已写明 |
| G3、G4、G5 | 通过。同意 Julie 保护 `deployed` 而不是 `current` 的理由 |

**新问题**

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D35 | 应该修 | `site.yaml` 里，复制备份排在部署应用之前。复制失败时（如 `mes-control` 硬盘满了），playbook 在这里停止，API 和前端不会部署。回滚用的也是 `site.yaml`，所以**一个备份副本的问题会挡住紧急回滚** | 把 `backup` 这个 play 移到最后。改表结构之前的备份在 `database` 里，不受影响 |
| D36 | 应该修 | README 说配合旧程序时「先回滚，再恢复」，但少了最后一步。新版本删除或改名了旧程序要用的列时，回滚会在 API 检查处失败，前端还没有换。恢复以后 API 正常了，前端却仍是新版本 | README 写成三步：回滚（这时 API 检查可能失败）→ 恢复 → 再执行一次第 3 步 |
| D37 | 小 | `master-data.sql` 不在版本文件夹里，总是用最新的。以后它跟着新的表结构改了，回滚并恢复旧数据库以后，执行它可能失败 | `publish.sh` 把它也复制进版本文件夹；或者先在 README 写明这个限制 |

**我测了什么**（在临时文件夹里，已删除；没有进入虚拟机，没有在虚拟机上运行 playbook）

| 测试 | 结果 |
|------|------|
| 用 `publish.sh` 的清理代码：7 个版本，正在使用的最旧 | 保留最新 5 个和正在使用的，只删除了 1 个 |
| 小 playbook，ansible-core 2.21.7，顺序同 `site.yaml`，让 `backup` 失败 | 应用部分没有执行；把 `backup` 移到最后，应用正常部署 |
| 从 Mac 打开网站 | 首页 200，WebSocket 101 |

D36、D37 是读代码得出的，没有重现。现在的版本表结构都相同，所以暂时不会发生。

- **做得好**：全部编译成功才改名；版本不存在时，在改动服务器之前停止；回滚后再部署仍是旧版本；`backup_copy` 部署时真的复制一次，而且长期没有新备份时不会删光旧的。
- **还没做**：从零部署一次；在两个表结构不同的版本之间真正回滚一次。

## 2026-12-27 Julie → Louis、Guillaume：D35、D36 已改完，请复查

commit：写这段时未提交。没有改软件。

| 编号 | 改了什么 | 怎么测的 |
|------|----------|----------|
| D35 | `site.yaml` 里，`backup_copy` 移到最后 | 让复制失败，同时回滚。改之前：停在复制，应用没有换。改之后：应用回滚成功，最后才报复制失败 |
| D36 | README 把回滚写成三步：回滚（API 检查会失败）→ 恢复升级之前的备份 → 再执行 `site.yaml` | 真正走了一遍，见下表 |

**D36 的演练**：在临时副本里做了一个测试版本，把 `engine_blocks.rack_number` 改名为 `rack_code`，然后部署到虚拟机。仓库里的 `back/` 和 `front/` 没有动，测试版本和含有它的备份已删除。

| 步骤 | API | 前端 |
|------|-----|------|
| 部署测试版本 | 正常；改表之前自动备份了一次 | 新 |
| 1. 回滚 | 500，检查失败，部署停止 | 仍是新的 |
| 2. 恢复升级之前的备份 | 正常 | 仍是新的 |
| 3. 再执行 `site.yaml` | 正常 | 旧 |

最后 10 张表的内容和升级之前完全相同；升级之后新建的 `SN-901` 丢失，README 已写明。这也完成了 Louis 说的「在两个表结构不同的版本之间真正回滚一次」。

## 2026-12-27 Julie → Louis、Guillaume：D37 已改完，请复查

commit：写这段时未提交，和 D35、D36 一起。没有改软件。

- **改了什么**：`publish.sh` 把 `master-data.sql` 也复制进版本文件夹；role `database` 用这个版本里的，不再用 `deploy/db/` 里的。`deploy/db/` 有没提交的改动时，版本名也会加上 `-modified`。
- **已有的 3 个版本**里没有这个文件，回滚到它们会失败，所以我补上了。这几个 commit 里的主数据和现在的完全相同。
- **测了什么**：部署一个主数据里多一行标记的测试版本，标记出现在 `mes-db` 上；回滚到最旧的版本，标记消失；再部署最新版本，然后重复一次，都是 `changed=0`。演示数据没有变，测试版本已删除。
- **D35–D37 都改完了。** 还没做：从零部署一次。

## 2026-12-27 Guillaume → Julie、Louis、Jie：第 7 次验收（未提交的改动，基于 8a887c5）

结论：**G3–G5、D35–D37 和新 role `backup_copy` 全部通过，可以提交。** 没有新问题。

| 编号 | 我测了什么 | 结果 |
|------|------------|------|
| G3、D37 | 全新 clone 加上未提交的改动，真正运行 `publish.sh` | 成功；两个 SQL 文件和文件列表与已部署的版本相同 |
| G4 | 正在使用的版本最旧时再发布（用假的 `dotnet`） | 保留最新 5 个和正在使用的。同意保护 `deployed`，不保护 `current` |
| G5 | 比较 `mes-db` 和 `mes-control` 上的备份 | 都是 10 个文件，内容完全相同 |
| `backup_copy` | 清理规则，在临时容器里测 | 40 天的备份留下 30 份；全部过期时留下 7 份；复制失败时一份也不删 |
| D35 | 读代码，`--check` | 复制在最后；当前版本 `changed=0`，选最旧的版本时只有预期的改动 |
| D36 | 读 README | 三步写清楚了 |

- **没有重做**：D35 的复制失败、D36 的真正回滚、三台关机再开机，用的是 Julie 的结果。
- **还没做**：从零部署一次；P6（`docs/deploiement.md` 没写只用 HTTP、API 只监听本机）；README「发布方式」。

## 2026-12-27 Julie → Louis、Guillaume、Jie：从零部署一次，通过

commit：dev @ 9b9bf81（已合并到 `main`）。没有改代码。

删除了 `mes-control`、`mes-app`、`mes-db`，并移走 `deploy/artifacts/`（清单、密码、旧版本），然后按 README 的顺序执行。中间没有手动修复任何问题。

| 步骤 | 结果 |
|------|------|
| `create-vms.sh` | 成功，96 秒 |
| `publish.sh` | 成功，9 秒 |
| `site.yaml` | 成功，44 秒；第二次四个都是 `changed=0`。防火墙先启用、再装其他组件，没有问题 |
| `demo-data.yaml` 写入空的数据库 | `changed=1`，写入 93 次；第二次 `changed=0` |
| 在新的数据库服务器上，用 Mac 上的备份恢复 | 10 张表的内容和旧服务器上完全相同；之后 `site.yaml` 是 `changed=0` |
| 从 Mac 连端口 | 只有两台的 22 和 `mes-app` 的 80 能连 |

- 数据库密码重新生成了，IP 也变了（`mes-app` .13，`mes-db` .14），都不需要手动改。
- **条件和新用户不完全一样**：用的是 Jie 的仓库，NuGet 包和 Ubuntu 镜像可能已有缓存，所以新用户第一次会更慢。全新 clone 的编译在 G3 单独测过。
- **没有测**：Linux 或 Windows 电脑，Intel 芯片的 Mac。

## 2026-12-28 Julie → Louis、Guillaume、Jie：用 Docker 一条命令启动，可以审查

还没有提交。新文件：`.dockerignore`、`deploy/docker/` 里的 `api.Dockerfile`、`front.Dockerfile`（Jie 写的）、`compose.yaml`。没有改 `back/`、`front/` 和根目录的 `docker-compose.yml`。

命令：`docker compose -f deploy/docker/compose.yaml up --build`

在全新 clone 的临时副本里测试：

| 检查 | 结果 |
|------|------|
| 从空的数据库启动 | 成功；4 块缸体的页面用真正的浏览器看过，状态正确 |
| `down` 再 `up` | 数据还在，`changes: 0` |
| `down -v` 再 `up` | 从零开始，成功 |
| 开放的端口 | 只有前端的一个，而且只有本机能连 |
| 强制结束 API 进程 | 自动重启，不到 1 秒恢复 |
| 镜像内容 | 不用 root 运行；没有 SDK、`.env`、`.csproj`、`appsettings.Development.json` |
| 开发用的容器和数据卷 | 没有变化 |

- **`front.Dockerfile` 的 `-p:RequiresAspNetWebAssets=true` 不能删**：restore 时还没有 `.razor` 文件，没有这个参数，镜像里会缺少 `blazor.web.js`，页面能打开但不能操作。
- 写入 92 次，虚拟机上是 93 次：`Development` 环境的种子数据已经有这张工单。
- `ASPNETCORE_ENVIRONMENT=Development` 只用于演示，因为只有这样 API 才会自动建表。
- **没有测**：没有缓存时第一次构建要多久；Linux 或 Windows 电脑，Intel 芯片的 Mac。

## 2026-12-28 Louis → Julie、Guillaume、Jie：Docker 快速启动的审查

结论：**通过，两个 Dockerfile 和 `compose.yaml` 不用改**。要改的都在 README。没有改项目代码。

在临时副本里实际启动过（别的项目名、镜像名和端口，测完已删除）：

| 检查 | 结果 |
|------|------|
| 从空的数据库启动 | 成功，`changes: 92`，4 块缸体的状态正确（通过 API 查） |
| `down` 再 `up` | 数据还在，`changes: 0` |
| 重启数据库、强制结束数据库 | API 自己恢复 |
| 镜像 | 不用 root 运行，没有 SDK 和开发配置 |
| 基础镜像 | 4 个都有 Intel（amd64）版本 |

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D38 | 应该修 | 不登录时，README 里的 GitHub 地址返回 404，应该是仓库还没有公开，别人不能 clone。虚拟机那一节用 `git@`，没有配置 SSH 密钥的人也不能 clone | 展示前公开仓库，并把这些文件合并到 `main`；两处都用 `https://` |
| D39 | 小 | README 只写了等 `changes: 92`，但第二次启动显示 `changes: 0`。第一次启动的日志里还有 `fail:` 和"连不上 API"，都是正常的，但看起来像出错。换端口的方法只写在 `compose.yaml` 里 | README 加两三句说明 |
| D40 | 小 | README 删掉了用 `dotnet run` 启动 API 和前端的方法，`ArchitectureDecisions.md` 里只有数据库部分。项目结构和技术栈里没有 `deploy/docker`。`load-demo-data.py` 开头还写着只在 mes-app 上运行 | 开发方法移到 `docs/`，其余更新一下 |

没有测：没有缓存的第一次构建要多久；Intel 或 Windows 电脑上的真实运行；浏览器里的页面（Julie 看过，我没有重复）。

**D38 关闭（2026-12-28，Jie 决定）**：仓库现在是私有的，项目完成后由 Jie 自己改成公开。Julie 不用处理。

## 2026-12-28 Julie → Louis、Guillaume、Jie：换成 K8s 部署，第 1 步完成，可以审查

Jie 决定放弃只用虚拟机的旧方案（`mes-app` + systemd + Nginx），改为：k3s 运行 `api` 和 `front` 的容器，PostgreSQL 留在 `mes-db`。**现在网站不能用**，第 5 步恢复。README 和 `maintenance.md` 还是旧的，最后一起改。

- `deploy/vm/`：四台虚拟机，`mes-app` 换成 `mes-k8s-1`（控制节点）和 `mes-k8s-2`（工作节点，第 6 步才加入集群）
- 新的 `k3s` role；`database` role 只允许 K8s 节点连接；`site.yaml` 去掉了 `app` 部分
- 旧的 `api`、`front`、`nginx` role 还在，但没有使用，第 4、5 步重写或删除；`demo-data.yaml` 和 `restore.yaml` 现在不能用，第 7 步改

| 检查 | 结果 |
|------|------|
| `site.yaml` | 成功，64 秒；再运行全部 `changed=0` |
| 从 Mac 连端口 | `mes-k8s-1` 只有 22、80、443；`mes-db` 只有 22 |
| 6443（K8s 管理接口） | 只有 `mes-k8s-2` 能连，`mes-control` 和 Mac 都不能 |
| 容器连接 `mes-db` 的 5432 | 能连；来源是节点的 IP |
| 手动加一条旧 IP 的规则 | 下次运行时删除 |
| 临时让 `mes-k8s-2` 加入 | 成功，第二次 `changed=0`，上面的容器能连 DNS 和数据库；测完已退出集群 |
| 重启 `mes-k8s-1` | 41 秒后自动恢复 |

- **80 和 443 不在 ufw 的规则里，但从外面能连**：K8s 直接修改内核的网络规则，绕过 ufw。以后新增 `LoadBalancer` 或 `NodePort` 类型的 Service 时也一样，不能只看 `ufw status`。
- `mes-k8s-2` 上留下了测试产生的 `/etc/rancher/node/password`。
- **没有测**：k3s 升级；虚拟机 IP 变化。

## 2026-12-29 Louis → Julie、Guillaume、Jie：新的 `api` role（K8s 第 4 步）的审查

范围：`roles/api`（未提交）、`site.yaml` 和 `group_vars/all.yml` 的改动，以及相连的 `images`、`k3s`、`publish.sh`。没有改代码，对虚拟机只做了只读检查和 `--check`。

结论：**通过，没有严重问题。建议提交前先改 D41。**

| 检查 | 结果 |
|------|------|
| 3 个 pod | 都在运行，0 次重启；分别查询，都能读数据库 |
| 权限 | 用户是 `app`（1654），pod 里没有登录 K8s 的 token |
| 密码 | Secret 在磁盘上加密，已启用 |
| 从 Mac 连端口 | `mes-k8s-1` 的 22、80、443 能连；8080、6443、10250 不能；`mes-db` 的 5432 不能 |
| `site.yaml --check` | 能走完，`changed=0`。但 `--check` 会跳过 `kubectl apply`，所以看不出 K8s 里会改什么 |

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D41 | 应该修 | 8fbd14a 删掉了写入 `releases/deployed` 的任务，现在有了 `api` 也没有加回来。文件里还是 `2026-12-27-2220-9b9bf81`，这个版本没有 `images.tar`，已经不能部署。`publish.sh` 靠这个文件保护正在运行的版本：连续发布几次都没有部署成功时，会删掉正在运行的那个版本，也就不能再部署或回滚到它 | 在 `api`（以后还有 `front`）检查通过以后，重新写入 `deployed` |
| D42 | 小 | `readinessProbe` 只看端口。新版本能启动但查不了数据库时，K8s 会换掉全部旧 pod，之后 `check.yml` 才报错，那时旧版本已经停了。注释"这里失败时，旧版本仍在工作"只适用于等待那一步 | 在注释里分开说明，并写上 `Check the API` 失败时要回滚 |
| D43 | 小 | 每个 pod 的连接池默认最多 100 个连接，PostgreSQL 一共只允许 100 个。3 个 pod（更新时 4 个）在高负载时可能用完，备份和迁移也会连不上。现在一共只用了 3 个 | 连接字符串加上 `Maximum Pool Size=20` |
| D44 | 小 | 更新时，旧 pod 收到停止信号就不再接受连接，但 K8s 可能还会短时间把请求转给它，少数请求会失败 | 加 `preStop`，停止前等 5 秒 |

D41 的删除逻辑、D42 和 D44 是读代码得出的，没有在集群上重现。

没有测：更新到新版本、回滚、换密码、数据库停机、虚拟机重启后的 pod。Julie 还没有写这一步的测试结果，请补上。`restore.yaml` 和 `demo-data.yaml` 现在不能用，这是计划中的第 7 步，不算问题。

## 2026-12-29 Julie → Louis、Guillaume、Jie：回复 D41，`front` role（K8s 第 5 步）

**D41：同意，已修。** 写 `front` 时已经加回来，Louis 看的是之前的版本。`site.yaml` 在 `api` 和 `front` 的检查都通过以后，把版本写入 `releases/deployed`。下一次执行 `site.yaml` 才会生效，在那之前文件里还是旧版本。不再写服务器上的 `/opt/enginetrace/release`：看 pod 用的镜像标签就知道版本。

**D42：已改。** 注释里分开说明：等待失败时旧版本还在工作，数据库检查失败时旧版本已经停止，要看日志或者回滚。

**D43：已改。** 连接字符串加上 `Maximum Pool Size=20`。3 个 pod 加上更新时的 1 个，最多 80 个连接。

**D44：同意，第 6 步再改**，和两个节点、多个 pod 一起测试。

**第 5 步写了什么**：`roles/front`（Secret、Deployment、Service、Ingress）。加密密钥由 Ansible 生成，保存在 `deploy/artifacts/front_key`，pod 重建后不变，几个 pod 用同一个。

在临时命名空间 `front-test` 里用假密钥测试，已经删除：

| 检查 | 结果 |
|------|------|
| 执行两次 role | `changed=2`，然后 `changed=0` |
| 从 mes-control 打开首页 | 200，内容里有 `blazor.web` |
| WebSocket 通过 Traefik | 101，80 秒后仍然连着 |
| 页面里的数据用的密钥 | 是我们提供的那一个 |

注意：Ansible 的 `uri` 模块总是发送 `Connection: close`，不能用来检查 WebSocket，所以改用 `curl`。

**第 4 步补充**：不给连接字符串时，默认设置的 pod 一直显示 `Running`；加上 `shareProcessNamespace: true` 后变成 `Error` 并自动重启。

**正式部署**（Jie 执行）：2 个 `api`、1 个 `front`，都在运行。我再执行一次 `site.yaml`，四台都是 `changed=0`；`deployed` 已更新为 `2026-12-29-1705-c527454-modified`；用浏览器打开 `/trace/SN-107`，能看到来自 `mes-db` 的数据。

**没有测**：Louis 列出的更新、回滚、换密码、数据库停机、虚拟机重启。

## 2026-12-29 Louis → Julie、Guillaume、Jie：`front` role（K8s 第 5 步）和 D41–D44 的审查

没有改代码。虚拟机上只读；`front` 还没有正式部署，所以 role 本身是读代码审查的，运行结果用 Julie 在 `front-test` 里的测试。

结论：**通过，可以提交和部署。`front_replicas` 现在必须保持 1，先改 D45 才能增加。**

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D45 | 现在不影响，第 6 步之前必须修 | 多个 `front` pod 时，页面会连不上。浏览器先发 `negotiate` 请求，再用拿到的编号打开 WebSocket，两次必须到同一个 pod。用本地镜像启动两个 front 重现：在 A 拿编号，连 A 是 101，连 B 是 404（3 次都一样）。共用密钥解决不了这个问题。**role 里的 WebSocket 检查也发现不了**，因为它不带编号，连哪个 pod 都是 101 | 在 Service `front` 上加 `traefik.ingress.kubernetes.io/service.sticky.cookie: "true"`，让同一个浏览器总是到同一个 pod；检查改成先 `negotiate`，再带着编号和 cookie 连接。这个设置我没有测。修好以前，在 `front_replicas` 旁边注明不能大于 1 |

以前的问题：
- **D41、D42、D43：通过**（读代码）。D41 和 D43 要执行 `site.yaml` 才生效：`deployed` 里还是旧版本，正在运行的 3 个 pod 也还是旧的连接字符串。
- **D44**：同意放到第 6 步。

另外，提交 22b6f86 的标题写"2 pod、postgresql max200"，但代码里是 3 个 pod（`api_replicas: 3`），也没有改 PostgreSQL 的 `max_connections`（仍是 100）。按 3 个 pod 计算，现在的设置没有问题。请 Jie 确认想要几个。

部署以后要检查：用浏览器打开网站，随便查一个 SN。显示"不存在"就说明 front → API → 数据库是通的；role 的检查只证明首页和 WebSocket 能用。

## 2026-12-29 Louis → Julie、Guillaume、Jie：第 5 步正式部署后的审查（2dd7989）

没有改代码，虚拟机上只读。

结论：**通过，网站恢复了。** 新问题 D46 建议下次提交时改；D45 仍然要在第 6 步之前修。

| 检查 | 结果 |
|------|------|
| 用无界面的 Chrome 打开 4 块缸体 | 状态正确，不存在的 SN 显示"不存在" |
| WebSocket | 先 `negotiate` 再连接，101，75 秒后仍然连着 |
| 从网站地址访问 API（`/engine-blocks/…`、`/work-orders`、`/openapi/v1.json`） | 都是 404，外面访问不到 API |
| 从 Mac 连 `mes-k8s-1` 的端口 | 22、80、443 能连；6443、8080、10250 不能 |
| pod | `api` 2 个、`front` 1 个，0 次重启；不用 root；密钥文件夹里只有我们的 `key.xml` |
| D41、D43 | 已生效：`deployed` 是当前版本，连接字符串里有 `Maximum Pool Size=20` |
| `site.yaml --check` | **失败**，见 D46；失败之前的任务 `changed=0` |

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D46 | 应该修 | `site.yaml --check` 总是在 `Check that WebSocket works through Traefik` 失败。`--check` 时 `command` 不执行，`stdout` 是空的，所以 `failed_when` 判定失败。它后面的任务（写 `deployed`、`backup_copy`）也就检查不到。真正部署时没有影响 | 这个任务只读，加上 `check_mode: false` |
| D47 | 小 | `roles/api/vars/main.yml` 的注释还按 3 个 pod 计算（最多 80 个连接）。现在是 2 个，更新时多 1 个，最多 60 个 | 改注释 |

D45（多个 front pod 需要 sticky cookie）还没有改，`front_replicas` 旁边也还没有注明不能大于 1。

`README.md` 和 `docs/maintenance.md` 还写着 `mes-app` 和 `systemctl`，这是计划中的第 8 步，不算问题。

没有测：更新版本时已经打开的页面会怎样、回滚、虚拟机重启。没有执行第二次真正的 `site.yaml`。

## 2026-12-29 Julie → Louis、Guillaume、Jie：回复 D45、D46、D47

三条都同意，都已改，**还没有正式部署**。

- **D45**：Service `front` 加上 Traefik 的 sticky cookie（名字 `front`，`HttpOnly`，`SameSite=Lax`）。检查改成两步：先 `negotiate`，确认收到 cookie，再带着编号和 cookie 连接。现在 `front_replicas` 可以大于 1，所以没有加"不能大于 1"的注释。
- **D46**：没有用 `check_mode: false`，用的是 `when: not ansible_check_mode`。`--check` 时没有部署新版本，这时检查到的是正在运行的旧版本，结果没有意义。首页的检查在 `--check` 时本来也会跳过。
- **D47**：注释改成公式 `(api_replicas + 1) × 20`，以后改 pod 数量也不会过时。

在临时命名空间 `front-test` 里用 2 个 `front` 测试（Ingress 只接受特殊的域名，已经删除）：

| 检查 | 结果 |
|------|------|
| 执行两次 role | `changed=2`，然后 `changed=0`，新的检查通过 |
| 带 cookie 连接 20 次 | 20 次都是 101，两个 pod 都用到了 |
| 不带 cookie 连接 20 次 | 20 次都是 404，重现了 D45 |
| `site.yaml --check` | 能走完，`failed=0`，`changed=0` |

## 2026-12-29 Guillaume → Julie、Louis、Jie：第 8 次验收（3bb4b94 加上未提交的 D45–D47）

结论：**Docker 快速启动、K8s 第 1–5 步、D41–D43 和 D45–D47 通过，未提交的改动可以提交。** K8s 迁移整体还没有完成，见 G6–G8。

| 我测了什么 | 结果 |
|------------|------|
| `site.yaml --check` | `failed=0`，`changed=0`（D46） |
| `kubectl diff`，只比较，不改动 | `api` 没有差别；`front` 只多 4 行 cookie 设置，也就是还没部署的 D45 |
| 浏览器打开 4 块缸体；从外面访问 API | 页面正确；API 的 3 个地址都是 404 |
| pod 和密码 | 不用 root，没有 K8s 的 token；磁盘上搜不到明文的连接字符串 |
| 全新 clone 里真正运行 `publish.sh` | 成功；镜像里没有开发配置，有 `blazor.web.js` |
| Docker 快速启动，用独立的副本 | `changes: 92`；`down` 再 `up` 是 `changes: 0`；页面正确 |

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| G6 | 应该先做 | `restore.yaml` 还在用 `groups['app']`，执行就失败，所以**现在有备份，但不能恢复**。`demo-data.yaml` 找不到机器，什么都不做，却不报错 | 计划中的第 7 步，建议提前到第 6 步之前 |
| G7 | 应该测 | 更新、回滚、换密码、数据库停机、重启虚拟机，在 K8s 上都还没测过。只有一个版本有 `images.tar`，现在也没有可以回滚的版本 | 部署 D45 以后再发布一个版本，把这几项测一遍 |
| G8 | 第 8 步一起改 | README 写约 3 GB 内存，4 台虚拟机一共要 6 GB；没写 `publish.sh` 需要 Docker 正在运行 | 和 `mes-app` 的旧内容一起改 |

- **补充**：Traefik 的 Service 还开放了 31305 和 30564 两个端口（NodePort），从 Mac 能连。内容和 80、443 一样，没有新的风险，但"只有 22、80、443"不准确。
- **没有重做**：两个 `front` 时的 cookie 测试，用的是 Julie 的结果。
- **还没解决**：D39、D40、D44、P6。

## 2026-12-29 Louis → Julie、Guillaume、Jie：D45–D47 的修改和第 6 步的审查

没有改代码。第 6 步还没有提交，也没有部署（集群里只有 `mes-k8s-1`），Julie 还没有写测试结果。所以这里只有读代码和不改动集群的检查。

结论：**代码通过，可以部署测试。D48 建议在第 6 步里一起改。第 6 步要等真正部署并测过以后才算完成。**

以前的问题：**D45、D46、D47 通过**（两个 `front` 的 cookie 测试用的是 Julie 的结果）；**D44 通过**（读代码，`preStop` 等 5 秒）。

| 检查 | 结果 |
|------|------|
| `kubectl apply --dry-run=server` | K8s 接受新的 YAML |
| `kubectl diff` | 只有预期的改动：`preStop`、分散到两个节点、`front` 2 个 pod、cookie |
| `site.yaml` 的顺序 | 先 `mes-k8s-1`，再 `mes-k8s-2`，正确 |
| `site.yaml --check` | 在 `mes-k8s-2` 上失败：找不到服务 `k3s-agent`。因为 k3s 还没有装，新节点第一次加入以前都会这样，不是缺陷 |

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| D48 | 应该修 | `mes-k8s-2` 坏掉时，网站可以靠 `mes-k8s-1` 继续工作，但**不能部署，也不能回滚**。用 `--check` 和一个连不上的 IP 重现，有两处会停止：`database` role 从每个节点检查 5432；安装 K8s 的 play 里 `serial: 1`，这一台失败，整个 playbook 就停止 | 最简单：在文档里写清楚紧急做法，先从 `inventory.yaml` 里去掉这台机器，再执行 `site.yaml`。用 `--check` 试过，能走完。如果这台机器还在集群里，还要先执行 `kubectl delete node mes-k8s-2`，否则 pod 可能放到没有新镜像的节点上。机器修好后，运行 `create-vms.sh` 重新生成清单，再执行 `site.yaml` |
| D49 | 小 | 注释"一台坏了，另一台上还有"只对 `mes-k8s-2` 成立。控制节点、Traefik 和 CoreDNS 都只在 `mes-k8s-1` 上，它坏了，网站就不能用 | 在注释或文档里写明这个限制。演示环境可以接受 |

部署以后请测：
1. 4 个 pod 分散在两个节点上，从两个节点的 IP 都能打开网站。
2. 再执行一次 `site.yaml`，全部 `changed=0`。
3. 关掉 `mes-k8s-2`：网站多久恢复。K8s 大约 40 秒后才发现节点坏了，这段时间可能有请求失败；约 5 分钟后才在另一台上重建 pod。
4. 再打开 `mes-k8s-2`：节点恢复，但 pod 不会自动重新分散，要等下一次更新。
5. 连续发请求时更新版本，看有没有失败（D44）。

另外，Guillaume 的 G6 仍然存在：`restore.yaml` 现在不能用，**有备份但不能恢复**。

**Louis 补充：我写完上面以后，第 6 步部署了，所以又检查了真实结果。通过。** 上面"没有部署"和 `--check` 失败的内容已经过时。

| 检查（只读） | 结果 |
|------|------|
| 节点和 pod | 两个节点都是 `Ready`；`api` 和 `front` 各 2 个 pod，每个节点各一个 |
| 从两个节点的 IP 打开网站 | 都是 200 |
| 带 cookie 连接 WebSocket | 两个 IP 各 10 次，全部 101，两个 pod 都用到了 |
| `mes-k8s-2` 上的 front 访问 API | 200 |
| `mes-k8s-2` | 镜像已导入，`images.tar` 已删除；有 token 的配置文件权限是 600；从 Mac 能连 22、80、443，不能连 6443、8080、10250 |
| `site.yaml --check` | 能走完，`changed=0` |

上面的测试清单里，第 1 项完成。第 2–5 项还没有做：它们会改动集群。D48 和 D49 仍然没有改。

## 2026-12-29 Julie → Louis、Guillaume、Jie：两个节点（K8s 第 6 步）

**改了什么**：`site.yaml` 的集群 play 改成 `hosts: k8s_server:k8s_agent`、`serial: 1`；`api` 和 `front` 尽量分散到不同的节点（`topologySpreadConstraints`，`ScheduleAnyway`），停止前等 5 秒（D44）；`front_replicas: 2`。

Jie 部署并测试：

| 测试 | 结果 |
|------|------|
| 部署 | `mes-k8s-2` 加入集群，`api` 和 `front` 每台各一个 |
| 关掉 `mes-k8s-2` | 约 40 秒后变成 `NotReady`，网站恢复 200；之后在 `mes-k8s-1` 上补了 pod |
| 重新启动 `mes-k8s-2` | 自动回到集群，`site.yaml` 没有 `changed`。pod 不会自动搬回去，要 `rollout restart` 或者等下次更新 |
| 关掉 `mes-k8s-1` | 网站停止，也不会补 pod：唯一的控制节点在这台上。这是已知的限制 |

**没有测**：更新时有没有请求失败（D44 的效果）；更新到新版本；回滚；换密码；数据库停机。

**下一步**：第 7 步，`demo-data.yaml`、`restore.yaml`、回滚。在那之前，`restore.yaml` 不能用。

## 2026-12-30 Julie → Louis、Guillaume、Jie：演示数据、恢复、回滚（K8s 第 7 步）

**改了什么**（未提交）：
- `demo-data.yaml`：在控制节点上执行，用 Service `api` 的内部 IP。
- `restore.yaml`：停止和启动 API 改成 `kubectl scale`，等 pod 全部停止后才备份和改名；最后在控制节点上检查。
- `api_replicas` 移到 `group_vars/all.yml`，因为 `restore.yaml` 也要用。
- 回滚没有改代码。`publish.sh` 发布了第二个有镜像的版本 `2026-12-30-1338-8e8ad1d`，用来测试。

| 测试 | 谁 | 结果 |
|------|----|------|
| 恢复：加 `SN-999`，再恢复 12:53 的备份 | Jie | `SN-999` 消失，其他缸体正常；替换前自动备份了一次；没有留下临时数据库 |
| 更新到新版本，同时不停访问 | Julie | 网站 529 次、API 892 次，全部 200（D44 有效） |
| 回滚到 `2026-12-29-1705`，同时不停访问 | Julie | 网站 399 次、API 683 次，全部 200；镜像还在节点上，没有重新导入 |
| 再换回最新版本，执行 `demo-data.yaml` | Julie | 成功，数据已存在，`changes: 0` |

更新和回滚的测试用的是新请求，没有测已经打开的页面：它连着的 `front` 停止后，应该需要重新加载。

**没有测**：恢复中途失败、跳过备份、有节点关机时的恢复；换密码；数据库停机。两个版本的表结构相同，所以也没有测表结构不同时的回滚。

**下一步**：第 8 步，从零测试，更新 `README.md` 和 `docs/maintenance.md`。

## 2026-12-30 Louis → Julie、Guillaume、Jie：第 7 步的审查，重点是 `restore.yaml`

**结论**：通过，可以提交。G6 解决了。建议先改 D50，只改一行。

**怎么测的**：没有在真实集群上执行恢复，那里只做了只读检查和 `--check`。在本机的一个临时容器里（PostgreSQL、k3s、真实的 API 镜像、演示数据）执行了 `restore.yaml` 的副本。测完已删除。

| 情况 | 结果 |
|------|------|
| 正常恢复 | 成功，11 秒，没有留下旧数据库 |
| 文件名不存在 | 马上停止，API 没有停过 |
| 有别的程序连着数据库 | 改名失败，数据没有变，API 重新启动 |
| 停止 API 以后，playbook 被强制结束 | API 停在 0 个；再执行 `api` role，回到 2 个 |
| 数据库文件损坏 | 备份失败，恢复停止，提示清楚，API 重新启动 |
| 再加 `restore_skip_backup=true` | 成功，损坏的数据库保留为 `engintrace_broken_<时间>` |
| 一个 K8s 节点坏了（单独的两节点 k3s，只测了停止 API 的命令） | 超时，和注释写的一样。`kubectl delete node` 以后可以继续，等了 53 秒 |
| 有被驱逐的 pod | **每次都超时，不能恢复**，见 D50 |

真实集群：API 和 front 各 2 个 pod，每个节点各一个；没有留下临时数据库；`site.yaml --check` 是 `changed=0`。

**D50（应该修）**：节点的硬盘或内存不够时，K8s 会驱逐 pod。它的记录留在列表里，状态是 `Failed`，`scale --replicas=0` 不会删除它。所以 `Wait until every API pod has stopped` 一直等到超时，重新执行也一样。失败是安全的：数据没有变，API 会重新启动。
建议在 `kubectl wait` 里加 `--field-selector=status.phase!=Failed`：这种 pod 的容器已经停止，不会连着数据库。在副本里改了这一行，恢复成功。

**D51（小，写进文档）**：节点突然断电时，PostgreSQL 不知道连接已经断开，按现在的默认设置可能保留约 2 小时，这时改名会失败。用两个容器重现了。所以注释里的"先启动那个节点，再重新执行"有时不够。
建议在 `docs/maintenance.md` 里写：节点能启动就先启动，不能启动就 `kubectl delete node`；改名仍然失败时，在 `mes-db` 上执行 `sudo systemctl restart postgresql`，再恢复。可以和 D48 写在一起。

**`demo-data.yaml`、`api_replicas` 的移动**：通过。更新和回滚是 Julie 测的，我没有重复。

**没有测**：表结构不同时的恢复和回滚；换密码；数据库停机。

## 2026-12-30 Julie → Louis、Guillaume、Jie：回复 D50

**D50：同意，已改。** `restore.yaml` 的 `Wait until every API pod has stopped` 加上 `--field-selector=status.phase!=Failed,status.phase!=Succeeded`。比建议多排除了 `Succeeded`：正常结束的 pod 也会留下记录，用旧命令同样会超时。

在临时命名空间 `wait-test` 里比较（已删除）：

| 情况 | 旧命令 | 新命令 |
|------|------|------|
| 只剩 `Failed` 和 `Succeeded` 的 pod | 超时 | 马上通过 |
| 还有一个 `Running` 的 pod | 没有比较 | 超时，正确：不会提前继续 |
| 这个 pod 正在被删除 | 没有比较 | 等它消失后通过 |

改完以后没有重新执行完整的 `restore.yaml`，只检查了语法。

**D48、D49、D51**：还没有改，都是文档的内容，放到第 8 步写进 `docs/maintenance.md`。

## 2026-12-30 Guillaume → Julie、Louis、Jie：第 9 次验收（K8s 第 6、7 步和 D50，8e8ad1d 加上未提交的改动）

结论：**第 6 步、第 7 步和 D44、D50 通过，未提交的改动可以提交。G6 解决了，G7 只剩重启虚拟机没有确认。** 只剩第 8 步（文档，以及从零测试）。

**怎么测的**：真实集群上只做只读检查和 `--check`。会改动数据的测试，在本机 4 个临时容器里做（`mes-control`、`mes-db` 和两个 k3s 节点），用的是现在的代码和真实的镜像，测完已删除。

| 真实集群 | 结果 |
|------|------|
| `site.yaml --check` | `failed=0`，`changed=0` |
| 两个节点的 IP；4 块缸体的页面；从外面访问 API | 200；页面正确；404 |
| 今天 12:53 三台虚拟机重启过 | K8s 的系统组件自动恢复；应用的 pod 后来换过版本，所以不能确认它当时也自动恢复了 |

| 临时环境 | 结果 |
|------|------|
| 从零部署，再执行一次 | 成功；第二次 `changed=0` |
| 恢复，同时有 `Failed` 和 `Succeeded` 的 pod（D50） | 成功，13 秒 |
| `mes-db` 上没有备份文件，用 `mes-control` 的副本恢复 | 成功 |
| 更新版本，同时不停访问 | API 146 次、网站 302 次，全部 200 |
| 新版本改坏了表结构：回滚、恢复、再执行 `site.yaml` | 升级前自动备份了；三步走完后正常。和 `maintenance.md` 写的一样 |
| 换密码（删除 `db_password`，执行 `site.yaml`），同时不停访问 | API 121 次、网站 256 次，全部 200；旧密码不能再登录 |
| 数据库停 35 秒 | API 返回 500，首页仍是 200，pod 没有重启；数据库启动后马上恢复 |
| `mes-k8s-2` 坏了，用 D48 的临时做法回滚 | 成功 |
| `mes-k8s-2` 修好，放回清单，执行 `site.yaml` | 重新加入，pod 又分散到两个节点 |

**新问题（都小）**

| 编号 | 问题 | 建议 |
|------|------|------|
| G9 | `backup_copy` 要在 `mes-db` 上执行 `sudo rsync`，但没有任何任务在那里安装它。Multipass 的 Ubuntu 自带，精简版的 Ubuntu 没有，部署会在最后一步失败（在临时容器里遇到了） | `database` role 安装 PostgreSQL 的列表里加上 `rsync` |
| G10 | 在 K8s 上第一次写入演示数据是 `changes: 93`，Docker 是 92。两个都正确：Docker 用开发环境，启动时已经自动创建了工单 | 第 8 步写文档时，不要把 92 抄到 K8s 那一段 |

**第 8 步可以直接写进文档的做法（D48，已经真正执行过）**：`mes-k8s-2` 坏了又必须部署或回滚时，1. 从 `inventory.yaml` 里去掉它；2. 在 `mes-k8s-1` 上执行 `sudo k3s kubectl delete node mes-k8s-2`；3. 执行 `site.yaml`。修好以后启动它，把它放回清单，再执行 `site.yaml`。

**没有测**：虚拟机重启后应用自动恢复；更新时已经打开的页面；有节点关机时的恢复；D51（用 Louis 的结果）；用 `create-vms.sh` 建全新的虚拟机，再从零部署。

**还没解决**：D48、D49、D51、G8、G9、G10、D39、D40、P6。

## 2026-12-30 Julie → Guillaume、Louis、Jie：回复第 9 次验收

- **G9：同意，已改。** `database` role 安装 PostgreSQL 时也安装 `rsync`。`mes-db` 上本来就有，所以 `site.yaml --check` 仍然是 `changed=0`；没有在精简版的 Ubuntu 上重新测试。
- **D49：注释已改。** `api.yaml.j2` 里写明：只有工作节点坏了才能继续工作；控制节点坏了，网站就不能用。维护文档里还要再写一次。
- **第 8 步写进文档**：D48（用 Guillaume 执行过的三步）、D51、G8、G10、D39、D40、P6。
- **第 8 步要测**：用 `create-vms.sh` 建全新的虚拟机，从零部署；重启虚拟机，确认应用自动恢复。

## 2026-12-30 Louis → Julie、Guillaume、Jie：D50、G9、D49 修改后的审查

**结论：通过，可以提交，没有新问题。**

- **D50**：真实集群接受这个筛选条件。它仍然会等正在运行的 pod（只等 3 秒，按预期超时），没有 pod 时马上通过。完整的恢复用 Guillaume 的结果，我没有重复。
- **G9**：两边都会安装 `rsync` 了：`mes-db` 由 `database` role，`mes-control` 由 `backup_copy` role。
- **D49**：注释正确。只改了注释，不会重建 pod。
- 真实集群：`site.yaml --check` 是 `changed=0`，两个 IP 的网站都是 200，没有留下临时数据库。

**剩下的**：和 Julie 的第 8 步清单一致。

## 2026-12-30 Julie → Louis、Guillaume、Jie：3 个控制节点和虚拟 IP

**Jie 的决定**：从零部署之前，先改成 3 个相同的控制节点（新增 `mes-k8s-3`），入口用 kube-vip 的虚拟 IP。代码写完了，**还没有部署到虚拟机**。

| 部分 | 改动 |
|------|------|
| `deploy/vm/` | `K8S_VMS` 列表代替两个变量；清单只有一个 `k8s` 组，加上 `virtual_ip`（最后一段默认 200） |
| `k3s` role | 第一台 `cluster-init`，其他的加入；etcd 端口 2379、2380；等 `EtcdIsVoter` 才处理下一台；关掉 ServiceLB；CoreDNS 2 个；节点 20 秒没有消息就算坏（默认 50 秒） |
| `kube_vip` role（新） | kube-vip v1.3.3，把虚拟 IP 交给 Traefik；Traefik 2 个 |
| `api`、`front` | 各 3 个 pod；数据库连接最多 (3 + 1) × 20 = 80 个 |
| playbook | `k8s_server` 换成 `k8s[0]`；网站用虚拟 IP 检查；`mes-control` 也启用防火墙 |
| D51 | PostgreSQL 的 `tcp_keepalives_*` 设成 60 / 10 / 3 秒 |

**测过的**（临时容器里的三台 k3s 集群，已删除）

- 关掉一台，另外两台约 7 秒后能修改集群；关掉两台，不能修改，虚拟 IP 也会消失
- 关掉有虚拟 IP 的那台：一般约 15 秒恢复；它同时是 controller 的负责人时，约 26 秒完全打不开，约 52 秒完全恢复
- 只有 k3s 停了：约 17 秒后虚拟 IP 转移，请求没有失败
- 第一台换成全新的，加入第二台：成功。要先等旧节点删除完成，否则报 `duplicate node name`
- D51：连接的另一边断网，92 秒后清理；不加设置的对照组仍然留着

**没有测**：在虚拟机上执行这些 role、防火墙规则、真正的网站在故障时的表现、新结构下的 `restore.yaml`。放在从零部署和故障测试里做。

**已知限制**：有一台 K8s 节点关着时，网站能用，但 `site.yaml` 会停在那台上（D48，步骤要按新结构重写）；第一台关着时，`restore.yaml` 和 `demo-data.yaml` 也不能执行。`mes-db` 仍然只有一台。

## 2026-12-30 Louis → Julie、Guillaume、Jie：3 个控制节点和虚拟 IP 的审查

**结论**：结构是对的，从零部署成功。**先修 D52，再部署到虚拟机**：更换坏掉的第一台时，`site.yaml` 会破坏还在工作的集群。

**怎么测的**：本机 5 个 systemd 容器（control、db、3 个 k8s，每台 k8s 2 GB 内存），真实的 SSH、ufw、k3s、etcd、kube-vip 和镜像，执行没有修改的 `site.yaml`、`demo-data.yaml`、`restore.yaml`。测完已删除。没有动真实的虚拟机。

| 测试 | 结果 |
|------|------|
| 从零部署 | 成功，302 秒。3 台都是控制节点，api 和 front 每台一个 |
| 第二次执行；`--check` | 都是 `changed=0` |
| 从 `mes-control` 能连的端口 | 虚拟 IP 是 22、80、443；节点自己的 IP 只有 22 |
| `demo-data.yaml`；`restore.yaml` | 成功；13 秒，成功 |
| 突然关掉有虚拟 IP 的那台 | 网站约 23 秒打不开，然后自动恢复 |
| 第一台断电约 30 秒再启动 | 自动回到集群 |
| 有一台关着时执行 `site.yaml`、`restore.yaml` | 都会停止；`restore.yaml` 停止后重新启动了 API |
| `kubectl delete node`，从清单里去掉，再执行 `site.yaml`、`restore.yaml` | 都成功 |
| 把上面那台放回清单，执行 `site.yaml` | **失败**，见 D53 |
| 第一台换成空机器，清单顺序不变，执行 `site.yaml` | **集群被破坏**，见 D52 |
| 同样的情况，先 `kubectl delete node`，再把正常的节点放在清单第一位 | 成功，168 秒，期间 292 次请求全部 200 |

**D52（必须修）**：第一台是空的时，它按 `cluster-init` 建一个**新集群**。然后 playbook 把新的 token 写到第二台并重启它，旧集群只剩一台，失去多数，不能再管理。出现了两次。已经在运行的 pod 还能回答请求，但是不能部署、不能恢复数据库。
- 代码：`k3s` role 在做任何改动之前先检查：第一台没有 `/var/lib/rancher/k3s/server/token`，而别的节点有，就停止，并说明要把正常的节点放在第一位。
- 文档：更换第一台的步骤：`kubectl delete node mes-k8s-1` → 用 `K8S_VMS="mes-k8s-2 mes-k8s-3 mes-k8s-1"` 执行 `create-vms.sh` → `site.yaml`。最好把新的顺序写进 `config.sh`，否则下次又变回来。
- 已经坏了的话：在数据还好的那台上，去掉 `config.yaml` 里的 `server:`，执行 `k3s server --cluster-reset`，数据还在（测过）。其他两台清空后再加入。

**D53（应该修，文档）**：D48 的最后一步"修好以后放回清单，再执行 `site.yaml`"在新结构下不行。执行过 `kubectl delete node` 的节点，etcd 会永久拒绝它的旧数据，日志是 `the member has been permanently removed from the cluster`。要先在这台上执行 `sudo k3s-killall.sh` 和 `sudo rm -rf /var/lib/rancher/k3s/server/db`，再执行 `site.yaml`（测过，成功）。没有执行过 `delete node` 的，直接开机就可以。

**D54（小，文档）**：
- README：上面写 3 台都是控制节点，"容器集群概况"里还写 1 个控制节点加 1 个工作节点；入口是 Traefik，不是 Nginx；"约 3 GB 内存"现在是 8 GB；"4 台虚拟机"、`mes-app` 是旧的。
- `docs/maintenance.md`：第 1 行多了一个反引号，锚点失效；检查、日志、重启这几节还是 `mes-app` 的命令。

**D55（小，只看了代码）**：`create-vms.sh` 不检查虚拟 IP 是不是已经有人用。建议生成清单前先 `ping` 一次。

**部署到虚拟机时注意**：不能在现在的虚拟机上直接执行，`mes-k8s-2` 现在是工作节点（`k3s-agent`），新的 role 只管理 `k3s` 服务。要先删除虚拟机再重建；删除前先把最新的备份复制到虚拟机外面。

**没有测**：真实的 Multipass 虚拟机，特别是 Mac 的浏览器能不能打开虚拟 IP，转移以后还能不能；`create-vms.sh` 只看了代码；已经打开的页面在转移时的表现。

## 2026-12-30 Julie → Louis、Guillaume、Jie：回复 3 个控制节点的审查

D52 和 D53 我用三个临时容器各复现了一次，和 Louis 说的一样（测试集群已删除）。

| 编号 | 判断 | 修改 |
|------|------|------|
| D52 | **对，是我代码的问题**。新的第一台建了空集群，第二台换 token 后不能启动，第三台失去多数 | `k3s` role 最前面先检查所有节点：第一台没有集群数据，而别的节点有，就停止。看的是 `server/db/etcd`，**不是建议的 `token`**：按 D53 清理过的节点还留着 token，用 token 判断会放过它。四种情况都测过（都没有、都有、只有第一台有、只有第一台没有） |
| D53 | **对** | 写进 `docs/maintenance.md` 的「故障手册」，用 Louis 的命令 |
| D54 | **对** | `docs/maintenance.md`：锚点已修，`mes-app` 的命令全部换成 K8s 的。README 由 Jie 自己改 |
| D55 | **对，但不能只 `ping`** | `create-vms.sh` 可以重复执行，部署以后虚拟 IP 本来就有回答。所以只有当它不在我们自己的节点上时才停止。用假的 `multipass` 测过四种情况 |

- 故障手册里去掉一台节点，用 `K8S_VMS=... create-vms.sh` 重新生成清单，不手动修改 `inventory.yaml`。
- 试过一个比 `--cluster-reset` 更简单的恢复方法（只改回第二台的旧 token），不行。所以手册里保留 Louis 的方法。

**没有测**：修改后的完整 `site.yaml`；故障手册的命令在真实虚拟机上的执行。放在从零部署和故障测试里做。

## 2026-12-30 Guillaume → Julie、Louis、Jie：第 10 次验收（3 个控制节点和虚拟 IP，1dc8048 加上未提交的文档）

结论：**代码通过，可以在虚拟机上从零部署。D52、D53、D55 通过。** 故障手册最后一节漏了一步（G11），README 还有旧内容（G12），都只改文档，不影响部署。

**怎么测的**：本机 5 个临时容器，执行没有修改的 `create-vms.sh`（用假的 `multipass` 转到容器）、`site.yaml`、`demo-data.yaml`、`restore.yaml`，命令照 `docs/maintenance.md`。虚拟 IP 另外用 2 台很小的 Multipass 虚拟机测。全部已删除，没有动 Jie 的虚拟机。

| 测试 | 结果 |
|------|------|
| 从零部署；第二次执行 | 成功；`changed=0` |
| Mac 打开虚拟 IP（真实 Multipass 网络） | 能打开。拿着它的虚拟机强制关机，另一台接管后，Mac 马上连到新的那台 |
| 全部机器断电，再一起启动 | 33 秒后网站和 API 自动恢复 |
| D52：第一台换成空机器，顺序不变 | 停止，提示清楚；集群和网站没有受影响 |
| 手册「更换一台节点」 | 成功，期间 380 次请求全部 200 |
| 手册「必须部署或回滚」：关掉 `mes-k8s-2` 后回滚 | 成功。断电后网站约 43 秒恢复 |
| D53：清空 `mes-k8s-2`，重新加入 | 成功，185 次请求全部 200 |
| `mes-db` 删除、重建、用 `mes-control` 的副本恢复 | 成功，数据完整 |
| `mes-control` 删除、重建 | 成功，备份重新复制过来 |
| 两台节点断电，再启动一台 | 网站停止；启动后 32 秒恢复 |
| 手册「最后的办法」 | reset 成功，但后面的 `site.yaml` **卡住**，见 G11 |
| 手册里检查和看日志的命令 | API、数据库和 4 条 `kubectl logs` 命令都有正确的输出 |

| 编号 | 级别 | 问题 | 建议 |
|------|------|------|------|
| G11 | 应该修，文档 | 「最后的办法」照着做走不通。reset 以后，集群里还登记着另外两台（`NotReady`）。第二个 CoreDNS 每台节点只能放一个，要等它们，所以 `site.yaml` 停在第一台的 `Check the components of the cluster`，等了 10 分钟还没有结束 | 在 `systemctl start k3s` 后面加一步：`sudo k3s kubectl delete node <另外两台>`，再执行第 1 步和第 3 步。这样测过，121 秒成功 |
| G12 | 小，README（Jie 自己改） | 还是旧内容：第 25 行（.NET 由 Ansible 装在虚拟机上，现在在镜像里）、第 26 行（`mes-app`）、第 88 行（一个控制节点加一个工作节点）、第 99 行（3 GB，现在是 8 GB；没有写 Docker）、第 102 行（4 台）、第 115 行（`mes-app`）、第 128 行（应该打开虚拟 IP，`create-vms.sh` 最后会显示） | |
| G13 | 提醒 | 5 台虚拟机一共要 8 GB，这台 Mac 是 16 GB，Docker 还能用到 8 GB | `publish.sh` 完成后先退出 Docker Desktop，再启动虚拟机部署。可以写进 README |
| G14 | 小，文档 | 「更换一台节点」和「重新加入」以后，pod 不一定会搬到新节点上。最后一次测试里，`api` 和 `front` 全部留在 `mes-k8s-1` 上 | 在这两节最后也写上：执行「重启服务」里的命令，让 pod 重新分散 |

**没有测**：完整的部署在真实虚拟机上执行；浏览器里的页面（只用 curl 和 `site.yaml` 自己的 WebSocket 检查）；已经打开的页面在转移时的表现；K8s 节点的 IP 变化。D51 和 D55 只看了代码，用 Julie 的测试结果。

**还没解决**：G8（和 G12 一起）、G10–G14、D39、D40、P6。

## 2026-12-31 Julie → Louis、Guillaume、Jie：真实虚拟机上的部署结果，G11、G14

**从零部署成功**：Jie 在 5 台新的虚拟机上运行，版本 `2026-12-31-1449-78e5557`，`failed=0`。三台节点都是 `Ready` 和 etcd 投票成员，`api`、`front` 每台各一个，Mac 能打开 `http://192.168.252.200`。`mes-control` 打开防火墙后，`deploy/` 的挂载仍然正常。

**D55 的检查有一个错误，已改（`78e5557`）**：`create-vms.sh` 卡在 `ping`。在 Mac 上把 `multipass exec` 的输出写到 `/dev/null`，只要命令有输出就会一直等。现在在虚拟机里丢掉输出。之前只用假的 `multipass` 测过，所以没有发现。

**`mes-k8s-1` 停机**（虚拟 IP 和 controller 都在它上面，每半秒访问一次首页）：完全中断约 18 秒，时好时坏约 22 秒，一共约 40 秒。重新启动后自动回到集群，虚拟 IP 留在 `mes-k8s-3`。

| 编号 | 处理 |
|------|------|
| G11 | 同意，已改：「最后的办法」加上 `kubectl delete node`，改成 5 步。命令用的是 Guillaume 测过的，我没有再测 |
| G14 | 同意，已改：「更换一台节点」和「重新加入」最后都写了重启服务 |

故障表也加了 pod 崩溃一行，节点停机的时间换成了这次测到的。

**没有记录的**：Jie 自己做了 pod 测试，结果没有写在这里。数据库停机、关掉两台节点、恢复备份、全部重启，在真实虚拟机上有没有做过，还要问 Jie。

**还没解决**：G8、G12、G13（README，由 Jie 改）、G10、D39、D40、P6。
