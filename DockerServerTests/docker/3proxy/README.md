# 3proxy/3proxy:0.9.9.4 (HTTP and SOCKS proxy with password auth)

Pulled image `3proxy/3proxy@sha256:3594ce8558f7f075277f2b47f5daf3ea73530e1d880a11cdfdc564ce38859d20` (no shell in the
image). `3proxy.cfg` here is mounted over `/etc/3proxy/3proxy.cfg`:

| Container port | What |
|---|---|
| 3128 | HTTP proxy (plain and CONNECT), `auth strong`: user `alice`, password `test123` (test-only) |
| 1080 | SOCKS4/4a/5 with the same user (SOCKS5 username/password; SOCKS4 has no password, so it is refused) |
| 3129 | open HTTP proxy, no auth |

## Run

```
docker network create <id>-net
docker run -d --name <id>-echo --network <id>-net --network-alias echo mendhak/http-https-echo:43   # any target
MSYS_NO_PATHCONV=1 docker run -d --name <id>-3proxy --network <id>-net \
  -v "$(pwd -W)/docker/3proxy/3proxy.cfg:/etc/3proxy/3proxy.cfg:ro" \
  -p 127.0.0.1:<P>:3128 -p 127.0.0.1:<P+1>:1080 -p 127.0.0.1:<P+2>:3129 3proxy/3proxy:0.9.9.4
```

Targets are named as the proxy sees them (`http://echo:8080/`). Clean up with
`docker rm -fv <id>-3proxy <id>-echo; docker network rm <id>-net`.

## Smoke results (2026-12-04, ports 39150-39152)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `-x http://alice:test123@127.0.0.1:39150 http://echo:8080/a` | 200 |
| WSL curl 8.18 | same with password `bad` / with no credentials | 407 / 407 |
| WSL curl 8.18 | `-x http://127.0.0.1:39152 http://echo:8080/a` (open port) | 200 |
| WSL curl 8.18 | `-k -x http://alice:test123@127.0.0.1:39150 https://echo:8443/a` (CONNECT) | 200 |
| WSL curl 8.18 | `-x socks5h://alice:test123@127.0.0.1:39151 http://echo:8080/a` | 200 |
| WSL curl 8.18 | `socks5h://alice:bad@...` / `socks5h://` with no credentials | exit 97 / exit 97 |
| WSL curl 8.18 | `-x socks4a://alice@127.0.0.1:39151 ...` | exit 97 (no password in SOCKS4) |
| Git for Windows 8.22 | HTTP proxy with `alice:test123` / `alice:x`; `socks5h://alice:test123@` | 200 / 407 / 200 |

## Gotchas

- 3proxy logs to stdout (`docker logs`), one line per request with user and target.
- Only Basic proxy auth is offered (no Digest/NTLM); use a different proxy for those.
