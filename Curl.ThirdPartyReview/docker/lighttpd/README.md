# curlreview/lighttpd:1

lighttpd **1.4.85 built from the release tarball** (SHA-512 checked) on `alpine:3.24.4`, with Nettle for digests,
OpenSSL 3.5.10 for TLS, brotli, zstd and zlib. A real server for HTTP Digest SHA-256 / **SHA-512-256** /
**`userhash`**, several algorithm challenges in one 401, brotli/zstd/gzip responses, h2/h2c, and TLS client
certificates.

Why not the Alpine package: Alpine's `lighttpd-1.4.85-r0` computes digests with OpenSSL, whose headers do not define
`SHA512_256_DIGEST_LENGTH`, so `"algorithm" => "SHA-512-256"` stops the server at start ("invalid algorithm").
Built with Nettle, lighttpd's `sys-crypto-md.h` takes the Nettle branch, which has SHA-512/256.

| Port | What |
|---|---|
| 80 | HTTP/1.1 and h2c (prior knowledge or Upgrade) |
| 443 | TLS, h2 via ALPN; client certificate requested but optional |
| 8443 | TLS; client certificate **required** (handshake fails without one) |

| Path | Auth (user `user`, password `Pass-2026`, test-only) |
|---|---|
| `/hello.txt`, `/big.txt` | none; `big.txt` is ~100 KB of text for `Accept-Encoding: br` / `zstd` / `gzip` / `deflate` |
| `/basic/` | Basic, realm `lighttpd` |
| `/digest/` | Digest, **three challenges in one 401**: SHA-512-256, SHA-256, MD5 (in that order), `qop="auth"` |
| `/sha256/` | Digest SHA-256 only |
| `/sha512-256/` | Digest SHA-512-256 only |
| `/userhash/` | Digest, realm `userhash`, challenges SHA-256 and MD5, both with `userhash=true` (htdigest backend) |
| `/mtls/` | `extern` auth: 200 only when a client certificate was sent (REMOTE_USER = cert CN), else 401 |

The CA, server certificate (SAN `localhost`, `lighttpd`, `127.0.0.1`) and a client certificate are generated in
`/certs` at **container start** (P-256, 30 days); no key is in the image or the repo. Copy them out with
`docker cp <name>:/certs/<file> .` (`ca.crt`, `client.crt`, `client.key`).

Not available: `qop=auth-int` (lighttpd has none; use httpbun), `-sess` algorithms are accepted in config but untested.
`stale=true` and `nextnonce` exist in lighttpd but need an expired nonce (nonces live ~10 minutes); untested.

## Build and run

```
docker build -t curlreview/lighttpd:1 docker/lighttpd
docker run -d --name lt -p 127.0.0.1:<P>:80 -p 127.0.0.1:<P+1>:443 -p 127.0.0.1:<P+2>:8443 curlreview/lighttpd:1
for f in ca.crt client.crt client.key; do docker cp lt:/certs/$f .; done
```

Clean up with `docker rm -fv lt`.

## Smoke results (2026-12-02, ports 39000-39002)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `--digest -u user:Pass-2026 http://127.0.0.1:39000/digest/hello.txt` | 200; it picks `algorithm=SHA-512-256` (first challenge) |
| WSL curl 8.18 | same on `/sha256/`, `/sha512-256/` | 200, 200 |
| WSL curl 8.18 | same on `/userhash/` | 200; sends `username="<sha256 hex>"`, `algorithm=SHA-256`, `userhash=true` |
| WSL curl 8.18 | `--digest -u user:wrong .../sha512-256/hello.txt` | 401 |
| Git for Windows curl 8.22 | `--basic -u user:Pass-2026 .../basic/hello.txt` | 200 |
| Git for Windows curl 8.22 | `--digest` on `/digest/` | 401, no Authorization header sent (SSPI has no SHA-256/512-256) |
| Git for Windows curl 8.22 | `--digest` on `/sha256/` | 401, exit 94 (known SSPI limit) |
| Git for Windows curl 8.22 | `-H 'Accept-Encoding: br'` / `zstd` / `gzip` on `/big.txt` | `Content-Encoding: br` / `zstd` / `gzip` |
| WSL curl 8.18 | `--compressed -H 'Accept-Encoding: zstd'` / `br` | decoded body correct (zstd: 1967 bytes on the wire) |
| WSL curl 8.18 | `--http2-prior-knowledge http://127.0.0.1:39000/hello.txt` | HTTP/2 200 |
| WSL curl 8.18 | `--cacert ca.crt https://localhost:39001/hello.txt` | HTTP/2 200 |
| Git for Windows curl 8.22 | `--cacert ca.crt --ssl-no-revoke https://localhost:39001/hello.txt` | 200 |
| WSL curl 8.18 | `--cert client.crt --key client.key https://localhost:39001/mtls/hello.txt` | 200; without the cert: 401 |
| WSL curl 8.18 | `https://localhost:39002/hello.txt` without / with client cert | exit 56 (handshake refused) / 200 |

## Gotchas

- Digest SHA-256 and SHA-512-256 comparisons need **WSL curl** as the reference (Schannel/SSPI cannot).
- Use `localhost` in TLS URLs (the certificate has no other public name); Schannel needs `--ssl-no-revoke`.
- lighttpd logs a spurious "openssl library version is outdated" warning at start with OpenSSL 3.5.10; ignore it.
- The container runs lighttpd as root so the default error log (stderr) stays writable.
