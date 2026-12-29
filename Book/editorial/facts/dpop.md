<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# dpop facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl (Curl 1aacee858f, v0.4.0-preview.31), 2026-12-24, Windows.

- `--dpop-required` needs a token to take (`--user :tok`, `--user-file`, an OAuth 2.0 client), else exit 2. `--dpop-nonce`, `--dpop-bind`, `--dpop-alg` need it, exit 2.
- It does not ask for a login. A server with only `--oauth2-client` and no account serves a request with no token, 200, `--auth bearer` or not. Add any `--user`; `--auth bearer` then leaves DPoP as the only challenge.
- Refusals are 401 with `www-authenticate: DPoP error="..."`: Bearer, unknown token or wrong key `invalid_token`; replayed, wrong algorithm, clock off by more than 300 s `invalid_dpop_proof`; nonce wanted `use_dpop_nonce` and a `DPoP-Nonce`. No token at all: the challenge has `algs` and no error.
- A provider token is bound to the key that signed the token request; `token_type` is `DPoP`. A `--user :tok` token is bound to nothing without `--dpop-bind <thumbprint>`.
- curl signs with ES256 for a P-256 key and RS256 for an RSA key; it has no way to send PS256. The thumbprint is `dpop_jkt` in its token cache.
- Events: Surl.Api `DpopEvent` (`RecordExchanges` on), surl-mcp `get_events` kind `dpop`: `action`, `path`, `reason` (`bearer-not-allowed`, `token-key-mismatch`, `nonce-required`, `algorithm-not-allowed`, `iat-too-old`).
- Curl.Api: with the `dpop` extension option `CurlResponse.Headers` is empty, on 200 and 401 alike (reported 2026-12-24; Curl says v0.4.0-preview.33 fixes it, not checked here); console `-i` is right. Set `HttpAuthentication = Bearer` with `XOAuth2Bearer` for a request without `dpop`, or no token is sent.
