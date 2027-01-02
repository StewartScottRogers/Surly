#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Serves site/ on the Unix socket file <socket>, waits until surl listens, runs <command>
# with SURL_PID set to surl's process ID, then stops surl. Exits with the command's exit code.
# Usage: sh on-a-socket.sh <socket> <listen URL> <command> [<argument>...]
socket=$1; url=$2; shift 2
: > surl.out   # so a line left by an earlier case is never read
surl --directory site --unix-socket "$socket" "$url" > surl.out &
SURL_PID=$!
export SURL_PID

# surl writes "Listening on" once the socket file is bound. If it exits first, it refused
# to start: pass its exit code on.
tries=0
until grep -q '^Listening on ' surl.out 2>/dev/null; do
  if ! kill -0 "$SURL_PID" 2>/dev/null; then wait "$SURL_PID"; exit; fi
  tries=$((tries + 1))
  if [ "$tries" -ge 300 ]; then echo "surl wrote no Listening on line" >&2; exit 1; fi
  sleep 0.1
done
cat surl.out

"$@"
status=$?
kill "$SURL_PID" 2>/dev/null
wait "$SURL_PID"
exit "$status"
