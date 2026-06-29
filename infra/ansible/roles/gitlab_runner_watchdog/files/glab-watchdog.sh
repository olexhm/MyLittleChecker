#!/bin/bash

PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin

HOSTNAME="mlc-dev-gitlab.ci.mlc.tff"
ALIAS="gitlab.linux.lan"
HOSTS_FILE="/etc/hosts"

# Resolve current IP
CURRENT_IP=$(getent hosts "$HOSTNAME" | awk '{print $1}')

if [ -z "$CURRENT_IP" ]; then
    echo "Failed to resolve $HOSTNAME"
    exit 1
fi

# Check existing entry
EXISTING_IP=$(awk "/[[:space:]]$ALIAS$/ {print \$1}" "$HOSTS_FILE")

if [ -z "$EXISTING_IP" ]; then
    echo "$CURRENT_IP $ALIAS" >> "$HOSTS_FILE"
    echo "Added: $CURRENT_IP $ALIAS"
elif [ "$EXISTING_IP" != "$CURRENT_IP" ]; then
    sed -i "/[[:space:]]$ALIAS$/d" "$HOSTS_FILE"
    echo "$CURRENT_IP $ALIAS" >> "$HOSTS_FILE"
    echo "Updated: $EXISTING_IP -> $CURRENT_IP"
else
    echo "No change required"
fi