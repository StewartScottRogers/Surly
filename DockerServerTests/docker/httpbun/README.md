# sharat87/httpbun:e6260370f331ac1a5c150ff6aa516a9ca1ca34c8

httpbin-like Go server (22 MB). Tags are commit SHAs (immutable). Adds Digest `qop=auth-int` and `/mix`, which builds
a reply from directives in the URL path. No config; listens on 80 (443 exposed but unused without certs).

```
docker run -d --name httpbun -p 127.0.0.1:<P>:80 sharat87/httpbun:e6260370f331ac1a5c150ff6aa516a9ca1ca34c8
```

Clean up with `docker rm -fv httpbun`.

| Path | What |
|---|---|
| `/digest-auth/<qop>/<user>/<pass>` | `qop` = `auth`, `auth-int` or `auth,auth-int`; MD5 only; `opaque`, `stale=FALSE` |
| `/mix/<d>=<v>/...` | `s=<status>`, `h=<name>:<value>`, `c=<name>:<value>` (Set-Cookie), `cd=` (delete cookie), `r=<url-encoded relative URL>` (Location), `b64=<base64 body>`, `d=<seconds delay>`, `t=<template>` |
| `/get`, `/post`, `/headers`, ... | httpbin-style echo |

## Smoke results (2026-12-02, port 39050)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `--digest -u u:p .../digest-auth/auth-int/u/p` | 200 `{"authenticated": true, "user": "u"}`; sends `qop=auth-int` |
| WSL curl 8.18 | `--digest -u u:p -d 'hello=world' .../digest-auth/auth-int/u/p` | **401**, body shows Given/Expected response hashes: curl hashes an empty entity body for auth-int (C curl limitation, a useful baseline) |
| WSL curl 8.18 | `.../digest-auth/auth,auth-int/u/p` | 200; curl picks `qop=auth` |
| WSL curl 8.18 | `--digest -u u:x .../digest-auth/auth/u/p` | 401 |
| Git for Windows curl 8.22 | `--digest` on `auth` / `auth,auth-int` | 200 / 200 |
| Git for Windows curl 8.22 | `--digest` on `auth-int` | 401, exit 94 (SSPI) |
| Git for Windows curl 8.22 | `-i /mix/s=418/h=X-Test:one/c=sid:abc/b64=aGVsbG8gbWl4Cg==` | `418 I'm a teapot`, `X-Test: one`, `Set-Cookie: sid=abc; Path=/`, body `hello mix` |
| Git for Windows curl 8.22 | `-L /mix/r=%2Fget` | 302 `Location: /get` → 200, 1 redirect |
| Git for Windows curl 8.22 | `/mix/d=1/s=204` | 204 after 1.0 s |

## Gotchas

- `r=` must be URL-encoded; an absolute URL (`r=http%3A%2F%2F...`) gets **403** (httpbun refuses open redirects).
- Use WSL curl as the auth-int reference; Schannel/SSPI cannot do it.
- Passing `&`-containing arguments through `wsl curl` from Git Bash needs `wsl -e curl ...` (otherwise bash in WSL
  splits at `&`).
