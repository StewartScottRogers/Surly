# smallstep/step-ca:0.30.2 (CRL over HTTP, revoked certificate for `--crlfile`)

Pulled image `smallstep/step-ca:0.30.2@sha256:a2b17872915c193259b75a5474c398326f41bd199f0842093e52cf4182bc8270`.
A real CA that issues TLS server and client certificates, revokes them, and publishes the **CRL over plain HTTP**
(`http://localhost:<P+1>/crl`, DER, `application/pkix-crl`). Every issued certificate carries that URL as its CRL
distribution point, so Schannel also checks revocation **online**.

`setup.sh` does everything: init, CRL config, a revoked server certificate, a good one, a client certificate
(`CN=alice`), and the CRL files. Keys are made in the container at run time and copied to a scratch folder only.

| File in `<outdir>` | What |
|---|---|
| `root_ca.crt` | root to pass as `--cacert` |
| `revoked-full.crt` / `.key`, `good-full.crt` / `.key` | server certificate + intermediate, SAN `localhost`, `127.0.0.1` |
| `alice.crt` / `.key` | client certificate (`clientAuth`) from the same CA |
| `intermediate.crl.pem` | step-ca's CRL (lists the revoked serial) |
| `root.crl.pem` | empty CRL signed by the root (step-ca makes none; the root key is deleted after) |
| `crls.pem` | both CRLs: what `--crlfile` needs |

## Run

```
sh docker/step-ca/setup.sh <id>-stepca <P> <scratch>/ca     # CA on <P>, CRL on http://localhost:<P+1>/crl
docker network create <id>-net; docker network connect --alias echo <id>-net <backend>   # any HTTP server on :8080
for c in revoked good; do docker run -d --name <id>-gt-$c --network <id>-net -v "<scratch>/ca:/certs:ro" \
  -p 127.0.0.1:<port>:8443 ghostunnel/ghostunnel:v1.11.5-alpine server --listen 0.0.0.0:8443 \
  --target echo:8080 --unsafe-target --cert /certs/$c-full.crt --key /certs/$c.key --disable-authentication; done
```

Clean up with `docker rm -fv <id>-stepca <id>-gt-revoked <id>-gt-good`. Any TLS server works in front; ghostunnel is
used because it takes the PEM files as they are (`--cacert /certs/root_ca.crt --allow-cn alice` instead of
`--disable-authentication` makes it mTLS with the alice certificate).

## Smoke results (2026-12-02, ports 39070-39073)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `curl -o crl.der http://127.0.0.1:39071/crl` | 200, `application/pkix-crl`, revoked serial listed |
| WSL curl 8.18 | `--crlfile crls.pem --cacert root_ca.crt https://localhost:<revoked>/x` | exit 60, `certificate revoked (23)` |
| WSL curl 8.18 | same on `<good>` | 200 |
| WSL curl 8.18 | same on `<good>` with only `intermediate.crl.pem` | exit 60, `unable to get certificate CRL (3)` |
| WSL curl 8.18 | `--cacert root_ca.crt` on `<revoked>` (no `--crlfile`) | 200 (OpenSSL curl does no online check) |
| Git for Windows 8.22 | `--cacert root_ca.crt https://localhost:<revoked>/x` | exit 60 `trust ... has been revoked` (Schannel fetched the CRL from the CDP) |
| Git for Windows 8.22 | same on `<good>` | exit 60 `the revocation status is unknown` (intermediate has no CDP) |
| Git for Windows 8.22 | `--ssl-revoke-best-effort` on `<revoked>` / `<good>` | exit 60 / 200 |
| Git for Windows 8.22 | `--crlfile crls.pem --ssl-no-revoke` on `<revoked>` | 200: **Schannel ignores `--crlfile`** silently |
| WSL curl 8.18 | `--cert alice.crt --key alice.key` through ghostunnel `--allow-cn alice` | 200; no cert or other CN → exit 56 |

## Gotchas

- Without a CRL distribution point in the certificate, OpenSSL rejects step-ca's CRL with **`different CRL scope
  (44)`**: its critical Issuing Distribution Point names a URL. `setup.sh` adds the CDP through the provisioner's
  X.509 template; certificates issued before that change cannot be checked.
- curl's OpenSSL backend sets `X509_V_FLAG_CRL_CHECK_ALL` with `--crlfile`: the file must hold a CRL for **every**
  CA in the chain (hence `root.crl.pem`), or a good certificate fails with `unable to get certificate CRL (3)`.
- The admin provisioner password is printed **once** in the container log at init; `setup.sh` reads it from there.
- The CA's own HTTPS port (`<P>`) uses the same root; the CRL URL bakes in `<P+1>`, so a re-run on other ports
  needs a fresh container.
- Schannel caches fetched CRLs (Windows URL cache) until their Next Update (24 h): re-using a port with a new CA can
  hit a stale cached CRL.

Re-confirmed 2026-12-04 (ports 39070-39073): CRL 200 `application/pkix-crl`; `--crlfile` revoked exit 60, good 200; Git for Windows on revoked exit 60.
