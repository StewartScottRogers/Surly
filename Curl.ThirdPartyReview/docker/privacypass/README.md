# curlreview/privacypass:1

Cloudflare's Privacy Pass issuer and origin (Cloudflare Workers) run locally with `wrangler dev` (workerd, local R2
for issuer keys). This is the stack `cloudflare/privacypass-config` orchestrates (`fbed718`, kept in `/pp/config` for
provenance), but each Worker is pinned by commit instead of the orchestrator's `origin/main` checkout:

- issuer `cloudflare/privacypass-issuer` `f16f5d2` (pnpm 10.19.0, wrangler 4.59.3, privacypass-ts 0.8.1): directory,
  `POST /token-request` (BlindRSA token type 2, also batched), `POST /admin/rotate`.
- origin `cloudflare/privacypass-origin` `93a1d8d` (wrangler 4.156.0, privacypass-ts 0.9.x): `GET /login` answers
  `401` with `WWW-Authenticate: PrivateToken challenge=..., token-key=..., max-age=10`, `200` with a valid token,
  `400` otherwise.
- All three are Apache-2.0.

Base `node:22.23.5-bookworm-slim`, not the planned `node:22.23.5-alpine`: workerd is glibc-only. 1.65 GB.

- Ports: issuer `ISSUER_PORT` (default 8787), origin `ORIGIN_PORT` (default 8789). Publish each on the **same** host
  port number so the issuer name in challenges (`localhost:<ISSUER_PORT>`) is valid from the host too.
- `start.sh` starts both, then POSTs `/admin/rotate` (the issuer has no key until then) and prints
  `privacypass ready`. Startup takes about 20 seconds.
- Clients (the project's own, inside the image):
  - `/pp/origin/redeem.mjs`: full challenge -> issue -> redeem, with `@cloudflare/privacypass-ts` (written for this
    image; the projects ship no redemption client).
  - `/pp/issuer/dist/index.js`: the issuer's own e2e test (`test/e2e`), single and batched issuance.

Build: `docker build -t curlreview/privacypass:1 .`

## Smoke

```
docker run -d --name h4-pp -p 127.0.0.1:39660:39660 -p 127.0.0.1:39661:39661 -e ISSUER_PORT=39660 -e ORIGIN_PORT=39661 curlreview/privacypass:1
# wait for "privacypass ready" in docker logs
export MSYS_NO_PATHCONV=1
docker exec -w /pp/origin h4-pp node redeem.mjs http://localhost:39661/login http://localhost:39660
docker exec -w /pp/issuer h4-pp node --experimental-vm-modules --no-warnings dist/index.js localhost:39660
docker exec -w /pp/issuer h4-pp node --experimental-vm-modules --no-warnings dist/index.js --type batched --tokens 3 localhost:39660
unset MSYS_NO_PATHCONV; C="/c/Program Files/Git/ucrt64/bin/curl.exe"
"$C" -sS -i http://127.0.0.1:39660/.well-known/private-token-issuer-directory
"$C" -sS -D - -o /dev/null http://127.0.0.1:39661/login
wsl curl -sS -o /dev/null -w "%{http_code} %{content_type}\n" http://127.0.0.1:39660/.well-known/private-token-issuer-directory
"$C" -sS -w " %{http_code}\n" -H "Authorization: PrivateToken token=!!" http://127.0.0.1:39661/login
```

Result (2026-12-02):

- redeem.mjs: `GET /login -> 401` with the PrivateToken challenge; directory `issuer-request-uri=/token-request,
  1 key(s)`; `POST token-request -> 200 application/private-token-response`; `GET /login` with
  `Authorization: PrivateToken token=...` -> `200`; one character of the token changed -> `400 Token verification failed`.
- Issuer e2e: `Single token validity: true`; `Batched token validity: true` (3 tokens; first run used 8787).
- Reference curl: directory `200`, `Content-Type: application/private-token-issuer-directory`,
  `Cache-Control: public, max-age=86400`, an `ETag`, JSON with one `token-type: 2` key and a `not-before` 2 hours
  ahead; `/login` -> `401` with the challenge; malformed Authorization -> `400 Malformed Authorization header`;
  garbage `POST /token-request` -> `500`.

Clean-up: `docker rm -fv h4-pp`.

## Gotchas and limits

- No attester: tokens are requested from the issuer directly (no Turnstile/attestation step). privacypass-config can
  add `cloudflare/privacypass-attester`; not built here.
- Keys live in the container's local R2 and change on every start; the challenge's `token-key` follows.
- The issuer logs `Error: WSHIM_ENDPOINT is undefined` / `WSHIM_SOCKET is undefined` stack traces on each request
  (Cloudflare's logging shim, missing locally because `ENVIRONMENT=production`). Harmless.
- The issuer's e2e client imports `node-fetch` without declaring it; the Dockerfile installs `node-fetch@3.3.2` in
  `/pp/node_modules` so it resolves.
- A malformed token request gets `500`, not `400` (upstream behaviour).
- Challenges are not quoted and have no space after commas (`challenge=...,token-key=...,max-age=10`): a good
  tolerance case for an auth-param parser.
- In Git Bash, `docker exec -w /pp/...` needs `MSYS_NO_PATHCONV=1` (`Cwd must be an absolute path`), and Git for
  Windows curl's `-o /dev/null` needs it unset (exit 23).
