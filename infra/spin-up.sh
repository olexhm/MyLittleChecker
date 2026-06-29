#!/usr/bin/env bash
set -Eeuo pipefail

trap 'echo "Failed at line $LINENO: $BASH_COMMAND"' ERR

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ANSIBLE_DIR="$ROOT_DIR/ansible"

PVE="$ROOT_DIR/pve_manager_cluster.py"
INVENTORY="$ANSIBLE_DIR/inventory.ini"

GATEWAYS="$ROOT_DIR/devices/gateways.yml"
CICD="$ROOT_DIR/devices/cicd.yml"
DEPLOY="$ROOT_DIR/devices/deploy.yml"

log() {
  echo
  echo "==> $*"
}

run_pve() {
  "$PVE" "$@"
}

run_ansible() {
  (
    cd "$ANSIBLE_DIR"
    ansible-playbook -i inventory.ini "$@"
  )
}

wait_ansible() {
  (
    cd "$ANSIBLE_DIR"
    ansible all -i inventory.ini -m wait_for_connection -a "timeout=120"
  )
}

log "Cloning gateway VMs"
run_pve clone -d "$GATEWAYS"

log "Waiting for gateway VMs to boot"
sleep 30

log "Generating Ansible inventory for gateways"
run_pve inventory -i "$INVENTORY" -d "$GATEWAYS"

log "Preparing SSH access"
(
  cd "$ANSIBLE_DIR"
  ./ssh-helper.py
)

log "Configuring gateway interfaces"
run_ansible gw-iface.yml

log "Restarting gateway VMs"
run_pve restart -d "$GATEWAYS"

log "Waiting for gateways after restart"
sleep 30

log "Refreshing gateway inventory"
run_pve inventory -i "$INVENTORY" -d "$GATEWAYS"

log "Generating gateway TSIG keys"
run_ansible gw-keygen.yml

log "Running gateway setup"
run_ansible gw-setup.yml

log "Cloning CI/CD VMs"
run_pve clone -d "$CICD"

log "Cloning deploy VMs"
run_pve clone -d "$DEPLOY"

log "Waiting for CI/CD and deploy VMs to boot"
sleep 20

log "Refreshing full VM inventory"
"$ROOT_DIR/vm-helper.sh" inventory

log "Waiting for all VMs to be reachable by Ansible"
wait_ansible

log "Running main Ansible playbook"
run_ansible playbook.yml

log "Deployment finished successfully"