#!/usr/bin/env bash
# 由 EF 迁移生成幂等的 SQL 脚本：deploy/artifacts/migrate.sql
# 用法（在任意目录）：deploy/db/generate-migrations.sh
# 发布时不用单独运行，deploy/app/publish.sh 会调用它
#
# 每次发布前重新生成，不提交到 git：来源是 back/src/EngineTrace.Persistence/Migrations
# 脚本可以重复执行：已经执行过的迁移记录在 __EFMigrationsHistory 表里，会自动跳过
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
output="$root/deploy/artifacts/migrate.sql"

mkdir -p "$(dirname "$output")"
cd "$root/back"   # dotnet-tools.json 在 back/ 里，dotnet ef 要在这里运行
dotnet tool restore
dotnet ef migrations script --idempotent \
  --project src/EngineTrace.Persistence \
  --startup-project src/EngineTrace.Api \
  --configuration Release \
  --output "$output"

echo "已生成 $output"
