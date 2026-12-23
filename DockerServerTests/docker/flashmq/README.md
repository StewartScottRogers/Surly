# FlashMQ — `privatecoder/flashmq:v1.27.4` (pulled, config only)

Pulled image (🟢, `privatecoder/flashmq@sha256:65a8c504ecb9da4682a75e4e85c8f012da942ce2791dd6b3a7687880362a31ab`,
FlashMQ 1.27.4, 22.9 MB): a **third MQTT 3.1.1 / 5 broker** (C++, besides mosquitto and NanoMQ) for `mqtt://` in
Part A, with a real password check. The image is distroless: no shell (`--entrypoint sh` fails), only `/bin/flashmq`.
Default config path `/etc/flashmq/flashmq.conf`; runs as user `flashmq`.

`flashmq.conf`: `allow_anonymous true` (the image's built-in default refuses anonymous clients with CONNACK 5),
TCP 1883, log to stdout, and `mosquitto_password_file /etc/flashmq/passwd`. With that file mounted, a known user with a
wrong password is refused; clients without a user name stay allowed.

Password file (mosquitto format; make it at run time in a scratch dir, never commit it; `alicepw` is a test value):

    MSYS_NO_PATHCONV=1 docker run --rm -v "<dir>:/w" --entrypoint sh eclipse-mosquitto:2.1.2-alpine \
      -c 'mosquitto_passwd -c -b /w/passwd alice alicepw && chmod 644 /w/passwd'

FlashMQ reads mosquitto 2.1's default `$7$` (PBKDF2-SHA512) hashes.

Run (Git Bash):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-flashmq \
      -v "<path to Surly>\DockerServerTests\docker\flashmq\flashmq.conf:/etc/flashmq/flashmq.conf:ro" \
      -v "<dir>\passwd:/etc/flashmq/passwd:ro" -p 127.0.0.1:<P>:1883 privatecoder/flashmq:v1.27.4

Ready in under a second ("Creating IPv4 non-SSL TCP listener on [0.0.0.0]:1883").

Smoke (2026-12-04, port 39460; subscribers `mosquitto_sub -V mqttv311` and `-V mqttv5` from
`eclipse-mosquitto:2.1.2-alpine` via `host.docker.internal`):

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `curl -sS -d hello-from-git mqtt://127.0.0.1:<P>/t/pub` | exit 0; both subscribers get `t/pub hello-from-git` |
| WSL curl 8.18 | `curl -sS -d hello-from-wsl mqtt://127.0.0.1:<P>/t/pub` | exit 0; both subscribers get it |
| both curls | same two commands with `-u alice:alicepw` | exit 0, delivered |
| mosquitto_pub | `-V mqttv5 -t t/ret -r -m retained-v5`, then `curl -sS -m 4 mqtt://127.0.0.1:<P>/t/ret` (both curls) | `\0 005 t/ret retained-v5` (2-byte topic length + topic + payload), then exit 28 (curl keeps listening) |
| both curls | `curl -sS -u alice:bad -d x mqtt://127.0.0.1:<P>/t/a` | `(8) Expected 0000 but got 0005` |
| mosquitto_pub | `-u alice -P bad` | `Connection Refused: not authorised`, exit 5 |

Gotchas:
- FlashMQ refuses a wrong password with CONNACK **5** (not authorised), where RabbitMQ answers **4** (bad user name or
  password). Both curls report it as exit 8.
- Without the `passwd` mount, remove the `mosquitto_password_file` line, or FlashMQ logs an error for the missing file.
- No TLS listener configured (add a `listen { protocol mqtt port 8883 fullchain … privkey … }` block with run-time
  certificates). WSL curl 8.18 has no `mqtts` anyway.
- Clear retained test messages afterwards: `mosquitto_pub -t <topic> -r -n`, or `docker rm -fv` (no persistence
  configured).
