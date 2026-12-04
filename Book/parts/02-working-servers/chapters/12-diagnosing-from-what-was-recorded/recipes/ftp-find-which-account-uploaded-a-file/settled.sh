#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# settled.sh LOG: waits until every exchange surl's log says was opened has ended, so the log holds the whole
# of each one. Only exchange lines are counted: a data connection logs "opened" too, and no "ended".
# It gives up after 25 tries, 0.2 seconds apart, leaving the log as it is.
tries=0
while [ "$(grep -c ' [*] Exchange [0-9]* opened: ' "$1")" -gt "$(grep -c ' [*] Exchange [0-9]* ended; ' "$1")" ] && [ "$tries" -lt 25 ]; do
  sleep 0.2
  tries=$((tries + 1))
done
