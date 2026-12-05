# bykva/dante:1.4.4-trixie (SOCKS5 server, username/password)

Pulled image `bykva/dante@sha256:cdd0dbc79bab2bc222e254e2aa5fb33cd54dd2a39495d573c917d4001f05015b` (Dante 1.4.4 on
Debian trixie). A second, independent SOCKS5 implementation next to 3proxy. `danted.conf` here: port 1080,
**username/password only** (RFC 1929, system user `alice` / `test123`, test-only); a client offering only
"no authentication" is refused.

**The image's own `/init` does not work**: it starts `/usr/sbin/danted` with `/etc/danted-rw/danted.conf`, but the
binary is `/usr/local/sbin/danted` and that config does not exist. Override the entrypoint (below).

**GSSAPI is untested**: this Dante build has no GSSAPI (`danted -vv` lists none; the binary links no krb5/gssapi
library), so `curlreview/krb5-kdc:1` cannot be used with it. A GSSAPI SOCKS5 test needs a Dante built with
`--with-gssapi`.

## Run

```
docker network create <id>-net
docker run -d --name <id>-echo --network <id>-net --network-alias echo mendhak/http-https-echo:43   # any target
MSYS_NO_PATHCONV=1 docker run -d --name <id>-dante --network <id>-net \
  -v "$(pwd -W)/docker/dante/danted.conf:/etc/danted.conf:ro" -p 127.0.0.1:<P>:1080 \
  --entrypoint sh bykva/dante:1.4.4-trixie \
  -c 'useradd -M -s /usr/sbin/nologin alice && echo alice:test123 | chpasswd && exec /usr/local/sbin/danted -f /etc/danted.conf'
```

Clean up with `docker rm -fv <id>-dante <id>-echo; docker network rm <id>-net`.

## Smoke results (2026-12-04, port 39160)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `-x socks5h://alice:test123@127.0.0.1:39160 http://echo:8080/a` | 200; log `pass(1): tcp/connect [: username%alice@...` |
| WSL curl 8.18 | `-k -x socks5h://alice:test123@... https://echo:8443/a` | 200 |
| WSL curl 8.18 | password `bad` / no credentials | exit 97 / exit 97 |
| Git for Windows 8.22 | `socks5h://alice:test123@` / `alice:no@` | 200 / exit 97 |

## Gotchas

- Dante's config parser needs rule blocks on several lines; `client pass { from: ... to: ... }` on one line is a
  syntax error at start.
- Only `connect` is allowed; UDP associate and bind are not configured.
