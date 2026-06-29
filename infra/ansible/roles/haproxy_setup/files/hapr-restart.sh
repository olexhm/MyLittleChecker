#!/bin/bash

PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin

BACKEND_URL="http://mlc-dev-manager1.cd.mlc.tff:80"
HAPROXY_CONFIG="/etc/haproxy/haproxy.cfg"
SERVICE_NAME="haproxy"

LOG_TAG="haproxy-watchdog"

# Check if backend is reachable
if ! curl -fsS --max-time 5 "$BACKEND_URL" > /dev/null; then
    logger -t "$LOG_TAG" "Backend is not reachable: $BACKEND_URL. Not restarting HAProxy."
    exit 1
fi

logger -t "$LOG_TAG" "Backend is reachable: $BACKEND_URL"

# Check if HAProxy is failed or inactive
if systemctl is-failed --quiet "$SERVICE_NAME" || ! systemctl is-active --quiet "$SERVICE_NAME"; then
    logger -t "$LOG_TAG" "HAProxy is failed/inactive. Checking config before restart."

    # Validate HAProxy config
    if haproxy -c -f "$HAPROXY_CONFIG" > /dev/null 2>&1; then
        logger -t "$LOG_TAG" "HAProxy config is valid. Restarting HAProxy."
        systemctl restart "$SERVICE_NAME"

        if systemctl is-active --quiet "$SERVICE_NAME"; then
            logger -t "$LOG_TAG" "HAProxy restarted successfully."
            exit 0
        else
            logger -t "$LOG_TAG" "HAProxy restart failed."
            exit 2
        fi
    else
        logger -t "$LOG_TAG" "HAProxy config is invalid. Restart aborted."
        exit 3
    fi
else
    logger -t "$LOG_TAG" "HAProxy is already running."
    exit 0
fi