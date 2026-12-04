#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Usage: sh keep.sh <smtp port> <imap port>
set -e
smtp=smtp://127.0.0.1:$1/example.com
inbox=imap://127.0.0.1:$2/INBOX
mkdir -p store

start() {
  : > surl.log
  surl --directory store --mail-domain example.com --mailbox shop@example.com:shoppass \
    --mailbox ann@example.com:annpass "smtp://127.0.0.1:$1/" "imap://127.0.0.1:$2/" >> surl.log 2>&1 &
  server=$!
  # Wait, 10 seconds at most, until surl says both ports are listening.
  try=0
  until [ "$(grep -c 'Listening on' surl.log)" -ge 2 ]; do
    try=$((try + 1))
    if [ "$try" -ge 50 ]; then cat surl.log >&2; exit 1; fi
    sleep 0.2
  done
}
stop() {
  kill -9 "$server"
  wait "$server" 2>/dev/null || true
  server=
}
trap 'if [ -n "$server" ]; then stop; fi' EXIT

# Start surl and send the mail.
start "$1" "$2"
curl -sS --crlf -u shop@example.com:shoppass \
  --mail-from shop@example.com --mail-rcpt ann@example.com -T order.eml "$smtp"
# Wait until Ann can read it, then flag it.
curl -sS --retry 10 --retry-all-errors --retry-delay 1 -o /dev/null -u ann@example.com:annpass "$inbox;UID=1"
curl -sS -o /dev/null -u ann@example.com:annpass -X 'STORE 1 +FLAGS \Flagged' "$inbox"

# Stop surl outright, then start it again with the same command.
stop
start "$1" "$2"

# Read the message, and ask which messages are flagged.
curl -sS -u ann@example.com:annpass "$inbox;UID=1;SECTION=TEXT"
curl -sS -u ann@example.com:annpass "$inbox?FLAGGED"
