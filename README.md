<a id="mes-enginetrace"></a>
# MES_EngineTrace🇫🇷

### Auteur : Jie Zhao
### Updated: 2026-12-31

- [MES_EngineTrace](#mes-enginetrace)
   * [Introduction](#introduction)
   * [Démarche de développement avec AI Agents](#developpement)
   * [Déploiement simulé en usine : VM et conteneurs](#deploiement_vm_k8s)
   * [Démarche de déploiement rapide avec Docker](#deploiement_docker)
   * [Intégration de l'IA MCP](#ai-mcp)
   * [Les références et les utiles](#utiles)


<a id="introduction"></a>
## Introduction
MES_EngineTrace simule le logiciel MES utilisé sur une ligne d'usinage de blocs moteurs dans une usine de groupes motopropulseurs automobiles.
Son périmètre commence à l'entrée en ligne du brut de fonderie en alliage d'aluminium et se termine quand le bloc est usiné, contrôlé et libéré, prêt à être envoyé à l'assemblage.
Dans le modèle en couches ISA-95 (niveau 0 à niveau 4), le MES appartient au niveau 3, entre l'ERP et la couche de supervision et de contrôle des équipements.
Il reçoit de l'ERP les ordres de production et les informations sur les matières, transmet aux équipements les tâches d'usinage et les paramètres de process, collecte les résultats d'usinage et assure la traçabilité par SN, puis remonte à l'ERP les résultats de synthèse, comme les pièces terminées et rebutées.

La pile technique du projet est la suivante
- Base de données : PostgreSQL, qui communique avec le back-end via ef core (npgsql).
- Back-end : architecture N-tier en 4 couches. Dans l'ordre des dépendances, de la plus dépendue à la plus dépendante : la couche domain, la couche persistence, la couche application et la couche api. Modélisation DDD avec un modèle de domaine riche.
- Front-end : blazor server. Avec cette architecture, les plugins peuvent non seulement ajouter de nouvelles pages, mais aussi étendre les pages existantes.
- Publication : publication dépendante du framework. api et front sont chacun construits dans une image Docker, et le runtime .NET est dans l'image.
- Déploiement : un cluster de 5 machines virtuelles est créé et géré par ansible. Une machine virtuelle, mes-control, sert de nœud de contrôle et utilise ansible pour gérer les autres machines virtuelles,
une machine virtuelle, mes-db, héberge la base de données, et les trois autres, mes-k8s-1, mes-k8s-2 et mes-k8s-3, sont les trois nœuds control plane de k8s. Ansible importe les images sur les trois nœuds, où elles s'exécutent dans des pods.
De plus, comme un système linux avec interface graphique consomme beaucoup de mémoire, nous utilisons l'ordinateur local pour simuler l'ordinateur d'un poste de travail en usine.


La structure du projet est la suivante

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
## Démarche de développement avec AI Agents


### Rôles et configuration des AI Agents, gestion de la mémoire, à compléter
  - Julie-dev
  - Louis-Reviewer
  - Guillaume-Acceptance

### Phases de développement
- Phase 1 : réaliser les fonctions minimales du MES. Pour un bloc moteur, du marquage qui génère son SN à l'OP10 jusqu'à sa libération à l'OP180, le SN permet de retrouver sur quel équipement chaque opération a été réalisée, quel a été le résultat et quelles sont les données clés. Quand une opération est non conforme, le bloc est mis en attente et ne peut pas passer à l'opération suivante.

- Phase 2 : des plugins, par exemple la gestion du magasin d'outils, chargés dynamiquement à l'exécution.

- Phase 3 : intégrer des fonctions d'AI Agent dans le back-end. MCP aide à générer des rapports de production et propose des optimisations, pour construire une ligne de production intelligente.


<a id="deploiement_vm_k8s"></a>
## Déploiement simulé en usine : VM et conteneurs


### Présentation du cluster de machines virtuelles
- Système d'exploitation : Linux Ubuntu 24.04
- Comme mon ordinateur personnel est un macbook avec une puce ARM, qui ne prend pas en charge proxmox, j'utilise multipass pour créer et gérer rapidement les machines virtuelles.
- 5 machines virtuelles au total :
   - mes-control : pare-feu, ansible installé pour gérer le déploiement, conserve des copies des fichiers de sauvegarde de la base de données.
   - mes-k8s-1 : nœud control plane de k8s, pare-feu, front-end et back-end api installés dans des conteneurs. Exécute k3s, une distribution légère de k8s. Traefik est fourni par l'ingress de k3s.
   - mes-k8s-2 : nœud control plane de k8s, pare-feu, front-end et back-end api installés dans des conteneurs. Exécute k3s, une distribution légère de k8s. Traefik est fourni par l'ingress de k3s.
   - mes-k8s-3 : nœud control plane de k8s, pare-feu, front-end et back-end api installés dans des conteneurs. Exécute k3s, une distribution légère de k8s. Traefik est fourni par l'ingress de k3s.
   - mes-db : pare-feu, base de données installée directement sur la machine virtuelle, sauvegarde automatique quotidienne.
  
### Présentation du cluster de conteneurs géré par k8s

> Une ip virtuelle (kube_vip) résout la question de savoir vers quelle ip envoyer les requêtes externes quand une vm tombe en panne
- Utilise k3s, une distribution légère de k8s
- 3 nœuds control plane sont déployés, sur mes-k8s-1, mes-k8s-2 et mes-k8s-3.
- Contenu des pods : les images api et front


### Étapes de démarrage
Cloner le dépôt et aller dans le répertoire racine :
  ```bash
  git clone git@github.com:JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  ```

Il faut d'abord installer [Multipass](https://canonical.com/multipass/install), le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et [Docker Desktop](https://www.docker.com/products/docker-desktop/), et garder environ 8 Go de mémoire disponibles. Les scripts sont écrits en bash et n'ont été testés pour l'instant que sur macOS (puce Apple).

#### Déploiement
1. Créer 5 machines virtuelles Ubuntu, et configurer SSH et Ansible (peut être exécuté plusieurs fois)

   ```bash
   deploy/vm/create-vms.sh
   ```
   

2. Publier une version de l'application, ce qui comprend la construction des images api et front et la création des tables de la base de données

   ```bash
   deploy/app/publish.sh
   ```

3. Déployer avec ansible depuis la machine de contrôle du cluster de vm

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook site.yaml'
   ```
   
#### Démonstration
Ouvrir l'IP virtuelle affichée à la fin de l'étape 1, par exemple http://192.168.252.200


4. Charger les données de démonstration (1 ordre de fabrication, 4 blocs moteurs, peut être exécuté plusieurs fois), puis rechercher les SN ci-dessous sur la page.

   ```bash
   multipass exec mes-control -- bash -c 'cd ~/deploy/ansible && ~/.venvs/ansible/bin/ansible-playbook demo-data.yaml'
   ```

   | SN       | Statut                                                                  |
   |----------|-------------------------------------------------------------------------|
   | `SN-107` | Les 18 opérations sont terminées, libéré                                |
   | `SN-201` | Fuite hors tolérance à l'OP60, rebuté                                   |
   | `SN-202` | Diamètre d'alésage du cylindre hors tolérance à l'OP150, en attente de décision |
   | `SN-301` | En production, OP40 terminée                                            |

5. Démonstration de pannes du déploiement
   - Quand la machine virtuelle qui porte l'ip virtuelle tombe en panne, l'ip virtuelle passe sur une machine virtuelle encore active. Ici, le nom de vm mes-k8s-1 est à modifier selon la situation réelle

     ```bash
      multipass stop mes-k8s-1
      ```

   - Un pod tombe en panne
     Voir quels pods existent, à exécuter sur un nœud control plane, ici n'importe lequel parmi mes-k8s-1,2,3
     ```bash
     sudo k3s kubectl get pods -n enginetrace
        ```
     Commande pour supprimer un pod :
     ```bash
     sudo k3s kubectl delete pod <podName> -n enginetrace
        ```


<a id="deploiement_docker"></a>
## Démarche de déploiement rapide avec Docker
 ```
  Navigateur → front (Blazor) → api (.NET) → db (PostgreSQL)
  ```

Nous exécutons l'image de chaque partie dans des conteneurs docker.
Le back-end api et le front-end ont chacun leur propre image,
tandis que la base de données PostgreSQL utilise l'image officielle.

Il suffit d'installer [Docker Desktop](https://www.docker.com/products/docker-desktop/). .NET, Python et PostgreSQL ne sont pas nécessaires.

Commandes de démarrage rapide
  ```bash
  git clone https://github.com/JieZ-aisance/MES_EnginTrace.git
  cd MES_EnginTrace
  docker compose -f deploy/docker/compose.yaml up --build
  ```

La première fois, il faut télécharger les images, ce qui prend quelques minutes. Quand `changes: 92` s'affiche, ouvrir http://localhost:8080 et rechercher les SN ci-dessous :

| SN | Statut |
  |----|------|
| `SN-107` | Prêt pour l'assemblage |
| `SN-201` | Rebuté |
| `SN-202` | En attente |
| `SN-301` | En production |

Appuyer sur `Ctrl+C` pour arrêter. Supprimer les conteneurs et toutes les données de démonstration :

  ```bash
  docker compose -f deploy/docker/compose.yaml down -v
  ```


<a id="utiles"></a>
## Les références et les utiles

1. Logiciel MES similaire pris comme référence, qcadoo : https://github.com/qcadoo/mes
2. Documentation de référence sur l'usinage de finition des blocs moteurs automobiles : /Users/jie_zhao_2025/MES_EnginTrace/docs/MachiningLine.md



<a id="ai-mcp"></a>
## Intégration de l'IA (phase 3, prévue)
Il est prévu de générer des rapports de production via MCP : production, taux de conformité, causes de rebut



