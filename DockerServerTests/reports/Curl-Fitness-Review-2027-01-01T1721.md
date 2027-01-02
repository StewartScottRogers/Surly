# Curl Fitness Review — 2027-01-01T1721 (re-check on v1.0.3)

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a self-contained
remediation task.**

**This run only re-checked the open findings of the three reports of 2027-01-01 on the new release.** It did not look for
new faults.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2027-01-01T1721 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `17e3efc8d81e1a9c6a1c04a92980a4784991d868` (tag `v1.0.3`) |
| Binaries tested | Release `v1.0.3`, `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified |
| Target version | curl 8.24.0 (`Gap/Baselines/target.json`) |
| Reference (Part A) | not run again: each finding's expected behaviour is the one recorded with curl 8.24.0 on 2027-01-01 |
| Platforms | Windows 11 x64; Linux x64 (a temporary Ubuntu 26.04 WSL distribution) |
| Part A counts (open) | 0 Critical, 0 High, 0 Medium, 4 Low |
| Part B counts (open) | 0 Critical, 0 High, 5 Medium, 3 Low |

**Original protocols:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`,
`ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss`,
`ipfs`, `ipns`.

**Extended protocols:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`,
`grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `memcached`, `memcacheds`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`,
`natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`,
`stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and `curl-proto-<scheme>` helpers.

## Release readiness verdict

This verdict judges Part B (extended protocols and extension options) only.

**Public preview, not ready for release.** The High security finding EXT-345 is fixed, but `coaps` still drops the
user's TLS version and cipher restrictions (EXT-348).

**Blockers:**

| ID | Problem |
| --- | --- |
| EXT-348 | `coaps` ignores `--tls-max`, `--tlsv1.3` and `--ciphers` and connects anyway |

**Before claiming ready for release:**

| ID | Problem |
| --- | --- |
| EXT-349 | `coaps` ignores `--cert`: the transfer runs without the client certificate the user named, exit 0 |

**Earlier blockers.** EXT-345 (`mcp+stdio://` ran a program from the current directory) is **fixed**. Windows: a
planted `whoami.exe` did not run, a name found only in the current directory ended with exit 7, and `npx.cmd` did not run
a planted `npm-prefix.js`. Linux: a planted `whoami` did not run, and a name found only in the current directory ended
with exit 7.

**Status of every finding re-checked:**

| ID | Status in v1.0.3 | Platforms re-run |
| --- | --- | --- |
| EXT-343 | open | Windows, Linux |
| EXT-344 | open | Windows, Linux |
| EXT-345 | fixed | Windows, Linux |
| EXT-346 | partly fixed | Windows |
| EXT-347 | open | Linux |
| EXT-348 to EXT-351 | open | Windows |
| STD-564, STD-653 | open | Windows, Linux |
| STD-631, STD-652 | open | Linux |

**Strengths.** The EXT-345 fix holds for all three of its forms.

**Limits of this verdict.** Mock servers, except libcoap for `coap`/`coaps`. Still not tested on v1.0.2 or v1.0.3:
`signalr`/`signalrs`, `socketio`/`socketios`, `webtransport` beyond mocks, and the extension options. No macOS, no arm64.

**Bar for "ready for release":** 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux
build.

---

## Part A, original C curl protocols

### STD-652 [Low]: Linux: `-B` / `--use-ascii` does not convert an HTTP upload as curl does

- Confidence: Confirmed (Linux; Windows matches curl there)
- Re-checked on v1.0.3: still open (Linux): `Content-Length` on all three requests, and the `-T f` body is `q\n`.
- Protocol/area: HTTP uploads with `-B`, Linux
- Repro: any HTTP server on port P that logs the raw request. `printf 'q\n' > f; curl -sS -B -T f http://127.0.0.1:P/u`.
  Also `curl -sS -B -d x http://127.0.0.1:P/u` and `curl -sS -B -F a=b http://127.0.0.1:P/u`.
- Expected (curl 8.24.0 on Linux): each request is sent with `Transfer-Encoding: chunked` and no `Content-Length`; for
  `-T f` the body bytes are `q\r\n`.
- Actual: each request is sent with `Content-Length`; for `-T f` the body is `q\n` (2 bytes). Exit 0 in both.
- Likely location: how `-B` (`CURLOPT_TRANSFERTEXT`) reaches the HTTP upload body in `Hosts/Curl/Curl.Console` or
  `Curl.Original.Protocol.Http` (not traced).
- Acceptance check: on Linux the three requests match curl's byte for byte (apart from the boundary).

### STD-653 [Low]: `%{num_connects}` is 1, not 2, when a proxy closes after its 407 and the authenticated CONNECT is then refused

- Confidence: Confirmed (Windows and Linux, mock proxy)
- Re-checked on v1.0.3: still open (Windows and Linux): `[1]` with exit 7, 56 and 8.
- Protocol/area: HTTP proxy CONNECT, write-out
- Repro: a proxy on port P that answers a CONNECT without `Proxy-Authorization` with `HTTP/1.1 407 auth`,
  `Proxy-Authenticate: Digest realm="r", nonce="n", qop="auth"`, `Content-Length: 2`, `Connection: close`, body `no`, then
  closes; and answers the CONNECT that carries `Proxy-Authorization` with the same 407 (the same result when it closes
  without a reply, or sends `garbage\r\n\r\n`).
  `curl -sS -k -x http://127.0.0.1:P -U u:p --proxy-digest -w "[%{num_connects}]" https://127.0.0.1:1/`
  (also `--proxy-anyauth`, and under `-Z` with two URLs).
- Expected (curl 8.24.0): `[2]`, with exit 7 (407), 56 (no reply) or 8 (garbage).
- Actual: `[1]`, same exit code and message. `-v` shows that the port does open the second connection.
- Likely location: `Curl.Networking.UnitLibrary/TcpConnector.ProxyChallenge.cs` and the connect count in the transfer
  report.
- Acceptance check: the repro prints `[2]` in all three proxy behaviours.

### STD-564 [Low]: `--trace-config network` shows `local address 0.0.0.0 port 0...`

- Confidence: Confirmed (Windows and Linux)
- Re-checked on v1.0.3: still open (Windows and Linux).
- Protocol/area: `--trace-config network`, verbose text
- Repro: any HTTP server on port P. `curl -s -o o --trace-config network -v http://127.0.0.1:P/x`
- Expected (curl 8.24.0): `* [TCP] local address 127.0.0.1 port <ephemeral port>`
- Actual: `* [TCP] local address 0.0.0.0 port 0...`. The first `[TIMER] [CONNECTTIMEOUT] expires in` / `gives multi
  timeout` pair also appears earlier in the output than curl's.
- The other items of STD-564 (`-vv`, `-vvv`, `--trace-config dns`, the `--libcurl` lines) now match.
- Likely location: the TCP info lines written around the connect in `Transfer/Networking` or `Transfer/Engine`.
- Acceptance check: the local address line names the bound address and port.

### STD-631 [Low]: Linux: a `-K` file name that is not UTF-8 is shown with U+FFFD in its error message

- Confidence: Confirmed (Linux)
- Re-checked on v1.0.3: still open (Linux): bytes EF BF BD.
- Protocol/area: command line, Linux
- Repro: `N="$(printf 'a\351b')"; printf data > "$N"; curl -sS -K "$N" http://127.0.0.1:1/`
- Expected (curl 8.24.0): stderr begins `curl: a<byte E9>b:1 config file option 'data' requires parameter`.
- Actual: stderr begins `curl: a<bytes EF BF BD>b:1 config file option 'data' requires parameter`. Same exit code.
- The rest of STD-631 (files opened and written under the exact bytes, request bytes) now matches.
- Likely location: the config-file error message in `CommandLine/Cli/Curl.Cli.UnitLibrary`.
- Acceptance check: the message carries the byte E9.

---

## Part B, .NET extended protocols

### EXT-343 [Medium]: `stomp` refuses `-H "host: ..."`, the documented way to name the virtual host

- Confidence: Confirmed (Windows and Linux)
- Re-checked on v1.0.3: still open (Windows and Linux): exit 4 with the same message.
- Protocol/area: `stomp`, `stomps`
- Repro: `curl -sS -H "host: vh" -d x stomp://127.0.0.1:61613/queue/q` (the same without `-d`). No broker is needed to see
  the failure.
- Expected: `--extended-help` for `stomp` says `-H "host: name"` names the virtual host (default `/`), and ADR-1285 says the
  same. The `CONNECT` frame carries `host:vh`.
- Actual: `curl: (4) stomp:// does not support -H/--header`, exit 4, before anything is connected. Only the default virtual
  host `/` can be reached, so a broker's other virtual hosts cannot be used at all.
- Likely location: `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompProtocolHandler.cs`:
  `UnderstoodRequestOptions` is `Data | UploadFile` and lacks `Header`, so `UnderstoodRequestOptionRefusal` refuses the
  option before `VirtualHostOf` is reached.
- Acceptance check: against a mock that logs frames, the repro sends `CONNECT` with `host:vh` and exits 0.

### EXT-344 [Low]: `s3://host:port/...` and `gs://host:port/...` drop the port and send the request to the cloud service

- Confidence: Confirmed (Windows)
- Re-checked on v1.0.3: still open (Windows and Linux).
- Protocol/area: `s3`, `gs` URL parsing
- Repro, with no `AWS_ENDPOINT_URL`: `echo data > u; curl -sS -u KEY:SECRET -x http://127.0.0.1:9 -T u
  s3://localhost:9000/bkt/k` (port 9 is closed, so nothing leaves the machine); the same with `gs://`. With `AWS_ENDPOINT_URL=http://127.0.0.1:P` and a mock on P:
  `curl -sS -u a:b s3://127.0.0.1:9999/b/k`.
- Expected: exit 3 and nothing sent, since a bucket name cannot hold `:`. A user who writes a MinIO address in the URL
  should be told, not sent elsewhere.
- Actual: the authority is read as the bucket and `:9000` is dropped without a message. The first command tries
  `localhost.s3.us-east-1.amazonaws.com:443` (`curl: (7) Failed to connect to ... over proxy 127.0.0.1 ...`), and `gs://`
  tries `storage.googleapis.com:443`, so without the proxy the key ID and, for an upload, the file go to the cloud
  service instead of the server the URL names. The second command sends `GET /127.0.0.1/b/k` to the mock. The secret key
  is never sent.
- Likely location: bucket and key parsing in `Extended/Protocols/S3` and `Extended/Protocols/GoogleCloudStorage`.
- Acceptance check: the commands exit 3 and no connection is opened.

### EXT-346 [Medium]: Windows: `mcp+stdio://localhost/npx` does not start; only `npx.cmd` does

- Confidence: Confirmed (Windows)
- Protocol/area: `mcp+stdio`, starting the local server
- Re-checked on v1.0.3: partly fixed. `npx.cmd` now lists the server's tools, exit 0. `npx` without its extension fails.
- Repro, with Node.js installed, from a folder holding an installed MCP server (`npm install
  @modelcontextprotocol/server-everything`):
  `curl "mcp+stdio://localhost/npx?--no-install&@modelcontextprotocol/server-everything"`
- Expected: `npx` is the documented example of a name looked up in `PATH` (ADR-1074, `McpStdioCommand`), and on Windows
  a shell finds `npx.cmd` for it through `PATHEXT`. The command lists the server's tools.
- Actual: `curl: (7) Failed to start the MCP server npx: no directory in PATH holds a program of that name`, exit 7.
- Likely location: the `PATH` search added for EXT-345 in
  `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/`: it does not try `PATHEXT`.
- Acceptance check: the command lists the tools and exits 0, and a program of that name in the current directory still
  does not run.

### EXT-347 [Low]: Linux: `mcp+stdio` sometimes ends with exit 2 "Broken pipe" when the server exits at once

- Confidence: Confirmed (Linux; 2 of 40 and 3 of 40 runs)
- Re-checked on v1.0.3: still open (Linux): 22 of 200 runs ended with exit 2, the rest with exit 8.
- Protocol/area: `mcp+stdio`, exit code
- Repro: `for i in $(seq 1 40); do curl -sS mcp+stdio://localhost/true; echo $?; done | sort | uniq -c`
- Expected: a server that exits before answering ends with exit 8 every time (ADR-1074):
  `curl: (8) The MCP server exited before it answered request 1.`
- Actual: most runs do that; some print `curl: (2) Broken pipe` and exit 2, the code for a bad command line. A script
  cannot tell the two apart.
- Likely location:
  `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpStdioSession.cs`: the `IOException`
  from writing to a closed pipe is not mapped to the exited-server error.
- Acceptance check: the loop prints exit 8 forty times.

### EXT-348 [Medium]: `coaps` ignores `--tls-max`, `--tlsv1.3` and `--ciphers`

- Confidence: Confirmed (Windows)
- Re-checked on v1.0.3: still open (Windows): all three exit 0 with the resource.
- Test server: from the Surly repository, `docker build -t curlreview/coap:1 DockerServerTests/docker/coap`, then `docker run -d --name coap -p 127.0.0.1:28002:5684/udp -p 127.0.0.1:28001:5683/udp curlreview/coap:1`.
- Protocol/area: `coaps`, TLS options; security
- Repro, each with the `coaps` server above:
  `curl -sS -k --tls-max 1.1 coaps://127.0.0.1:28002/; echo $?`
  `curl -sS -k --tlsv1.3 coaps://127.0.0.1:28002/; echo $?`
  `curl -sS -k --ciphers NOPE coaps://127.0.0.1:28002/; echo $?`
- Expected: a restriction that cannot be met fails the transfer, as for `https://` in the same binary:
  `--tls-max 1.1` exits 35 and `--ciphers NOPE` exits 59 there. `coaps` speaks only DTLS 1.2 (ADR-1042), so
  `--tlsv1.3` cannot be met and must fail too.
- Actual: all three print the server's resource and exit 0. `-v` shows `DTLSv1.2`.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Dtls/DtlsClientSession.cs` and
  `Secure/`: no TLS version or cipher setting is read anywhere in the library.
- Acceptance check: all three repros print nothing on stdout and exit non-zero; `curl -sS -k --tlsv1.2
  coaps://127.0.0.1:28002/` still exits 0.

### EXT-349 [Medium]: `coaps` ignores `--cert`, even a file that does not exist

- Confidence: Confirmed for the ignored option (Windows). That a valid certificate is not sent either is Probable: read
- Re-checked on v1.0.3: still open (Windows): exit 0 with the resource.
- Test server: from the Surly repository, `docker build -t curlreview/coap:1 DockerServerTests/docker/coap`, then `docker run -d --name coap -p 127.0.0.1:28002:5684/udp -p 127.0.0.1:28001:5683/udp curlreview/coap:1`.
  from the source, which takes no client certificate, and not tried against a server that demands one.
- Protocol/area: `coaps`, client authentication
- Repro: `curl -sS -k --cert nosuch.pem coaps://127.0.0.1:28002/; echo $?`
- Expected: as for `https://` in the same binary, exit 58 (`Failed to get certificate location or file for nosuch.pem`).
  A valid `--cert`/`--key` is offered when the server asks for a certificate, or the transfer is refused as unsupported.
- Actual: the resource is printed, exit 0, no message.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Dtls/DtlsClientSession.cs`
  (no client certificate in the handshake).
- Acceptance check: the repro exits non-zero and prints nothing on stdout.

### EXT-350 [Medium]: `coaps` ignores `--connect-timeout` during the DTLS handshake

- Confidence: Confirmed (Windows)
- Re-checked on v1.0.3: still open (Windows): exit 28 after 20 seconds, the `-m` value.
- Test server: a UDP port that answers nothing: `python -c "import socket,time; s=socket.socket(socket.AF_INET,socket.SOCK_DGRAM); s.bind(('127.0.0.1',28010)); time.sleep(900)"`.
- Protocol/area: `coaps`, timeouts
- Repro, with the silent server:
  `curl -sS -m 20 --connect-timeout 2 -w '%{time_total}\n' coaps://127.0.0.1:28010/; echo $?`
- Expected: `--connect-timeout` covers the handshake, as for `https://` and `syslogs://`: exit 28 after about 2 seconds.
- Actual: `curl: (28) Connection timed out after 20003 milliseconds`: only `-m` ends it. With neither option, the command
  was still running after 420 seconds, when it was killed: longer than curl's default connect timeout of 300 seconds,
  while plain `coap://` gives up by itself after four retransmissions.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary`: the handler never reads the
  context's `ConnectTimeout` (`Observe/CoapObserveContext.cs` only forwards it).
- Acceptance check: the repro exits 28 with a `time_total` under 5.

### EXT-351 [Low]: `coap` and `coaps` accept `-u` and silently drop it

- Confidence: Confirmed (Windows, `coap`)
- Re-checked on v1.0.3: still open (Windows, `coap`): exit 0 with the resource.
- Test server: from the Surly repository, `docker build -t curlreview/coap:1 DockerServerTests/docker/coap`, then `docker run -d --name coap -p 127.0.0.1:28002:5684/udp -p 127.0.0.1:28001:5683/udp curlreview/coap:1`.
- Protocol/area: `coap`, `coaps`, unsupported options
- Repro: with `-p 127.0.0.1:28001:5683/udp` added to the server:
  `curl -sS -u user:secret coap://127.0.0.1:28001/; echo $?`
- Expected: as for `-H`, `-b` and `-F` on the same scheme, and `-u` for `curl-proto-<scheme>` helpers: exit 4 with a
  message saying the scheme does not support it.
- Actual: the resource is printed, exit 0. The user may believe the request was authenticated.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Client/CoapProtocolHandler.cs`, the
  set of request options it declares as understood.
- Acceptance check: the repro exits 4 and prints nothing on stdout.

## Upstream curl defect candidates

None: no original protocol was compared again.
