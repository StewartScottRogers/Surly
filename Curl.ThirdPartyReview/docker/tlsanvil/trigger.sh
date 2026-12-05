#!/bin/bash
# Runs inside the TLS-Anvil container before each handshake: ask the host listener to start one client.
# TRIGGER_URL defaults to the listener on the Docker host.
curl -s -m 5 -o /dev/null "${TRIGGER_URL:-http://host.docker.internal:39041/trigger}"
exit 0
