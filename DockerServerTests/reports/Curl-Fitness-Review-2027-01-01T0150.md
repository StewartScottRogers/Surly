# Curl Fitness Review — 2027-01-01T0150

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a self-contained
remediation task.**

This was meant as a full run. The review machine ran short of disk and memory part way through, and no further test
server could be pulled or built. **Most extended protocols were therefore tested against scripted mocks only, and some
protocols were not tested** (see the limits of the verdict).

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2027-01-01T0150 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `2034264a293b5089330c115438e225e67b214bd6` (tag `v1.0.2`) |
| Binaries tested | Release `v1.0.2`, `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified |
| Target version | curl 8.24.0 (`Gap/Baselines/target.json`) |
| Primary reference (Part A) | Official curl 8.24.0 for Windows from curl.se (`curl-8.24.0_5-win64-mingw`, LibreSSL 4.4.1) |
| Linux reference | curl 8.24.0 from `curlimages/curl:8.24.0` (OpenSSL 3.5.10), run under WSL |
| Secondary reference | Windows' own `curl.exe` 8.23.0, for Schannel behaviour |
| Platforms | Windows 11 x64; Linux x64 (a temporary Ubuntu 26.04 WSL distro) |
| Part A counts | 0 Critical, 0 High, 0 Medium, 4 Low |
| Part B counts | 0 Critical, 0 High, 1 Medium, 1 Low |

**Original protocols:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`,
`ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss`,
`ipfs`, `ipns`.

**Extended protocols:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`,
`grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `memcached`, `memcacheds`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`,
`natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`,
`stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and `curl-proto-<scheme>` helpers.

## Release readiness verdict

This verdict judges Part B (extended protocols and extension options) only.

**Ready for release, within what this run tested:** no Critical, High or data-loss finding in Part B, on Windows or
Linux. Two new findings
are open, one Medium (EXT-343) and one Low (EXT-344); neither meets the bar's conditions. EXT-344 is not in the tables
below: the secret key is not sent, and the transfer ends in an error unless the cloud service accepts the request.

**Blockers:** none found.

| ID | Problem |
| --- | --- |
| (none) | |

**Before claiming ready for release:** nothing found.

| ID | Problem |
| --- | --- |
| (none) | |

**Earlier blockers.** The latest report (2026-12-30T1825, `v1.0.1`) listed no blockers and one Low finding, EXT-342,
which is **fixed** (four repros, Windows and Linux).

Status of the 40 Part B findings of the last full review (2026-12-27T1135):

- **Re-run on `v1.0.2`, fixed (16):** EXT-308, 309, 311, 317, 318, 322, 323, 325, 326, 327, 329, 330, 335, 336, 339, 340.
- **Verified on `v1.0.1` on 2026-12-30, not re-run (21):** EXT-302 to 307, 310, 312 to 316, 319, 320, 321, 324, 328, 331,
  337, 338, 341 (313 and 320 by reading the source). Between `v1.0.1` and `v1.0.2` the only source changes under
  `Extended/` are in `memcached`; shared engine and networking code did change.
- **Never run by a review (3):** EXT-332, 333, 334. The Curl task board records them as done (BL-7481, BL-7491).

Status of the 45 Part A findings of the last full review:

- **Fixed (41):** every STD finding of that report except the four below.
- **Closed by a recorded decision (2):** STD-568 (`Documentation/Known-Upstream-Curl-Defects.md`) and STD-647 (ADR-2016).
- **Partly fixed (2):** STD-564 and STD-631, both repeated below.
- STD-618 was run 40 times and STD-625 40 times per upload form against nginx in Docker only; the second STD-625 set-up
  (through WSL port forwarding) was not run.

**Strengths:**

- All five High findings of the last full Part A hold fixed: parallel and early-answered HTTP/2 uploads, active FTPS,
  FTP `--resolve`, and SASL restriction on mail protocols.
- The differential matrices for HTTP, FTP/FTPS, mail, `file`, `dict`, `telnet`, `tftp`, `mqtt` and `ws` showed no new
  difference other than the findings below, and for SFTP/SCP none.
- Extended schemes tried against a dead, garbled or short-answering server ended with a non-zero exit and a message
  (`syslog` over TCP, which reads no reply, exits 0 as documented).
- `-x` and `--socks5-hostname` were honoured by every extended scheme that got as far as connecting; none went direct.

**Limits of this verdict:**

- **Real servers** were used only for HTTP/2 over TLS (nginx) and SFTP/SCP (OpenSSH). Everything else ran against
  scripted mocks on the loopback.
- **Part A not tested:** `ldap`, `ldaps`, `imaps`, `pop3s`, `smtps`, `mqtts`, `wss`, `gophers`, `ipns`; `rtsp` only through
  the earlier findings; `ipfs` one case; NTLM, Kerberos, ECH and most TLS options; HTTP/2 and HTTP/3 beyond the earlier
  findings.
- **Part B only probed for failure handling, proxy use and `--resolve`:** `kafka`, `xmpp`, `signalr`, `socketio`, `grpc`,
  `smb`, `webtransport`, `amqp1`.
- **Part B barely or not tested:** `amqp` (0-9-1), `az`, `abfs`, `mcp` (no successful tool call), `mcp+stdio`, every TLS
  variant of an extended scheme, `curl-proto-<scheme>` helpers, and the extension options other than those named in the
  re-run findings.
- **Linux coverage of Part B is narrow:** the re-run findings, the memcached repros and the `stomp` header only. The
  other Part B probes ran on Windows.
- No macOS, no arm64.

**Bar for "ready for release":** 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux
build.

---

## Part A, original C curl protocols

### STD-652 [Low] (new): Linux: `-B` / `--use-ascii` does not convert an HTTP upload as curl does

- Confidence: Confirmed (Linux; Windows matches curl there)
- Protocol/area: HTTP uploads with `-B`, Linux
- Repro: any HTTP server on port P that logs the raw request. `printf 'q\n' > f; curl -sS -B -T f http://127.0.0.1:P/u`.
  Also `curl -sS -B -d x http://127.0.0.1:P/u` and `curl -sS -B -F a=b http://127.0.0.1:P/u`.
- Expected (curl 8.24.0 on Linux): each request is sent with `Transfer-Encoding: chunked` and no `Content-Length`; for
  `-T f` the body bytes are `q\r\n`.
- Actual: each request is sent with `Content-Length`; for `-T f` the body is `q\n` (2 bytes). Exit 0 in both.
- Likely location: how `-B` (`CURLOPT_TRANSFERTEXT`) reaches the HTTP upload body in `Hosts/Curl/Curl.Console` or
  `Curl.Original.Protocol.Http` (not traced).
- Acceptance check: on Linux the three requests match curl's byte for byte (apart from the boundary).

### STD-653 [Low] (new): `%{num_connects}` is 1, not 2, when a proxy closes after its 407 and the authenticated CONNECT is then refused

- Confidence: Confirmed (Windows and Linux, mock proxy)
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

### STD-564 [Low] (PARTLY FIXED): `--trace-config network` shows `local address 0.0.0.0 port 0...`

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `--trace-config network`, verbose text
- Repro: any HTTP server on port P. `curl -s -o o --trace-config network -v http://127.0.0.1:P/x`
- Expected (curl 8.24.0): `* [TCP] local address 127.0.0.1 port <ephemeral port>`
- Actual: `* [TCP] local address 0.0.0.0 port 0...`. The first `[TIMER] [CONNECTTIMEOUT] expires in` / `gives multi
  timeout` pair also appears earlier in the output than curl's.
- The other items of STD-564 (`-vv`, `-vvv`, `--trace-config dns`, the `--libcurl` lines) now match.
- Likely location: the TCP info lines written around the connect in `Transfer/Networking` or `Transfer/Engine`.
- Acceptance check: the local address line names the bound address and port.

### STD-631 [Low] (PARTLY FIXED): Linux: a `-K` file name that is not UTF-8 is shown with U+FFFD in its error message

- Confidence: Confirmed (Linux)
- Protocol/area: command line, Linux
- Repro: `N="$(printf 'a\351b')"; printf data > "$N"; curl -sS -K "$N" http://127.0.0.1:1/`
- Expected (curl 8.24.0): stderr begins `curl: a<byte E9>b:1 config file option 'data' requires parameter`.
- Actual: stderr begins `curl: a<bytes EF BF BD>b:1 config file option 'data' requires parameter`. Same exit code.
- The rest of STD-631 (files opened and written under the exact bytes, request bytes) now matches.
- Likely location: the config-file error message in `CommandLine/Cli/Curl.Cli.UnitLibrary`.
- Acceptance check: the message carries the byte E9.

---

## Part B, .NET extended protocols

### EXT-343 [Medium] (new): `stomp` refuses `-H "host: ..."`, the documented way to name the virtual host

- Confidence: Confirmed (Windows and Linux)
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

### EXT-344 [Low] (new): `s3://host:port/...` and `gs://host:port/...` drop the port and send the request to the cloud service

- Confidence: Confirmed (Windows)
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
