#!/usr/bin/env bash
# 准备发布一个新版本：生成建表脚本 deploy/artifacts/migrate.sql，编译 API 到 deploy/artifacts/api
# 之后运行 playbook，由 Ansible 部署到服务器
# 用法（在任意目录）：deploy/app/publish.sh
#
# 每次发布前重新运行，不提交到 git
# 服务器上只装运行时，不装 SDK，所以在自己的电脑上编译。结果和处理器类型无关，ARM 和 x64 都能用
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
output="$root/deploy/artifacts/api"

# 建表脚本和程序必须来自同一份代码，所以一起生成：否则可能程序是新的，数据库还是旧结构
"$root/deploy/db/generate-migrations.sh"

rm -rf "$output"   # 先清空，避免留下已经不用的旧文件
dotnet publish "$root/back/src/EngineTrace.Api" \
  --configuration Release \
  --output "$output" \
  -p:UseAppHost=false   # 不生成当前系统专用的可执行文件，服务器上用 dotnet EngineTrace.Api.dll 启动

rm -f "$output/appsettings.Development.json"   # 开发环境的配置，服务器上用不到

echo "已生成 $output"
