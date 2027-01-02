#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Starts surl on the Windows named pipe <name>, waits until it listens, runs <command>, then
# stops surl. The word PIPE in the command becomes the pipe's full name, \\.\pipe\<name>.
# Exits with the command's exit code.
# Usage: sh on-a-pipe.sh <name> <listen URL> <command> [<argument>...]
name=$1; url=$2; shift 2

: > surl.out   # so a line left by an earlier case is never read
surl --directory site --named-pipe "$name" "$url" > surl.out 2>&1 &
surl=$!
tries=0
until grep -q '^Listening on ' surl.out; do
  if ! kill -0 "$surl" 2>/dev/null; then cat surl.out >&2; exit 1; fi
  tries=$((tries + 1))
  if [ "$tries" -ge 300 ]; then echo "surl wrote no Listening line" >&2; kill "$surl"; exit 1; fi
  sleep 0.1
done
cat surl.out

for argument; do
  shift
  if [ "$argument" = PIPE ]; then argument='\\.\pipe\'"$name"; fi
  set -- "$@" "$argument"
done
"$@"
status=$?
kill "$surl"
wait "$surl" 2>/dev/null
exit "$status"
