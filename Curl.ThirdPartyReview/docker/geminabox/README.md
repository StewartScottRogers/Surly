# curlreview/geminabox:1

geminabox 4.1.1 (a private RubyGems server) on `ruby:3.4.13-alpine3.24`, served by WEBrick 1.9.2 via rackup 2.3.1.
Every gem is pinned in the Dockerfile. Its compact index (`/versions`, `/names`, `/info/<gem>`) sends RFC 9530
`Repr-Digest: sha-256=:<base64>:` plus the legacy `Digest: sha-256=<base64>`, an MD5 `ETag`, and honours single byte
ranges. On a 206 the digest is that of the **full** representation, as RFC 9530 requires. For the port's
`--content-digest`, `--segments` and `--checksum` options.

- Port: 9292. Map it with `-p 127.0.0.1:<PORT>:9292`.
- Preloaded at build time (uploaded through geminabox's own `POST /upload`): five versions of a throw-away gem
  `digesttest` (1.0.0, 1.0.1, 1.1.0, 1.2.0, 2.0.0, built from `digesttest.gemspec`), so `/info/digesttest` is 469 bytes
  and `-r 0-99` is a real partial. Data lives in `/data` inside the container.
- `rubygems_proxy` is off: no outbound traffic.

Build: `docker build -t curlreview/geminabox:1 .`

Run: `docker run -d --name h4-geminabox -p 127.0.0.1:39630:9292 curlreview/geminabox:1`

## Smoke (Git for Windows curl 8.22 and WSL curl 8.18)

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"
"$C" -sS -D - -o info.full http://127.0.0.1:39630/info/digesttest
openssl dgst -sha256 -binary info.full | base64
"$C" -sS -D - -r 0-99 -o info.part http://127.0.0.1:39630/info/digesttest
wsl curl -sS -D - -o /dev/null -r 0-99 http://127.0.0.1:39630/versions
"$C" -sS -o /dev/null -w "%{http_code}\n" http://127.0.0.1:39630/info/nope
```

Result (2026-12-02; the hash depends on build-time upload timestamps, so it changes with each image build):

- Full: `200`, `Content-Length: 469`,
  `Repr-Digest: sha-256=:gAUgdnBaGU549OPumF3cSMypXnz+nJfhiZt0Ta2O4EQ=:`, `Digest: sha-256=gAUgdnBa...=`,
  `ETag: "c4be14b6c1be1bc9f00f3875373042e9"`, `Accept-Ranges: bytes`. `openssl dgst` of the body gives the same
  `gAUgdnBaGU549OPumF3cSMypXnz+nJfhiZt0Ta2O4EQ=`.
- `-r 0-99`: `206`, `Content-Range: bytes 0-99/469`, `Content-Length: 100`, and the **same** `Repr-Digest` (full file).
- `/versions` with `-r 0-99` (WSL): `206`, `Content-Range: bytes 0-99/287`, its own full-file `Repr-Digest`.
- Unknown gem: `404`.

Clean-up: `docker rm -fv h4-geminabox`.

## Gotchas and limits

- No `Content-Digest` and no `Want-Repr-Digest` / `Want-Content-Digest` negotiation: always sha-256 Repr-Digest.
- Only one range form per request: multipart, malformed or unsatisfiable ranges get a full `200`, never `416`
  (permitted by RFC 9110, documented in geminabox's `compact_index_api.rb`).
- `If-None-Match` with the ETag gives `304`.
- In Git Bash with `MSYS_NO_PATHCONV=1` exported, Git for Windows curl's `-o /dev/null` fails with exit 23 (the
  path is no longer translated). Unset it for those commands.
