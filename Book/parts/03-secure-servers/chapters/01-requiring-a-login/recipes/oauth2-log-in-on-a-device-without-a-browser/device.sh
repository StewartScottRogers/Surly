#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Runs the device, reads the code it shows, and decides for the person. Exits as the device does.
# Usage: sh device.sh <base URL> <control URL> <approve|deny|ignore> <seconds the device waits>
base=$1
control=$2
: > device-errors.txt
curl -sS --max-time "$4" --cacert server.pem \
  --oauth2-device "${base}oauth2/token" --oauth2-device-url "${base}oauth2/device" \
  --oauth2-client-id tv --oauth2-token-cache "" \
  "${base}hello.txt" > device-output.txt 2> device-errors.txt &
device=$!

tries=0
until user_code=$(grep -o 'code [A-Z]*-[A-Z]*$' device-errors.txt | cut -d ' ' -f 2) && [ -n "$user_code" ]; do
  tries=$((tries + 1))
  [ "$tries" -lt 150 ] || break
  sleep 0.2
done

decide() {
  curl -sS -H "Authorization: Bearer $(head -n 1 control-token.txt)" --json "{\"arguments\":{$2}}" \
    "${control}v1/stores/oauth2/operations/$1"
  echo
}
case $3 in
  approve) decide approve_device "\"user_code\":\"$user_code\",\"account\":\"alice\"" ;;
  deny) decide deny_device "\"user_code\":\"$user_code\"" ;;
  *) echo "nobody answers" ;;
esac

wait "$device"
device_exit=$?
cat device-output.txt
grep '^curl:' device-errors.txt >&2
exit "$device_exit"
