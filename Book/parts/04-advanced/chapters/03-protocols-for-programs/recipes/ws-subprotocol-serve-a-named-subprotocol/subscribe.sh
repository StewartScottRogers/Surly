#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Usage: sh subscribe.sh WS_PORT MQTT_PORT SUBPROTOCOL TOPIC FILE. One curl subscribes over the
# WebSocket. Once the server has answered it, a second curl publishes FILE to TOPIC over MQTT.
# Then the script prints everything the subscriber was sent, with STOMP's NUL bytes as new lines.
curl -s -m 60 --ws-subprotocol "$3" "ws://127.0.0.1:$1/" > seen.txt &
subscriber=$!
tries=0
until [ -s seen.txt ] || [ "$tries" -ge 40 ]; do
  tries=$((tries + 1))
  sleep 0.5
done
sleep 1    # the subscription went out right behind the message that was answered
answered=$(wc -c < seen.txt)
curl -s -d "@$5" "mqtt://127.0.0.1:$2/$4"
tries=0
until [ "$(wc -c < seen.txt)" -gt "$answered" ] || [ "$tries" -ge 20 ]; do
  tries=$((tries + 1))
  sleep 0.5
done
kill "$subscriber"
tr '\000' '\n' < seen.txt
