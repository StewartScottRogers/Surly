# curlreview/nghttp2:1 (HTTP/2 servers with odd settings)

nghttp2 **1.71.0** (`nghttp2-server` = nghttpd, `nghttp2-proxy` = nghttpx, Debian packages `1.71.0-1`) on
`debian:sid-20261123-slim@sha256:221cb1673dc474811ff69c5d40750ad1c7043b45df553072709a58328b6a156e`. Real HTTP/2 peers
for flow control with tiny windows, small HPACK dynamic tables, response trailers, h2c prior knowledge, and a proxy
front end. A self-signed certificate (SAN `localhost`, `127.0.0.1`) and `/srv/1m.bin` (random, 1 MiB; its SHA-256 is
in the log) are made at every start; no key is in the image.

| Container port | What |
|---|---|
| 8441 | nghttpd TLS h2, stream and connection receive windows 2^4-1 = **15 bytes** (`WIN` env, default 4) |
| 8442 | nghttpd TLS h2, `SETTINGS_HEADER_TABLE_SIZE` 64 and encoder table 64 (`HPACK` env) |
| 8443 | nghttpd TLS h2, trailers `x-trailer-a: one`, `x-trailer-b: two` after every body |
| 8444 | nghttpd **h2c** (prior knowledge), tiny windows + small HPACK + trailer together |
| 8445 | nghttpx TLS h2 front end (tiny frontend windows, HPACK 64) -> nghttpd h2c on 8444 |

Every nghttpd port echoes the request body back for POST/PUT (`--echo-upload`). Files: `/hello.txt`, `/1m.bin`.

## Build and run

```
docker build -t curlreview/nghttp2:1 docker/nghttp2
docker run -d --name <id>-nghttp2 -p 127.0.0.1:<P>:8441 -p 127.0.0.1:<P+1>:8442 -p 127.0.0.1:<P+2>:8443 \
  -p 127.0.0.1:<P+3>:8444 -p 127.0.0.1:<P+4>:8445 curlreview/nghttp2:1
docker logs <id>-nghttp2     # 1m.bin sha256 and the "ready" line
```

Clean up with `docker rm -fv <id>-nghttp2`.

## Smoke results (2026-12-04, ports 39100-39104, WSL curl 8.18 with `-k`)

| Command | Result |
|---|---|
| `https://localhost:39100/hello.txt` | HTTP/2 200 |
| `-o d.bin https://localhost:39100/1m.bin` (15-byte windows are the server's receive side) | exit 0, SHA-256 matches the log |
| `--data-binary @up.bin` (200 KB random) to `:39100` | exit 0, echoed body SHA-256 equals the upload; **2.9 s** vs 0.007 s on `:39102` (window really tiny) |
| two URLs with 100-byte `X-A` / `X-B` headers on `:39101` | 200, 200 |
| `-v https://localhost:39102/hello.txt` | headers `trailer: x-trailer-a, x-trailer-b`, then trailers `x-trailer-a: one`, `x-trailer-b: two` |
| `--http2-prior-knowledge -i http://127.0.0.1:39103/hello.txt` | `HTTP/2 200`, `server: nghttpd nghttp2/1.71.0` |
| 1 MiB download and 200 KB echo upload via nghttpx `:39104` | HTTP/2 200, both hashes match |
| Git for Windows curl 8.22 `-k https://localhost:39102/hello.txt` | exit 52 (no HTTP/2; nghttpd speaks no HTTP/1.1) |

## Gotchas

- **Use WSL curl** (or a container curl) as the reference: Git for Windows curl has no HTTP/2 and gets exit 52.
- The window setting limits what the **server receives** (uploads); downloads are governed by the client's windows.
- The image has no `nghttp`/`h2load` client, so SETTINGS frames cannot be dumped inside it; the upload timing is the
  evidence that the tiny window is active.
