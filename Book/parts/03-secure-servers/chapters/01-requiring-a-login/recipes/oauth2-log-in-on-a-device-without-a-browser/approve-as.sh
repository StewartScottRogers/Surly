#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Asks for a device code, approves it for the account given, and lists the device codes.
# Usage: sh approve-as.sh <base URL> <control URL> <account>
user_code=$(curl -sS --cacert server.pem -d client_id=tv "$1oauth2/device" | sed 's/.*"user_code":"\([^"]*\)".*/\1/')
authorization="Authorization: Bearer $(head -n 1 control-token.txt)"
curl -sS -H "$authorization" --json "{\"arguments\":{\"user_code\":\"$user_code\",\"account\":\"$3\"}}" \
  "$2v1/stores/oauth2/operations/approve_device"
curl -sS -H "$authorization" -X POST "$2v1/stores/oauth2/operations/list_device_codes"
