<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# wireguard facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl 0.4.0-preview.31 (Curl 1aacee858f), 2026-12-24, windows. Linux and macOS not run.

## Listen URLs and readiness
`wireguard://127.0.0.1:{{port}}/`, UDP, `ready: none` (verify waits for the `Listening on` lines). A second listen URL whose host is the tunnel address (`http://10.77.0.1/`) is served inside the tunnel and opens no socket. User space on both sides: no interface, no administrator.

## Server options that matter
- `--wireguard-private-key <file>`: base64 of 32 bytes. Without it a key is made at each start and stdout has `wireguard public key: <base64>` after the `Listening on` lines (Surl.Api: `WireGuardPublicKey`; surl-mcp: in `log_lines`).
- `--wireguard-peer <public key>[,<client address>]`, repeatable. `--wireguard-preshared-key <public key>=<file>` (probed: without the matching `PresharedKey` line the client times out). `--wireguard-address` moves the tunnel address.
- `--wireguard-accept-any-peer`: loosens, warns.

## Secure by default
- An unlisted key, a listed key from another inner address, or another address in the tunnel network: silence, curl 28 with `--connect-timeout`. A port nobody serves inside: reset, curl 7.
- A key or other option given but no client: exit 2. With no `--wireguard-*` option at all (and in Surl.Api with an empty `WireGuardPeers`) surl starts anyway, a peer nobody can use (reported to Surl, 2026-12-24).

## Client: curl
`--wireguard <wg-quick file>`; Curl.Api and the curl tool: extension option `wireguard`. `AllowedIPs` must cover the URL's address.

## MCP
surl-mcp counts the tunnel address as not loopback: `start_server` is refused unless the host was started with `--allow-non-loopback`. `login_judged` names the client's public key as `account`, refused ones too; `tunnel_session` has the counters.

## Gotchas
- Any 32 bytes are a private key, so a test key can be readable text in base64. `openssl pkey` derives the public half (`public-key.sh` in `wireguard-serve-a-wireguard-peer`); LibreSSL on macOS not tried.
- With `-v` surl prints every encrypted datagram; filter for lines with ` * `.

## Recipes
`wireguard-serve-a-wireguard-peer` and twins; `wireguard-fetch-through-a-wireguard-tunnel` and twins (a Python peer that answers for every address).
