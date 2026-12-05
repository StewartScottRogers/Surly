# i81b4u/byo-curl:8.23.0-2026120101

A prebuilt curl client image (one-person project; pin the dated tag, digest
`sha256:cfbea7179cb9fbc49a8bb4e3be39b64057af396b31f0501bd0090da825fe39cf`). It is the only reference client here
with **HTTP/3 and ECH** together. Entrypoint is `/opt/byo-curl/bin/curl`, so arguments go straight to curl.

`curl -V`: `curl 8.23.0-i81b4u (x86_64-pc-linux-musl) libcurl/8.23.0-i81b4u OpenSSL/4.1.1 ... nghttp2/1.71.0
ngtcp2/1.26.0 nghttp3/1.19.0 ...`; Features include `ECH HTTP2 HTTP3 HTTPSRR`. Image 123 MB.

```
# on a server's Docker network:
docker run --rm --network <net> i81b4u/byo-curl:8.23.0-2026120101 -sk --http3-only https://<alias>/
# against a port published on the host (publish UDP too):
docker run --rm i81b4u/byo-curl:8.23.0-2026120101 -sk --http3-only https://host.docker.internal:<P>/
# ECH: mount the server's files and pass the ECHConfigList
MSYS_NO_PATHCONV=1 docker run --rm --network <net> -v "<dir>:/e:ro" i81b4u/byo-curl:8.23.0-2026120101 \
  -sv --cacert /e/ca.crt --ech hard --ech "ecl:$(cat <dir>/good.ecl)" https://backend.test/hello.txt
```

## Smoke results (2026-12-02)

| Target | Result |
|---|---|
| cached `caddy:2.11.9-alpine` (`docker/caddy/Caddyfile`), `--http3-only --connect-to ::caddy:39010 https://localhost:39010/` | `hello from caddy HTTP/3.0`, http_version 3 |
| `traefik:v3.8.0` (`docker/traefik`), `--http3-only https://traefik/` and via `host.docker.internal:39012` | HTTP/3 200 |
| `curlreview/ech:1` (`docker/ech`), `--ech hard` with the right config | `ECH: result 'succeeded' (inner=backend.test, outer=public.test)` |
| `curlreview/ech:1`, wrong config | exit 101, retry_configs logged |

## Gotchas

- It is a client in a container: anything address-dependent (PROXY, `X-Forwarded-For`, `--interface`) differs
  from the port running on the host.
- Not a distro build; cross-check HTTP/3 results with `curlreview/curl-fedora:1` (no ECH there).
