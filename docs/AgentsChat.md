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
