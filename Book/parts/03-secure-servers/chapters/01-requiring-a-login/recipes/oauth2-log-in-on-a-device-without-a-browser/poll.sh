#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Asks for a device code, then polls twice with no pause, and prints the two answers' errors.
# Usage: sh poll.sh <base URL>
device_code=$(curl -sS --cacert server.pem -d client_id=tv "$1oauth2/device" | sed 's/.*"device_code":"\([^"]*\)".*/\1/')
form="client_id=tv&device_code=$device_code&grant_type=urn:ietf:params:oauth:grant-type:device_code"
curl -sS --cacert server.pem -d "$form" "$1oauth2/token" \
  --next -sS --cacert server.pem -d "$form" "$1oauth2/token" | grep -o '"error":"[^"]*"'
