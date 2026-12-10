# varnish:9.1.0 in front of go-httpbin

A real shared HTTP cache for the port's `--cache-dir` extension option: `Age`, cache hits, 304 on conditional
requests answered from cache, and `Vary`. Image `varnish:9.1.0` (Docker Hub official; `varnishd` 9.1.0) with
`default.vcl` from this folder, backend `mccutchen/go-httpbin:2.26.0`.

`default.vcl` adds `X-Cache: HIT|MISS|PASS` and `X-Cache-Hits` for visibility; everything else is the builtin VCL
(caches GET/HEAD without `Authorization`/`Cookie`, TTL from `Cache-Control`/`Expires`, default TTL 120 s, honours `Vary`).

Run (Git Bash, from this folder):

```
docker network create cachenet
docker run -d --name httpbin --network cachenet --network-alias httpbin mccutchen/go-httpbin:2.26.0
MSYS_NO_PATHCONV=1 docker run -d --name varnish --network cachenet -p 127.0.0.1:<PORT>:80 \
  -v "$(pwd -W)/default.vcl:/etc/varnish/default.vcl:ro" varnish:9.1.0
```

Smoke (reference curl, `B=http://127.0.0.1:<PORT>`):

| Check | Command | Result (2026-12-02) |
|---|---|---|
| Age + HIT | `curl -si $B/cache/60` twice, 2 s apart | 1st `Age: 0`, `X-Cache: MISS`; 2nd `Age: 3`, `X-Cache: HIT` |
| ETag 304 | `curl -si $B/etag/abc` then `curl -si -H 'If-None-Match: "abc"' $B/etag/abc` | 200 MISS, then `304 Not Modified` from cache (HIT) |
| IMS 304 | `U="$B/response-headers?Cache-Control=public,max-age=60&Last-Modified=Wed,%2001%20Jan%202025%2000:00:00%20GMT"`; `curl -si -H 'If-Modified-Since: Wed, 01 Jan 2025 00:00:00 GMT' "$U"` | 304 (an older IMS date gives 200) |
| Vary | `V="$B/response-headers?Cache-Control=public,max-age=60&Vary=Accept-Language"`; `curl -si -H 'Accept-Language: en' "$V"` with en, de, en, de, fr | MISS, MISS, HIT, HIT, MISS |

Gotchas:
- go-httpbin `/cache` sends `Last-Modified: ... UTC` (not `GMT`); Varnish then ignores `If-Modified-Since` and answers
  200. Use `/response-headers?Last-Modified=...GMT` for IMS tests.
- go-httpbin `/etag/{etag}` sends no `Cache-Control`, so Varnish caches it for the default 120 s.
- Requests with `Authorization` or `Cookie` are passed, not cached (builtin VCL).
- The image also listens on 8443 for PROXY protocol; it is not published here.
