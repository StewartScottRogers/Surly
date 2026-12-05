# curlreview/caddy-webbotauth:1

Caddy v2.11.9 with the **cloudflare/web-bot-auth Caddy plugin** (`examples/caddy-plugin`, commit `6762be2`), built
from `golang:1.27.4-alpine3.24` onto `caddy:2.11.9-alpine` (`sha256:003a97808e78…`); 171 MB. A real verifier of
**ed25519 RFC 9421 HTTP message signatures with the web-bot-auth profile** for the port's `--httpsig` /
web-bot-auth options (Part B): `tag="web-bot-auth"`, `created`, `expires` and `keyid` required, `@authority`
covered, `keyid` = RFC 7638 JWK SHA-256 thumbprint. The Dockerfile explains the dependency downgrades needed to build.

| Port | What |
|---|---|
| 8080 | verifier: 200 `Signature verification succeeded!` or 401 `Invalid HTTP signature`; `/health` is unprotected |
| 8081 | key directory: `/.well-known/http-message-signatures-directory` (`application/http-message-signatures-directory+json`) |

The directory holds only the **published RFC 9421 Appendix B.1.4 ed25519 test key** (`directory.json`); `sign.sh`
signs with its private half (public test vector, not a secret). Keyid: `poqkLGiymh_W0uP6PZFw-dvez3QJT5SolqXBCW38r0U`.

## Run (two containers)

The plugin fetches the directory **once at start** and never retries. In one container the verifier starts before
its own `:8081` listener, so every request gets **503 `HTTP signature validator is unavailable`** (log:
`failed to fetch directory … connection refused`). Run the directory from a second copy of the image:

    docker build -t curlreview/caddy-webbotauth:1 docker/caddy-webbotauth
    docker network create <id>-net
    docker run -d --name <id>-wbadir --network <id>-net curlreview/caddy-webbotauth:1
    docker run -d --name <id>-wba --network <id>-net -e DIRECTORY_BASE=http://<id>-wbadir:8081 \
      -p 127.0.0.1:<P>:8080 curlreview/caddy-webbotauth:1

To test the port's own key, put its public JWK in another directory host and point `DIRECTORY_BASE` at it.

Sign a request (Git Bash's OpenSSL 3.5 works; the argument is the exact `Host` value the client sends):

    sh docker/caddy-webbotauth/sign.sh 127.0.0.1:<P> [tag] [ttl-seconds] > sig.txt

Clean up: `docker rm -fv <id>-wba <id>-wbadir; docker network rm <id>-net`.

## Smoke results (2026-12-04, P=39810)

| Client | Request | Result |
|---|---|---|
| Git for Windows curl 8.22 | `-H "$(sed -n 1p sig.txt)" -H "$(sed -n 2p sig.txt)" http://127.0.0.1:39810/` | 200 `Signature verification succeeded!` |
| WSL curl 8.18 | same headers | 200 |
| Git for Windows curl 8.22 | no signature headers | 401 `Invalid HTTP signature` |
| Git for Windows curl 8.22 | one base64 character of `Signature` changed | 401 |
| Git for Windows curl 8.22 | valid headers plus `-H "Host: example.com"` (authority mismatch) | 401 |
| Git for Windows curl 8.22 | signed with `tag="other"` | 401 |
| Git for Windows curl 8.22 | `expires` 120 s in the past (`sign.sh … web-bot-auth -120`) | 401 |
| Git for Windows curl 8.22 | single container (directory on its own `:8081`) | 503 `HTTP signature validator is unavailable` |

Limits: ed25519 only; only `@authority` was signed in the smoke, so signing `signature-agent` or a `nonce` (as
newer web-bot-auth drafts do) is untested here. Unsigned requests are refused (401), not passed through.
