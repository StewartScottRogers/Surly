# emqx/nanomq:0.25.7-full (pulled, config only)

NanoMQ 0.25.7 (EMQ, C, NNG-based): a second MQTT 3.1.1 / 5 broker with a TLS listener, for `mqtt://` and
`mqtts://` (Part A) and MQTT 5 (Part B). 309 MB. No `VOLUME`.

`nanomq.conf`: anonymous; TCP 1883, TLS 8883, WebSocket 8083 (`/mqtt`). **Mount it at `/etc/nanomq.conf`**: the
image's own path `/usr/local/etc/nanomq/nanomq.conf` is not read (the log says "using default config file:
/usr/local/bin/nanomq.conf ... not found" and the broker starts with built-in defaults, TCP only).

TLS: mount a throw-away `cert.pem`/`key.pem` at `/etc/certs` (never commit them; recipe in `docker/glauth/README.md`).

Run:

    docker run -d --name <id>-nanomq -v <repo>/docker/nanomq/nanomq.conf:/etc/nanomq.conf:ro -v <dir>:/etc/certs:ro \
      -p 127.0.0.1:<P>:1883 -p 127.0.0.1:<P+1>:8883 -p 127.0.0.1:<P+2>:8083 emqx/nanomq:0.25.7-full

Smoke (2026-12-02; client `eclipse-mosquitto:2.1.2-alpine` via `host.docker.internal`):

    mosquitto_sub -V mqttv311 and -V mqttv5 -t m5/pub; git: curl -sS -d hello-from-git mqtt://127.0.0.1:<P>/m5/pub
        -> both subscribers get "m5/pub hello-from-git", curl exit 0
    mosquitto_pub -V mqttv5 -t m5/ret -r -m retained-v5; curl -sS -m 5 mqtt://127.0.0.1:<P>/m5/ret (git and wsl)
        -> "\0 006 m5/ret retained-v5" (2-byte topic length + topic + payload), then exit 28 (curl keeps listening)
    wsl: curl -sS -d wsl-pub mqtt://127.0.0.1:<P>/m5/x -> 0
    mosquitto_sub --cafile /c/cert.pem --insecure -p <P+1>; git: curl -sS -k -d tls-git mqtts://127.0.0.1:<P+1>/m5/tls
        -> subscriber gets "m5/tls tls-git", exit 0
    git: curl -sS -k -m 4 mqtts://127.0.0.1:<P+1>/m5/tret (retained over TLS) -> topic + payload, 28
    git: curl -sS -d x mqtts://127.0.0.1:<P+1>/m5/tls (no -k) -> (60) SEC_E_UNTRUSTED_ROOT

Gotchas:
- **WSL curl 8.18 has no `mqtts`** (`(1) Protocol "mqtts" not supported`): Git for Windows curl 8.22 is the only
  host reference for mqtts.
- The WebSocket listener (8083) was not smoke-tested.
- Clear retained test messages afterwards: `mosquitto_pub -t <topic> -r -n`.

Re-confirmed 2026-12-04 (ports 39450-39452): both curls publish to MQTT 3.1.1 + 5 subscribers, retained read (exit 28 after), Git `-k` mqtts publish 0, without `-k` 60.
