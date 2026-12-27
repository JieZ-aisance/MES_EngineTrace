#!/usr/bin/env bash
# 准备发布一个新版本：生成建表脚本，编译 API 和前端
# 之后运行 playbook，由 Ansible 部署到服务器
# 用法（在任意目录）：deploy/app/publish.sh
#
# 每个版本放在自己的文件夹里，不覆盖旧版本，这样新版本有问题时可以回滚：
#   deploy/artifacts/releases/2026-12-27-2130-94421c1/   日期-时间-commit，里面有 api、front、migrate.sql、master-data.sql
#   deploy/artifacts/releases/current                    playbook 要部署哪个版本
#   deploy/artifacts/releases/deployed                   最近一次部署成功的版本，由 site.yaml 写入
# 保留最近 5 个版本和部署成功的版本，不提交到 git
# 服务器上只装运行时，不装 SDK，所以在自己的电脑上编译。结果和处理器类型无关，ARM 和 x64 都能用
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
releases="$root/deploy/artifacts/releases"
keep=5

commit="$(git -C "$root" rev-parse --short HEAD 2>/dev/null || echo no-git)"
# 代码改了但没有提交：编译出来的程序和这个 commit 不一样，在名字里标出来
if [ -n "$(git -C "$root" status --porcelain -- back front deploy/db 2>/dev/null)" ]; then
  commit="$commit-modified"
fi
version="$(date +%Y-%m-%d-%H%M)-$commit"

# 先放在 .building 里，全部成功后才改名：编译中断时，不会留下不完整的版本
building="$releases/.building"
rm -rf "$building"
mkdir -p "$building"

# 用法：publish <项目文件夹> <输出文件夹>
publish() {
  local output="$building/$2"

  dotnet publish "$root/$1" \
    --configuration Release \
    --output "$output" \
    -p:UseAppHost=false   # 不生成当前系统专用的可执行文件，服务器上用 dotnet xxx.dll 启动

  rm -f "$output/appsettings.Development.json"   # 开发环境的配置，服务器上用不到
}

# 建表脚本和程序必须来自同一份代码，所以一起生成：否则可能程序是新的，数据库还是旧结构
"$root/deploy/db/generate-migrations.sh" "$building/migrate.sql"
# 主数据也要和表结构一致，否则回滚以后，新的主数据可能写不进旧的表
cp "$root/deploy/db/master-data.sql" "$building/master-data.sql"

publish back/src/EngineTrace.Api api
publish front/src/EngineTrace.Web front

rm -rf "${releases:?}/$version"   # 同一分钟内发布了两次
mv "$building" "$releases/$version"
echo "$version" > "$releases/current"

# 只保留最近的几个版本。名字以日期开头，所以按名字排序就是按时间排序，最新的在前
# 部署成功的版本再旧也不删：回滚到旧版本以后又发布了有问题的新版本时，还要靠它回滚
deployed="$(cat "$releases/deployed" 2>/dev/null || true)"
find "$releases" -mindepth 1 -maxdepth 1 -type d -name '20*' | sort -r | tail -n +$((keep + 1)) |
  while read -r old; do
    if [ "$(basename "$old")" = "$deployed" ]; then
      continue
    fi
    rm -rf "$old"
    echo "已删除旧版本 $(basename "$old")"
  done

echo "已生成版本 $version"
