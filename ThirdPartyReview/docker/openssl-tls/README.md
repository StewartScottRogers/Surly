# curlreview/openssl-tls:1 (legacy TLS, OCSP stapling, OCSP responder)

`openssl s_server` and `openssl ocsp` from
`alpine/openssl:3.5.9@sha256:b5d60ce9b9a318fa4efda9b0cd2111fa1e536342072885e8e2ce37c40f653ed9`. `start.sh` makes a
fresh CA, a good and a revoked server certificate and an OCSP signer at every start (no key in the image or repo),
plus a fixed OCSP response for each server certificate to staple.

| Container port | What |
|---|---|
| 4410 | TLS **1.0 only** (`DEFAULT@SECLEVEL=0`) |
| 4411 | TLS **1.1 only** (`DEFAULT@SECLEVEL=0`) |
| 4412 | TLS 1.2+, staples a **good** OCSP response |
| 4413 | TLS 1.2+, revoked certificate, staples a **revoked** OCSP response |
| 4414 | TLS 1.2+, no staple |
| 2560 | `openssl ocsp` responder (real; the certificates' AIA points at `OCSP_URL`) |

Every TLS port serves `/hello.txt` (`-WWW`). The CA is `/pki/ca.crt`.

## Build and run

```
docker build -t curlreview/openssl-tls:1 docker/openssl-tls
docker run -d --name <id>-ossl -e OCSP_URL=http://127.0.0.1:<P+5> -p 127.0.0.1:<P>:4410 -p 127.0.0.1:<P+1>:4411 \
  -p 127.0.0.1:<P+2>:4412 -p 127.0.0.1:<P+3>:4413 -p 127.0.0.1:<P+4>:4414 -p 127.0.0.1:<P+5>:2560 curlreview/openssl-tls:1
docker cp <id>-ossl:/pki/ca.crt ossl-ca.crt
```

Set `OCSP_URL` to the host-published responder port, or Schannel's online check cannot reach it. Clean up with
`docker rm -fv <id>-ossl`.

## Smoke results (2026-12-04, ports 39110-39115, `--cacert ossl-ca.crt`)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `https://localhost:39110/hello.txt` (defaults) | exit 35 (TLS 1.0 refused by default) |
| WSL curl 8.18 | `--tlsv1.0 --tls-max 1.0 --ciphers DEFAULT@SECLEVEL=0` on `:39110` | 200 |
| WSL curl 8.18 | `--tlsv1.1 --tls-max 1.1 --ciphers DEFAULT@SECLEVEL=0` on `:39111` (default: exit 35) | 200 |
| WSL curl 8.18 | `--cert-status` on `:39112` / `:39113` / `:39114` | exit 0 / **exit 91** (revoked) / **exit 91** (no staple) |
| WSL curl 8.18 | `:39114` without `--cert-status` | 200 |
| WSL openssl 3.5.5 | `openssl ocsp -issuer ca -cert <server> -url http://127.0.0.1:39115` | `good`, `Response verify OK`; revoked certificate: `revoked` |
| Git for Windows 8.22 | `:39112` (default revocation check) | 200 (Schannel asked the responder: good) |
| Git for Windows 8.22 | `:39113` with or without `--cert-status` | exit 60 `trust ... has been revoked` (online OCSP via AIA) |
| Git for Windows 8.22 | `--tlsv1.0 --tls-max 1.0` on `:39110`; `--tlsv1.1 --tls-max 1.1` on `:39111` | 200, 200 |

## Gotchas

- OpenSSL curl needs `--ciphers DEFAULT@SECLEVEL=0` as well as the version flags for TLS 1.0/1.1; Schannel on this
  machine still allows both with only the version flags.
- Schannel checks revocation **online** through the AIA URL, so the port number in `OCSP_URL` must be the one published
  on the host; it does not use the staple to decide `--cert-status` (the revoked result comes from the responder).
- Not configured: TLS 1.3 0-RTT (`s_server -early_data` is not set) and session-ticket checks. `-WWW` closes each
  connection, so resumption within one curl run is not visible. Use `docker/openlitespeed` for 0-RTT/resumption.
