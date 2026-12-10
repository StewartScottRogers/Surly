# bitcoin/bitcoin:32.1-alpine (regtest JSON-RPC)

Bitcoin Core 32.1 `bitcoind -regtest` as a real JSON-RPC over HTTP server for the port's `--jsonrpc` option (Part B):
Basic auth, JSON-RPC 1.0 and 2.0 replies, batches, and **notifications answered with `204 No Content`**.
Digest `bitcoin/bitcoin@sha256:84e306bddae6cda089977c6afaee112e842a72d13a713e037548c793381fceff`, 92 MB.

Run (test password; regtest RPC port is 18443; no chain data to download):

    docker run -d --name <id>-btc -p 127.0.0.1:<P>:18443 bitcoin/bitcoin:32.1-alpine -regtest -printtoconsole \
      -rpcuser=rpc -rpcpassword=test123 -rpcbind=0.0.0.0 -rpcallowip=0.0.0.0/0

Clean up: `docker rm -fv <id>-btc` (Tor-control warnings in the log are harmless).

## Smoke results (2026-12-04, Git for Windows curl 8.22, `-u rpc:test123 -H "Content-Type: application/json"`, P=39860)

| Body | Result |
|---|---|
| `{"jsonrpc":"1.0","id":"a","method":"getblockcount","params":[]}` | 200 `{"result":0,"error":null,"id":"a"}` (1.0 shape) |
| `{"jsonrpc":"2.0","id":1,"method":"getblockchaininfo","params":[]}` | 200 `{"jsonrpc":"2.0","result":{"chain":"regtest",…}}` (no `error` member) |
| `{"jsonrpc":"2.0","method":"getblockcount","params":[]}` (notification) | **204 No Content**, empty body |
| batch: call id 1, notification, unknown method id 3 | 200 `[{…"result":0,"id":1},{…"error":{"code":-32601…},"id":3}]` (notification left out) |
| batch of notifications only | 204, empty body |
| `[]` (empty batch) | 200 `[]` (the spec asks for one `-32600` error; geth does that) |
| `{"jsonrpc":"2.0","id":9,"method":"nosuch"}` | 200, `-32601 Method not found` |
| `{"id":9,"method":"nosuch"}` (1.0 style) | **404**, `-32601` in the body |
| `{bad` | **500**, `-32700 Parse error`, `"id":null` |
| `-u rpc:wrong` | 401 (empty body) |
| GET | 405 |

Limits: HTTP status codes differ between 1.0 and 2.0 requests (1.0 errors use 404/500; 2.0 errors use 200), which is
Bitcoin Core's documented behaviour. Plain HTTP only. Wallet calls need `createwallet` first.
