#!/usr/bin/env bash
# 用 Multipass 创建演示环境：3 台 Ubuntu 虚拟机，并配置好 Ansible
# 用法：deploy/vm/create-vms.sh
#
# 可以重复执行：已经存在的虚拟机、密钥、Ansible 会跳过。中途失败时，解决问题后重新运行即可
# 删除全部虚拟机：deploy/vm/delete-vms.sh
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
deploy_dir="$(cd "$here/.." && pwd)"
source "$here/config.sh"

if ! command -v multipass > /dev/null; then
  echo "没有找到 multipass，请先安装：https://canonical.com/multipass/install" >&2
  exit 1
fi

# 在虚拟机里执行命令。</dev/null：避免 multipass exec 读走本脚本的标准输入
in_vm() {
  local vm="$1"
  shift
  multipass exec "$vm" -- "$@" < /dev/null
}

create_vm() {
  local name="$1" memory="$2"
  if multipass info "$name" > /dev/null 2>&1; then
    echo "== $name 已存在，跳过创建"
    multipass start "$name"   # 已经在运行时什么都不做
  else
    echo "== 创建 ${name}（内存 ${memory}，磁盘 ${DISK}）"
    multipass launch "$UBUNTU_VERSION" --name "$name" --cpus 1 --memory "$memory" --disk "$DISK" --timeout 900
  fi
}

ip_of() {
  in_vm "$1" hostname -I | awk '{print $1}'
}

create_vm "$CONTROL_VM" "$CONTROL_MEMORY"
create_vm "$APP_VM" "$APP_MEMORY"
create_vm "$DB_VM" "$DB_MEMORY"

echo "== 在 $CONTROL_VM 上安装 Ansible"
# 装在 venv 里：Ubuntu 24.04 不允许用 pip 直接往系统里装包
in_vm "$CONTROL_VM" bash -c '
  set -euo pipefail
  venv="$HOME/.venvs/ansible"
  # 比较版本，不只看有没有：改了 config.sh 里的版本，或者上次安装中断，都会重新安装
  installed="$("$venv/bin/pip" freeze 2>/dev/null | grep "^ansible==" || true)"
  if [ "$installed" = "$1" ]; then
    echo "已安装 $1，跳过"
    exit 0
  fi
  echo "现在是 ${installed:-未安装}，要安装 $1"
  # 新虚拟机可能正在自动更新并占用 apt 的锁，最多等 5 分钟
  sudo apt-get -o DPkg::Lock::Timeout=300 update -q
  sudo apt-get -o DPkg::Lock::Timeout=300 install -y -q python3-venv
  python3 -m venv "$venv"
  "$venv/bin/pip" install --quiet --no-cache-dir "$1"
' _ "$ANSIBLE_PACKAGE"

echo "== 让 $APP_VM 和 $DB_VM 信任 $CONTROL_VM 的 SSH 公钥"
in_vm "$CONTROL_VM" bash -c '[ -f ~/.ssh/id_ed25519 ] || ssh-keygen -q -t ed25519 -N "" -f ~/.ssh/id_ed25519'
public_key="$(in_vm "$CONTROL_VM" bash -c 'cat ~/.ssh/id_ed25519.pub')"
for vm in "$APP_VM" "$DB_VM"; do
  in_vm "$vm" bash -c 'grep -qxF "$1" ~/.ssh/authorized_keys || echo "$1" >> ~/.ssh/authorized_keys' _ "$public_key"
done

echo "== 生成 Ansible 清单"
# IP 由 Multipass 分配，每台电脑都不一样，所以清单是产物，不进 git。IP 变了就重新运行本脚本
inventory="$deploy_dir/artifacts/inventory.yaml"
app_ip="$(ip_of "$APP_VM")"
db_ip="$(ip_of "$DB_VM")"
mkdir -p "$deploy_dir/artifacts"
cat > "$inventory" <<YAML
# 由 deploy/vm/create-vms.sh 生成，不要手动修改
all:
  vars:
    ansible_user: ubuntu
    ansible_python_interpreter: /usr/bin/python3
    # 第一次连接时自动信任主机指纹；之后指纹变了仍会报错
    ansible_ssh_common_args: "-o StrictHostKeyChecking=accept-new"
  children:
    app:
      hosts:
        $APP_VM:
          ansible_host: $app_ip
    db:
      hosts:
        $DB_VM:
          ansible_host: $db_ip
    # 存放备份副本的机器。Ansible 就在这台上运行，所以不用 SSH
    backup:
      hosts:
        $CONTROL_VM:
          ansible_connection: local
YAML

echo "== 把 deploy/ 挂载到 $CONTROL_VM:/home/ubuntu/deploy"
if in_vm "$CONTROL_VM" mountpoint -q /home/ubuntu/deploy; then
  echo "已挂载，跳过"
else
  multipass mount "$deploy_dir" "$CONTROL_VM:/home/ubuntu/deploy"
fi

echo "== 检查 Ansible 能否连上两台虚拟机"
in_vm "$CONTROL_VM" bash -c '~/.venvs/ansible/bin/ansible all -i ~/deploy/artifacts/inventory.yaml -m ping'

cat <<EOT

完成。
  $APP_VM: $app_ip
  $DB_VM:  $db_ip

进入 ${CONTROL_VM}：multipass shell $CONTROL_VM
激活 Ansible：    source ~/.venvs/ansible/bin/activate
EOT
