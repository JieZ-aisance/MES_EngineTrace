#!/usr/bin/env bash
# 用 Multipass 创建演示环境：config.sh 里写的 Ubuntu 虚拟机，并配置好 Ansible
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
  local name="$1" cpus="$2" memory="$3" disk="$4"
  if multipass info "$name" > /dev/null 2>&1; then
    echo "== $name 已存在，跳过创建"
    multipass start "$name"   # 已经在运行时什么都不做
  else
    echo "== 创建 ${name}（CPU ${cpus}，内存 ${memory}，磁盘 ${disk}）"
    multipass launch "$UBUNTU_VERSION" --name "$name" --cpus "$cpus" --memory "$memory" --disk "$disk" --timeout 900
  fi
}

# 取第一个 IP，但跳过虚拟 IP：重新运行本脚本时，它可能就在这台机器上
ip_of() {
  in_vm "$1" hostname -I | awk -v end=".$VIRTUAL_IP_END" '{for (i = 1; i <= NF; i++) if ($i !~ end "$") {print $i; exit}}'
}

create_vm "$CONTROL_VM" "$CPUS" "$CONTROL_MEMORY" "$DISK"
create_vm "$DB_VM" "$CPUS" "$DB_MEMORY" "$DISK"
for vm in $K8S_VMS; do
  create_vm "$vm" "$K8S_CPUS" "$K8S_MEMORY" "$K8S_DISK"
done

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

echo "== 让其他虚拟机信任 $CONTROL_VM 的 SSH 公钥"
in_vm "$CONTROL_VM" bash -c '[ -f ~/.ssh/id_ed25519 ] || ssh-keygen -q -t ed25519 -N "" -f ~/.ssh/id_ed25519'
public_key="$(in_vm "$CONTROL_VM" bash -c 'cat ~/.ssh/id_ed25519.pub')"
for vm in "$DB_VM" $K8S_VMS; do
  in_vm "$vm" bash -c 'grep -qxF "$1" ~/.ssh/authorized_keys || echo "$1" >> ~/.ssh/authorized_keys' _ "$public_key"
done

echo "== 生成 Ansible 清单"
# IP 由 Multipass 分配，每台电脑都不一样，所以清单是产物，不进 git。IP 变了就重新运行本脚本
inventory="$deploy_dir/artifacts/inventory.yaml"
db_ip="$(ip_of "$DB_VM")"
virtual_ip="${db_ip%.*}.$VIRTUAL_IP_END"   # 前三段和虚拟机相同
k8s_hosts=""
virtual_ip_is_ours=false
for vm in $K8S_VMS; do
  k8s_hosts+="
        $vm:
          ansible_host: $(ip_of "$vm")"
  if [[ " $(in_vm "$vm" hostname -I) " == *" $virtual_ip "* ]]; then virtual_ip_is_ours=true; fi
done

# 虚拟 IP 不是 Multipass 分配的，可能已经有别的机器在用。在我们自己的节点上是正常的：已经部署过
# 在虚拟机里丢掉 ping 的输出：在 Mac 上把 multipass exec 的输出写到 /dev/null，它会一直卡住
if ! $virtual_ip_is_ours && in_vm "$CONTROL_VM" bash -c 'ping -c 1 -W 1 "$1" > /dev/null' _ "$virtual_ip"; then
  echo "$virtual_ip 已经有别的机器在用。换一个再运行，例如：VIRTUAL_IP_END=210 deploy/vm/create-vms.sh" >&2
  exit 1
fi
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
    db:
      hosts:
        $DB_VM:
          ansible_host: $db_ip
    # K8s 集群的全部节点，都是控制节点。第一台负责建立集群，其他的加入
    k8s:
      vars:
        virtual_ip: $virtual_ip   # 用户访问的 IP，在哪台节点上由 kube-vip 决定
      hosts:$k8s_hosts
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

echo "== 检查 Ansible 能否连上全部虚拟机"
in_vm "$CONTROL_VM" bash -c '~/.venvs/ansible/bin/ansible all -i ~/deploy/artifacts/inventory.yaml -m ping'

cat <<EOT

完成。
虚拟机的 IP 在 deploy/artifacts/inventory.yaml 里。部署以后，网站的地址是 http://$virtual_ip

进入 ${CONTROL_VM}：multipass shell $CONTROL_VM
激活 Ansible：    source ~/.venvs/ansible/bin/activate
EOT
