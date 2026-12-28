#!/usr/bin/env bash
# 永久删除 create-vms.sh 创建的 4 台虚拟机，包括数据库，和 mes-db、mes-control 上的全部备份
# 用法：deploy/vm/delete-vms.sh
set -euo pipefail

source "$(cd "$(dirname "$0")" && pwd)/config.sh"

echo "将永久删除：${CONTROL_VM}、${DB_VM}、${K8S_SERVER_VM}、${K8S_AGENT_VM}（数据库，和 ${DB_VM}、${CONTROL_VM} 上的备份都会删除，无法恢复）"
read -r -p "确认删除请输入 yes：" answer
if [[ "$answer" != "yes" ]]; then
  echo "已取消"
  exit 1
fi

for vm in "$CONTROL_VM" "$DB_VM" "$K8S_SERVER_VM" "$K8S_AGENT_VM"; do
  if multipass info "$vm" > /dev/null 2>&1; then
    # 只清除这一台；不用 multipass purge，它会清空回收站里的所有虚拟机
    multipass delete --purge "$vm"
    echo "已删除 $vm"
  else
    echo "$vm 不存在，跳过"
  fi
done
