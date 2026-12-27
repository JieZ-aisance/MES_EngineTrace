#!/usr/bin/env bash
# 由 EF 迁移生成幂等的 SQL 脚本
# 用法：deploy/db/generate-migrations.sh <输出文件的完整路径>
# 发布时不用单独运行，deploy/app/publish.sh 会调用它
#
# 每次发布前重新生成，不提交到 git：来源是 back/src/EngineTrace.Persistence/Migrations
# 脚本可以重复执行：已经执行过的迁移记录在 __EFMigrationsHistory 表里，会自动跳过
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
output="${1:?要指定输出文件的完整路径}"

mkdir -p "$(dirname "$output")"
cd "$root/back"   # dotnet-tools.json 在 back/ 里，dotnet ef 要在这里运行
dotnet tool restore
dotnet restore src/EngineTrace.Api   # 刚 clone 的仓库里还没有下载 NuGet 包，dotnet ef 不会自己下载
dotnet ef migrations script --idempotent \
  --project src/EngineTrace.Persistence \
  --startup-project src/EngineTrace.Api \
  --configuration Release \
  --output "$output"

echo "已生成 $output"
