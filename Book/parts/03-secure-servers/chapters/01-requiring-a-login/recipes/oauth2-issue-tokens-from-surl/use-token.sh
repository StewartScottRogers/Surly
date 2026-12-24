#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Gets a token from surl, keeps it for a while, then calls the API with it.
# Usage: sh use-token.sh <base URL> <seconds to keep the token>
base=$1
answer=$(curl -sSf --cacert server.pem -u app:s3cret -d grant_type=client_credentials "${base}oauth2/token") || exit $?
token=$(printf '%s' "$answer" | sed 's/.*"access_token":"\([^"]*\)".*/\1/')
sleep "$2"
curl -sS --cacert server.pem --oauth2-bearer "$token" -o answer.txt -w "%{response_code} %header{www-authenticate}\n" "${base}hello.txt"
