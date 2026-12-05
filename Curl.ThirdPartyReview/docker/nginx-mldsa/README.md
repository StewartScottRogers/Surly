# curlreview/nginx-mldsa:1 (ML-DSA certificate chains on nginx)

Built on `nginx:1.30.8-alpine@sha256:8eb04fe3b385090e9aa02961f77398ad09b6bf33ab07f6669a5bb7acce22c0d3` plus the Alpine
`openssl` CLI. nginx is **built with OpenSSL 3.5.9 and runs with 3.5.10** (`nginx -V`; ML-DSA needs >= 3.5).
`40-mldsa-certs.sh` makes four chains in `/certs` at every start (SAN `localhost`, `mldsa.test`, `127.0.0.1`; no key in
the image or repo). TLS 1.3 only. Useful for ML-DSA verification in general and for the port's ML-DSA extension
options (Part B).

| Container port | Chain (key / signature) | Trust anchor |
|---|---|---|
| 8443 | pure: ML-DSA-87 root -> ML-DSA-65 intermediate -> ML-DSA-44 leaf | `root-mldsa.pem` |
| 8444 | ecleaf: same root/intermediate -> P-256 leaf key signed with ML-DSA-65 | `root-mldsa.pem` |
| 8445 | classic: P-256 root -> P-256 leaf (ECDSA only) | `root-ec.pem` |
| 8446 | mixed: P-256 root -> ML-DSA-44 leaf key, ECDSA signature | `root-ec.pem` |

## Build and run

```
docker build -t curlreview/nginx-mldsa:1 docker/nginx-mldsa
docker run -d --name <id>-mldsa -p 127.0.0.1:<P>:8443 -p 127.0.0.1:<P+1>:8444 -p 127.0.0.1:<P+2>:8445 \
  -p 127.0.0.1:<P+3>:8446 curlreview/nginx-mldsa:1
docker cp <id>-mldsa:/certs/root-mldsa.pem .; docker cp <id>-mldsa:/certs/root-ec.pem .
```

`docker logs` lists each certificate's key and signature algorithm. Clean up with `docker rm -fv <id>-mldsa`.

## Smoke results (2026-12-04, ports 39130-39133)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 (OpenSSL 3.5.5) | `--cacert root-mldsa.pem https://localhost:39130/` | 200; `SSL connection using TLSv1.3 / ... / id-ml-dsa-44` |
| WSL curl 8.18 | same on `:39131` | 200 |
| WSL curl 8.18 | `--cacert root-ec.pem` on `:39132` / `:39133` | 200 / 200 |
| WSL curl 8.18 | wrong anchor on any port (e.g. `root-ec.pem` on `:39130`) | exit 60 `unable to get local issuer certificate (20)` |
| Git for Windows 8.22 (Schannel) | `--ssl-no-revoke --cacert root-mldsa.pem` on `:39130` / `:39131` | exit 35 `SEC_E_ILLEGAL_MESSAGE` / `SEC_E_INVALID_TOKEN` |
| Git for Windows 8.22 | `--ssl-no-revoke --cacert root-ec.pem` on `:39132` / `:39133` | 200 / exit 35 |

## Gotchas

- **Which client can verify ML-DSA:** WSL curl 8.18 (OpenSSL 3.5.5) and the container curls (`curlreview/curl-fedora:1`
  OpenSSL 4.0.3, `i81b4u/byo-curl` OpenSSL 4.1.1, `curlreview/debian-curl:1` OpenSSL 3.6.5). **Schannel on this
  Windows 11 build cannot**: any chain or handshake with an ML-DSA signature fails with exit 35.
- Ports 8445/8446 are "must fail" only for a client that trusts `root-mldsa.pem` alone (or insists on ML-DSA); with
  `root-ec.pem` a normal OpenSSL 3.5 client accepts both.
