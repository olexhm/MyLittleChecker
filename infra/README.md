# Infrastructure root directory

This directory contains the project infrastructure tooling for the development
environment. It contains the Proxmox VM helper, device definitions, Ansible
inventory, Ansible playbooks, and roles used to build the CI/CD and deployment
hosts for My Little Checker.

The current infrastructure is built around one Proxmox node, `pve228`, with
separate VM groups for gateways, CI/CD services, deployment services, database
hosts, monitoring, and OpenBao.

## Current layout

| Path                     | Purpose                                                                                                            |
|--------------------------|--------------------------------------------------------------------------------------------------------------------|
| `config.yml`             | Main Proxmox configuration, template IDs, default node, default storage, inventory path, and SSH target.           |
| `devices/gateways.yml`   | Gateway VMs for the CI and deployment networks.                                                                    |
| `devices/cicd.yml`       | CI/CD VMs for the registry, GitLab, and GitLab runner.                                                             |
| `devices/deploy.yml`     | Deployment VMs for HAProxy, Docker Swarm, PostgreSQL, watcher, and OpenBao.                                        |
| `devices/guardian.yml`   | Standalone OpenBao device definition.                                                                              |
| `pve_manager_cluster.py` | Python helper for cloning, starting, stopping, destroying, restarting, inspecting, and inventorying VMs.           |
| `vm-helper.sh`           | Shell helper that runs common VM actions across the main device groups.                                            |
| `spin-up.sh`             | Full bootstrap helper that clones VMs, generates inventory, prepares gateways, and runs the main Ansible playbook. |
| `ansible/`               | Inventory, playbooks, group variables, host variables, and roles for the development infrastructure.               |

## Important notice

TSIG keys that are generated in the `ansible/gw-keygen.yml` playbook are secrets and should not be treated the way they currently are.
Including the DDNS configuration permissions, this questionable design choice stayed because it's a PoC.

### OpenBao secret mapping

| OpenBao secret field                              | Docker secret                         |
|---------------------------------------------------|---------------------------------------|
| `kv/secret/auth-api:postgres_password`            | `auth_api_postgres_password`          |
| `kv/secret/auth-api:db_password`                  | `auth_api_db_password`                |
| `kv/secret/auth-api:jwt_key`                      | `auth_api_jwt_key`                    |
| `kv/secret/auth-api:jwt_key`                      | `business_api_jwt_key`                |
| `kv/secret/auth-api:db_password`                  | `monitoring_auth_db_password`         |
| `kv/secret/business-api:postgres_password`        | `business_api_postgres_password`      |
| `kv/secret/business-api:db_password`              | `business_api_db_password`            |
| `kv/secret/business-api:db_password`              | `monitoring_business_db_password`     |
| `kv/secret/monitoring/grafana:admin_user`         | `monitoring_grafana_admin_user`       |
| `kv/secret/monitoring/grafana:admin_password`     | `monitoring_grafana_admin_password`   |

## pve_manager_cluster.py

IaC-like helper for managing a Proxmox cluster.

#### Development history

During the development of the project infrastructure, the need for a declarative way to define the infrastructure became
clear.
After researching OpenTofu and current Proxmox providers, such as the BPG and Telmate Proxmox providers, the first VMs
were deployed.

Due to bare-metal availability constraints, the organization's internal networking limitations, and the natural
complexity of clustering, the decision was made to abandon the OpenTofu approach and start the IaC project from scratch.

After several development iterations and as the infrastructure became more complex, YAML files defining the devices were
chosen instead of simple configuration files.

Throughout the project's evolution, one of the servers stopped working correctly in the cluster. As a result, the
decision was made to use a single server and abandon clustering completely. The script still keeps cluster-aware names
and migration options, but the current configuration uses the single Proxmox node `pve228`.

#### Usage

Run the script from this directory so that it can find `config.yml` and resolve relative paths:

```bash
cd infra
```

The general syntax is:

```bash
./pve_manager_cluster.py ACTION [OPTIONS]
```

Available actions:

| Action      | Description                                                                                                 |
|-------------|-------------------------------------------------------------------------------------------------------------|
| `clone`     | Create missing VMs from templates, migrate them to their configured host nodes if required, and start them. |
| `start`     | Start the configured VMs.                                                                                   |
| `shutdown`  | Gracefully shut down the configured VMs.                                                                    |
| `destroy`   | Stop and permanently delete the configured VMs.                                                             |
| `restart`   | Gracefully shut down and restart the configured VMs.                                                        |
| `inventory` | Generate an Ansible inventory from the configured VMs and their discovered IP addresses.                    |
| `status`    | Print the current status and configuration summary for the configured VMs.                                  |

By default, the script uses the paths configured in `config.yml`. Use `-d` to select a device definition file and `-i`
to override the inventory output path:

```bash
./pve_manager_cluster.py status -d devices/gateways.yml
./pve_manager_cluster.py clone -d devices/cicd.yml
./pve_manager_cluster.py inventory -i ansible/inventory.ini -d devices/deploy.yml
```

Use `-a` with `inventory` to preserve previously generated hosts and add or refresh the hosts from the selected device
file. This is useful when building one inventory from multiple device files:

```bash
./pve_manager_cluster.py inventory -a -i ansible/inventory.ini -d devices/gateways.yml
./pve_manager_cluster.py inventory -a -i ansible/inventory.ini -d devices/cicd.yml
./pve_manager_cluster.py inventory -a -i ansible/inventory.ini -d devices/deploy.yml
```

Use `--dry-run` to print commands without executing them:

```bash
./pve_manager_cluster.py clone --dry-run -d devices/gateways.yml
```

Run `./pve_manager_cluster.py --help` for the complete CLI reference.

## vm-helper.sh

#### Development history

While pve_manager_cluster provided much-needed flexibility and a plethora of useful functions, its verbose syntax,
paired with separate infrastructure files, led us to develop simple scripts for managing virtual machines using the said
Python app.

After the appearance of multiple helper scripts, they were merged into a single utility.

#### Usage

Run the helper from this directory:

```bash
cd infra
./vm-helper.sh ACTION
```

The helper applies the selected action to `devices/gateways.yml`, `devices/cicd.yml`, and `devices/deploy.yml`, with
short delays between each group.

Available actions:

| Action      | Description                                                     |
|-------------|-----------------------------------------------------------------|
| `clone`     | Clone and start all configured VMs.                             |
| `destroy`   | Permanently delete all configured VMs.                          |
| `inventory` | Add or refresh all configured hosts in `ansible/inventory.ini`. |
| `restart`   | Gracefully restart all configured VMs.                          |
| `start`     | Start all configured VMs.                                       |

Examples:

```bash
./vm-helper.sh clone
./vm-helper.sh inventory
./vm-helper.sh restart
```

## spin-up.sh

`spin-up.sh` is the current bootstrap helper for the development infrastructure.

It runs the VM manager and Ansible in the required order:

1. Clone gateway VMs.
2. Generate the gateway inventory.
3. Prepare SSH access with `ansible/ssh-helper.py`.
4. Configure gateway interfaces.
5. Restart the gateways and refresh inventory.
6. Generate gateway TSIG keys.
7. Run the gateway setup playbook.
8. Clone CI/CD and deployment VMs.
9. Refresh the full inventory.
10. Wait for Ansible connectivity.
11. Run the main Ansible playbook.

Usage:

```bash
cd infra
./spin-up.sh
```

It helper expects the Proxmox templates, bridges, SSH access, and Ansible
dependencies to already be available.

## Device groups

The current device files split the infrastructure by network, purpose and initial management order:

| Device file            | Current hosts                                                                                                                                                         |
|------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `devices/gateways.yml` | `mlc-dev-gateway1`, `mlc-dev-gateway2`                                                                                                                                |
| `devices/cicd.yml`     | `mlc-dev-registry`, `mlc-dev-gitlab`, `mlc-dev-runner`                                                                                                                |
| `devices/deploy.yml`   | `mlc-dev-haproxy1`, `mlc-dev-haproxy2`, `mlc-dev-manager1`, `mlc-dev-worker1`, `mlc-dev-worker2`, `mlc-dev-db1`, `mlc-dev-db2`, `mlc-dev-watcher`, `mlc-dev-guardian` |
| `devices/guardian.yml` | `mlc-dev-guardian`                                                                                                                                                    |

The generated Ansible inventory is stored in `ansible/inventory.ini`.

## Ansible

The Ansible directory contains the current configuration management for the
development infrastructure.

Important playbooks:

| Playbook               | Purpose                                                                                                                                             |
|------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------|
| `gw-iface.yml`         | Configure gateway network interfaces and common OS tasks.                                                                                           |
| `gw-keygen.yml`        | Install gateway DNS/DHCP dependencies, configure forwarding, and generate TSIG keys.                                                                |
| `gw-setup.yml`         | Configure Kea DHCP, BIND DNS, DDNS, gateway cron jobs, and website port forwarding.                                                                 |
| `playbook.yml`         | Main infrastructure setup for OS tasks, firewalld, Docker, registry, GitLab, GitLab runner, Docker Swarm, HAProxy, Keepalived, and runner SSH keys. |
| `bao-init.yml`         | Install and configure OpenBao on the guardian host.                                                                                                 |
| `db-init.yml`          | Install and initialize the PostgreSQL hosts for the business and auth databases with passwords read from OpenBao.                                   |
| `local-ssh-config.yml` | Optionally write local SSH config entries from the inventory.                                                                                       |
| `local-etc-host.yml`   | Optionally write local `/etc/hosts` entries from the inventory.                                                                                     |

Run Ansible from `infra/ansible`:

```bash
cd infra/ansible
ansible-playbook -i inventory.ini playbook.yml
```

OpenBao and database initialization are separate steps:

```bash
ansible-playbook -i inventory.ini bao-init.yml
ansible-playbook -i inventory.ini db-init.yml
```

The database initialization playbook expects OpenBao AppRole values and stored
secrets to be available through the variables used by the playbook.
