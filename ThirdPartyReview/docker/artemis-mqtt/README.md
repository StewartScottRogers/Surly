# ActiveMQ Artemis MQTT acceptor — `apache/activemq-artemis:2.44.0-alpine` (config only, no new image)

Same image as `docker/artemis` (AMQP/STOMP), here used as a fifth MQTT 3.1.1 / 5 broker (Java) with a **real
password check** for `mqtt://` in Part A. Pinned digest
`apache/activemq-artemis@sha256:1bce124d2324faeb1253e2db4bb68d64decf46412ecfd8d9ef46c08b1b4af5b4`.

No config file is needed: the instance the image creates at start already has an MQTT-only acceptor on 1883
(log: `Started EPOLL Acceptor at 0.0.0.0:1883 for protocols [MQTT]`; port 61616 also accepts MQTT). The image
defaults are `ARTEMIS_USER=artemis`, `ARTEMIS_PASSWORD=artemis` (published defaults, test-only) and
`ANONYMOUS_LOGIN=false`, so a connect without the right user name and password is refused. Declares
`VOLUME /var/lib/artemis-instance`: always remove with `docker rm -fv`.

Run (ready in ~5 s):

    docker run -d --name <id>-artemis-mqtt -e ARTEMIS_USER=artemis -e ARTEMIS_PASSWORD=artemis \
      -p 127.0.0.1:<P>:1883 apache/activemq-artemis:2.44.0-alpine

Add `-e ANONYMOUS_LOGIN=true` for anonymous connects.

Smoke (2026-12-04, port 39470; subscribers `mosquitto_sub -u artemis -P artemis -V mqttv311` and `-V mqttv5` from
`eclipse-mosquitto:2.1.2-alpine` via `host.docker.internal`):

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `curl -sS -u artemis:artemis -d hello-from-git mqtt://127.0.0.1:<P>/t/pub` | exit 0; both subscribers get `t/pub hello-from-git` |
| WSL curl 8.18 | `curl -sS -u artemis:artemis -d hello-from-wsl mqtt://127.0.0.1:<P>/t/pub` | exit 0; both subscribers get it |
| mosquitto_pub | `-V mqttv5 -r -t t/ret -m retained-v5`, then `curl -sS -u artemis:artemis -m 4 mqtt://127.0.0.1:<P>/t/ret` (both curls) | `\0 005 t/ret retained-v5`, then exit 28 |
| Git for Windows curl | `curl -sS -d x mqtt://127.0.0.1:<P>/t/a` (no `-u`) | `(8) Expected 0000 but got 0005` |
| both curls | `curl -sS -u artemis:bad -d x mqtt://127.0.0.1:<P>/t/a` | `(8) Expected 0000 but got 0005` |

Gotchas:
- Artemis answers a wrong password with CONNACK **5** (not authorised), like FlashMQ; RabbitMQ answers 4.
- Retained messages persist in the instance volume: `docker rm -fv` clears them, or `mosquitto_pub -r -n`.
- No MQTT TLS acceptor (needs a custom `broker.xml` with `sslEnabled=true` and a keystore made at run time).
