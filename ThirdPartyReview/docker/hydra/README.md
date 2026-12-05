# oryd/hydra:v26.2.0

Ory Hydra (Go, fosite) as a third OAuth 2.0 server for `--oauth2-*` (Part B): client credentials and RFC 8628
device flow, approved through Hydra's **admin API** by script (`hydra-device.sh`, no browser, no login UI needed).
Digest `sha256:ff67c7fb5f95…`, 74 MB.

Run (the system secret is generated at start; `URLS_*` point at an unused port because the script answers the
login, consent and device challenges itself):

    SEC=$(openssl rand -hex 16)
    docker run -d --name <id>-hydra -p 127.0.0.1:<P>:4444 -p 127.0.0.1:<A>:4445 -e DSN=memory -e SECRETS_SYSTEM=$SEC \
      -e URLS_SELF_ISSUER=http://127.0.0.1:<P>/ -e URLS_LOGIN=http://127.0.0.1:<X>/login \
      -e URLS_CONSENT=http://127.0.0.1:<X>/consent -e URLS_DEVICE_VERIFICATION=http://127.0.0.1:<X>/device \
      -e URLS_DEVICE_SUCCESS=http://127.0.0.1:<X>/done oryd/hydra:v26.2.0 serve all --dev
    curl -X POST http://127.0.0.1:<A>/admin/clients -H "Content-Type: application/json" -d \
      '{"client_id":"curl-cli","client_secret":"smokesecret","grant_types":["client_credentials","urn:ietf:params:oauth:grant-type:device_code","refresh_token"],"scope":"openid offline read"}'

Optional: `-e TTL_DEVICE_USER_CODE=8s -e OAUTH2_DEVICE_AUTHORIZATION_TOKEN_POLLING_INTERVAL=2s` (both honoured in
the device response).

Smoke (2026-12-02, Git for Windows curl 8.22, P=39710, A=39711):

    curl -u curl-cli:smokesecret -d grant_type=client_credentials -d scope=read $P/oauth2/token   -> 200 ory_at_… bearer
    curl -u curl-cli:bad -d grant_type=client_credentials $P/oauth2/token                         -> 401 invalid_client
    curl -u curl-cli:smokesecret -d client_id=curl-cli -d "scope=openid offline" $P/oauth2/device/auth
                                       -> device_code, user_code, verification_uri(_complete), expires_in 599, interval 5
    poll                                                       -> 400 authorization_pending (also on rapid re-poll)
    ./hydra-device.sh $P $A <user_code> ; poll                 -> 200 access_token + id_token (+ refresh_token)
    poll again                                                 -> 400 invalid_grant
    ./hydra-device.sh $P $A <user_code> reject ; poll          -> still authorization_pending

Gotchas:
- `DSN=memory` still needs `SECRETS_SYSTEM`, or every token request fails with "Could not ensure that signing keys".
- `/oauth2/device/auth` needs `client_id` in the body even with Basic auth ("Provided client_id mismatch").
- The device response carries a stray `"Header":null` member.
- No `slow_down`, no `access_denied` (a rejected login leaves the poll pending) and **no `expired_token`**: with
  `TTL_DEVICE_USER_CODE=8s` a poll 10 s later still says `authorization_pending`. Use `curlreview/oidc-provider:1`
  for those error codes.
- `hydra-device.sh` needs `node` on PATH (JSON parsing).
