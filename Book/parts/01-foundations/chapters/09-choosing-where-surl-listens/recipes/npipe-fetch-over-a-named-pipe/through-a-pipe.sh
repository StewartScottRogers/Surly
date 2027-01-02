#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Starts pipe-relay.ps1 on \\.\pipe\<name>, relaying to the server on <port>, waits until the
# pipe exists, runs curl --npipe \\.\pipe\<name> with the rest of the arguments, then stops
# the relay. A port of none starts no relay. Exits with curl's exit code.
# Usage: sh through-a-pipe.sh <name> <port> [<curl argument>...]
name=$1; port=$2; shift 2
pipe='\\.\pipe\'"$name"
relay=
if [ "$port" != none ]; then
  : > relay.out   # so a line left by an earlier case is never read
  pwsh -NoProfile -File pipe-relay.ps1 "$name" "$port" > relay.out &
  relay=$!

  # The relay writes "Relaying" once the pipe exists. If it exits first, show why and fail.
  tries=0
  until grep -q '^Relaying ' relay.out 2>/dev/null; do
    if ! kill -0 "$relay" 2>/dev/null; then cat relay.out >&2; exit 1; fi
    tries=$((tries + 1))
    if [ "$tries" -ge 300 ]; then echo "the relay wrote no Relaying line" >&2; exit 1; fi
    sleep 0.1
  done
  cat relay.out
fi

curl --npipe "$pipe" "$@"
status=$?
if [ -n "$relay" ]; then
  kill "$relay" 2>/dev/null
  wait "$relay"
fi
exit "$status"
