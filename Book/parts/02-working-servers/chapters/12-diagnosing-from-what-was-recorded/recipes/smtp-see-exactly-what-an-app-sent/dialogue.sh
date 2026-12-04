#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Usage: sh dialogue.sh TRACE [FIRST]. Finds the last SMTP exchange in surl's --trace-ascii file,
# waits (at most 10 s) until surl has ended it, then prints its dialogue, one line per protocol
# line: C: for what the client sent, S: for what surl answered. With FIRST, it starts at the
# first client line that begins with FIRST.
# The trace shows at most 64 bytes in a row, so a longer line comes in pieces. A line has
# ended only where the next offset, or the block's size, leaves room for the CR and LF that
# the trace does not show; until then the script joins the pieces.
trace=$1
n=$(grep 'opened: smtp ' "$trace" | tail -n 1 | sed 's/^#\([0-9]*\) .*/\1/')
if [ -z "$n" ]; then echo "no SMTP exchange in $trace" >&2; exit 1; fi
tries=0
until grep -q "^#$n \* Exchange $n ended" "$trace"; do
  tries=$((tries + 1))
  if [ "$tries" -gt 10 ]; then echo "exchange $n has not ended" >&2; exit 1; fi
  sleep 1
done
tr -d '\r' < "$trace" | LC_ALL=C awk -v n="$n" -v first="$2" '
  function hex(s,   i, v) {
    for (i = 1; i <= length(s); i++) v = v * 16 + index("0123456789abcdef", substr(s, i, 1)) - 1
    return v + 0
  }
  function show() {
    if (!held) return
    if (!on && from == "C" && index(line, first) == 1) on = 1
    if (on) print from ": " line
    held = 0; line = ""
  }
  function close_block() {
    if (who != "" && size > next_at) show()
    who = ""
  }
  function open_block(dir) {
    if (held && from != dir) show()
    who = dir; size = $(NF - 2) + 0; next_at = -1
  }
  BEGIN { on = (first == "") }
  /^#/ {
    close_block()
    if (index($0, "#" n " <= Recv data") == 1) open_block("C")
    if (index($0, "#" n " => Send data") == 1) open_block("S")
    next
  }
  who != "" && /^[0-9a-f]+: / {
    colon = index($0, ":")
    at = hex(substr($0, 1, colon - 1))
    if (next_at >= 0 && at > next_at) show()
    piece = substr($0, colon + 2)
    line = line piece; from = who; held = 1; next_at = at + length(piece)
  }
  END { close_block(); show() }'
