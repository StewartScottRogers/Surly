#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Starts hv-relay.ps1 on the Hyper-V socket loopback:<service>, relaying to the server on
# <port>, waits until it listens, runs curl --vm-socket loopback:<service> with the rest of
# the arguments, then stops the relay. The service GUID is <port> in the vsock template,
# <port in hex>-facb-11e6-bd58-64006a7986d3. A relay of none starts no relay.
# Exits with curl's exit code.
# Usage: sh through-a-vm-socket.sh <port> relay|none [<curl argument>...]
port=$1; mode=$2; shift 2
service=$(printf '%08x' "$port")-facb-11e6-bd58-64006a7986d3
relay=
if [ "$mode" = relay ]; then
  pwsh -NoProfile -File hv-relay.ps1 "$service" "$port" > relay.out 2>&1 &
  relay=$!

  # The relay writes "Relaying" once it listens. If it exits first, show why and fail.
  tries=0
  until grep -q '^Relaying ' relay.out 2>/dev/null; do
    if ! kill -0 "$relay" 2>/dev/null; then cat relay.out >&2; exit 1; fi
    tries=$((tries + 1))
    if [ "$tries" -ge 300 ]; then echo "the relay wrote no Relaying line" >&2; exit 1; fi
    sleep 0.1
  done
  cat relay.out
fi

curl --vm-socket "loopback:$service" "$@"
status=$?
if [ -n "$relay" ]; then
  kill "$relay" 2>/dev/null
  wait "$relay"
fi
exit "$status"
