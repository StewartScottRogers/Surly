# curlreview/curl-fedora:1

Fedora 45's packaged curl (**8.21.0-9.fc45**, OpenSSL 4.0.3, ngtcp2 1.22.1, nghttp3 1.18.0) as a distro-built
**HTTP/3 reference client**. Neither Git for Windows curl 8.22 nor WSL curl 8.18 speaks HTTP/3. A second,
independent HTTP/3 client next to `i81b4u/byo-curl` (a one-person build).

`curl -V` Features: `alt-svc AsynchDNS brotli GSS-API HSTS HTTP2 HTTP3 HTTPS-proxy IDN IPv6 Kerberos Largefile libz
NTLM PSL SPNEGO SSL threadsafe TLS-SRP UnixSockets zstd`. **No ECH** (`--ech` is rejected, exit 2): use byo-curl for ECH.

The base is pinned by digest (`fedora:45@sha256:a7d72ba2…`) because `fedora:45` floats; the build fails if
`curl -V` stops listing HTTP3.

## Build and use

```
docker build -t curlreview/curl-fedora:1 docker/curl-fedora
# on the server's network:
docker run --rm --network <net> curlreview/curl-fedora:1 -sk --http3-only https://<server-alias>/
# against a server published on the host (UDP must be published too, e.g. -p 127.0.0.1:P:443/udp):
docker run --rm curlreview/curl-fedora:1 -sk --http3-only https://host.docker.internal:<P>/
```

## Smoke results (2026-12-02)

| Command | Result |
|---|---|
| `curl -V` | 8.21.0, HTTP3 listed |
| `--network <net> -sk --http3-only --connect-to ::caddy:39010 https://localhost:39010/` (cached `caddy:2.11.9-alpine`, repo `docker/caddy/Caddyfile`) | `hello from caddy HTTP/3.0`, http_version 3, 200 |
| `-sk --http3-only https://traefik/` (`traefik:v3.8.0`, `docker/traefik`) | HTTP/3 200 |
| `-sk --http3-only https://host.docker.internal:39012/` (Traefik's host-published UDP port) | HTTP/3 200 |
| `--ech true` | `the installed libcurl version does not support this`, exit 2 |

## Gotchas

- The port runs on the host; compare its HTTP/3 output with this container's output for the same URL. Paths that
  depend on the client's address (PROXY, `X-Forwarded-For`) differ between host and container clients.
- Image size ~300 MB.
