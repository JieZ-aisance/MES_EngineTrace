# 虚拟机的名称和配置，由 create-vms.sh 和 delete-vms.sh 读取
# 不用改文件，用环境变量就能覆盖，如：K8S_MEMORY=3G deploy/vm/create-vms.sh

CONTROL_VM="${CONTROL_VM:-mes-control}"       # 运行 Ansible，管理其他虚拟机；存放备份的另一份
DB_VM="${DB_VM:-mes-db}"                      # PostgreSQL

# K8s 的节点，名字之间用空格分开。每一台都是控制节点，也都运行前端和 API
# 数量要是奇数：做决定要超过一半的节点同意，3 台可以坏 1 台，5 台可以坏 2 台
K8S_VMS="${K8S_VMS:-mes-k8s-1 mes-k8s-2 mes-k8s-3}"

# 虚拟 IP 的最后一段。用户访问这个 IP，它所在的节点坏了，会自动转移到另一台
# 前三段和虚拟机的 IP 相同（每台电脑不一样），由 create-vms.sh 拼接，例如 192.168.252.200
VIRTUAL_IP_END="${VIRTUAL_IP_END:-200}"

UBUNTU_VERSION="${UBUNTU_VERSION:-24.04}"

# mes-control 和 mes-db
CPUS="${CPUS:-1}"
CONTROL_MEMORY="${CONTROL_MEMORY:-1G}"
DB_MEMORY="${DB_MEMORY:-1G}"
DISK="${DISK:-8G}"                        # 每台的磁盘上限，按实际使用量占用

# 每台 K8s 节点。K8s 自己也要占用 CPU 和内存，还要存放镜像，所以配置更高
K8S_CPUS="${K8S_CPUS:-2}"
K8S_MEMORY="${K8S_MEMORY:-2G}"
K8S_DISK="${K8S_DISK:-20G}"

ANSIBLE_PACKAGE="${ANSIBLE_PACKAGE:-ansible==14.7.0}"   # 固定版本，保证每个人装到的一样
