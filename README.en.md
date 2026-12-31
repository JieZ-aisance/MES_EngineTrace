<a id="mes-enginetrace"></a>
# MES_EngineTrace🇬🇧

### Author: Jie Zhao
### Updated: 2026-12-31

- [MES_EngineTrace](#mes-enginetrace)
   * [Introduction](#introduction)
   * [Development process with AI Agents](#developpement)
   * [Simulated factory deployment: VMs and containers](#deploiement_vm_k8s)
   * [Quick deployment with Docker](#deploiement_docker)
   * [AI integration MCP](#ai-mcp)
   * [References and useful links](#utiles)


<a id="introduction"></a>
## Introduction
MES_EngineTrace simulates the MES software used on an engine block machining line in an automotive powertrain plant.
Its scope starts when the cast aluminium alloy blank enters the line, and ends when the block has been machined, inspected and released, and can be sent to assembly.
In the ISA-95 layer model (level 0 to level 4), the MES belongs to level 3, between the ERP and the equipment monitoring and control layer.
It receives production orders and material information from the ERP, sends machining tasks and process parameters to the equipment, collects machining results and traces them by SN, then reports summary results such as completed and scrapped parts back to the ERP.

The technology stack of this project is as follows
- Database: PostgreSQL, communicating with the back end through ef core (npgsql).
- Back end: N-tier architecture with 4 layers. In dependency order, from the most depended-on to the most dependent, they are the domain layer, the persistence layer, the application layer and the api layer. Modelled with DDD rich domain models.
- Front end: blazor server. With this architecture, plugins can not only add new pages, but also extend existing pages.
- Release: framework-dependent publishing. api and front are each built into a Docker image, and the .NET runtime is in the image.
- Deployment: a cluster of 5 virtual machines is created and managed by ansible. One virtual machine, mes-control, acts as the control node and uses ansible to manage the other virtual machines,
one virtual machine, mes-db, hosts the database, and the other three virtual machines, mes-k8s-1, mes-k8s-2 and mes-k8s-3, are the three k8s control plane nodes. Ansible imports the images into the three nodes, where they run in pods.
In addition, because a graphical linux system uses a lot of memory, we use the local computer to simulate a factory workstation computer.


The structure of this project is as follows

```text
.
├── back/
│   ├── src/
│   │   ├── EngineTrace.Api/
│   │   ├── EngineTrace.Application/
│   │   ├── EngineTrace.Domain/
│   │   └── EngineTrace.Persistence/
│   └── tests/
│       ├── EngineTrace.Application.Tests/
│       ├── EngineTrace.Architecture.Tests/
│       ├── EngineTrace.Domain.Tests/
│       └── EngineTrace.Persistence.Tests/
├── deploy/
│   ├── ansible/
│   │   ├── group_vars/
│   │   └── roles/
│   ├── app/
│   ├── db/
│   ├── demo/
│   ├── docker/
│   └── vm/
├── docs/
└── front/
    └── src/
        ├── EngineTrace.UI/
        └── EngineTrace.Web/
```


<a id="developpement"></a>
## Development process with AI Agents


### AI Agent roles, setup and memory management, to be completed
  - Julie-dev
  - Louis-Reviewer
  - Guillaume-Acceptance

### Development phases
- Phase 1: complete the minimum MES features. For one engine block, from the marking that generates its SN at OP10 to its release at OP180, the SN can be used to look up which equipment performed each operation, what the result was and what the key data were. When an operation fails, the block is put on hold and cannot move on to the next operation.

- Phase 2: plugins, for example tool library management, loaded dynamically at runtime.

- Phase 3: integrate AI Agent features into the back end. MCP helps generate production reports and provides optimisation suggestions, to build a smart production line.


<a id="deploiement_vm_k8s"></a>
## Simulated factory deployment: VMs and containers


### Overview of the virtual machine cluster
- Operating system: Linux Ubuntu 24.04
- Because my personal computer is a macbook with an ARM chip, which does not support proxmox, I use multipass to create and manage virtual machines quickly.
- 5 virtual machines in total:
   - mes-control: firewall, ansible installed to manage the deployment, stores copies of the database backup files.
   - mes-k8s-1: k8s control plane node, firewall, front end and back end api installed in containers. Runs k3s, a lightweight distribution of k8s. Traefik is provided by the k3s ingress.
   - mes-k8s-2: k8s control plane node, firewall, front end and back end api installed in containers. Runs k3s, a lightweight distribution of k8s. Traefik is provided by the k3s ingress.
   - mes-k8s-3: k8s control plane node, firewall, front end and back end api installed in containers. Runs k3s, a lightweight distribution of k8s. Traefik is provided by the k3s ingress.
   - mes-db: firewall, database installed directly on the virtual machine, automatic daily backup.
  
### Overview of the container cluster managed by k8s

> A virtual ip (kube_vip) solves the problem of which ip external requests should go to after one vm goes down
- Uses k3s, a lightweight distribution of k8s
- 3 control plane nodes are deployed, on mes-k8s-1, mes-k8s-2 and mes-k8s-3.
- Contents of the pods: the api and front images


### Startup steps
Clone the repository and go to the root directory:
  ```bash
  git clone git@github.com:JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  ```

You first need to install [Multipass](https://canonical.com/multipass/install), the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Docker Desktop](https://www.docker.com/products/docker-desktop/), and keep about 8 GB of memory free. The scripts are written in bash and have so far only been tested on macOS (Apple silicon).

#### Deployment
1. Create 5 Ubuntu virtual machines, and configure SSH and Ansible (can be run repeatedly)

   ```bash
   deploy/vm/create-vms.sh
   ```
   

2. Release a version of the application, including building the api and front images and the database table creation

   ```bash
   deploy/app/publish.sh
   ```

3. Deploy with ansible from the control machine of the vm cluster

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml'
   ```
   
#### Demo
Open the virtual IP shown at the end of step 1, for example http://192.168.252.200


4. Load the demo data (1 work order, 4 engine blocks, can be run repeatedly), then look up the SNs below on the page.

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook demo-data.yaml'
   ```

   | SN       | Status                                                               |
   |----------|----------------------------------------------------------------------|
   | `SN-107` | Went through all 18 operations, released                             |
   | `SN-201` | Leak rate out of tolerance at OP60, scrapped                         |
   | `SN-202` | Cylinder bore diameter out of tolerance at OP150, on hold, awaiting disposition |
   | `SN-301` | In production, OP40 completed                                        |

5. Demonstrate deployment failures
   - After the virtual machine holding the virtual ip goes down, the virtual ip moves to a virtual machine that is still alive. Change the vm name mes-k8s-1 here according to the actual situation

     ```bash
      multipass stop mes-k8s-1
      ```

   - A pod goes down
     See which pods exist, run this on a control plane node, here any of mes-k8s-1,2,3
     ```bash
     sudo k3s kubectl get pods -n enginetrace
        ```
     Command to delete a pod:
     ```bash
     sudo k3s kubectl delete pod <podName> -n enginetrace
        ```


<a id="deploiement_docker"></a>
## Quick deployment with Docker
 ```
  Browser → front (Blazor) → api (.NET) → db (PostgreSQL)
  ```

We run the image of each part in docker containers.
The back end api and the front end are each packaged into their own image,
while the PostgreSQL database uses the official image.

You only need to install [Docker Desktop](https://www.docker.com/products/docker-desktop/). .NET, Python and PostgreSQL are not needed.

Quick start commands
  ```bash
  git clone https://github.com/JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  docker compose -f deploy/docker/compose.yaml up --build
  ```

The first time, the images have to be downloaded, which takes a few minutes. When you see `changes: 92`, open http://localhost:8080 and look up the SNs below:

| SN | Status |
  |----|------|
| `SN-107` | Ready for assembly |
| `SN-201` | Scrapped |
| `SN-202` | On hold |
| `SN-301` | In production |

Press `Ctrl+C` to stop. Delete the containers and all the demo data:

  ```bash
  docker compose -f deploy/docker/compose.yaml down -v
  ```


<a id="utiles"></a>
## References and useful links

1. Similar MES software for reference, qcadoo: https://github.com/qcadoo/mes
2. Reference material on the finish machining of automotive powertrain engine blocks: /Users/jie_zhao_2025/MES_EnginTrace/docs/MachiningLine.md



<a id="ai-mcp"></a>
## AI integration (phase 3, planned)
Plan to generate production reports through MCP: output, pass rate, scrap reasons



