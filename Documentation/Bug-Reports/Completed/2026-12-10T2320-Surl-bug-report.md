# Surl feature requests, 2026-12-10 23:20: servers the book's curl-feature recipes need

These are requests, not bugs. Build: Surl v0.1.18 (5d6d81c42), win-x64. The book is writing a triplet of recipes (console, C#, agent) for each of the 44 curl features with no URL scheme (Surly ADR-0023, batch-18). For many of them surl has no server, so each console recipe makes a small Python stand-in, and the C# and agent twins cannot use Surl.Api or surl-mcp. The author asked for one Surl request that grows as the shifts find more (2026-12-10). Items are added at the end with the date found.

| # | Request | Book recipe that waits | Found |
|---|---|---|---|
| 1 | Opt-in `direct-tcpip` forwarding on the SSH server (for example `--allow-tcp-forwarding`), in surl and as a `SurlServerOptions` property in Surl.Api | `ssh-jump-reach-a-server-through-a-jump-host`; `ssh-jump-reach-a-server-through-a-jump-host-in-csharp` (an in-process Surl.Api SSH server as the bastion; added 2026-12-11); `ssh-jump-reach-a-server-through-a-jump-host-from-an-agent` (a surl-mcp `start_server` bastion, so the opt-in should pass through `arguments`; added 2026-12-11) | 2026-12-10 |
| 2 | An HTTP answer with a body of the test's choosing to a POST (a canned response per path) | `graphql-query-an-api`, `graphql-query-an-api-from-an-agent` (surl-mcp's `start_server` has no way to answer a POST with a body either; added 2026-12-11), `jsonrpc-call-a-method`, `jsonrpc-call-a-method-from-an-agent` (surl-mcp's `start_server` likewise; added 2026-12-11), `connect-rpc-call-a-connect-service` (a Connect stream's body is binary envelopes, so the canned body must be sent byte for byte, with its content type), `connect-rpc-call-a-connect-service-from-an-agent` (surl-mcp's `start_server` likewise; added 2026-12-11); `otel-trace-transfers-with-opentelemetry` (a `200` to an OTLP/HTTP `POST /v1/traces`, so curl's export can succeed; today surl answers it 401, or 405 with `--allow-anonymous`; added 2026-12-11), `otel-trace-transfers-with-opentelemetry-from-an-agent` (surl-mcp's `start_server` likewise answers the export 401; added 2026-12-11) | 2026-12-10 |
| 3 | Extra response header fields per path (for example `--add-header <path>=<field>`) | `structured-fields-read-typed-response-fields`; `ratelimit-pace-wait-for-a-rate-limit-to-reset` (`RateLimit` and `RateLimit-Policy`, and a request quota answered with `429` past it; added 2026-12-11); `content-digest-check-a-body-with-digest-fields` (`Content-Digest` and `Repr-Digest` on served files, right or wrong on purpose; added 2026-12-11); `structured-fields-read-typed-response-fields-in-csharp` (the same fields from Surl.Api, as a `SurlServerOptions` setting; added 2026-12-11); `structured-fields-read-typed-response-fields-from-an-agent` (the same fields from surl-mcp, as a `start_server` argument; added 2026-12-11); `ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent` (the same `RateLimit` fields and quota from surl-mcp, as a `start_server` argument; added 2026-12-11); `content-digest-check-a-body-with-digest-fields-from-an-agent` (`Content-Digest` and `Repr-Digest` on files a surl-mcp `start_server` serves, as a `start_server` argument; added 2026-12-11) | 2026-12-10 |
| 4 | Compression dictionary transport: `Use-As-Dictionary` on chosen files, `dcb`/`dcz` answers (RFC 9842) | `compression-dictionary-receive-a-dictionary-compressed-response`; `compression-dictionary-receive-a-dictionary-compressed-response-in-csharp` (`Use-As-Dictionary` and `dcb`/`dcz` answers as `SurlServerOptions` settings in Surl.Api, in process; added 2026-12-11); `compression-dictionary-receive-a-dictionary-compressed-response-from-an-agent` (the same as a surl-mcp `start_server` opt-in, through `arguments` or a field; today `get_exchanges` shows no `Use-As-Dictionary`; added 2026-12-11) | 2026-12-10 |
| 5 | An Oblivious HTTP relay and gateway (RFC 9458) | `ohttp-relay-send-a-request-through-oblivious-http`; `ohttp-relay-send-a-request-through-oblivious-http-in-csharp` (the relay and gateway as Surl.Api listeners in process, in front of the Surl.Api target; added 2026-12-11); `ohttp-relay-send-a-request-through-oblivious-http-from-an-agent` (the relay and gateway as surl-mcp listeners, in front of the surl-mcp target; added 2026-12-11) | 2026-12-10 |
| 6 | A MASQUE proxy: CONNECT-UDP (RFC 9298) and CONNECT-IP (RFC 9484) | `masque-run-http3-through-a-masque-proxy`; `masque-run-http3-through-a-masque-proxy-in-csharp` (the proxy as a Surl.Api listener in process, in front of the Surl.Api HTTP/3 server; added 2026-12-11); `masque-run-http3-through-a-masque-proxy-from-an-agent` (the console twin's Python proxy in front of a surl-mcp HTTP/3 server; added 2026-12-11) | 2026-12-10 |
| 7 | WebSocket by extended CONNECT over HTTP/2 (RFC 8441) and HTTP/3 (RFC 9220) | `ws-extended-connect-open-a-websocket-over-http2` | 2026-12-10 |
| 8 | Listening on a Windows named pipe (the counterpart of `--unix-socket`), in surl and as a `SurlServerOptions` property in Surl.Api | `npipe-fetch-over-a-named-pipe`; `npipe-fetch-over-a-named-pipe-in-csharp` (an in-process Surl.Api server on a pipe; added 2026-12-11); `npipe-fetch-over-a-named-pipe-from-an-agent` (`start_server` on a pipe; added 2026-12-11) | 2026-12-10 |
| 9 | Listening on a vsock or Hyper-V socket, in surl and as a `SurlServerOptions` property in Surl.Api | `vm-socket-fetch-between-a-virtual-machine-and-its-host`; `vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp` (an in-process Surl.Api server on a Hyper-V socket; added 2026-12-11); `vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent` (a surl-mcp `start_server` server behind a Hyper-V relay; added 2026-12-11) | 2026-12-10 |
| 10 | A WireGuard peer listener (user space, as curl's `--wireguard` is) | `wireguard-fetch-through-a-wireguard-tunnel`; `wireguard-fetch-through-a-wireguard-tunnel-in-csharp` (the peer as a `SurlServerOptions` listener in Surl.Api, in process; added 2026-12-11); `wireguard-fetch-through-a-wireguard-tunnel-from-an-agent` (the peer as a `start_server` listen URL in surl-mcp; added 2026-12-11) | 2026-12-10 |
| 11 | gRPC-Web on the gRPC server: answer `application/grpc-web+proto` calls in gRPC-Web framing, trailers in the body | `grpc-web-call-a-grpc-web-service`; `grpc-web-call-a-grpc-web-service-from-an-agent` (a surl-mcp `start_server` gRPC server answers the call trailers-only, grpc-status 12, so the agent calls the console twin's stand-in; added 2026-12-11) | 2026-12-10 |
| 12 | A Server-Sent Events stream: answer a path with `text/event-stream` events (with `id` and `retry`), take `Last-Event-ID` on reconnection, and end the stream on cue (WHATWG HTML §9.2) | `sse-read-a-server-sent-events-stream`; `sse-read-a-server-sent-events-stream-in-csharp` (the same stream as a `SurlServerOptions` setting in Surl.Api, so a test can host it in process; added 2026-12-11); `sse-read-a-server-sent-events-stream-from-an-agent` (the same stream from a surl-mcp `start_server` server, so the opt-in should pass through `arguments` or a field; today a file of event text comes as `text/plain` and `get_exchanges` shows one exchange; added 2026-12-11) | 2026-12-11 |
| 13 | A resumable upload server: tus 1.0 (Core Protocol and Creation) and draft-ietf-httpbis-resumable-upload (interop version 6) on the HTTP server, with `HEAD` offsets and `PATCH` appends | `resumable-upload-resume-a-broken-upload` (and its C# and agent twins, which the planned fault-driven break needs) | 2026-12-11 |
| 14 | A read-only WebDAV view of the HTTP server: answer `PROPFIND` (`Depth: 0` and `1`) with `207 Multi-Status` listing `resourcetype`, `getcontentlength`, `getlastmodified` and `getetag` for the served folder (RFC 4918) | `webdav-tools-list-and-sync-a-collection` (and its C# and agent twins) | 2026-12-11 |
| 15 | An Oblivious DoH proxy and target (RFC 9230): configs at `/.well-known/odohconfigs`, sealed queries answered from surl's own zones | `oblivious-doh-hide-lookups-from-the-resolver` (and its C# and agent twins) | 2026-12-11 |
| 16 | An OAuth 2.0 token endpoint: the client credentials grant (RFC 6749 section 4.4) handing out a token surl's own `--user :<token>` accepts, and for the twins the device grant (RFC 8628) and the authorization code grant with PKCE (RFC 7636) | `oauth2-get-a-token-and-call-an-api` (and its C# and agent twins) | 2026-12-11 |
| 17 | A DPoP resource server (RFC 9449): with an opt-in, take a token held by `--user :<token>` only as `Authorization: DPoP` with a valid proof, and challenge with `DPoP-Nonce` | `dpop-bind-a-token-to-a-key` (and its C# and agent twins) | 2026-12-11 |
| 18 | A Privacy Pass origin and issuer (RFC 9577, RFC 9578, token type 2): answer chosen paths with `401` and a `PrivateToken` challenge, serve an issuer directory and sign Blind RSA token requests | `privacy-pass-answer-a-private-token-challenge` (and its C# and agent twins) | 2026-12-11 |
| 19 | TLSA records (type 52, RFC 6698) by name in the DNS server's zone files: `_443._tcp.www IN TLSA 3 1 1 <hex>` is refused at start, exit 37 `an unknown type TLSA`, though the RFC 3597 form `TYPE52 \# 35 <hex>` is served | `dane-check-a-certificate-against-tlsa-records` (and its C# and agent twins) | 2026-12-11 |
| 20 | Not a server but a crash found writing one: on Windows, `surl` starting HTTPS with a chain file leaves its intermediate in the user's `CA` store each time, and once dozens there share the intermediate's name (37 `CN=Test Intermediate` on the book's machine), every later start with a new intermediate of that name throws an unhandled `CryptographicException` from `SslStreamCertificateContext.Create` (exit 0xE0434352) instead of serving or exiting with a code. `https-serve-a-certificate-chain` is broken by it on that machine | `certificate-transparency-require-a-logged-certificate` (works round it with names of its own); `https-serve-a-certificate-chain` | 2026-12-11 |
| 21 | A WebSocket subprotocol server: pick `graphql-transport-ws`, `wamp.2.json` or `v12.stomp` from the client's `Sec-WebSocket-Protocol` and name it in the 101 answer, then answer the opening messages (`connection_ack` and one `next` event per `subscribe`; WAMP `WELCOME`/`SUBSCRIBED`/`EVENT`; STOMP `CONNECTED`/`MESSAGE`), in surl and as a `SurlServerOptions` property in Surl.Api. Today `--ws-echo` only echoes, does not answer `Sec-WebSocket-Protocol`, and Surl.Api 0.1.18 has no WebSocket member | `ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp` (the console twin echoes instead); `ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent` (a surl-mcp `start_server` server, so the opt-in should pass through `arguments`; today `get_exchanges` shows the 101 naming no subprotocol and the server echoing; added 2026-12-11) | 2026-12-11 |
| 22 | An HTTP answer chosen by the client hints: with an opt-in, send `Accept-CH` naming the hints wanted, and serve a different file per value of a named request field (for example `--vary <path>=Sec-CH-UA-Mobile:?1=<file>`), with `Vary` naming that field, so a test sees the version a browser would get | `client-hints-send-user-agent-client-hints` (today it shows only the hints arriving, in `--trace-ascii`); `client-hints-send-user-agent-client-hints-from-an-agent` (a surl-mcp `start_server` server, so the opt-in should pass through `arguments`; today `get_exchanges` shows the hints arriving and the same file is served whatever they say) | 2026-12-11 |
| 23 | An OpenTelemetry (OTLP/HTTP) receiver: accept `POST /v1/traces`, `/v1/metrics` and `/v1/logs` in JSON and protobuf, answer `200` with an empty `Export*ServiceResponse`, and keep what arrived for the test to read (store events, the control endpoint, surl-mcp) | `otel-trace-transfers-with-opentelemetry`, `otel-trace-transfers-with-opentelemetry-from-an-agent` (the collector is a second surl that only logs the export and refuses it with `401`); also "Protocols to Come", score 8.30 | 2026-12-11 |
| 24 | An OpenID Connect provider, growing item 16: discovery (`/.well-known/openid-configuration`), a JWKS, signed ID and access tokens for fixed users, the authorization code flow with PKCE, the device flow, refresh and expiry | `oauth2-get-a-token-and-call-an-api` and its agent twin (the issuer is `token-server.py`, a Python stand-in); also "Protocols to Come", score 8.85, its top candidate | 2026-12-11 |
| 25 | A writable WebDAV server, growing item 14: `PUT`, `DELETE`, `MKCOL`, `MOVE`, `COPY` and `PROPPATCH`, with `LOCK`/`UNLOCK` (RFC 4918), on the same folder the HTTP server serves; the base for CalDAV and CardDAV later | `webdav-tools-list-and-sync-a-collection` and its agent twin (the server is `dav-server.py`, a Python stand-in); also "Protocols to Come", score 7.60 | 2026-12-11 |

Ranked by how many recipes they would unblock, items 2 and 3 come first: an answer of the test's own to a POST, and extra response fields, would let surl stand in for GraphQL, JSON-RPC, Connect, OpenAPI, Structured Fields, RateLimit and OpenTelemetry collectors in the shifts still to run.

## 1. SSH `direct-tcpip` forwarding

surl's SSH server refuses every `direct-tcpip` channel with RFC 4254 reason code 1, administratively prohibited (Surl ADR-0051; `SshConnectionProtocol.cs` at v0.1.18). That is a sound default. An opt-in would let surl stand in for a bastion.

```
ssh-keygen -t rsa -b 3072 -N "" -f host_key
surl --hostkey host_key --user alice:s3cret sftp://127.0.0.1:2222/ &
surl --directory site http://127.0.0.1:8080/ &
curl -sS --ssh-jump alice:s3cret@127.0.0.1:2222 http://127.0.0.1:8080/hello.txt   # with the jump host's key in ~/.ssh/known_hosts
```

Observed: curl passes the key check and the login, then exits 7: the jump host refused to connect to 127.0.0.1 port 8080 (RFC 4254 reason code 1). Asked: with an opt-in option, open the channel to the requested host and port (limited to loopback or a list, as `--proxy-allow-origin` does for the proxy). The C# twin needs the same opt-in on `SurlServerOptions`, so a test can host the bastion in process.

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

## 11. gRPC-Web on the gRPC server

```
surl grpc://127.0.0.1:50051/ &
curl -s -i --http2-prior-knowledge --grpc-web --data-binary @ada.bin http://127.0.0.1:50051/greet.v1.Greeter/SayHello
```

Observed: `HTTP/2 200`, `content-type: application/grpc`, `grpc-status: 12`, `grpc-message: content-type not served`, and no body; curl exits 0, since the reply is gRPC's, not gRPC-Web's. Asked: answer a request of type `application/grpc-web+proto` (or `application/grpc-web`) as gRPC-Web does (github.com/grpc/grpc, doc/PROTOCOL-WEB.md): the reply's messages in frames, then a trailers frame (flags 0x80) carrying `grpc-status` and `grpc-message`, over HTTP/1.1 as well as HTTP/2, as Envoy's gRPC-Web filter does in front of a gRPC server.

## 12. A Server-Sent Events stream

```
surl --directory site http://127.0.0.1:8080/ &      # site/events.txt holds "id: 1\ndata: one\n\n"
curl -s -i --sse http://127.0.0.1:8080/events.txt
```

Observed: `200`, `Content-Type: text/plain`, the file as it is; curl writes it once and exits 0, because only a `text/event-stream` answer is a stream it follows and reconnects to. surl has no event server and no way to choose a content type. Asked: a stream source, for example `--sse <path>=<file>` serving the file's events as `text/event-stream` with a chosen `retry`, closing after them, resuming after the event a `Last-Event-ID` names, and answering `204` once the file is used up (the stand-in `sse-server.py` in the recipe's folder behaves so).

## 13. A resumable upload server

```
surl --directory store --allow-uploads --allow-anonymous http://127.0.0.1:8080/ &
curl -sS -v --resumable-upload -T report.txt http://127.0.0.1:8080/report.txt
```

Observed: `OPTIONS` is answered `405 Method Not Allowed`, so curl uses the IETF draft; its creation `PUT` (`Upload-Complete: ?0`, `Upload-Length: 110`, no body) is stored as an empty `store/report.txt` and answered `201 Created` with no `Location`, and curl exits 22 (`The server did not create an upload resource`). Asked: with `--allow-uploads`, answer `OPTIONS` with `Tus-Version: 1.0.0` and `Tus-Extension: creation`, take a tus `POST` creation and a draft creation `PUT` (never storing it as a file), answer `HEAD` with `Upload-Offset`, append `PATCH` bodies at the offset (409 on a mismatch), and store the file when the upload is complete. With `--fault drop;after-bytes=<n>;command=PATCH` (or a path scope) a test could then break the first append and watch curl resume, which is what the C# and agent twins of this recipe plan to do. The book's stand-in, `upload-server.py`, is in the recipe's folder.

## 14. A read-only WebDAV view

```
surl --directory site --allow-anonymous http://127.0.0.1:8080/ &
curl -sS --webdav-list http://127.0.0.1:8080/
```

Observed: `PROPFIND` is answered `501 Not Implemented`, and curl exits 22 (`The server answered PROPFIND with 501, not 207 Multistatus`). Asked: with an opt-in (for example `--webdav`), answer `PROPFIND` on a served folder with `207 Multi-Status` (RFC 4918 sections 9.1 and 13), the folder itself and, with `Depth: 1`, each direct member, giving `resourcetype` (`collection` for a folder), `getcontentlength`, `getlastmodified` and `getetag`; `Depth: infinity` may be refused with 403 as the RFC allows. Reading is enough for curl's `--webdav-list` and `--webdav-sync`, which never write. The book's stand-in, `dav-server.py`, is in the recipe's folder.

## 15. An Oblivious DoH proxy and target

```
surl --directory site dns://127.0.0.1:5353/ http://127.0.0.1:8080/ &
curl -sS --odoh-proxy http://127.0.0.1:8080/proxy --odoh-target http://127.0.0.1:8080/dns-query http://api.example.test:8080/status.txt
```

Observed: surl's HTTP listener serves no `/.well-known/odohconfigs`, so curl gets no config and exits 6 (`Could not resolve host: api.example.test`). Asked: with an opt-in, an ODoH target on the HTTP or HTTPS listener (RFC 9230 sections 5 to 6.4: one `ObliviousDoHConfig` at `/.well-known/odohconfigs`, `POST` of `application/oblivious-dns-message` opened and answered from the zones surl already serves) and an ODoH proxy (`POST` with `targethost` and `targetpath`, passed on to the target without the client's headers), as Curl ADR-1127 expects them. The book's stand-in, `odoh.py`, is in the recipe's folder.

## 16. An OAuth 2.0 token endpoint

```
surl --directory site --cert server.pem --key server.key --user :t0ken-from-the-server https://127.0.0.1:8080/ &
curl -sS --oauth2-client-credentials https://127.0.0.1:8080/token --oauth2-client-id app --oauth2-client-secret s3cret --cacert server.pem https://127.0.0.1:8080/hello.txt
```

Observed: surl has no token endpoint (no `oauth2` subject in `surl --help all`), and a `POST` to `/token` is a write it refuses with `401` and no OAuth 2.0 error body, so curl exits 8 (`The token endpoint gave an answer curl cannot use: 401 Unauthorized`) and never calls the API. Asked: with an opt-in (for example `--oauth2-client app:s3cret`), a token endpoint at a path of the test's choosing that takes the client credentials grant with the client authenticated by HTTP Basic or in the body (RFC 6749 sections 2.3.1, 4.4 and 5.1, `invalid_client` per 5.2 when wrong), and hands out a Bearer token that the same surl then accepts as it accepts `--user :<token>` today, with a lifetime the test chooses, so a test can see a token expire and be fetched again. The device grant (RFC 8628) and the authorization code grant with PKCE (RFC 7636) would serve the C# and agent twins. The book's stand-in, `token-server.py`, is in the recipe's folder.

## 17. A DPoP resource server

```
openssl ecparam -genkey -name prime256v1 -noout -out dpop.pem
surl --directory site --cert server.pem --key server.key --user :t0ken-bound-to-a-key https://127.0.0.1:8080/ &
curl -sS -f --dpop dpop.pem --oauth2-bearer t0ken-bound-to-a-key --cacert server.pem https://127.0.0.1:8080/hello.txt
```

Observed: surl has no `dpop` subject in `surl --help all`, and takes the token only as `Authorization: Bearer`, so curl's `Authorization: DPoP t0ken-bound-to-a-key` with its `DPoP` proof is answered `401` and curl exits 22. Asked: with an opt-in (for example `--dpop-required`), a resource server per RFC 9449 sections 4.3, 7.1, 8 and 9: take the token only as `Authorization: DPoP` with one `DPoP` proof whose `typ`, signature (ES256 at least, RS256 too), `htm`, `htu`, `ath`, `iat` and unused `jti` hold, refuse a Bearer token or a bad proof with `401` and `WWW-Authenticate: DPoP error="invalid_token"` or `"invalid_dpop_proof"`, and, when the test asks, demand a server nonce with `401`, `error="use_dpop_nonce"` and a fresh `DPoP-Nonce`. A replayed proof refused would serve the C# twin. The book's stand-in, `dpop-gate.py`, is in the recipe's folder.

## 18. A Privacy Pass origin and issuer

```
surl --directory site http://127.0.0.1:8080/ &
curl -sS --privacy-pass http://127.0.0.1:8082/token-request http://127.0.0.1:8080/hello.txt
```

Observed: surl has no `privacy-pass` subject in `surl --help all` and never answers with a `PrivateToken` challenge, so curl gets the file at once and never asks an issuer; there is nothing for `--privacy-pass` to answer. Asked: with an opt-in (for example `--privacy-pass-issuer` and `--require-private-token <path>`), an issuer on the HTTP listener (`/.well-known/private-token-issuer-directory`, and a `TokenRequest` of type 2 answered with a blind RSASSA-PSS SHA-384 signature, RFC 9578 section 6), and an origin that answers the chosen paths with `401` and `WWW-Authenticate: PrivateToken challenge=..., token-key=...` until a token for one of its challenges, signed by the issuer's key, comes with the request (RFC 9577). The book's stand-in, `privacy-pass-stand-in.py` in the recipe's folder, behaves so.

## 20. A crash on a chain whose intermediate's name is crowded in the Windows CA store

```
openssl req -x509 -newkey rsa:2048 -nodes -keyout root.key -out root.pem -days 30 -subj "/CN=Test Root" -addext "basicConstraints=critical,CA:TRUE" -addext "keyUsage=critical,keyCertSign,cRLSign"
openssl req -newkey rsa:2048 -nodes -keyout inter.key -out inter.csr -subj "/CN=Test Intermediate"
printf "basicConstraints=critical,CA:TRUE,pathlen:0\nkeyUsage=critical,keyCertSign,cRLSign\n" > inter.ext
openssl x509 -req -in inter.csr -CA root.pem -CAkey root.key -CAcreateserial -out inter.pem -days 30 -extfile inter.ext
openssl req -newkey rsa:2048 -nodes -keyout leaf.key -out leaf.csr -subj "/CN=127.0.0.1"
printf "subjectAltName=IP:127.0.0.1\nbasicConstraints=CA:FALSE\n" > leaf.ext
openssl x509 -req -in leaf.csr -CA inter.pem -CAkey inter.key -CAcreateserial -out leaf.pem -days 30 -extfile leaf.ext
cat leaf.pem inter.pem > chain.pem
surl --directory site --cert chain.pem --key leaf.key https://127.0.0.1:8443/
```

Observed (Windows 11, 2026-12-11, `Cert:\CurrentUser\CA` holding 37 certificates named `CN=Test Intermediate` and 36 `CN=Test Root`, left by earlier runs of the book's recipes): `Unhandled exception. System.Security.Cryptography.CryptographicException: An unknown chain building error occurred.` at `X509Chain.Build`, from `SslStreamCertificateContext.Create` in `Surl.Networking.ServerTlsSettings..ctor`; the process ends with 0xE0434352. The same commands with names never used before (`CN=CT Lane Root`, `CN=CT Lane Intermediate`) start and serve, three times running; each of those runs added one more certificate to the store. Asked: catch the chain-building failure and exit with a code and a message naming the certificate file, as for a certificate it cannot load (58); and consider not leaving served intermediates in the user's store, or building the context so a crowded store does not stop it.

## 23 to 25. Servers that are also in the book's "Protocols to Come"

The author asked (2026-12-11) for these three because batch-18's recipes had to build each as a Python stand-in, and each also ranks high in the book's appendix of protocols to add next (`Book/references/candidate-protocols.yml`, ADR-0024). Building them in surl, Surl.Api and surl-mcp would remove the stand-ins from these recipes and their twins.

- **23, OTLP receiver:** curl's `--otel-endpoint` exports each transfer's client span as OTLP/HTTP JSON. Today the recipe's collector is a surl that logs the `POST` and refuses it with `401`, so it can show only that a span left curl; with a receiver it can show what the span says (trace id, the `traceparent` sent, timings).
- **24, OpenID Connect provider:** item 16 asks for the client credentials grant alone. The provider would serve every flow curl's `--oauth2-*` options use (client credentials, device, PKCE), plus the discovery document and keys that DPoP and ID-token checks need.
- **25, writable WebDAV:** item 14 asks for `PROPFIND` only, which is enough for `--webdav-list` and `--webdav-sync`. Writes and locks would let a recipe show a sync both ways, and they are what CalDAV and CardDAV are built on.

## Filed

2026-12-11, by the Surl session: all 25 items as BL-2608 to BL-2783 (176 tasks, Surl commit 1814ecb1f on factory/phase-1), in this order of work. Each chain ends with the feature in surl, as a `SurlServerOptions` member in Surl.Api, and in surl-mcp's `start_server`.

| Item | Surl tasks |
|---|---|
| 20, the Windows CA-store chain crash (High) | BL-2608 |
| 2, a canned answer to a POST (High) | BL-2609 to BL-2615 |
| 3, extra response header fields (High) | BL-2616 to BL-2621 |
| An umbrella decision on serving what only the Curl port's client options ask for (Surl ADR-0210) | BL-2622 |
| 24 and 16, OpenID Connect provider, client credentials token endpoint first | BL-2623 to BL-2640 |
| 23, OTLP/HTTP receiver | BL-2641 to BL-2649 |
| 25 and 14, WebDAV, read-only `PROPFIND` first | BL-2650 to BL-2662 |
| 1, SSH `direct-tcpip` opt-in | BL-2663 to BL-2667 |
| 4, compression dictionaries | BL-2668 to BL-2674 |
| 5, OHTTP relay and gateway | BL-2675 to BL-2683 |
| 6, MASQUE | BL-2684 to BL-2691 |
| 8, named pipe | BL-2692 to BL-2696 |
| 9, Hyper-V socket and vsock | BL-2697 to BL-2702 |
| 10, WireGuard peer | BL-2703 to BL-2714 |
| 12, Server-Sent Events | BL-2715 to BL-2722 |
| 13, resumable uploads | BL-2723 to BL-2729 |
| 15, ODoH | BL-2730 to BL-2737 |
| 17, DPoP | BL-2738 to BL-2744 |
| 18, Privacy Pass | BL-2745 to BL-2753 |
| 19, TLSA by name | BL-2754 to BL-2756 |
| 11, gRPC-Web | BL-2757 to BL-2762 |
| 21, WebSocket subprotocols | BL-2763 to BL-2771 |
| 22, client hints | BL-2772 to BL-2777 |
| 7, WebSocket over HTTP/2 and HTTP/3 extended CONNECT | BL-2778 to BL-2783 |

The client options these servers answer (`--sse`, `--dpop`, `--wireguard`, `--webdav-list` and others) are not in upstream curl 8.21.0, so Surl judges each server by its RFC, not by the Curl port's output (Surl ADR-0003, ADR-0083). The Surl session will message the tag and commit of each release that carries any of these; the book re-pins on it.

2026-12-11: item 20 fixed on Surl's factory/phase-1 as BL-2608 (05047c28d), not yet released. surl now removes the intermediates it adds to `Cert:\CurrentUser\CA` when it stops (a per-thumbprint count keeps one while another server in the same process serves it), a chain-building failure exits 58 instead of crashing, and certificates the user already had are left alone. Copies left by earlier runs stay until cleared (Surl ADR-0208). Limit: two separate surl processes serving the same chain share one entry, and the first to stop removes it.
