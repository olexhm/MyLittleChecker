#!/bin/bash

clone() {
  ./pve_manager_cluster.py clone -d devices/gateways.yml
  sleep 20s

  ./pve_manager_cluster.py clone -d devices/cicd.yml
  sleep 5s

  ./pve_manager_cluster.py clone -d devices/deploy.yml
  sleep 5s
}

destroy() {
  ./pve_manager_cluster.py destroy -d devices/gateways.yml
  sleep 5s

  ./pve_manager_cluster.py destroy -d devices/cicd.yml
  sleep 5s

  ./pve_manager_cluster.py destroy -d devices/deploy.yml
  sleep 5s
}

inventory() {
  ./pve_manager_cluster.py inventory -a -i ansible/inventory.ini -d devices/gateways.yml
  sleep 1s

  ./pve_manager_cluster.py inventory -a -i ansible/inventory.ini -d devices/cicd.yml
  sleep 1s

  ./pve_manager_cluster.py inventory -a -i ansible/inventory.ini -d devices/deploy.yml
  sleep 1s
}

restart () {
  ./pve_manager_cluster.py restart -d devices/gateways.yml
  sleep 30s

  ./pve_manager_cluster.py restart -d devices/cicd.yml
  sleep 5s

  ./pve_manager_cluster.py restart -d devices/deploy.yml
  sleep 5s
}

start() {
  ./pve_manager_cluster.py start -d devices/gateways.yml
  sleep 20s

  ./pve_manager_cluster.py start -d devices/cicd.yml
  sleep 5s

  ./pve_manager_cluster.py start -d devices/deploy.yml
  sleep 5s
}

ACTION="$1"

if [ "$ACTION" = "" ]; then
  echo "Usage: ./labctl.sh clone|destroy|inventory|restart|start"
  exit 1
fi

if [ "$ACTION" = "clone" ]; then
  clone

elif [ "$ACTION" = "destroy" ]; then
  destroy

elif [ "$ACTION" = "inventory" ]; then
  inventory

elif [ "$ACTION" = "restart" ]; then
  restart

elif [ "$ACTION" = "start" ]; then
  start

else
  echo "Unknown action: $ACTION"
  echo "Usage: ./labctl.sh clone|destroy|inventory|restart|start"
  exit 1
fi
