# darkweak/souin:v1.7.10 in front of go-httpbin

Second real shared cache for the port's `--cache-dir` extension option. Souin standalone (reverse proxy mode) sends the
RFC 9211 `Cache-Status` structured field. Config: `configuration.yml` (60 s default TTL, in-memory storage,
backend `http://httpbin:8080` = `mccutchen/go-httpbin:2.26.0`).

Run (Git Bash, from this folder):

```
docker network create cachenet
docker run -d --name httpbin --network cachenet --network-alias httpbin mccutchen/go-httpbin:2.26.0
docker run -d --name souin --network cachenet -p 127.0.0.1:<PORT>:80 \
  -v "$(pwd -W)/configuration.yml:/configuration/configuration.yml:ro" darkweak/souin:v1.7.10
```

Smoke (reference curl, `B=http://127.0.0.1:<PORT>`):

| Check | Command | Result (2026-12-02) |
|---|---|---|
| MISS then HIT | `curl -si $B/cache/60` twice | `Cache-Status: Souin; fwd=uri-miss; stored; key=GET-http-127.0.0.1:<PORT>-/cache/60`, then `Age: 3`, `Cache-Status: Souin; hit; ttl=57; key=...; detail=DEFAULT` |
| ETag 304 from cache | `U="$B/response-headers?Cache-Control=public,max-age=60&ETag=%22v1%22"`; `curl -si "$U"` twice, then `curl -si -H 'If-None-Match: "v1"' "$U"` | MISS, HIT, then `304 Not Modified` (hit) |
| ETag mismatch | same URL with `-H 'If-None-Match: "v2"'` | 200, `fwd=uri-miss; stored` (forwarded) |
| no-store | `curl -si "$B/response-headers?Cache-Control=no-store"` | `Cache-Status: Souin; fwd=uri-miss; detail=NO-STORE-DIRECTIVE; ...` |
| Expiry | `Cache-Control=max-age=2`, wait 4 s | refetched: `fwd=uri-miss; stored` |

Gotchas:
- **`Cache-Status` is not always a valid structured field.** Souin writes `key=` as a bare token holding the
  request URL; when the URL has a query with `,`, `=`, `%` or `?` (e.g. `/response-headers?...`) the member no
  longer parses as an sf-token. Use `/cache/<n>` paths for strict `--structured-fields` checks, and the query URLs as
  a tolerance case.
- Souin does not send `Age` on a MISS (Varnish sends `Age: 0`).
- An expired entry is refetched with a plain GET; no conditional revalidation to the backend was seen.
- Startup warns that the default in-memory storage is for development; that is fine for tests.
