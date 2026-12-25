#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Runs the app, then does what the person does in the browser: open the address the app shows,
# log in, and follow the redirect back to the app. Exits as the app does.
# Usage: sh sign-in.sh <base URL> <redirect port> <user:password> <seconds the app waits>
base=$1
: > app-errors.txt
curl -sS --max-time "$4" --cacert server.pem \
  --oauth2-pkce "${base}oauth2/token" --oauth2-authorize-url "${base}oauth2/authorize" \
  --oauth2-client-id notes --oauth2-redirect-port "$2" --oauth2-token-cache "" \
  "${base}hello.txt" > app-output.txt 2> app-errors.txt &
app=$!

tries=0
until address=$(grep '^https://' app-errors.txt); do
  tries=$((tries + 1))
  [ "$tries" -lt 150 ] || break
  sleep 0.2
done
curl -sS -L -u "$3" --cacert server.pem -o page.txt -w "browser: %{response_code}\n" "$address"

wait "$app"
app_exit=$?
cat app-output.txt
grep '^curl:' app-errors.txt >&2
exit "$app_exit"
