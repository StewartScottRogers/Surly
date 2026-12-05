# HiveMQ CE — `hivemq/hivemq-ce:2026.5` (pulled, no config)

Pulled image (🟢, `hivemq/hivemq-ce@sha256:bac6d4d1d815bffe4bc9a7fca8d06ea12b32d34f84ef2f1851ff4548560ee67b`,
HiveMQ Community Edition 2026.5, Java 21, 609 MB): a fourth MQTT 3.1.1 / 5 broker (Java, besides mosquitto, NanoMQ,
FlashMQ) for `mqtt://` in Part A and MQTT 5 in Part B. TCP 1883, WebSocket 8000. Declares `VOLUME /opt/hivemq/data`
and `/opt/hivemq/log`: always remove with `docker rm -fv`.

Authentication: CE has no password store. `HIVEMQ_ALLOW_ALL_CLIENTS=true` (image default) loads the "allow all"
extension: every client is accepted, any user name or password. `HIVEMQ_ALLOW_ALL_CLIENTS=false` removes it and,
with no other security extension, **every** connect is refused (CONNACK 5). Real password checks need the HiveMQ
File RBAC extension (not set up here; use RabbitMQ MQTT, FlashMQ or Artemis for user/password tests).

Run:

    docker run -d --name <id>-hivemq -p 127.0.0.1:<P>:1883 -p 127.0.0.1:<P+1>:8000 hivemq/hivemq-ce:2026.5
    docker run -d --name <id>-hivemq-deny -e HIVEMQ_ALLOW_ALL_CLIENTS=false -p 127.0.0.1:<P+2>:1883 hivemq/hivemq-ce:2026.5

Ready in ~3 s ("Started HiveMQ in … ms").

Smoke (2026-12-04, ports 39465/39466; subscribers `mosquitto_sub -V mqttv311` and `-V mqttv5` from
`eclipse-mosquitto:2.1.2-alpine` via `host.docker.internal`):

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `curl -sS -d hello-from-git mqtt://127.0.0.1:<P>/t/pub` | exit 0; MQTT 3.1.1 and MQTT 5 subscribers both get `t/pub hello-from-git` |
| WSL curl 8.18 | `curl -sS -d hello-from-wsl mqtt://127.0.0.1:<P>/t/pub` | exit 0; both subscribers get it |
| mosquitto_pub | `-V mqttv5 -t t/ret -r -m retained-v5`, then `curl -sS -m 4 mqtt://127.0.0.1:<P>/t/ret` (both curls) | `\0 005 t/ret retained-v5`, then exit 28 (curl keeps listening) |
| both curls | `curl -sS -d x mqtt://127.0.0.1:<P+2>/t/a` (deny container) | `(8) Expected 0000 but got 0005` |

Gotchas:
- Publishing to a wildcard topic (`mqtt://…/t/%23`) gives exit 0 from Git for Windows curl: HiveMQ drops the
  connection after the PUBLISH, and curl does not wait for anything after a QoS 0 publish. Not a usable negative.
- The WebSocket listener (8000, path `/mqtt`) was not smoke-tested.
- No TLS listener in the default config (needs a `config.xml` with a keystore).
