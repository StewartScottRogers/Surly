# ghcr.io/dexidp/dex:v2.46.1

Dex (CNCF OIDC provider, Go) as a second OAuth 2.0 server for the port's `--oauth2-*` options (Part B): client
credentials, and a device flow whose approval and rejection run from a script (no browser), with **native**
`slow_down` and `expired_token`. Digest `sha256:65b72ca0f4b0…`, 218 MB.

`config.yaml`: in-memory storage, `mockCallback` connector (logs in without a password), client `curl-cli` /
`smokesecret` (test value), device requests expire after 8 s. Set `issuer` to the published port.

Run (Git Bash, from this folder):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-dex -p 127.0.0.1:<P>:5556 \
      -v "$(cygpath -w $PWD)/config.yaml:/etc/dex/config.yaml:ro" ghcr.io/dexidp/dex:v2.46.1 dex serve /etc/dex/config.yaml

Smoke (2026-12-02, Git for Windows curl 8.22, `P=http://127.0.0.1:39700/dex`):

    curl -u curl-cli:smokesecret -d grant_type=client_credentials -d scope=openid $P/token  -> 200 access_token (JWT)
    curl -u curl-cli:bad -d grant_type=client_credentials $P/token                          -> 401 invalid_client
    curl -d client_id=curl-cli -d client_secret=smokesecret -d scope=openid $P/device/code > ddev.json
                                                     -> device_code, user_code XXXX-XXXX, expires_in, interval 5
    poll (grant_type=urn:ietf:params:oauth:grant-type:device_code)  -> 400 authorization_pending
    poll again at once                                                -> 400 slow_down
    ./dex-device.sh $P approve ; poll                                 -> 200 access_token
    poll again after success                                          -> 200 same token again (not invalid_grant)
    ./dex-device.sh $P rejected ; poll                                -> 500 page "Approval rejected."; poll stays authorization_pending
    wait > 8 s, poll                                                  -> 400 expired_token

Gotchas:
- The device-flow redirect URI must be registered literally as `/dex/device/callback`.
- Rejection never reaches the device: the poll stays `authorization_pending` until `expired_token`. For
  `access_denied` use `curlreview/oidc-provider:1`.
- A device code can be redeemed more than once (same token back).
- `dex-device.sh` needs `ddev.json` in the current folder and `node` on PATH.
