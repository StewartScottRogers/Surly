# traefik:v3.8.0 + traefik/whoami:v1.12.0

A second implementation of response compression (zstd / br / gzip with server preference), a PROXY protocol
entrypoint, and HTTP/3. Traefik uses the **file provider** (`traefik.yml` + `dynamic.yml`); no Docker socket.
`whoami` echoes the request it received (headers, `X-Forwarded-For`, `X-Real-Ip`), and `/data?size=N` returns N bytes.

| Container port | Entry point |
|---|---|
| 80/tcp | `web`: plain HTTP/1.1 |
| 81/tcp | `pp`: PROXY protocol v1/v2 accepted from any source (`trustedIPs` 0.0.0.0/0, ::/0) |
| 443/tcp + 443/udp | `websecure`: TLS (Traefik's self-signed default certificate) and HTTP/3 |

Paths: `/...` goes to whoami unchanged; `/c/...` goes through the `compress` middleware (encodings
`["zstd", "br", "gzip"]`, `minResponseBodyBytes: 1`) and has `/c` stripped, e.g. `/c/data?size=5000`.

## Run

```
docker network create <net>
docker run -d --name whoami --network <net> --network-alias whoami traefik/whoami:v1.12.0
MSYS_NO_PATHCONV=1 docker run -d --name traefik --network <net> --network-alias traefik \
  -p 127.0.0.1:<P>:80 -p 127.0.0.1:<P+1>:81 -p 127.0.0.1:<P+2>:443 -p 127.0.0.1:<P+2>:443/udp \
  -v "<repo>/docker/traefik/traefik.yml:/etc/traefik/traefik.yml:ro" \
  -v "<repo>/docker/traefik/dynamic.yml:/etc/traefik/dynamic.yml:ro" traefik:v3.8.0
```

Clean up with `docker rm -fv traefik whoami` and `docker network rm <net>`.

## Smoke results (2026-12-02, ports 39010-39012)

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `-H "Accept-Encoding: zstd" http://127.0.0.1:39010/c/data?size=5000` (also `br`, `gzip`) | `Content-Encoding: zstd` / `br` / `gzip` |
| Git for Windows curl 8.22 | `-H "Accept-Encoding: gzip, br, zstd"` | `zstd` (server preference wins on equal q) |
| Git for Windows curl 8.22 | `-H "Accept-Encoding: gzip;q=1, br;q=0.5"` | `gzip` (q-values respected) |
| WSL curl 8.18 | `--compressed http://127.0.0.1:39010/c/data?size=5000` | 200, decoded body 5000 bytes |
| Git for Windows curl 8.22 | `--haproxy-protocol http://127.0.0.1:39011/` | `X-Forwarded-For: 127.0.0.1` |
| Git for Windows curl 8.22 | `--haproxy-clientip 203.0.113.7 http://127.0.0.1:39011/` | `X-Forwarded-For: 203.0.113.7`, `X-Real-Ip: 203.0.113.7` |
| WSL curl 8.18 | `--haproxy-clientip 2001:db8::7 http://127.0.0.1:39011/` | connection closed, no reply (curl writes `PROXY TCP6 2001:db8::7 127.0.0.1 ...`, mixed families; Traefik rejects it) |
| byo-curl 8.23 (in network) | `-k --http3-only https://traefik/` | HTTP/3 200 |
| byo-curl 8.23 (in network) | `-k --http3-only -H 'Accept-Encoding: br' https://traefik/c/data?size=5000` | HTTP/3, `content-encoding: br` |
| byo-curl 8.23 (no network) | `-k --http3-only https://host.docker.internal:39012/` | HTTP/3 200 through the host-published UDP port |

## Gotchas

- **The PROXY header is optional on `pp`**: a request without one still gets 200 (Traefik's proxyproto listener
  only parses a header when present). It cannot test "server requires a PROXY header"; HAProxy `accept-proxy` can.
- An IPv6 `--haproxy-clientip` to an IPv4 destination makes curl write a mixed-family line, which Traefik drops.
  Compare the port's behaviour against WSL curl's, not against a 200.
- The default certificate is self-signed (`TRAEFIK DEFAULT CERT`): use `-k`, or `--insecure` for the port.
- Startup logs an `aliasHeadersStrategy` warning; harmless here.
