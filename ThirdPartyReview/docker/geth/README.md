# ethereum/client-go:v1.17.10 (`geth --dev` JSON-RPC)

Geth 1.17.10 in `--dev` mode (in-memory chain, chain id 1337) as a second real JSON-RPC 2.0 server for the port's
`--jsonrpc` option (Part B). Unlike Bitcoin Core it answers a notification with **200 and an empty body**, rejects an
empty batch with `-32600`, and requires `Content-Type: application/json` (else 415).
Digest `ethereum/client-go@sha256:5015dcab74ec5c9ef6584ada930ea353264a1c4e72383f256802e3178e10918c`, 103 MB.

Run (no auth):

    docker run -d --name <id>-geth -p 127.0.0.1:<P>:8545 ethereum/client-go:v1.17.10 --dev --http --http.addr 0.0.0.0 \
      --http.vhosts '*' --http.api eth,net,web3

Clean up: `docker rm -fv <id>-geth`.

## Smoke results (2026-12-04, Git for Windows curl 8.22, `-H "Content-Type: application/json"`, P=39862)

| Body | Result |
|---|---|
| `{"jsonrpc":"2.0","id":1,"method":"eth_chainId","params":[]}` | 200 `{"jsonrpc":"2.0","id":1,"result":"0x539"}` |
| `{"jsonrpc":"2.0","id":2,"method":"web3_clientVersion"}` (no `params`) | 200 `Geth/v1.17.10-stable-1df30b18/linux-amd64/go1.27.3` |
| `{"jsonrpc":"2.0","method":"eth_chainId"}` (notification) | **200, empty body**, `application/json` |
| batch: call id 1, notification, unknown method id 3 | 200, two replies (notification left out), `-32601` for id 3 |
| `[]` | 200 `{"jsonrpc":"2.0","id":null,"error":{"code":-32600,"message":"empty batch"}}` |
| `{"jsonrpc":"2.0","id":4,"method":"nosuch"}` | 200, `-32601` |
| `{bad` | 200, `-32700 parse error`, `"id":null` |
| `eth_getBalance` with `"0xzz"` | 200, `-32602 invalid argument 0 …` |
| same call, curl's default `application/x-www-form-urlencoded` | **415** `invalid content type, only application/json is supported` |
| GET `/` | 200 (empty) |

Limits: no authentication on the HTTP endpoint (`--authrpc.jwtsecret` is for the engine API port only). All JSON-RPC
errors come back as HTTP 200. WebSocket (`--ws`, 8546) not tested.
