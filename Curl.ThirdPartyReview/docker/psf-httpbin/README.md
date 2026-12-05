# ghcr.io/psf/httpbin:0.10.4 (the original httpbin, with a start-up fix)

Pulled image `ghcr.io/psf/httpbin@sha256:c0a0cc396b38d7083a3664076e6f728649e2b2a42ed3d493dbf9266ca55c461f` (405 MB).
The Python httpbin: `/brotli`, `/digest-auth/{qop}/{user}/{passwd}/{algorithm}/{stale_after}` with algorithms MD5,
SHA-256 and **SHA-512**, `auth-int`, plus the usual `/anything`, `/redirect`, `/cookies`.

## Run

**The image as published does not start**: its `httpbin.bash` runs gunicorn with `-k gevent`, and the installed
gunicorn refuses the bundled gevent (`RuntimeError: gevent worker requires gevent 24.10.1 or higher`); every request
gets exit 7/52. Override the command with a threaded worker:

```
MSYS_NO_PATHCONV=1 docker run -d --name <id>-httpbin -p 127.0.0.1:<P>:8080 ghcr.io/psf/httpbin:0.10.4 \
  /opt/httpbin/bin/gunicorn -b 0.0.0.0:8080 -k gthread --threads 8 httpbin:app
```

Clean up with `docker rm -fv <id>-httpbin`.

## Smoke results (2026-12-02, port 39030)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `--compressed http://127.0.0.1:39030/brotli` | `Content-Encoding: br`, decoded JSON `"brotli": true` |
| WSL curl 8.18 | `--digest -u u:p .../digest-auth/auth/u/p/MD5` / `SHA-256` | 200 / 200 |
| WSL curl 8.18 | `--digest -u u:p .../digest-auth/auth/u/p/SHA-512` | 401: **C curl sends no Authorization** for `algorithm=SHA-512` (not an RFC 7616 algorithm; curl knows SHA-512-256 only) |
| WSL curl 8.18 | `--digest -u u:p .../digest-auth/auth-int/u/p/MD5` (no body) | 200 |
| Git for Windows 8.22 | `--digest` on `MD5` / `SHA-512` | 200 / 401 |
| WSL curl 8.18 | `-b "" --digest` on `.../MD5/1` twice in one command | 401 → 200 each time; `stale=TRUE` never reached |

## Gotchas

- `stale_after` counts requests that **reuse** a nonce, tracked in a cookie (`stale_after=N`, needs `-b ""`). C curl
  starts every URL with a fresh 401 round trip, so it never reuses a nonce and never sees `stale=TRUE`; the case is
  only reachable with a hand-made `Authorization` header.
- The `WWW-Authenticate` header writes `stale=False` (Python capitalisation).
- The SHA-512 endpoint is a negative case: the port should behave like C curl (no Authorization, 401, exit 0).

Re-confirmed 2026-12-04 (port 39030, WSL curl): Digest MD5 / SHA-256 / SHA-512 = 200 / 200 / 401; wrong password 401; `/brotli` decoded.
