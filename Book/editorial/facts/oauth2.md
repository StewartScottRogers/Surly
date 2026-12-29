<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# oauth2 facts (surl's OAuth 2.0 and OpenID Connect provider)
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df75), curl 0.4.0-preview.31 (Curl 1aacee858f), 2026-12-24, windows.

## Listen URLs and readiness
Any `https` listen URL (`--cert` or `--self-signed`); on `http` surl exits 2 unless `--oauth2-allow-http`. `ready: port`,
except that a `{{portN}}` in `--oauth2-redirect-uri` is not listened on: use `stderr-contains: Listening on`.

## Server
- Fixed paths: `/oauth2/authorize`, `/oauth2/device`, `/oauth2/jwks`, `/.well-known/openid-configuration`; `/oauth2/token` can move.
- **A client is not an account.** With `--oauth2-client` and no `--user`, a GET with no token is 200. A bad token is still 401.
- Client credentials: 43-character token, `expires_in` 3600, no refresh token. Wrong secret: 401 `invalid_client`.
- An expired or revoked token: 401 with `Bearer error="invalid_token"`. A token the server never had: 401, plain challenges.
- `--seed "oauth2:issue_token;client=app;value=known-token"` puts in a known token.
- Code flow: login is HTTP Basic, no page. No login 401; wrong password, or an account no `--oauth2-user` names, 302
  `error=access_denied`; unregistered redirect URI 400, no redirect; no `code_challenge` 302 `error=invalid_request`.
- A code lives 60 s and works once; a second use also revokes the token of the first (200, then 401).
- ID token: scope `openid`; the email claim needs scope `email`, the name claims need `profile`. ES256 (P-256) by default.
- Device flow: user code `ABCD-EFGH`, 600 s (no option), interval 5; `authorization_pending`, then `slow_down`.
  `approve_device` accepts an `account` that does not exist. An unknown user code: 409 over `--control`, a tool error in MCP.
- Discovery's `grant_types_supported` leaves out `refresh_token`, though the grant works (reported 2026-12-24).
- The clock is `SurlServerOptions.TimeProvider`; no console option moves it.

## Client: curl
- `--oauth2-pkce` listens on 127.0.0.1 at `--oauth2-redirect-port`; register `http://127.0.0.1:<port>/`, trailing slash included.
- Exit codes: 67 any refusal, 28 `--max-time` or `expired_token`. The app hears nothing after an unregistered redirect.
- `--oauth2-token-cache ""` in every test. A lifetime of 30 s or less counts as expired at once, so curl never sends an old token.
- The sign-in line goes to the `--stderr <file>` since Curl v0.4.0-preview.33, and to the real standard error before.
- Curl.Api: `CurlRequest.StandardError` gets the sign-in line, flushed, before the wait.
- curl-mcp: `standardError` comes only when curl ends. Device flow works beside `list_device_codes`; PKCE does not.

## Refresh
- Only a code or device grant gives a refresh token. A refresh spends it and writes a new pair; a used, expired or revoked one is 400 `invalid_grant`.
- When the refresh is refused curl says nothing about it: it drops the cached entry and starts the sign-in again, so give `--max-time` (exit 28). A 401 from the API does not make it refresh.
- Store events name them: `client/app/refresh/refresh-1` `written`, then `deleted` when used. `revoke_refresh_token` takes `id=refresh-1`.
