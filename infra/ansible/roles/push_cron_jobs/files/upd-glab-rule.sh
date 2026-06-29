#!/bin/bash

PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin

if [[ $EUID -ne 0 ]]; then
    exec sudo "$0" "$@"
fi

set -euo pipefail

INTERFACE="ens18"
HOSTNAME="mlc-dev-gitlab.ci.mlc.tff"

PORTS=(
    "8904"
    "2904"
)

NEW_IP=$(getent hosts "$HOSTNAME" | awk '{print $1}' | head -n1)

if [[ -z "$NEW_IP" ]]; then
    echo "Failed to resolve $HOSTNAME"
    exit 1
fi

echo "Resolved $HOSTNAME -> $NEW_IP"

for PORT in "${PORTS[@]}"; do
    echo "Checking port $PORT"

    EXISTING_RULE=$(iptables -t nat -S PREROUTING | \
        grep -- "--dport $PORT" | \
        grep DNAT || true)

    if [[ -n "$EXISTING_RULE" ]]; then
        CURRENT_IP=$(echo "$EXISTING_RULE" | \
            sed -n 's/.*--to-destination \([0-9.]*\):.*/\1/p')

        if [[ "$CURRENT_IP" == "$NEW_IP" ]]; then
            echo "Rule already up to date"
            continue
        fi

        echo "IP changed: $CURRENT_IP -> $NEW_IP"

        DELETE_RULE=$(echo "$EXISTING_RULE" | sed 's/^-A /-D /')

        iptables -t nat $DELETE_RULE

        echo "Old rule removed"
    else
        echo "Rule does not exist"
    fi

    iptables -t nat -A PREROUTING \
        -i "$INTERFACE" \
        -p tcp \
        --dport "$PORT" \
        -j DNAT \
        --to-destination "${NEW_IP}:${PORT}"

    echo "New rule added"
done
