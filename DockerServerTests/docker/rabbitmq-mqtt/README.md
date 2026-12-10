# RabbitMQ MQTT plugin on rabbitmq:4.4.0-alpine (config only, no new image)

RabbitMQ 4.4.0's built-in `rabbitmq_mqtt` plugin: a third MQTT 3.1.1 / 5 broker (Erlang) with real username/password
checks, using the image already pinned for AMQP/STOMP (no `-management` image needed). Enabled by mounting
`enabled_plugins`; `rabbitmq.conf` lets `guest` (also the user for anonymous MQTT connects) log in from outside the
container. `guest`/`guest` is RabbitMQ's published default.

Run (ready in ~15 s; wait for "started MQTT TCP listener"):

    docker run -d --name <id>-rabbitmq-mqtt \
      -v <repo>/docker/rabbitmq-mqtt/enabled_plugins:/etc/rabbitmq/enabled_plugins:ro \
      -v <repo>/docker/rabbitmq-mqtt/rabbitmq.conf:/etc/rabbitmq/conf.d/90-review.conf:ro \
      -p 127.0.0.1:<P>:1883 rabbitmq:4.4.0-alpine

Smoke (2026-12-02; client `eclipse-mosquitto:2.1.2-alpine` via `host.docker.internal`):

    mosquitto_sub -V mqttv311 and -V mqttv5 -t m5/pub; git: curl -sS -d hello-from-git mqtt://127.0.0.1:<P>/m5/pub
        -> both subscribers get the message, exit 0
    mosquitto_pub -V mqttv5 -r; curl -sS -m 5 mqtt://127.0.0.1:<P>/m5/ret (git and wsl) -> retained message, then 28
    git: curl -sS -u guest:guest -d authed mqtt://127.0.0.1:<P>/m5/a -> 0
    git and wsl: curl -sS -u guest:bad -d x mqtt://127.0.0.1:<P>/m5/a -> (8) Expected 0000 but got 0004 (CONNACK
        "bad user name or password")

Gotchas:
- Anonymous MQTT connects log in as `guest`; without `loopback_users.guest = false` they are refused from the host.
- Retained messages live in a DETS store inside the container: `docker rm -fv` clears them.
- No TLS listener configured (add `mqtt.listeners.ssl.default = 8883` + `ssl_options.*` with run-time certs).

Re-confirmed 2026-12-04 (port 39455): both curls publish, retained read, Git `-u guest:bad` → (8) got 0004.
