# Redis-family second implementations (Part B `redis` / `rediss`)

Pulled images, no build. Smoke 2026-12-02 with `redis-cli` 8.8.4 (from `redis:8.8.4-alpine`) on a user network.

| Image | Port | Server reports |
|---|---|---|
| `valkey/valkey:9.2.0-alpine` | 6379 | `valkey_version:9.2.0` (`redis_version:7.2.4`) |
| `redis:8.8.4-alpine` | 6379 | `redis_version:8.8.4` |
| `ghcr.io/dragonflydb/dragonfly:v2.1.0` (BSL 1.1) | 6379 | `dragonfly_version:df-v2.1` |
| `ghcr.io/microsoft/garnet:2.2.14` | 6379 | `garnet_version:2.2.14` |
| `apache/kvrocks:2.17.0` | **6666** | `kvrocks_version:2.17.0` |

Run (password is a test value; Garnet has no `--requirepass`, run it without auth):

    docker run -d --name <id>-valkey  -p 127.0.0.1:<P>:6379 valkey/valkey:9.2.0-alpine valkey-server --requirepass smokepw
    docker run -d --name <id>-redis8  -p 127.0.0.1:<P>:6379 redis:8.8.4-alpine redis-server --requirepass smokepw
    docker run -d --name <id>-dfly    -p 127.0.0.1:<P>:6379 ghcr.io/dragonflydb/dragonfly:v2.1.0 --requirepass smokepw
    docker run -d --name <id>-kvrocks -p 127.0.0.1:<P>:6666 apache/kvrocks:2.17.0 --requirepass smokepw
    docker run -d --name <id>-garnet  -p 127.0.0.1:<P>:6379 ghcr.io/microsoft/garnet:2.2.14

Smoke (`resp-smoke.sh`, all five): no auth -> `NOAUTH`; wrong password -> `WRONGPASS` (kvrocks: `ERR Invalid password`);
SET/GET; `HELLO 3` returns a map (`%7`, kvrocks `%6`, garnet `%8`); RESP3 raw types on the wire: HGETALL `%2`,
SMEMBERS `~2`, ZSCORE `,1.5`, missing key `_`; unknown command `ERR unknown command` (quote style differs:
`'X'` vs `` `X` ``, with or without "with args beginning with:").

## Garnet TLS (`rediss`)

Garnet wants a PKCS#12 file. Generate it at start time into a named volume (never commit it):

    docker volume create <id>-garnetcert
    docker run --rm -v <id>-garnetcert:/c --entrypoint sh redis:8.8.4-alpine -c 'apk add -q openssl; cd /c &&
      openssl req -x509 -newkey rsa:2048 -nodes -keyout k.pem -out cert.pem -days 2 -subj /CN=localhost
        -addext subjectAltName=DNS:localhost,IP:127.0.0.1 &&
      openssl pkcs12 -export -out garnet.pfx -inkey k.pem -in cert.pem -passout pass:smoketest && chmod 644 *'
    docker run -d --name <id>-garnet-tls -v <id>-garnetcert:/c:ro -p 127.0.0.1:<P>:6379 ghcr.io/microsoft/garnet:2.2.14 \
      --tls --cert-file-name /c/garnet.pfx --cert-password smoketest --client-certificate-required false

Smoke: `redis-cli --tls --cacert /c/cert.pem PING` -> `PONG`; `HELLO 3` over TLS -> proto 3; no `--cacert` ->
`certificate verify failed`; plain-text client -> connection closed. Remove the volume by name afterwards.

## Garnet cluster (MOVED / ASK)

Two nodes with `--cluster` on one network (no published ports needed), then `cluster-smoke.sh`:
`ADDSLOTSRANGE 0 8191` / `8192 16383`, `CLUSTER MEET <ip2> 6379` -> `cluster_state:ok`.
`SET foo` on node 1 -> `MOVED 12182 <ip2>:6379`; `redis-cli -c` follows it. `SETSLOT 5061 MIGRATING/IMPORTING`, then
`GET bar` on node 1 -> `ASK 5061 <ip2>:6379`; node 2 without `ASKING` -> `MOVED 5061 <ip1>:6379`.

Gotchas:
- Garnet's `--client-certificate-required` defaults to **true**: without `false`, a client with no certificate is
  dropped right after the handshake ("Server closed the connection").
- MOVED/ASK carry container IPs, so the redirected client must run on the Docker network (or use
  `--connect-to`-style mapping). Garnet's `ASKING` + `GET` sent inline through `nc` returned nothing; use RESP arrays.
- Garnet accepts inline `PING` but not every inline command; send RESP arrays in raw tests.
- Dragonfly is BSL 1.1 (testing use is fine). kvrocks listens on 6666.

Re-checked 2026-12-04: `resp-smoke.sh` on all five (container names edited to the run's prefix): NOAUTH / WRONGPASS (kvrocks `ERR Invalid password`), SET/GET, RESP3 map/set/double/null, unknown command; unchanged.
