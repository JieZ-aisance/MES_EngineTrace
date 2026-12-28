# 虚拟机的名称和配置，由 create-vms.sh 和 delete-vms.sh 读取
# 不用改文件，用环境变量就能覆盖，如：K8S_MEMORY=3G deploy/vm/create-vms.sh

CONTROL_VM="${CONTROL_VM:-mes-control}"       # 运行 Ansible，管理另外三台；存放备份的另一份
K8S_SERVER_VM="${K8S_SERVER_VM:-mes-k8s-1}"   # K8s 控制节点，也运行前端和 API
K8S_AGENT_VM="${K8S_AGENT_VM:-mes-k8s-2}"     # K8s 工作节点，运行前端和 API 的第二个副本
DB_VM="${DB_VM:-mes-db}"                      # PostgreSQL

UBUNTU_VERSION="${UBUNTU_VERSION:-24.04}"

# mes-control 和 mes-db
CPUS="${CPUS:-1}"
CONTROL_MEMORY="${CONTROL_MEMORY:-1G}"
DB_MEMORY="${DB_MEMORY:-1G}"
DISK="${DISK:-8G}"                        # 每台的磁盘上限，按实际使用量占用

# 两台 K8s 节点。K8s 自己也要占用 CPU 和内存，还要存放镜像，所以配置更高
K8S_CPUS="${K8S_CPUS:-2}"
K8S_MEMORY="${K8S_MEMORY:-2G}"
K8S_DISK="${K8S_DISK:-20G}"

ANSIBLE_PACKAGE="${ANSIBLE_PACKAGE:-ansible==14.7.0}"   # 固定版本，保证每个人装到的一样
