# curlreview/oidc-provider:1

`panva/node-oidc-provider` 9.16.0 on `node:22.23.5-alpine` (lockfile committed) for the port's `--oauth2-*`
device-flow and `--dpop` extension options. Fills the gaps Keycloak and mock-oauth2 leave: `slow_down`,
`expired_token`, `access_denied` without a browser, and DPoP nonce challenges.

Clients:

| client_id | Auth | Grant | Notes |
|---|---|---|---|
| `device-client` | none (public) | device_code, refresh_token | device code lives 600 s |
| `device-short` | none (public) | device_code | device code lives `SHORT_TTL` s (default 15) |
| `dpop-client` | Basic `dpop-client:dpop-secret` | client_credentials | `dpop_bound_access_tokens: true`; scopes `api` |

DPoP is on for every client with **a nonce always required** (`requireNonce: () => true`).
Endpoints: `/device/auth`, `/token`, `/device` (verification page), discovery at `/.well-known/openid-configuration`.

Test-only extras in `server.js`:
- `POST /approve` / `POST /deny` with `user_code=XXXX-XXXX`: approve (as account `test-user`) or deny a pending device
  code with one curl call, no browser. The normal `/device` page plus devInteractions login also works.
- `slow_down`: a device_code poll that arrives less than 5 s after the previous poll of the same code gets
  `slow_down` instead of `authorization_pending` (oidc-provider defines the error but never sends it itself).
- An in-memory adapter that keeps expired entries, so an expired code gives `expired_token` (the built-in adapter
  evicts it and you get `invalid_grant`).
- `dpop-proof.mjs`: prints a DPoP proof JWT (fresh ES256 key per run, never stored):
  `node /app/dpop-proof.mjs <HTM> <HTU> [nonce] [access_token]`.

Build: `docker build -t curlreview/oidc-provider:1 .`

Run (`ISSUER` must be the URL the client uses, because DPoP `htu` is checked against it):
`docker run -d --name oidc -p 127.0.0.1:<PORT>:3000 -e ISSUER=http://127.0.0.1:<PORT> curlreview/oidc-provider:1`
(add `-e DEBUG='oidc-provider:*'` to log the reason behind each error.)

Smoke (Git Bash, reference curl, `B=http://127.0.0.1:<PORT>`, `G=urn:ietf:params:oauth:grant-type:device_code`):

```
curl -s -d client_id=device-client -d scope=openid $B/device/auth               # device_code, user_code, expires_in 600
curl -s -d client_id=device-client -d grant_type=$G -d device_code=$DC $B/token   # 400 authorization_pending
curl -s -d client_id=device-client -d grant_type=$G -d device_code=$DC $B/token   # at once: 400 slow_down
curl -s -d user_code=$UC $B/approve                                              # {"ok":true,...}
curl -s -d client_id=device-client -d grant_type=$G -d device_code=$DC $B/token   # 200 Bearer access_token
# device-short + wait 17 s -> 400 expired_token ; /deny -> 400 access_denied
export MSYS_NO_PATHCONV=1
P=$(docker exec oidc node /app/dpop-proof.mjs POST $B/token)
curl -si -u dpop-client:dpop-secret -H "DPoP: $P" -d grant_type=client_credentials -d scope=api $B/token
#   400 use_dpop_nonce + DPoP-Nonce: <n>
P=$(docker exec oidc node /app/dpop-proof.mjs POST $B/token <n>)
curl -si -u dpop-client:dpop-secret -H "DPoP: $P" -d grant_type=client_credentials -d scope=api $B/token
#   200 {"token_type":"DPoP",...}
```

Result (2026-12-02): `authorization_pending`, `slow_down`, approve then token (second use `invalid_grant`),
`access_denied`, `expired_token`; DPoP: no proof `invalid_grant` (detail "DPoP proof JWT not provided"), proof without
nonce and with a bad nonce `use_dpop_nonce` + `DPoP-Nonce`, proof with nonce 200 `token_type: DPoP`, replayed proof
`invalid_grant` (detail "Replay detected"), wrong `htu` `invalid_dpop_proof`.

Gotchas:
- The device authorization response has **no `interval`** member (RFC 8628 default 5 s applies).
- In oidc-provider 9 the feature key is `dPoP` (not `dpop`); a wrong key aborts start-up.
- Git Bash rewrites `/app/dpop-proof.mjs` in `docker exec` unless `MSYS_NO_PATHCONV=1` is set.
- Device-flow approval through `/approve` returns only an access token (no id_token); refresh tokens need
  `offline_access` plus consent through the real `/device` page.
- Signing keys are development keys generated at start-up, so tokens do not survive a restart.
- DPoP nonces rotate; always take the latest `DPoP-Nonce` header.
