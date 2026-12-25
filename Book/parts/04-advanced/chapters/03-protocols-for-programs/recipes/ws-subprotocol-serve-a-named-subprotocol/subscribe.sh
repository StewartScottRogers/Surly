#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Usage: sh subscribe.sh WS_PORT MQTT_PORT SUBPROTOCOL ANSWER TOPIC FILE. One curl subscribes over
# the WebSocket. Once the server has sent it ANSWER, a second curl publishes FILE to TOPIC over
# MQTT. Then the script prints all the subscriber was sent, with STOMP's NUL bytes as new lines.
curl -s -m 60 --ws-subprotocol "$3" "ws://127.0.0.1:$1/" > seen.txt &
subscriber=$!
tries=0
until grep -q -s -F "$4" seen.txt || [ "$tries" -ge 40 ]; do
  tries=$((tries + 1))
  sleep 0.5
done
answered=$(wc -c < seen.txt)
tries=0
until [ "$(wc -c < seen.txt)" -gt "$answered" ] || [ "$tries" -ge 40 ]; do
  # The answer can come just before the subscription is in, and a message sent then is lost.
  # So the message is published now, and again after each 5 seconds with nothing received.
  if [ $((tries % 10)) -eq 0 ]; then
    curl -s -m 5 -d "@$6" "mqtt://127.0.0.1:$2/$5"
  fi
  tries=$((tries + 1))
  sleep 0.5
done
kill "$subscriber"
tr '\000' '\n' < seen.txt
