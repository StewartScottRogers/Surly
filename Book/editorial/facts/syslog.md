<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# syslog facts
Checked against: Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33, 2026-12-28, Windows. The whole agreement: Documentation/Planning/Protocols-In-Work/Syslog.md.

- `syslog://` is UDP and TCP on one port; `syslogs://` is TLS. `--allow-anonymous` is needed (exit 2), for `syslogs` or `--cacert` in its place; `syslogs` needs a certificate (exit 58).
- A message is published to `syslog/<facility>/<severity>`, or `syslog/malformed`. Any topic has a log: `server.Messages.ReadLogAsync`, `read_log`. A topic nothing has reached has none (`SurlNotFoundException`, tool error).
- Console read-back: `--topic "syslog/#;retain" --mqtt5-disconnect-after-retained` and an `mqtt5` listener; only the last message of a topic. `mqtt://` with `--mqtt-hold-subscription 1` waits for a message, but curl writes the topic's bytes in front of it.
- curl: exit 0 means sent. Nothing listening: UDP 0, TCP 7. `-u` 4, no data 2, bad query 3, `--ssl-reqd` with `syslog://` 64. A client certificate that is missing: some nonzero code.
- Curl.Api: the `Body` of a POST is one message; since Curl v0.4.0-preview.34 a PUT is `-T`, a message for each line (checked), and before that it was refused.
