#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Points wg0.conf's Endpoint at UDP <port> on 127.0.0.1, starts wg-peer.py there with the
# given peer file, relaying to the server on TCP <port>, waits until it listens, runs curl
# with the rest of the arguments, then stops the peer. A peer file of none starts no peer.
# Exits with curl's exit code.
# Usage: sh through-the-tunnel.sh <port> <peer file>|none [<curl argument>...]
port=$1; peer_file=$2; shift 2
sed "s/^Endpoint = .*/Endpoint = 127.0.0.1:$port/" wg0.conf > wg0.conf.new && mv wg0.conf.new wg0.conf
peer=
if [ "$peer_file" != none ]; then
  : > peer.out   # so a line left by an earlier case is never read
  python3 wg-peer.py "$peer_file" "$port" "$port" > peer.out 2>&1 &
  peer=$!

  # The peer writes "WireGuard peer on" once it listens. If it exits first, show why and fail.
  tries=0
  until grep -q '^WireGuard peer on ' peer.out 2>/dev/null; do
    if ! kill -0 "$peer" 2>/dev/null; then cat peer.out >&2; exit 1; fi
    tries=$((tries + 1))
    if [ "$tries" -ge 300 ]; then echo "the peer wrote no listening line" >&2; exit 1; fi
    sleep 0.1
  done
fi

curl "$@"
status=$?
if [ -n "$peer" ]; then
  kill "$peer" 2>/dev/null
  wait "$peer"
fi
exit "$status"
