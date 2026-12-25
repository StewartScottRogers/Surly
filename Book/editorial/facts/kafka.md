<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# kafka facts
Checked against: surl 1.0.0 (Surl 9ad60d80c), curl (Curl 7d167fa10a), 2026-11-20, windows (SASL re-probed; the rest carried from Surl 763754785 / Curl b9ca725077). Batch-09 sections (Curl.Api publish, AMQP 1.0, durable queues, STOMP worker, keys and the log) against Surl 9ad60d80c, Curl 7d167fa10a, 2026-11-21, windows.

## Listen URLs and readiness
`kafka://`, `kafkas://` (TLS, needs `--cert`/`--key`); TCP, `ready: port`. Every topic has one partition, 0.

## Server options that matter
- `--allow-anonymous` (loosens, warns): any client in, unchecked.
- `--user alice:s3cret`: an account. Mechanisms (`surl --aihelp kafka`, Surl's SCRAM ADR, new in 763754785): `kafka://` enables SCRAM-SHA-256 and SCRAM-SHA-512; `kafkas://` PLAIN as well; PLAIN over `kafka://` needs `--allow-plaintext-auth` (loosens, warns); `--auth` replaces the offer.
- With an `mqtt5://` listener in the same surl, Kafka `shop.orders` is MQTT `shop/orders`. Kafka to MQTT needs `--topic "shop/#;retain"` and `--mqtt5-disconnect-after-retained`, so curl's later subscriber gets the record and ends.

## Secure by default
- No login, no `--allow-anonymous`: connection closed, curl exit 56, `Connection disconnected`.
- `-u` over `kafka://` without `--allow-plaintext-auth`: curl logs in with SCRAM (Curl 7d167fa10a, BL-5600), produce and consume work. Wrong password: exit 67, `Kafka SASL SCRAM-SHA-512 authentication failed: Authentication failed` (512 when both are offered; `--auth SCRAM-SHA-256` gives 256).
- `--auth PLAIN` over `kafka://` without `--allow-plaintext-auth`: surl warns `--auth: accepted methods are plain` and offers nothing; curl exit 67 `SASL is not enabled on the Kafka listener, it offers no SASL mechanism`.
- With `--allow-plaintext-auth` (PLAIN offered too) curl picks PLAIN: wrong password exit 67, `Kafka SASL PLAIN authentication failed`.

## Client: curl
- `kafka://host:port/<topic>[/<partition>][?offset=N]`. `-d v` produces one record; no `-d` consumes from offset 0 (or N) to the end, each value and a newline, then exits 0 (no time limit needed).
- Broker errors exit 8 with `error N (NAME)`: 1 OFFSET_OUT_OF_RANGE (past the end; an offset equal to the count is empty, exit 0), 3 UNKNOWN_TOPIC_OR_PARTITION (partition 1), 17 INVALID_TOPIC_EXCEPTION (`a%20b`). No topic: exit 3, `No Kafka topic found`.
- SASL PLAIN, SCRAM-SHA-256, SCRAM-SHA-512; prefers PLAIN when offered, else SCRAM-SHA-512. `--cacert` for kafkas; untrusted: exit 60.

## Offsets and replay (kafka-replay-a-topic-from-an-offset)
- Offsets are 0-based record counts; `?offset=N` after the topic (and after `/0`). N equal to the count: empty, exit 0; N past it, also on an empty topic: exit 8 `error 1 (OFFSET_OUT_OF_RANGE) for topic orders partition 0`. `?offset=abc` or `-1`: exit 3 `Kafka URL query is offset=<number>`. A `-d` produce ignores the query. The log is in memory: after a surl restart it is empty.

## MCP
surl-mcp `start_server(listen_urls ["kafka://127.0.0.1:0"], arguments ["--allow-anonymous"])`; `publish_message(server_id, topic, payload)` appends a record; `read_log(server_id, topic, from_offset, limit)` answers `{records:[{offset,timestamp,text}], next_offset, has_more}`, and an offset past the end is a tool error `Offset 9 is outside the log, which holds 0 to 5.`. curl-mcp `curl(args ["-sS","-d","d",url+"orders"])` produces; an error exit is a tool error (`isError` true) with `exitCode` 8 or 3.

## C#
- `SurlServerOptions { ListenUrls = { "kafka://127.0.0.1:0" }, AllowAnonymous = true }`; `server.Messages.PublishAsync(topic, bytes)` appends; `ReadLogAsync(topic, fromOffset: n, cancellationToken: ...)` returns `SurlLogPage` (`Records` with `Offset`, `Payload`; `NextOffset`), `SurlReadRefusedException` past the end.
- Curl.Api 0.2.0: `GET kafka://.../orders?offset=3` consumes (lines of values). A `POST`/`PUT` body does NOT produce (status 0, no error, no record): produce with `server.Messages.PublishAsync`. Errors: `CurlException` 8 `WeirdServerReply` (broker error 1), 3 `UrlMalformat` (bad offset).

## Gotchas
- Records stay after a consume: a log, not a queue.

## Recipes
kafka-produce-and-consume, kafka-replay-a-topic-from-an-offset (and twins)

- Libcurl answers `UnsupportedProtocol` for this scheme by design: Libcurl mirrors upstream libcurl's protocol set, and extensions never change Libcurl or `curl -V`. Use Curl.Api or the console (Curl session, 2026-11-20).

## Logging in over TLS (kafka-log-in-over-tls and twins; Surl 9ad60d80c / Curl 7d167fa10a, 2026-11-21, windows)
- curl cannot be made to insist on PLAIN (`--login-options AUTH=PLAIN`, `--sasl-ir` change nothing): it takes PLAIN where offered (kafkas://, or kafka:// with `--allow-plaintext-auth`), else SCRAM-SHA-512. The mechanism is named in the refusal: `Kafka SASL PLAIN authentication failed`, `Kafka SASL SCRAM-SHA-512 authentication failed` (kafka:// default), `SCRAM-SHA-256` with `--auth SCRAM-SHA-256`; Curl.Api messages end `: Authentication failed`. `--auth PLAIN` over kafka://: exit 67 `SASL is not enabled on the Kafka listener, it offers no SASL mechanism`.
- kafkas:// no login: exit 56 (Curl.Api `RecvError` `Connection disconnected`); untrusted certificate: 60 (message is the TLS library's: print only the code).
- Surl.Api: `AuthenticationMethods = ["SCRAM-SHA-256"]` (`IList<string>`, `--auth`), `AllowPlaintextAuthentication`, `CertificateFile`/`KeyFile`; Curl.Api `Authentication` on a GET consumes after login. surl-mcp: `--user`, `--cert`, `--auth X` in `arguments`; curl-mcp `curl -sS -u alice:s3cret -d first kafkas://.../orders`; `read_log` then answers the record. RFC 4616 is not in the bibliography.

## Keys and the log (batch-09, `kafka-read-a-topic-log-after-a-test`, `kafka-check-a-consumer-saw-every-record`)
- No producer here sets a record key: `curl -d` has no key option (`?key=` is refused, exit 3 `Kafka URL query is offset=<number>`),
  and `PublishAsync` / `publish_message` take none. Every `SurlLogRecord.Key` has no value. A recipe that claims keys says so.
- `ReadLogAsync(topic, fromOffset, limit 1..1000, ct)`: a `SurlLogPage` (`Records` with `Offset`, `Timestamp`, `Key`, `Payload`;
  `NextOffset`; `HasMore`). Past the end: `SurlReadRefusedException` `Offset 9 is outside the log, which holds 0 to 4.` A topic nobody
  wrote to: `SurlNotFoundException` `No log for topic refunds.` Reads take nothing; Curl.Api `GET ...orders?offset=2` afterwards
  still sees the records.
- MCP `read_log(server_id, topic, from_offset, limit)`: `{records:[{offset, timestamp, text}], next_offset, has_more}`; a refused read
  is a tool error with the same text. A Kafka produce (curl `-d` or `publish_message`) is acknowledged before it returns, so the log
  holds the record at once and no wait is needed.


## Reading the log from an agent (kafka-read-a-topic-log-from-an-agent; Surl 5da5b3eaf / Curl c84035f797, 2026-11-22, windows)
- `--allow-anonymous` broker; `curl -s -S --max-time 20 -d order-1001:placed kafka://h:p/orders` x4 then `read_log`: offsets 0 to 3, `next_offset` 4, `has_more` false; `from_offset 2` gives 2 and 3; `limit 2` gives `next_offset 2`, `has_more` true. `curl ...orders?offset=2` afterwards still prints `order-1001:packed` and `order-1001:shipped`. Past the end: tool error `Offset 9 is outside the log, which holds 0 to 4.`; a topic nobody wrote to (or a broker with no `--allow-anonymous`, where the producer's curl exit is 56 `Connection disconnected`): `No log for topic refunds.` / `... orders.`

## Kafka over MQTT and the bus names (kafka-read-records-over-mqtt and twins; Surl v0.1.5 d64faa4bb / Curl 2145a49eae, 2026-11-24, windows)
- CHANGED: Curl.Api 0.2.0 on this build DOES produce: `POST kafka://.../shop.orders` with a `CurlContent` body appends one record (status 0, empty body), read at once by a consumer and by `ReadLogAsync`. No login and no `AllowAnonymous`: `CurlException` 56 `RecvError` `Connection disconnected`.
- The bus names topics the MQTT way even with no MQTT listener: a Kafka produce to `shop.orders` is bus topic `shop/orders`. `ReadLogAsync("shop/orders")` / `read_log(topic: "shop/orders")` hold it; `ReadLogAsync("shop.orders")` throws `SurlNotFoundException` `No log for topic shop.orders.` (`read_log` tool error, same text). `PublishAsync("shop.orders", ...)` writes a different topic that a Kafka consumer of `shop.orders` never sees; `PublishAsync("shop/orders")` / `publish_message(topic: "shop/orders")` is appended to the Kafka log of `shop.orders`. By design (Surl ADR-0100 3.2, ADR-0105).
- With `--topic "shop/#;retain"` a Kafka record is kept as the retained message of `shop/orders` (`read_retained_message` says `qos` 1). `kafka://h:p/shop/orders` is refused by curl before connecting: exit 3 `Kafka partition in the URL is not a number`. An mqtt5 publish to `shop/orders` is appended to Kafka `shop.orders` (read with `?offset=N`).

## Token logins and compressed batches (Surl v0.4.0-preview.32 / Curl v0.4.0-preview.31, 2026-12-24, windows)
- surl's Kafka does NOT offer SASL OAUTHBEARER (Surl ADR-0105: "GSSAPI and OAUTHBEARER are not offered"). `curl --oauth2-bearer tok-1` (no `-u`) against `--user :tok-1`: exit 67 `Kafka broker does not enable SASL OAUTHBEARER for --oauth2-bearer, it enables: PLAIN, SCRAM-SHA-256, SCRAM-SHA-512` on kafkas (SCRAM only on kafka), the same with a wrong token, `--allow-plaintext-auth` or `--allow-anonymous`; with `--auth oauthbearer` exit 67 `SASL is not enabled on the Kafka listener, it offers no SASL mechanism for --oauth2-bearer`. With `-u alice --oauth2-bearer`, curl uses the password mechanism.
- `--kafka-fetch-compression gzip|snappy|lz4|zstd` (default none; another word exit 2 `option --kafka-fetch-compression: is badly used here`); no `SurlServerOptions` property, use `AdditionalArguments`. curl and Curl.Api read all four. Proof in `--trace`: gzip `1f 8b 08`, snappy `82 53 4e 41 50 50 59 00`, lz4 `04 22 4d 18`, zstd `28 b5 2f fd`. Several records come in one batch. Curl.Api does produce with a `POST` body.
