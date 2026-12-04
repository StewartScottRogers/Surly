# mendhak/http-https-echo:43 (echoes the request and the client certificate)

Pulled image `mendhak/http-https-echo@sha256:c4a81744e620ad3cfbffa97374c9c0e545bb3d132b07ebc7745cce6ddee745a1`
(Node.js). Answers every path with JSON: method, path, query, headers, body, cookies, HTTP version, and with
`MTLS_ENABLE=1` the **client certificate** it received (`clientCertificate.subject`, `issuer`, `fingerprint256`;
`{}` when none was sent). Self-signed server certificate built into the image: use `-k`.

## Run

```
docker run -d --name <id>-echo -e MTLS_ENABLE=1 -p 127.0.0.1:<P>:8080 -p 127.0.0.1:<P+1>:8443 mendhak/http-https-echo:43
```

Make a throwaway client certificate in a scratch folder (never the repo):
`wsl -e openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -keyout ck.key -out ck.crt -subj /CN=test-client -days 2`

## Smoke results (2026-12-02, ports 39000-39001)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `curl -sk --cert ck.crt --key ck.key https://127.0.0.1:39001/x` | HTTP/2; `clientCertificate.subject.CN = test-client`, `fingerprint256` equals `openssl x509 -fingerprint -sha256` |
| WSL curl 8.18 | same without `--cert` | `clientCertificate: {}` |
| WSL curl 8.18 | `-X POST -d a=b -H 'X-T: 1' 'http://127.0.0.1:39000/p?q=1'` | `method POST`, `body a=b`, `query {q: 1}`, header `x-t: 1` |
| Git for Windows 8.22 | `http://127.0.0.1:39000/hi` | 200, JSON echo |
| Git for Windows 8.22 | `--cert-type P12 --cert ck.p12:x` (HTTPS) | exit 35 `SEC_E_INTERNAL_ERROR` / `SEC_E_UNKNOWN_CREDENTIALS` (see Gotchas) |

## Gotchas

- The client certificate is optional (requested, not required, any issuer accepted): it shows what the client sent,
  it does not test refusal. For refusal put `ghostunnel` in front (`docker/ghostunnel`).
- HTTPS speaks HTTP/2 by ALPN; header names arrive lower-case, plus `:method`/`:path` pseudo-headers.
- Git for Windows curl (Schannel) failed to send any PFX client certificate here and to ghostunnel: use WSL curl.

Re-confirmed 2026-12-04 (ports 39000-39001): client certificate CN `test-client` echoed; `{}` without `--cert`; Git for Windows HTTP 200.
