#!/usr/bin/env bash
# 准备发布一个新版本：生成建表脚本，构建 API 和前端的镜像
# 之后运行 playbook，由 Ansible 部署到服务器
# 需要 .NET SDK（生成建表脚本）和正在运行的 Docker（构建镜像）
# 用法（在任意目录）：deploy/app/publish.sh
#
# 每个版本放在自己的文件夹里，不覆盖旧版本，这样新版本有问题时可以回滚：
#   deploy/artifacts/releases/2026-12-27-2130-94421c1/   日期-时间-commit，里面有 images.tar、migrate.sql、master-data.sql
#   deploy/artifacts/releases/current                    playbook 要部署哪个版本
#   deploy/artifacts/releases/deployed                   最近一次部署成功的版本，由 site.yaml 写入
# 保留最近 5 个版本和部署成功的版本，不提交到 git
# 现在没有镜像仓库，所以把镜像导出成文件，再由 Ansible 导入 K8s 节点
# 镜像只能在同一种处理器上运行。服务器和这台电脑不同时，docker build 要加上 --platform，例如 linux/amd64
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
releases="$root/deploy/artifacts/releases"
keep=5

commit="$(git -C "$root" rev-parse --short HEAD 2>/dev/null || echo no-git)"
# 代码改了但没有提交：构建出来的镜像和这个 commit 不一样，在名字里标出来
if [ -n "$(git -C "$root" status --porcelain -- back front deploy/db deploy/docker .dockerignore 2>/dev/null)" ]; then
  commit="$commit-modified"
fi
version="$(date +%Y-%m-%d-%H%M)-$commit"

# 先放在 .building 里，全部成功后才改名：构建中断时，不会留下不完整的版本
building="$releases/.building"
rm -rf "$building"
mkdir -p "$building"

# 用法：build_image <api 或 front>
# 和 Docker 快速启动用同一个 Dockerfile。标签是版本名，不用 latest：能看出运行的是哪个版本，也能回滚
build_image() {
  docker build \
    --file "$root/deploy/docker/$1.Dockerfile" \
    --tag "enginetrace-$1:$version" \
    "$root"
}

# 建表脚本和程序必须来自同一份代码，所以一起生成：否则可能程序是新的，数据库还是旧结构
"$root/deploy/db/generate-migrations.sh" "$building/migrate.sql"
# 主数据也要和表结构一致，否则回滚以后，新的主数据可能写不进旧的表
cp "$root/deploy/db/master-data.sql" "$building/master-data.sql"

build_image api
build_image front

# 两个镜像放在同一个文件里：它们的底层相同，只保存一次
echo "正在导出镜像"
docker save --output "$building/images.tar" "enginetrace-api:$version" "enginetrace-front:$version"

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
    # 这台电脑上的镜像也删除。改用镜像之前的旧版本没有镜像，所以找不到时不算错误
    docker image rm "enginetrace-api:$(basename "$old")" "enginetrace-front:$(basename "$old")" >/dev/null 2>&1 || true
    echo "已删除旧版本 $(basename "$old")"
  done

echo "已生成版本 $version"
