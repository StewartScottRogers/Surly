# curlreview/ohttp-gateway:1

Oblivious HTTP gateway (RFC 9458) with RFC 9540 key discovery, from `worldcoin/oblivious-gateway-rs` v0.3.1
(`d7bfe79`, BSD-3-Clause), plus `ohttp-client` from `martinthomson/ohttp` v0.8.0 (`84f59d0`) as an independent
client. Builder: the upstream-pinned `rust:1.99.0-slim-bookworm@sha256:2c3a22f0...`; runtime `debian:bookworm-slim`
(the upstream image is distroless, which has no shell for the seed step). For the port's `--ohttp-relay` /
`--ohttp-keys` options.

- Port: 8080 (plain HTTP). `POST /gateway` (`message/ohttp-req`), `GET /ohttp-keys` (`application/ohttp-keys`),
  `GET /health`. Metrics are off.
- Keys: one generation, X25519 key id 128 and X-Wing key id 64, both derived from `OBLIVIOUS_GATEWAY_SEED`. If the
  env var is unset, `entrypoint.sh` makes a random one, so keys change on every start. Never commit a seed.
- Targets: `--allow-any-target` by default (any authority in the inner request). `-e ALLOWED_ONLY=1` restricts to
  `target` / `target:80` (`gateway.toml`).
- Any first argument other than `gateway` runs instead, e.g. `ohttp-client URL KEYS_HEX < request.txt`.

Build: `docker build -t curlreview/ohttp-gateway:1 .` (several minutes: two Rust builds)

## Smoke (Git Bash)

```
export MSYS_NO_PATHCONV=1
docker network create h4-ohttp
docker run -d --name h4-ohttp-target --network h4-ohttp --network-alias target caddy:2.11.9-alpine \
  caddy respond --listen :80 --body "hello from the OHTTP target"
docker run -d --name h4-ohttp-gw --network h4-ohttp --network-alias gateway -p 127.0.0.1:39650:8080 curlreview/ohttp-gateway:1
unset MSYS_NO_PATHCONV; C="/c/Program Files/Git/ucrt64/bin/curl.exe"
"$C" -sS -D - -o keys.bin http://127.0.0.1:39650/ohttp-keys
printf 'GET http://target/hello HTTP/1.1\r\nHost: target\r\n\r\n' > req.txt
docker run --rm --network h4-ohttp -i curlreview/ohttp-gateway:1 ohttp-client http://gateway:8080/gateway $(xxd -p -c 2000 keys.bin) < req.txt
# X25519 only: the first length-prefixed entry
docker run --rm --network h4-ohttp -i curlreview/ohttp-gateway:1 ohttp-client http://gateway:8080/gateway $(xxd -p -c 2000 keys.bin | cut -c1-86) < req.txt
"$C" -sS -o /dev/null -w "%{http_code}\n" -H "content-type: message/ohttp-req" --data-binary garbage http://127.0.0.1:39650/gateway
```

Result (2026-12-02):

- `/ohttp-keys`: `200`, `content-type: application/ohttp-keys`, `cache-control: max-age=92198, private`, 1270 bytes:
  a 41-byte X25519 config (`0029 80 0020 ...`) then the X-Wing config (key id `0x40`, KEM `0x647a`).
- Full key list: ohttp-client picks X-Wing (`Request: 40647a...`); decapsulated reply `HTTP/1.1 200`,
  `server: Caddy`, body `hello from the OHTTP target`.
- X25519 entry only: `Request: 800020...`, same 200 and body.
- Garbage body -> `400`; no `content-type` -> `400`; `/health` -> `ok`.

Clean-up: `docker rm -fv h4-ohttp-gw h4-ohttp-target; docker network rm h4-ohttp`.

## Gotchas and limits

- `ohttp-client` takes the whole `application/ohttp-keys` list as hex (`from_encoded_config_list`), not a bare
  KeyConfig: a bare config fails with `Error: Truncated` / `Missing(13)`.
- The inner request must be CRLF text and absolute-form (`GET http://target/...`). With origin-form plus `Host`,
  the scheme defaults to https and the gateway answers an inner `500 target request failed` (outer status still 200,
  as the upstream README warns).
- `ohttp` v0.8.0 has no `Cargo.lock`, so the client's crate dependencies resolve at build time. The gateway is
  `--locked`.
- No OHTTP relay is included: the port's `--ohttp-relay` can point straight at `/gateway` (no privacy, same wire
  format), or a relay image is needed.
- In Git Bash with `MSYS_NO_PATHCONV=1` exported, Git for Windows curl's `-o /dev/null` fails with exit 23.
