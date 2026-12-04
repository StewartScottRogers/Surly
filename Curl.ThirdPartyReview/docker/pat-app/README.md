# curlreview/pat-app:1

cloudflare/pat-app (Go, commit `c614c06`; the repo has no tags) built from `golang:1.27.4-alpine3.24` onto
`alpine:3.24.4` (`sha256:f59abe656b69…`); 48 MB. A **second Privacy Pass implementation** (issuer + origin +
attester) for the port's `--privacy-pass` (Part B), next to `curlreview/privacypass:1`. It speaks the **pre-RFC 9578
shapes**: the issuer directory is at `/.well-known/token-issuer-directory` (the RFC path
`/.well-known/private-token-issuer-directory` is 404), and the origin challenges for
**rate-limited token type 3 by default**, publicly verifiable Blind RSA **type 2** only when the request carries
`Sec-Ch-Token-Type: 2`. The Dockerfile explains why circl is pinned to v1.3.2 (upstream `main` does not build).

| Port (same inside and outside) | What |
|---|---|
| 39870 | issuer: directory, `POST /token-request` (`message/token-request`) |
| 39871 | origin: 401 `WWW-Authenticate: PrivateToken challenge=…, token-key=…, issuer-encap-key=…, max-age=10`; 200 with a valid token |
| 39872 | attester (rate-limited flow: client → attester → issuer) |

The issuer name in the challenge is `localhost:39870`, and the origin fetches the issuer by that name at start, so the
ports must be mapped **P:P**. To use other ports, set `-e ISSUER_PORT= -e ORIGIN_PORT= -e ATTESTER_PORT=` and map the
same numbers. A throw-away CA and a `localhost`/`127.0.0.1` certificate are made at every start in `/tls`; the RSA
token key is generated in memory. Nothing secret is in the image or the repo.

## Run

    docker build -t curlreview/pat-app:1 docker/pat-app
    docker run -d --name <id>-pat -p 127.0.0.1:39870:39870 -p 127.0.0.1:39871:39871 -p 127.0.0.1:39872:39872 curlreview/pat-app:1
    docker cp <id>-pat:/tls/ca.pem pat-ca.pem
    # the bundled client: trust the CA system-wide first (Go ignored SSL_CERT_FILE here)
    MSYS_NO_PATHCONV=1 docker exec <id>-pat sh -c 'cat /tls/ca.pem >> /etc/ssl/certs/ca-certificates.crt'
    docker exec <id>-pat pat-app fetch --secret $(openssl rand -hex 32) --origin localhost:39871 \
      --attester localhost:39872 --token-type basic|rate-limited

Clean up: `docker rm -fv <id>-pat`.

## Smoke results (2026-12-04)

| Client | Request | Result |
|---|---|---|
| Git for Windows curl 8.22 | `--cacert pat-ca.pem --ssl-no-revoke https://localhost:39870/.well-known/token-issuer-directory` | 200 JSON: `issuer-request-uri`, `token-keys` (`token-type` 2) |
| Git for Windows curl 8.22 | same host, `/.well-known/private-token-issuer-directory` | 404 |
| Git for Windows curl 8.22 | `https://localhost:39871/` | 401, challenge begins `AAMA` (type 3) |
| Git for Windows curl 8.22 | same with `-H "Sec-Ch-Token-Type: 2"` | 401, challenge begins `AAIA` (type 2) |
| Git for Windows curl 8.22 | `-H "Authorization: PrivateToken token=AAIAAAAA…"` (bogus) | 400 `Bad Request` |
| pat-app fetch (bundled client) | `--token-type basic` | 200, the origin's HTML page (token type 2 issued and redeemed) |
| pat-app fetch (bundled client) | `--token-type rate-limited` | 200 (attester forwarded to issuer, `Sec-Token-Limit: 100`) |

Limits: reference curl can read challenges and directories but cannot mint a token (blind RSA), so a positive
redemption is proven only with the bundled Go client. A bad token gets 400, not a fresh 401 challenge. A port that
only knows the RFC 9578 directory path will not find this issuer; that is a server limit, not a port finding by itself.
