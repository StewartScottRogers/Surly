#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Signs in once, so that the cache folder holds an access token and a refresh token. The first
# curl prints an address and waits; the second opens it as alice, where a person would use a browser.
# Usage: sh sign-in.sh <server> <redirect port> <cache folder>
mkdir -p "$3"
rm -f "$3/sign-in.txt"
curl -sS --max-time 40 --cacert server.pem --oauth2-pkce "$1/oauth2/token" \
  --oauth2-authorize-url "$1/oauth2/authorize" --oauth2-redirect-port "$2" \
  --oauth2-client-id app --oauth2-token-cache "$3" -o "$3/answer.txt" "$1/hello.txt" 2> "$3/sign-in.txt" &
tries=0
until grep -q '^https:' "$3/sign-in.txt" 2> /dev/null || [ "$tries" -ge 150 ]; do
  tries=$((tries + 1))
  sleep 0.2
done
curl -sS --max-time 40 --cacert server.pem -L -u alice:s3cret -o "$3/browser.txt" "$(grep '^https:' "$3/sign-in.txt")"
wait $!
