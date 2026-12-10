# apache/bifromq:4.0.1-incubating (Part B `mqtt5`)

Pulled image `apache/bifromq@sha256:4f1e0f617d7666e4c218e8dfc9de4ca36fd6cd674c372017b5ec75e6b9fdfe95` (Java,
Apache-2.0): a second MQTT 5 broker implementation, multi-tenant, MQTT 3.1/3.1.1/5 on 1883.

Out of the box BifroMQ **accepts any user and password** (dev fallback). `standalone.yml` here turns on the bundled
`DemoAuthProvider`, which asks a webhook: `POST <url>/auth` with MQTT3AuthData as protobuf JSON (`username`,
`password` base64) and expects `{"ok":{"tenantId":…,"userId":…}}` or `{"reject":{"code":"BadPass",…}}`;
`POST <url>/check` must answer `true`. `authhook.py` is that webhook; it accepts only `smoke` / `smokepw` (test values).
`mqtt5-smoke.py <host> <port> <user> <pass>` is the reference client (paho-mqtt 2.1.0, MQTTv5).

## Run (Git Bash; the webhook runs in a python container on the same network)

    docker network create <id>-net
    docker run -d --name <id>-hook --network <id>-net python:3.12.16-slim sleep 3600
    docker cp authhook.py <id>-hook:/authhook.py; docker exec -d <id>-hook python -I /authhook.py 8080
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-bifromq --network <id>-net -p 127.0.0.1:<P>:1883 \
      -e EXTRA_JVM_OPTS=-Dplugin.authprovider.url=http://<id>-hook:8080 \
      -v "$(cygpath -w $PWD/standalone.yml):/home/bifromq/conf/standalone.yml:ro" apache/bifromq:4.0.1-incubating

Wait ~30 s after start (see Gotchas). `docker exec <id>-bifromq grep DemoAuthProvider logs/info.log` must show
"DemoAuthProvider's webhook URL: …". Clean up: `docker rm -fv <id>-bifromq <id>-hook; docker network rm <id>-net`.

## Smoke results (2026-12-04)

`docker exec <id>-hook sh -c 'pip install -q paho-mqtt==2.1.0; python -I /mqtt5-smoke.py <id>-bifromq 1883 smoke smokepw'`:

| Check | Result |
|---|---|
| CONNECT v5 smoke/smokepw | CONNACK Success; properties ReceiveMaximum 200, TopicAliasMaximum 10, MaximumPacketSize 262144 |
| SUBSCRIBE `smoke/#` QoS 1, PUBLISH QoS 1 with UserProperty k=v, ContentType, MessageExpiryInterval 60 | PUBACK 0; message delivered with all three properties |
| retained PUBLISH, then a new client subscribes | retained message delivered with the retain flag set |
| CONNECT with a wrong password | **CONNACK 0x86 "Bad user name or password"** (webhook logged `reject`) |

Gotchas:
- In the first ~20-30 s after start, CONNECT gets CONNACK "Implementation specific error" with reason string
  "Inbox service call[exist] needs retry". Wait and retry.
- Without `-Dplugin.authprovider.url` the demo provider grants everything (log: "No webhook url specified").
- Topic alias maximum is 10 and maximum packet size 256 KiB by default; useful for the port's limits handling.
- No TLS or WebSocket listener configured (BifroMQ has both; add `tlsListener` / `wsListener` to the yml).
