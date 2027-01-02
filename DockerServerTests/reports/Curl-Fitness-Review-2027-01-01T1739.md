# Curl Fitness Review — 2027-01-01T1739 (SignalR, Socket.IO, WebTransport and extension options on v1.0.3)

An outside fitness review of the .NET curl port. This file is written to be handed to the .NET Curl repository's AI.
**Every finding below is a self-contained remediation task.**

**This run covered only what no report had covered on v1.0.3:** `signalr`/`signalrs`, `socketio`/`socketios` and
`webtransport` against real servers, and the extension options. No original protocol was compared.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2027-01-01T1739 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `17e3efc8d81e1a9c6a1c04a92980a4784991d868` (tag `v1.0.3`) |
| Binaries tested | Release `v1.0.3`, `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified |
| Target version | curl 8.24.0 (`Gap/Baselines/target.json`) |
| Reference (Part A) | not run |
| Platforms | Windows 11 x64; Linux x64 (a temporary Ubuntu 26.04 WSL distribution) |
| Part A counts (new) | 0 Critical, 0 High, 0 Medium, 0 Low |
| Part B counts (new) | 0 Critical, 0 High, 8 Medium, 1 Low |

**Original protocols:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`,
`ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss`,
`ipfs`, `ipns`.

**Extended protocols:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`,
`grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `memcached`, `memcacheds`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`,
`natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`,
`stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and `curl-proto-<scheme>` helpers.

## Release readiness verdict

This verdict judges Part B (extended protocols and extension options) only.

**Public preview, not ready for release.** No Critical or High finding and no data loss, but several places drop or
bypass a security setting the user gave.

**Blockers:**

| ID | Problem |
| --- | --- |
| EXT-348 | (earlier report, not re-run) `coaps` ignores `--tls-max`, `--tlsv1.3` and `--ciphers` and connects anyway |
| EXT-352 | `webtransport` ignores `--ciphers`, `--tls13-ciphers`, `--curves` and `--tls-max` |
| EXT-353 | `webtransport` ignores `--cert`, even a file that does not exist |
| EXT-354 | `webtransport` ignores `--cert-status` |
| EXT-355 | `webtransport` ignores `HTTPS_PROXY` and connects directly |
| EXT-356 | `--powershell` and `--csharp` code sends the cookie to another host on a redirect |
| EXT-357 | A `--cache-dir` hit skips `--require-sct`, `--mldsa-verify` and `--dane` |
| EXT-358 | `--npipe` and `--vm-socket` are ignored by UDP transfers, which go out over IP |
| EXT-360 | `signalrs` follows a negotiate redirect to `http://` despite `--ssl-reqd` or `--proto-redir =https` |

**Before claiming ready for release:**

| ID | Problem |
| --- | --- |
| EXT-359 | `--ws-extended-connect h3` ignores `--unix-socket` and connects over UDP |
| EXT-349 | (earlier report, not re-run) `coaps` ignores `--cert` |

**Earlier blockers.** The latest report's one blocker, EXT-348, was not re-run.

**Strengths.** SignalR and Socket.IO worked against real ASP.NET Core and socket.io 4.8.4 servers: invocations, streams,
events, namespaces, bearer tokens, TLS options over `signalrs`. WebTransport's three modes worked against webtransport-go,
up to 3 MB byte for byte. In the extension options these held up against hostile replies: `--webdav-sync` refused every
escaping or unsafe name and kept the old file after a cut download; `--cache-dir` did not reuse answers across
credentials or cookies and did not store cut replies; `--segments` fell back on mismatched ranges and validators;
`--har`, `--otel-endpoint`, `--record` and `--log-file` did not write the test credentials (a JSON body in HAR is written
as documented); `--ssh-jump` checked the jump host's key and sent no UDP around it; `--wireguard` and `--masque` sent no
UDP around their tunnels; `--openapi` refused path escapes and header injection; generated code quoted hostile values
correctly.

**Limits of this verdict.** Real servers only for SignalR (ASP.NET Core), Socket.IO (Node), WebTransport (webtransport-go)
and OpenSSH as a jump host; everything else was Python mocks. The real SignalR and Socket.IO servers were tried from
Windows only. Not exercised, or only their refusals: the success paths of `--sigstore-bundle`, `--privacy-pass`,
`--odoh-*`, `--ohttp-*`, `--masque`, `--wireguard`, `--npipe`, `--vm-socket`, `--quic-migrate`, `--require-sct`,
`--mldsa-verify`, `--dane`, `--compression-dictionary`, `--user-from-keychain`, `--oauth2-device`, `--oauth2-pkce`,
`--ws-repl` and `--zsync`. No macOS, no arm64.

**Bar for "ready for release":** 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux
build.

---

## Part A, original C curl protocols

No findings: not compared in this run.

---

## Part B, .NET extended protocols and extension options

The WebTransport server used below: `martenseemann/webtransport-go-interop:v0.14.0`, set up as in
`DockerServerTests/docker/webtransport-go/README.md` of the Surly repository (`TESTCASE=transfer`, a self-signed
certificate, `www/ep1/hello.txt`, UDP 443 published as port P). It also answers plain HTTP/3. The server serves one
session per process; run `./server` in a loop.

### EXT-352 [Medium]: `webtransport` ignores `--ciphers`, `--tls13-ciphers`, `--curves` and `--tls-max`

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `webtransport`, TLS options; security
- Repro, with the server above:
  `curl -sS -k --tls13-ciphers NOPE -d "GET hello.txt" webtransport://127.0.0.1:P/ep1`
  and the same with `--ciphers NOPE`, `--curves NOPE`, `--tls-max 1.2`.
- Expected: as for `https://` over HTTP/3 in the same binary against the same server (`--http3-only`): `--ciphers`,
  `--tls13-ciphers` and `--curves NOPE` exit 59, `--tls-max 1.2` exits 35.
- Actual: all four send the data, print the server's file and exit 0.
- Likely location: `Extended/Protocols/WebTransport/Curl.Extended.Protocol.WebTransport.UnitLibrary/Session/WebTransportQuicDialer.cs`:
  `CreateQuicSettings` builds the TLS settings from the server name only.
- Acceptance check: each repro exits non-zero, prints nothing on stdout and the server receives no session.

### EXT-353 [Medium]: `webtransport` ignores `--cert`, even a file that does not exist

- Confidence: Confirmed for the ignored option (Windows and Linux). That a valid certificate is not sent either is
  Probable: read from the source.
- Protocol/area: `webtransport`, client authentication; security
- Repro: `curl -sS -k --cert nosuch.pem -d "GET hello.txt" webtransport://127.0.0.1:P/ep1; echo $?`
- Expected: as for `https://` with `--http3-only` in the same binary: exit 58. A valid `--cert`/`--key` is offered when
  the server asks, or the transfer is refused.
- Actual: the file is printed, exit 0, no message.
- Likely location: `.../WebTransport.UnitLibrary/Session/WebTransportQuicDialer.cs` (no client certificate in the QUIC
  TLS settings).
- Acceptance check: the repro exits non-zero and prints nothing on stdout.

### EXT-354 [Medium]: `webtransport` ignores `--cert-status`

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `webtransport`, certificate revocation; security
- Repro, with a server certificate that has no stapled OCSP response:
  `curl -sS -k --cert-status -d "GET hello.txt" webtransport://127.0.0.1:P/ep1; echo $?`
- Expected: as for `https://` with `--http3-only` against the same server: exit 91.
- Actual: the data is exchanged, exit 0. The revocation check the user asked for is not made.
- Likely location: `.../WebTransport.UnitLibrary/Session/TlsProviderCertificateVerifier.cs` and
  `WebTransportQuicDialer.cs`.
- Acceptance check: the repro exits 91 and sends no data.

### EXT-355 [Medium]: `webtransport` ignores `HTTPS_PROXY` and connects directly

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `webtransport`, proxy environment variables
- Repro (nothing listens on port 9):
  `HTTPS_PROXY=http://127.0.0.1:9 curl -sS -k -d "GET hello.txt" webtransport://127.0.0.1:P/ep1; echo $?`
- Expected: as for `https://` with `--http3-only`, `wss://`, `socketios://` and `signalrs://`, which all use
  `HTTPS_PROXY`: the proxy is selected, so exit 7 here. `--extended-help` says the server is "spoken as https".
  `-x` and `ALL_PROXY` are already honoured.
- Actual: the session goes straight to the server, the data is sent, exit 0.
- Likely location: proxy selection for extension schemes (ADR-1297 lists `oci`, `s3`, `gs`, `az`, `signalrs`).
- Acceptance check: the repro exits 7 and the server receives no datagram; `--noproxy '*'` still connects directly.

### EXT-356 [Medium]: `--powershell` and `--csharp` code sends the cookie to another host on a redirect

- Confidence: Confirmed (generated on Windows and Linux; both generated programs run on Windows)
- Protocol/area: code generation; credential leak
- Repro: server A on 127.0.0.1:A answers `302` with `Location: http://localhost:B/data`; server B logs request headers.
  `curl -sS -L -b s=SECRETC "http://127.0.0.1:A/x" --powershell k.ps1` then `pwsh -File k.ps1`;
  the same with `--csharp app.cs` then `dotnet run app.cs`.
- Expected: curl itself sends `Cookie: s=SECRETC` to A only. The generated code does the same, or does not follow the
  redirect and says so in a "Left out" comment.
- Actual: both generated programs send `Cookie: s=SECRETC` to server B. (`Authorization` from `-u` is dropped by both.)
  `-H "Cookie: ..."` is written the same way.
- Likely location: the `--powershell` and `--csharp` writers in
  `Extended/Features/CodeGeneration/Curl.Extension.CodeGeneration.UnitLibrary`: the cookie is a plain request header and
  automatic redirects are on.
- Acceptance check: after running either generated program, server B's log holds no `Cookie`.

### EXT-357 [Medium]: A `--cache-dir` hit skips `--require-sct`, `--mldsa-verify` and `--dane`

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `--cache-dir`, certificate checks; security
- Repro: an HTTPS server on localhost:P with a certificate that is not ML-DSA and carries no SCT, answering `200` with
  `Cache-Control: max-age=60`. `echo '{"operators":[]}' > ll.json`.
  `curl -sS -k --cache-dir cm https://localhost:P/x`
  `curl -sS -k --cache-dir cm --mldsa-verify https://localhost:P/x`
  `curl -sS -k --cache-dir cm --require-sct ll.json https://localhost:P/x`
  `curl -sS -k --cache-dir cm --dane 127.0.0.1:9 https://localhost:P/x`
  (the same with `--cacert ca.pem` instead of `-k`).
- Expected: as without the cache entry, each of the last three exits 60. A stored answer counts only for a request whose
  certificate checks it passed (the reason ADR-1567 keys `-k`, `--cacert` and `--pinnedpubkey`).
- Actual: all three print the stored body, exit 0, without contacting the server.
- Likely location: `Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/TlsTrustIdentity.cs`: the three
  options are not part of the key.
- Acceptance check: after the first command, each of the other three exits 60.

### EXT-358 [Medium]: `--npipe` and `--vm-socket` are ignored by UDP transfers, which go out over IP

- Confidence: Confirmed (`--vm-socket`: Windows and Linux; `--npipe`: Windows)
- Protocol/area: `--npipe`, `--vm-socket`; `coap`, `dns`, `syslog`, `tftp`, `webtransport`, `--ws-extended-connect h3`
- Repro: a UDP socket on 127.0.0.1:P that logs what it receives.
  `curl -sS -m 4 --vm-socket 2:1 -d SECRET-LOG syslog://127.0.0.1:P/; echo $?`
  `curl -sS -m 4 --npipe \\.\pipe\nosuch -d hi coap://127.0.0.1:P/x`
  and the same two options with `dns://127.0.0.1:P/example.com`, `tftp://127.0.0.1:P/f`,
  `-k -d x webtransport://127.0.0.1:P/a`, `-k --ws-extended-connect h3 wss://127.0.0.1:P/a`.
- Expected: `--extended-help` says each option "runs every transfer" over the pipe or socket. A transfer that cannot is
  refused with nothing sent, as `--ssh-jump` does (exit 7, "carries TCP only") and `--http3-only` does here (exit 7).
- Actual: each sends its datagrams to the URL's host over IP. The `syslog` command exits 0 with the message sent; the
  others wait for a reply from the logger.
- Likely location: the connection hooks of `Extended/Features/NamedPipe` and
  `Extended/Features/VirtualMachineSocket`: they replace the TCP connector but not the datagram connector.
- Acceptance check: each repro exits non-zero and the logger receives nothing.

### EXT-359 [Low]: `--ws-extended-connect h3` ignores `--unix-socket` and connects over UDP

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `--ws-extended-connect h3`
- Repro: a UDP logger on 127.0.0.1:P.
  `curl -sS -m 4 -k --unix-socket nosuch --ws-extended-connect h3 wss://127.0.0.1:P/a`
- Expected: as `--http3-only` with `--unix-socket`: exit 96, "HTTP/3 cannot be used over UNIX domain sockets", nothing
  sent.
- Actual: QUIC datagrams reach the logger and the command ends with exit 28.
- Likely location: `Extended/Features/WebSocketExtendedConnect`.
- Acceptance check: the repro fails at once and the logger receives nothing.

### EXT-360 [Medium]: `signalrs` follows a negotiate redirect to `http://` despite `--ssl-reqd` or `--proto-redir =https`

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `signalrs`, negotiate redirect; security
- Repro: a plain SignalR server (or a logger) on 127.0.0.1:B, and a TLS server on localhost:A whose
  `POST /dg/negotiate` answers `200` with
  `{"negotiateVersion":1,"url":"http://127.0.0.1:B/hub","accessToken":"SRVTOKEN"}`.
  `curl -sS -k --ssl-reqd --proto-redir =https -d '{"type":1,"target":"Echo","arguments":["SECRETDATA"]}' signalrs://localhost:A/dg`
- Expected: the redirect to cleartext is refused (exit 64 for `--ssl-reqd`, as `oci://` does for an `http://` redirect;
  exit 1 for `--proto-redir`), and nothing is sent to B.
- Actual: the command prints `"SECRETDATA"`, exit 0: the server's access token and the `-d` data went over plain HTTP.
  The user's own `Authorization` and `Cookie` are correctly not sent.
- Likely location: `Extended/Protocols/SignalR/Curl.Extended.Protocol.SignalR.UnitLibrary/Transport/SignalRNegotiator.cs`:
  `NegotiateAsync` accepts `http` and `https` without looking at either option.
- Acceptance check: with either option alone the command exits non-zero and B receives no request.

## Upstream curl defect candidates

None: no original protocol was compared.
