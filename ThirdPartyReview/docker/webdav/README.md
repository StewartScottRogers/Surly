# WebDAV: sigoden/dufs:v0.47.0 and ghcr.io/hacdias/webdav:v5.18.0

Two independent WebDAV servers for the port's `--webdav-list` / `--webdav-sync` extension options. dufs (Rust) needs no
config; hacdias/webdav (Go `x/net/webdav`) uses `hacdias-config.yml` from this folder (Basic auth `user`/`pass`,
full CRUD on `/data`). Both serve an in-memory `tmpfs`, so every run starts empty.

Run (Git Bash, from this folder):

```
MSYS_NO_PATHCONV=1 docker run -d --name dufs -p 127.0.0.1:<P1>:5000 --tmpfs /data:mode=1777 sigoden/dufs:v0.47.0 -A /data
MSYS_NO_PATHCONV=1 docker run -d --name webdav -p 127.0.0.1:<P2>:6065 --tmpfs /data:mode=1777 \
  -v "$(pwd -W)/hacdias-config.yml:/config.yml:ro" ghcr.io/hacdias/webdav:v5.18.0 --config /config.yml
```

Smoke (reference curl; add `-u user:pass` for hacdias):

```
curl -X MKCOL $B/d1/ ; curl -X MKCOL $B/d1/sub/
curl -T - $B/d1/a.txt <<<"0123456789abcdef" ; curl -X PUT --data-binary deep $B/d1/sub/b.txt
curl -sD - -o /dev/null $B/d1/a.txt                       # ETag, Last-Modified, Accept-Ranges
curl -s -o /dev/null -w '%{http_code}' -H 'If-None-Match: <etag>' $B/d1/a.txt
curl -s -r 2-5 $B/d1/a.txt                                # 206, "2345"
curl -s -X PROPFIND -H 'Depth: 1' $B/d1/
curl -s -X PROPFIND -H 'Depth: infinity' $B/d1/
curl -s -X PROPPATCH -H 'Content-Type: application/xml' --data '<?xml version="1.0"?><D:propertyupdate xmlns:D="DAV:" xmlns:Z="urn:x"><D:set><D:prop><Z:color>red</Z:color></D:prop></D:set></D:propertyupdate>' $B/d1/a.txt
```

Result (2026-12-02):

| Check | dufs 0.47.0 | hacdias/webdav 5.18.0 |
|---|---|---|
| MKCOL / MKCOL existing | 201 / 405 | 201 / 405 |
| PUT | 201 (empty body) | 201 (body `Created`) |
| ETag / `If-None-Match` | `"1796232610823-17"` (mtime-size) / 304 | `"18ed800f49e0e3d411"` / 304 |
| Range `2-5` | 206 `bytes 2-5/17` | 206 `bytes 2-5/17` |
| PROPFIND Depth 1 | 207: `/d1/`, `a.txt`, `sub/`; **no `getetag`** | 207 with `getetag` |
| PROPFIND Depth infinity | **400** `Invalid depth: only 0 and 1 are allowed.` | 207, recursive (includes `/d1/sub/b.txt`) |
| PROPFIND no Depth | 207 (treated as 1) | 207 |
| PROPFIND of a named prop | ignores the request body, returns allprop | 207 with the prop under `404 Not Found` |
| PROPPATCH dead prop | 207, propstat `403 Forbidden`, **empty `<D:prop>`** | 207, propstat `403 Forbidden`, names the prop |
| Auth | none (`-A`) | Basic; 401 `WWW-Authenticate: Basic realm="Restricted"` without or with wrong credentials |
| `DAV:` header | `1, 2, 3` | `1, 2, sabredav-partialupdate` |

Gotchas:
- Neither server stores dead properties (PROPPATCH is always 403 in a 207) and neither supports `sync-collection`
  (RFC 6578); for `--webdav-sync` use xandikos (medium-priority candidate) or a mock.
- dufs refuses `Depth: infinity` with 400 and omits `getetag`: use it as the negative case, hacdias as the positive one.
- In Git Bash, dufs' `/data` argument is rewritten to `C:/Program Files/Git/data` unless `MSYS_NO_PATHCONV=1` is set.
- dufs' image has no `/data`; the `--tmpfs` mount provides it.
