# curlreview/debian-curl:1 (Debian sid curl: a third HTTP/3 reference, and a GnuTLS one)

Built on `debian:sid-20261123-slim@sha256:221cb1673dc474811ff69c5d40750ad1c7043b45df553072709a58328b6a156e`.
A **client**, not a server. Two reference clients in one image:

| Command | What |
|---|---|
| `curl` (entrypoint) | Debian's curl **8.24.0~rc2-1**, OpenSSL 3.6.5, HTTP/3 via ngtcp2 1.24.0 (`crypto-ossl`), nghttp3 1.17.0 |
| `curl-gnutls` | `h3get.c` (a tiny libcurl program) linked to `libcurl4-gnutls` 8.24.0~rc2-1, **GnuTLS 3.8.14**, HTTP/3 via `ngtcp2-crypto-gnutls`. Debian ships no curl binary for that flavour. Options: `-k`, `--cacert F`, `--connect-to`, `--resolve`, `--http3-only`/`--http3`/`--http2`/`--http1.1`, `-v`, `-V`. It prints the body, then `backend=... http_version=... status=... rc=...` on stderr; exit = CURLcode |

Package versions are in `/versions.txt`. Debian sid moves: the build fails if either flavour stops listing HTTP/3.

## Build and run

```
docker build -t curlreview/debian-curl:1 docker/debian-curl
docker run --rm --network <net> curlreview/debian-curl:1 -sk --http3-only https://<server>/hello.txt
docker run --rm --network <net> --entrypoint curl-gnutls curlreview/debian-curl:1 -k --http3-only https://<server>/hello.txt
```

Run it on the server's Docker network (QUIC over Docker Desktop's UDP port forwarding is not relied on).

## Smoke results (2026-12-04, against `docker/openlitespeed` on network `m1-h3`)

| Client | Command | Result |
|---|---|---|
| curl (OpenSSL) | `-sk --http3-only https://ols/hello.txt -w '%{http_version}'` | `3`, 200 |
| curl (OpenSSL) | `-s --http3-only https://ols/hello.txt` (self-signed, no `-k`) | exit 60 |
| curl-gnutls | `-k --http3-only https://ols/hello.txt` | `backend=GnuTLS/3.8.14 http_version=3 status=200 rc=0` |
| curl-gnutls | `-k --http3-only https://ols/big.bin` (300 KB) | SHA-256 matches the server file |
| curl-gnutls | `--http3-only https://ols/hello.txt` (no `-k`) | rc=60 `SSL peer certificate or SSH remote key was not OK` |

## Gotchas

- `curl-gnutls` is not the curl tool: only the options above exist; compare transfer results, not curl's stderr text.
- 8.24.0 is a release candidate (Debian sid); record the version from `/versions.txt` with any comparison.
