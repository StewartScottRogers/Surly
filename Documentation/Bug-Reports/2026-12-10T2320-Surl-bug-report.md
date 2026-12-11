# Surl feature requests, 2026-12-10 23:20: servers the book's curl-feature recipes need

These are requests, not bugs. Build: Surl v0.1.18 (5d6d81c42), win-x64. The book is writing a triplet of recipes (console, C#, agent) for each of the 44 curl features with no URL scheme (Surly ADR-0023, batch-18). For many of them surl has no server, so each console recipe makes a small Python stand-in, and the C# and agent twins cannot use Surl.Api or surl-mcp. The author asked for one Surl request that grows as the shifts find more (2026-12-10). Items are added at the end with the date found.

| # | Request | Book recipe that waits | Found |
|---|---|---|---|
| 1 | Opt-in `direct-tcpip` forwarding on the SSH server (for example `--allow-tcp-forwarding`) | `ssh-jump-reach-a-server-through-a-jump-host` | 2026-12-10 |
| 2 | An HTTP answer with a body of the test's choosing to a POST (a canned response per path) | `graphql-query-an-api`, `jsonrpc-call-a-method` | 2026-12-10 |
| 3 | Extra response header fields per path (for example `--add-header <path>=<field>`) | `structured-fields-read-typed-response-fields` | 2026-12-10 |
| 4 | Compression dictionary transport: `Use-As-Dictionary` on chosen files, `dcb`/`dcz` answers (RFC 9842) | `compression-dictionary-receive-a-dictionary-compressed-response` | 2026-12-10 |
| 5 | An Oblivious HTTP relay and gateway (RFC 9458) | `ohttp-relay-send-a-request-through-oblivious-http` | 2026-12-10 |
| 6 | A MASQUE proxy: CONNECT-UDP (RFC 9298) and CONNECT-IP (RFC 9484) | `masque-run-http3-through-a-masque-proxy` | 2026-12-10 |
| 7 | WebSocket by extended CONNECT over HTTP/2 (RFC 8441) and HTTP/3 (RFC 9220) | `ws-extended-connect-open-a-websocket-over-http2` | 2026-12-10 |
| 8 | Listening on a Windows named pipe (the counterpart of `--unix-socket`) | `npipe-fetch-over-a-named-pipe` | 2026-12-10 |
| 9 | Listening on a vsock or Hyper-V socket | `vm-socket-fetch-between-a-virtual-machine-and-its-host` | 2026-12-10 |
| 10 | A WireGuard peer listener (user space, as curl's `--wireguard` is) | `wireguard-fetch-through-a-wireguard-tunnel` | 2026-12-10 |

Ranked by how many recipes they would unblock, items 2 and 3 come first: an answer of the test's own to a POST, and extra response fields, would let surl stand in for GraphQL, JSON-RPC, Connect, OpenAPI, Structured Fields, RateLimit and OpenTelemetry collectors in the shifts still to run.

## 1. SSH `direct-tcpip` forwarding

surl's SSH server refuses every `direct-tcpip` channel with RFC 4254 reason code 1, administratively prohibited (Surl ADR-0051; `SshConnectionProtocol.cs` at v0.1.18). That is a sound default. An opt-in would let surl stand in for a bastion.

```
ssh-keygen -t rsa -b 3072 -N "" -f host_key
surl --hostkey host_key --user alice:s3cret sftp://127.0.0.1:2222/ &
surl --directory site http://127.0.0.1:8080/ &
curl -sS --ssh-jump alice:s3cret@127.0.0.1:2222 http://127.0.0.1:8080/hello.txt   # with the jump host's key in ~/.ssh/known_hosts
```

Observed: curl passes the key check and the login, then exits 7: the jump host refused to connect to 127.0.0.1 port 8080 (RFC 4254 reason code 1). Asked: with an opt-in option, open the channel to the requested host and port (limited to loopback or a list, as `--proxy-allow-origin` does for the proxy).

## 2. An answer of the test's choosing to a POST

```
surl --directory site http://127.0.0.1:8080/ &
curl -s -o /dev/null -w "%{http_code}\n" -d '{"query":"{a}"}' -H "Content-Type: application/json" http://127.0.0.1:8080/graphql
```

Observed: `401` (a POST without `--allow-uploads`); a GET of a served file is `200`. Surl.Api has response overrides for this, but surl and surl-mcp do not. Asked: an option that answers a method and path with a fixed status, content type and body from a file (for example `--respond POST:/graphql=200;application/json;@answer.json`), and the same in surl-mcp.

## 3. Extra response header fields

surl has `--set-cookie` but no way to add another field. Asked: `--add-header <path or *>=<field>: <value>` (repeatable), so a test can send `Cache-Status`, `Priority`, `RateLimit` and the like.

## 4 to 10

Each is a listener surl does not have today: `surl -V` and `surl --help all` (v0.1.18) list none of them. The book's stand-ins (Python, standard library only) are in each recipe's folder under `Book/parts/`, if a reference helps.
