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
