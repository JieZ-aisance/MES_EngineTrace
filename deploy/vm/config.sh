# 虚拟机的名称和配置，由 create-vms.sh 和 delete-vms.sh 读取
# 不用改文件，用环境变量就能覆盖，如：APP_MEMORY=2G deploy/vm/create-vms.sh

CONTROL_VM="${CONTROL_VM:-mes-control}"   # 运行 Ansible，管理另外两台；存放备份的副本
APP_VM="${APP_VM:-mes-app}"               # Nginx + 前端 + API
DB_VM="${DB_VM:-mes-db}"                  # PostgreSQL

UBUNTU_VERSION="${UBUNTU_VERSION:-24.04}"
CONTROL_MEMORY="${CONTROL_MEMORY:-1G}"
APP_MEMORY="${APP_MEMORY:-1G}"
DB_MEMORY="${DB_MEMORY:-1G}"
DISK="${DISK:-8G}"                        # 每台的磁盘上限，按实际使用量占用

ANSIBLE_PACKAGE="${ANSIBLE_PACKAGE:-ansible==14.7.0}"   # 固定版本，保证每个人装到的一样
