# quay.io/strimzi/kafka:1.3.1-0-kafka-4.3.0 with SASL OAUTHBEARER (Keycloak JWTs)

Kafka 4.3.0 (Strimzi image, strimzi-kafka-oauth 0.18.1 jars included) as a single KRaft node whose client listeners
accept only **SASL OAUTHBEARER with real JWTs** from the cached Keycloak (`quay.io/keycloak/keycloak:26.8.2`, realm
`curlreview` from `docker/keycloak/curlreview-realm.json`). For the port's `kafka` extended protocol OAuth path. No
build: the image runs `run.sh` with this folder mounted at `/cfg`.

Files: `server.properties` (broker config template), `client.properties` (console client template),
`run.sh` (fills in URLs, formats KRaft storage, starts Kafka).

| Listener | Port in container | Security | Advertised as |
|---|---|---|---|
| CLIENT | 9092 | SASL_PLAINTEXT / OAUTHBEARER | `localhost:9092` (tools inside the container) |
| EXTERNAL | 9094 | SASL_PLAINTEXT / OAUTHBEARER | `127.0.0.1:$EXTERNAL_PORT` (host clients, e.g. the port) |
| REPL / CONTROLLER | 9091 / 9093 | PLAINTEXT | internal only |

Validation: signature against Keycloak's JWKS (fetched over the docker network), `iss` must equal
`$KEYCLOAK_ISSUER_BASE/realms/curlreview`, audience not checked, user name from `azp`. OAuth client:
`curl-confidential` / `curl-secret` (client credentials).

Run (Git Bash, `MSYS_NO_PATHCONV=1`; `KW` = realm file as a Windows path, `DW` = this folder as a Windows path):

```
docker network create kafnet
docker run -d --name keycloak --network kafnet -p 127.0.0.1:<PK>:8080 \
  -e KC_BOOTSTRAP_ADMIN_USERNAME=admin -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin \
  -e KC_HOSTNAME=http://127.0.0.1:<PK> -e KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true \
  -v "$KW:/opt/keycloak/data/import/curlreview-realm.json:ro" quay.io/keycloak/keycloak:26.8.2 start-dev --import-realm
# wait for "Keycloak 26.8.2 ... started" (~25 s)
docker run -d --name kafka-oauth --network kafnet -p 127.0.0.1:<PX>:9094 -v "$DW:/cfg:ro" \
  -e KEYCLOAK_INTERNAL=http://keycloak:8080 -e KEYCLOAK_ISSUER_BASE=http://127.0.0.1:<PK> -e EXTERNAL_PORT=<PX> \
  quay.io/strimzi/kafka:1.3.1-0-kafka-4.3.0 bash /cfg/run.sh
# wait for "Kafka Server started" (~20 s)
```

Smoke (2026-12-02, all passed):

```
docker exec kafka-oauth bash -c 'export LOG_DIR=/tmp/kafka-app-logs
 printf "hello-oauth-1\nhello-oauth-2\n" | /opt/kafka/bin/kafka-console-producer.sh --bootstrap-server localhost:9092 \
   --topic oauth-smoke --command-config /tmp/client.properties
 /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server localhost:9092 --topic oauth-smoke --from-beginning \
   --max-messages 2 --command-config /tmp/client.properties'
#  hello-oauth-1 / hello-oauth-2 / Processed a total of 2 messages
```

- Host path (EXTERNAL listener, token from `http://127.0.0.1:<PK>`), from a client container with `--network host`
  and bootstrap `127.0.0.1:<PX>`: produced `from-host-listener` and consumed all 3 messages.
- Wrong client secret: the client's token request fails (`LoginException ... HTTP POST`), producer exits 1.
- Unsecured token (`unsecuredLoginStringClaim_sub="mallory"`, no Keycloak): broker rejects with
  `SaslAuthenticationException: Token validation failed: Failed to parse JWT.`
- A token for the port can be fetched with reference curl:
  `curl -u curl-confidential:curl-secret -d grant_type=client_credentials http://127.0.0.1:<PK>/realms/curlreview/protocol/openid-connect/token`
  (its `iss` is `http://127.0.0.1:<PK>/realms/curlreview`, which the broker accepts).

Gotchas:

- `KC_HOSTNAME` pins the token `iss` to the host-visible URL, so tokens fetched from the host and from inside the
  network are both valid. Without it, `iss` follows the URL used and the broker rejects one side.
- The broker also needs `unsecuredLoginStringClaim_sub` in each listener's JAAS config, or it dies at start with
  "No principal name in JWT claim: sub".
- `LOG_DIR` must be set (`run.sh` does it): `/opt/kafka/logs` does not exist, and the JVM fails on the GC log.
- `--producer.config`/`--consumer.config` are deprecated in 4.3: use `--command-config`.
- No TLS (SASL_SSL) and no SCRAM configured here; both are possible with this image. Storage is in `/tmp`, lost on
  restart (fresh cluster id each run).
