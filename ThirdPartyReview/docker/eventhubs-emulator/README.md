# mcr.microsoft.com/azure-messaging/eventhubs-emulator:2.2.1 (Part B `kafka`)

Pulled image `mcr.microsoft.com/azure-messaging/eventhubs-emulator@sha256:be413f0d59541621879e6d197d73f64f3b3ac5fa45861641fdc1430252b8b44b`
(.NET, Microsoft). A third Kafka wire implementation (beside Apache Kafka and the earlier one), Kafka on 9092 with
**SASL PLAIN required** (user `$ConnectionString`, password = an Event Hubs connection string), AMQP 1.0 on 5672.
It needs **Azurite** for blob and table metadata: `mcr.microsoft.com/azure-storage/azurite:3.38.0`
(`…@sha256:c26024d62bf4a5b88a40968afd217234c00e1fc9a4790dc6105d1ca7979f6eec`).

**EULA:** the emulator refuses to start unless `ACCEPT_EULA=Y` is set. Setting it accepts Microsoft's emulator licence
(https://github.com/Azure/azure-event-hubs-emulator-installer/blob/main/EMULATOR_EULA.txt); the user running the
review is the one accepting it.

`Config.json` here: namespace `emulatorNs1`, event hub (Kafka topic) `eh1` with 2 partitions, consumer group `cg1`
(plus `$default`). `kafka-smoke.py <bootstrap> [connection-string]` is the reference client (confluent-kafka 2.12.0 =
librdkafka).

## Run

    docker network create <id>-net
    docker run -d --name <id>-azurite --network <id>-net mcr.microsoft.com/azure-storage/azurite:3.38.0
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-eh --network <id>-net -p 127.0.0.1:<P>:9092 -p 127.0.0.1:<P+1>:5672 \
      -e BLOB_SERVER=<id>-azurite -e METADATA_SERVER=<id>-azurite -e ACCEPT_EULA=Y \
      -v "$(cygpath -w $PWD/Config.json):/Eventhubs_Emulator/ConfigFiles/Config.json:ro" \
      mcr.microsoft.com/azure-messaging/eventhubs-emulator:2.2.1

Ready in ~10 s ("Emulator Service is Successfully Up!"). Connection string (a published test value):
`Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;`
Clean up: `docker rm -fv <id>-eh <id>-azurite; docker network rm <id>-net`.

The broker advertises **`localhost:9092`**: a client must reach it as `localhost:9092`, i.e. from the host with the
port published as 9092, or from a container sharing its network (`--network container:<id>-eh`, used below). With
another host port, map it (the port under test would need `--connect-to`-style help; librdkafka has none).

## Smoke results (2026-12-04), client in `python:3.12.16-slim --network container:<id>-eh`

| Check | Result |
|---|---|
| metadata with the connection string | broker 0 `localhost:9092`, topic `eh1` |
| produce 3 records (key, value, header `h=v`) | 3 delivery reports ok (partition 1, same key hash) |
| consume group `cg1` from earliest | 3 records back with keys and the `h` header |
| SASL password `garbage` | **SASL authentication error** "The Service Bus connection string is not of the expected format" |
| no SASL at all | connection reset, nothing delivered |
| well-formed connection string with **wrong** `SharedAccessKey` | **accepted, delivered**: the emulator does not check the key |
| produce to an unknown topic | times out (no auto-create) |

Limits: the key itself is not verified (only the connection-string format), so "wrong key -> refused" cannot be
tested here; use Apache Kafka with SASL/SCRAM for that. No TLS (real Event Hubs is SASL_SSL on 9093). Only entities in
`Config.json` exist. From another network, reaching the advertised `localhost:9092` was refused.
