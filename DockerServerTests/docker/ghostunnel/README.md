# ghostunnel/ghostunnel:v1.11.5-alpine (mTLS terminator)

Pulled image `ghostunnel/ghostunnel@sha256:65c4e34ec0ee0f30ea1f72b7411ec70a91c32fc50f067a8466ad2adb1e7420f2`.
A TLS terminator (Go `crypto/tls`, TLS 1.3) that puts **client-certificate checks by CN/SAN** in front of any plain
HTTP server, so a mock or a real server gains mTLS without changing it. Refusals happen in the handshake.

## Certificates (scratch folder only, never the repo)

```
wsl -e sh -c '
openssl req -x509 -newkey rsa:2048 -nodes -keyout ca.key -out ca.crt -subj /CN=test-ca -days 2
openssl req -newkey rsa:2048 -nodes -keyout srv.key -out srv.csr -subj /CN=localhost
printf "subjectAltName=DNS:localhost,IP:127.0.0.1\nextendedKeyUsage=serverAuth\n" > srv.ext
openssl x509 -req -in srv.csr -CA ca.crt -CAkey ca.key -CAcreateserial -out srv.crt -days 2 -extfile srv.ext
for n in alice mallory; do openssl req -newkey rsa:2048 -nodes -keyout $n.key -out $n.csr -subj /CN=$n
  printf "extendedKeyUsage=clientAuth\n" > c.ext
  openssl x509 -req -in $n.csr -CA ca.crt -CAkey ca.key -CAcreateserial -out $n.crt -days 2 -extfile c.ext; done
chmod 644 *'
```

`docker/step-ca/setup.sh` makes a CA-issued set instead (with a CRL).

## Run

```
docker network create <id>-net
docker run -d --name <id>-echo --network <id>-net --network-alias echo mendhak/http-https-echo:43   # any backend
MSYS_NO_PATHCONV=1 docker run -d --name <id>-ghostunnel --network <id>-net -v "<scratch>:/certs:ro" \
  -p 127.0.0.1:<P>:8443 ghostunnel/ghostunnel:v1.11.5-alpine server --listen 0.0.0.0:8443 \
  --target echo:8080 --unsafe-target --cert /certs/srv.crt --key /certs/srv.key --cacert /certs/ca.crt --allow-cn alice
```

`--disable-authentication` (instead of `--cacert`/`--allow-cn`) gives plain TLS. Clean up with
`docker rm -fv <id>-ghostunnel <id>-echo; docker network rm <id>-net`.

## Smoke results (2026-12-02, port 39010; WSL curl 8.18)

| Command | Result |
|---|---|
| `curl --cacert ca.crt --cert alice.crt --key alice.key https://localhost:39010/x` | 200 (backend reached; log shows `[CN=alice]`) |
| same with `mallory.crt` (same CA, CN not allowed) | exit 56, log `invalid principal, or principal not allowed` |
| no client certificate | exit 56, `tlsv13 alert certificate required`, log `client didn't provide a certificate` |

## Gotchas

- `--target` must be `localhost:PORT` or `unix:PATH` unless `--unsafe-target` is given (the container exits at start).
- Errors come only as handshake alerts (exit 56 from OpenSSL curl), never as an HTTP 401/403.
- Git for Windows curl (Schannel) could not present a PFX client certificate to this server or to
  `mendhak/http-https-echo` (TLS 1.3: `SEC_E_INTERNAL_ERROR`; `--tls-max 1.2`: `SEC_E_ALGORITHM_MISMATCH`; RSA or EC,
  AES or legacy 3DES PFX). Use WSL curl as the client-certificate reference.

Re-confirmed 2026-12-04 (port 39074, step-ca certificates, `--allow-cn alice`): alice 200; no client certificate exit 56.
