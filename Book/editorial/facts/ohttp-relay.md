<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# ohttp-relay

Probed on Windows with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 (2026-12-24).

- Same name, two meanings: surl `--ohttp-relay /relay=<gateway URL>` is a relay; curl `--ohttp-relay <URL>` sends through one, and needs `--ohttp-keys <URL or file>` (exit 2 without).
- surl `--ohttp-gateway /gateway` answers sealed requests from its own content and connects nowhere; the authority inside (`surl.test`) need not exist. Keys: `GET` of the path or of `/.well-known/ohttp-gateway`, `application/ohttp-keys`.
- `--ohttp-key <file>`: 64 hexadecimal digits (`openssl rand -hex -out gateway.key 32`); a file that is no key is exit 37. Without it a new key at each start: saved keys get 422, curl exit 22 `The Oblivious HTTP relay returned error: 422`.
- Relay to a gateway that is down, outside loopback, or with an untrusted certificate: 502 each time, curl exit 22. `--ohttp-relay-insecure` skips the certificate check and is refused unless a relay names an `https` gateway. GET of a relay path 405.
- `-v --log-file` on the gateway: `* POST /gateway: 200, the sealed GET /plan.txt was answered 200`; on the relay `* POST /relay: 200, the gateway's answer was returned as it came`. The relay's post has five headers: Host, Content-Type, Content-Length, Connection, Accept.
- Surl.Api: `OhttpGatewayPath`, `OhttpRelays` (`SurlObliviousRelay(path, url)`), `OhttpKey` (hex text), `ObliviousRequestEvent` (`SurlEventKind.ObliviousRequest`). surl-mcp event kind `oblivious_request`: `method`, `inner_scheme`, `authority`, `path`, `status`.
- surl-mcp `get_exchanges` gives a sealed chunk as Base64 (`encoding`), so decode before searching it.
- Git Bash rewrites a bare `/gateway` argument as a disk path (surl then exits 2): `export MSYS_NO_PATHCONV=1`.
- Two surl processes cannot share one `--directory` (exit 124).
