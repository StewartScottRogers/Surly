# Curl Fitness Review — 2026-12-10T2143

An outside fitness review of the .NET curl port against the original C curl, run as a deep, adversarial pass.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-10 21:43 (local); testing ran 2026-12-10 evening |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `ff1554e1d30f92983ab9346dbdcb8d11b69c21dd` (merge of PR #482, 2026-12-10 19:39 -0700), 183 commits after `3e98161` (report 2026-12-10T1200). |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `ff1554e`, equal to the cloned HEAD). Windows `-V`: `curl 8.23.0 (Windows) libcurl/8.23.0 Schannel zlib/1.3.2 WinIDN WinLDAP`. |
| Target version | curl 8.23.0 (ADR-1528, `Gap/Baselines/target.json`), unchanged. |
| Primary reference (Part A) | Windows' own `C:\Windows\System32\curl.exe` 8.23.0 (Schannel, WinLDAP, WinIDN). It has no brotli, zstd, scp/sftp, PSL, NTLM, HTTP/2 or HTTP/3, and RTSP is off at runtime. |
| Secondary references | Git for Windows `curl.exe` 8.22.0 (Schannel, Debug build) for SFTP/SCP, NTLM, PSL, brotli and zstd. winget curl 8.18.0 (LibreSSL, nghttp2, ngtcp2) for Windows HTTP/2 and HTTP/3. WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2, MIT krb5) for the Linux build. Every 8.18-vs-8.23 difference was checked against curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`, which is also the deciding reference for RTSP and Windows-only gaps of System32 curl. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS, LDAP, Kerberos/Negotiate, DoH, HTTP/1.1 and proxies, HTTP/2, HTTP/3, WebSocket, FTP/SFTP/SCP/TFTP/gopher/RTSP/TELNET, mail, and Part B (storage, extension options, messaging and UDP extended protocols). |
| Test servers | Pinned real servers from the review workspace's `TestServers.md`: OpenLDAP 1.5.0, MIT KDC + apache-gssapi, CoreDNS 1.15.0, go-httpbin, squid, gost, go-socks5-proxy, nghttp2, Caddy (HTTP/3, UDP loss proxy), jmalloc/echo-server, vsftpd, pyftpdlib, ProFTPD, openssh-server, dropbear, dictd, geomyidae, telnetd, live555, mosquitto 2.1.2 (ACL, TLS, WebSocket, `max_packet_size`), Dovecot 2.4.5, Cyrus, Exim 4.98.2, RabbitMQ 4.4.0 (AMQP 0-9-1, AMQP 1.0, STOMP, STOMP over TLS), Artemis 2.44.0, Kafka 4.4.0 (behind ghostunnel for kafkas), NATS 2.15.3, Redis 7.4.12, Prosody 13, Samba 4.23.8, gripmock, podinfo, libcoap, MCP, SignalR, Socket.IO and webtransport-go images. Python mocks: `openssl s_server` 3.5.9 / 4.1.1 PKIs with CRLs, malformed-TLS-record servers, raw HTTP/1.1, CONNECT-proxy, HTTP/2 (hyper-h2), HTTP/3 (aioquic 1.9.3), WebSocket, RTSP, TELNET, TFTP, POP3/IMAP/SMTP, storage, OAuth2, OTLP, WebDAV and `curl-proto-*` helper mocks. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 0 | 8 | 34 | 42 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 4 | 12 | 16 |

Part A counts include four earlier findings that are not or partly fixed (STD-374, STD-400, STD-401, STD-421); Part B counts include two partly fixed ones (EXT-197, EXT-198). All six are Low.

About 2,900 differential and spec cases were run by 8 parallel reviewers (Windows TLS ~1,000, Linux TLS/LDAP/Kerberos/DoH ~230, HTTP/1.1/CLI/proxies ~400, HTTP/2/HTTP/3/WebSocket ~260, file transfer and simple protocols ~330, mail ~230, storage and extension options ~170, messaging and UDP extended protocols ~230). Every finding of report 2026-12-10T1200 was re-checked. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced the Part B credential finding EXT-201 on Windows: with `--connect-to 127.0.0.9:29098:<non-loopback IP>:29030` and token URL `http://127.0.0.9:29098/token`, a listener on the non-loopback address received `Authorization: Basic b2ZmaG9zdDpPRkZIT1NUU0VDUkVU` (`offhost:OFFHOSTSECRET`); without `--connect-to`, a plain-http non-loopback token URL is refused with exit 2.

### Protocols

- **Original (C curl) protocols, Part A:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`, `ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss` (`ipfs`/`ipns` are rewritten into HTTP gateway requests).
- **Extended (.NET-only) protocols, Part B:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`, `grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`, `natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`, `stomps`, `webtransport`, `xmpp`, `xmpps`, and the plugin protocol (any scheme served by a `curl-proto-<scheme>` helper on `PATH`). Part B also covers the extension options listed by `curl --extended-help` (`--cache-dir`, `--oauth2-*`, `--otel-*`, `--log-file`, `--har`, `--record`, `--segments`, `--checksum`, `--content-digest`, `--dpop`, `--webdav-*`, `--http-file`, `--openapi`, …). The list is unchanged since the last report.

### Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: two Medium and three Low security blockers in Part B, and two Medium data-loss findings. Fix those and the port is fit for a public preview.** Part B has no Critical or High finding. Every Part B blocker and data-loss item of report 2026-12-10T1200 is fixed, on Windows and Linux; the new ones are in code paths next to those fixes (the OAuth2 loopback exception, the OTel and log redaction lists, and the receive side of the brokers whose send side was made durable).

**Blockers — fix before any release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-201 | Medium | `--connect-to` sends the OAuth2 client secret over plain http to a non-loopback host, bypassing the "plain http only for a loopback literal" rule (re-verified by the orchestrator) |
| EXT-202 | Medium | the OAuth2 token and device requests and the `--otel-endpoint` export ignore `-x`, `HTTPS_PROXY` and `ALL_PROXY` and connect directly |
| EXT-205 | Low | `--log-file` writes credential query values (`access_token=…`) in the redirect `Location` and "following" lines |
| EXT-206 | Low | Linux `--har` files and `--record` exchanges are created 644/755 and hold cookie and API-key values |
| EXT-207 | Low | the OTel span's `url.full` keeps `key=`, `token=`, `code=`, `secret=` and `Access-Token=` query values |

**Before claiming ready for release — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-203 | stomp SENDs are non-persistent: a SEND that exited 0 (receipt received) is gone after a broker restart |
| EXT-204 | amqp and amqp1 receive acknowledge the message before writing it, so a failed write (exit 23) loses the message |
| EXT-209 | the plugin protocol silently drops `X-Api-Key`, `Proxy-Authorization` and `-b` cookies (exit 0) |
| EXT-210 | `--cache-dir` serves one `-b` session's `private` response to another `-b` session and to anonymous requests |
| EXT-211 | an xmpp message to a domain the server cannot reach exits 0 |

**Earlier reports, status now:**
- Report 2026-12-10T1200 (`reports/Done/`). Its Part B blockers EXT-189, EXT-191, EXT-192, EXT-193 and EXT-200 are **all FIXED** (Windows and Linux). Its "before release" items EXT-194, EXT-196, EXT-190, EXT-195 (by documenting the destination rule in `--extended-help`) and EXT-199 are all FIXED. EXT-182, EXT-184 and EXT-186 are FIXED. EXT-197 and EXT-198 are PARTLY FIXED (below). Its Part A findings: 41 of 48 FIXED; STD-426 and STD-432 are partly fixed, and their remainders are filed as new findings (STD-436, STD-464, STD-465); STD-414's remainder is part of STD-469; STD-374 is **not fixed** (the binary never calls the new check; root cause below); STD-400, STD-401 and STD-421 are partly fixed.
- Reports 2026-12-08T2149 and earlier: their blockers stayed fixed; OAuth2, OTel, cache-dir, storage hash and broker refusal paths were re-exercised without regressions.

**Strengths:**
- **Part B, all previous blockers fixed on both platforms:** `-k` no longer weakens the OAuth2 token/device or OTLP certificate checks; the token cache is keyed by grant; `--log-file` hides credential header values and is 0600 off Windows; `--cache-dir` is 0700/0600; the plugin protocol refuses `-u`, `--oauth2-bearer` and `Authorization` headers and keeps the password off the helper's argv.
- **Part B, brokers:** a refused mqtt5 publish exits 8 with the reason code; amqp and amqp1 messages survive RabbitMQ and Artemis restarts; a stomp SEND without a receipt exits 28 after 5 s. TLS certificate, host-name and pin checks hold on every TLS variant (mqtt5s, stomps, amqps, amqp1s, natss, xmpps, smbs, grpcs, kafkas, signalrs, socketios, mcps, coaps; webtransport differs only in its exit code, EXT-212). SignalR negotiate redirects never forward user credentials; `-L` to non-HTTP extended schemes is refused; redis and grpc resist injection.
- **Part B, features:** `--checksum`, `--segments`, `--content-digest`, `--dpop` (`htu`), `--webdav-sync` traversal refusal, OCI digest checks and no Authorization on blob redirects, storage refusals and `--openapi` all behaved as documented.
- **Part A:** 41 of 48 earlier findings fixed with no regression found in their areas. The Windows TLS version/cipher matrix (288 cases), malformed-record statuses (80 × 2), `-J` device names (240), FTP/FTPS (incl. CCC), SFTP, SCP, TFTP, gopher, dict, MQTT and file:// showed no difference; 22 WebSocket frame-level cases and HTTP/3 downloads under 10–30% loss match exactly.

**Limits of this verdict:**
- **Platforms:** Windows x64 and Linux x64 (WSL Ubuntu). No macOS, no Linux arm64.
- **Real servers vs mocks in Part B:** s3, gs, az/abfs/abfss and oci were tested against mocks only this run (real s3proxy/Azurite/registry passed last run); not tested: Kafka SASL, NATS JetStream, EMQX, AMQP 1.0 over TLS on Artemis, coaps PSK, webtransport through a proxy, SignalR MessagePack, the full PKCE flow, device-flow polling errors, `--zsync`, `--resumable-upload`, `--replay` matching, DoQ pin exit codes.
- **Not tested in Part A:** OCSP with a real responder; LDAPS (the OpenLDAP image's TLS is not set up; all clients fail alike); NTLM/Negotiate proxy auth; HTTPS proxies; `--proxy-http2`; HTTP/3 uploads under loss; TFTP loss; `--rtsp-*` options; POP3 with a server that never answers (probably the same gap as STD-439); SPNEGO falling back to NTLM via gss-ntlmssp.
- **Docker Desktop's engine stopped once during the run.** The file-transfer reviewer re-ran its interrupted batches; the mail reviewer had finished its real-server runs and continued on mocks.
- **Observed, not reported:**
  - Every option-parse error prints `curl: try 'curl --help' or 'curl --manual' for more information`; System32 curl prints `… 'curl --help' for more information` (the port ships a manual; System32 curl has none).
  - FTP `-v` over AUTH TLS lacks curl's `* Remembering we are in directory ""` after `-I ftp://…`, and an FTPS handshake failure omits the final `* closing connection #0` (seen twice by the TLS reviewer, outside its area, not investigated).
  - `--ssl-sessions <dangling symlink>` exits 2 with `.NET`-style `Could not find file '<path>'`; no reference build supports `--ssl-sessions`, so it could not be compared.
  - Windows `--anyauth -T -` from a pipe still sends an empty body on the 401 retry (`ok len=0`); the file-redirect form (STD-392) is fixed.

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, 0 High on Windows **and** Linux, but two data-loss findings (EXT-203, EXT-204) and five security blockers remain.

---

## Part A — Original C curl protocols

Each finding compares the port with the reference curl named in it. Paths are relative to the Curl repository.

### STD-433: Windows IDN: a Unicode host with a misplaced hyphen is refused with exit 3; curl (WinIDN) accepts and contacts it

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** URL host names, IDN · **Platform:** Windows
- **Server:** any HTTP server on `127.0.0.1:P` that echoes the `Host` header.
- **Repro:** `curl -sS -m 5 --connect-to ::127.0.0.1:P -w "[%{exitcode}]" "http://-ü.example/p"`. Also the hosts `ü-.example`, `-ü-.example`, `ab--ü.example`, `üb--c.example`, `x.-ü.example`, `ü.-a.example`; also `--connect-to "-ü.example::127.0.0.1:P"` and `-x http://127.0.0.1:P`.
- **Expected (System32 curl 8.23.0):** exit 0; the server sees `Host:` `xn----eha.example` (for `-ü.example`), `xn----dha.example` (`ü-.example`), `xn-----xka.example` (`-ü-.example`), `xn--ab---3ra.example` (`ab--ü.example`), `xn--b--c-zra.example` (`üb--c.example`), `x.xn----eha.example` (`x.-ü.example`), `xn--tda.-a.example` (`ü.-a.example`). WinIDN does no hyphen check. `--resolve "-ü.example:80:127.0.0.1"` gives `curl: (6) Could not resolve host: xn----eha.example`.
- **Actual:** `curl: (3) URL using bad/illegal format or missing URL`, exit 3, no connection; the `--resolve` form exits 3 instead of 6. Pure-ASCII `-a.example` and `a-.example` are accepted, as by curl.
- **Likely location:** `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CurlUrlHost.cs`, `ToAsciiLabel` → `HasMisplacedHyphen`. This is libidn2's rule (CGR-059), applied on Windows too and to every label once any label is non-ASCII. On Windows skip it, as `IdnToAscii` does. Regression from the STD-405 fix.
- **Acceptance check:** on Windows the repro prints `Host: xn----eha.example[0]`; `ab--ü.example` sends `xn--ab---3ra.example`; `ü.-a.example` sends `xn--tda.-a.example`. Linux behaviour is unchanged.

### STD-434: Linux: `-v` or `--trace` switches the TLS code path, so a cipher list OpenSSL refuses locally is sent to the server and the error and `%{ssl_verify_result}` change

- **Severity:** Medium · **Confidence:** Confirmed (against OpenSSL 4.1.1 and 3.5.5 servers) · **Area:** TLS, `--tls13-ciphers` / `--ciphers` · **Platform:** Linux
- **Server:** `openssl s_server -accept 22501 -www -quiet -cert leaf.pem -key leaf.key` (leaf for `localhost`, CA `ca.pem`).
- **Repro:**
  1. `curl -sS -o /dev/null -w 'vr=%{ssl_verify_result}\n' --cacert ca.pem --tlsv1.3 --tls13-ciphers TLS_AES_128_CCM_8_SHA256 https://localhost:22501/`
  2. The same with `-v` added, or with `--trace-ascii /dev/null`.
  3. `--tls-max 1.2 --ciphers ECDHE-ECDSA-AES128-GCM-SHA256` against the RSA server, with and without `-v`.
- **Expected (curl 8.18 and 8.23.0, with and without `-v`):** no ClientHello is sent; `-v` shows `* TLSv1.3 (OUT), TLS alert, internal error (592):`; `curl: (35) TLS connect error: error:0A0000B5:SSL routines::no ciphers available`; `vr=1`. Case 3: `vr=1` both ways.
- **Actual:** without `-v` the port matches. With `-v` or `--trace-ascii` it prints `* TLSv1.3 (OUT), TLS handshake, Client hello (1):`, sends the ClientHello, receives `* TLSv1.3 (IN), TLS alert, handshake failure (552):` and ends with `curl: (35) TLS connect error: error:0A000410:SSL routines::ssl/tls alert handshake failure` and `vr=0`. Case 3: `vr=1` without `-v`, `vr=0` with `-v`. Turning on tracing changes what the transfer does, so `-v` no longer shows what a normal run does.
- **Likely location:** the TLS provider choice in `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.TlsHandshake.cs` and `HandBuiltTlsProvider*`: the provider used when tracing does not apply OpenSSL's local cipher and security-level checks, and records no verify result of 1 for a handshake that fails before verification.
- **Acceptance check:** commands 1 and 2 both exit 35 with `no ciphers available` and `vr=1`; the `-v` run shows no `Client hello` line. Case 3 prints `vr=1` with and without `-v`.

### STD-435: `-J` keeps blanks after `filename=` and turns the quotes into `_`, so the file is saved under the wrong name

- **Severity:** Medium (wrong file name on disk, exit 0) · **Confidence:** Confirmed · **Area:** HTTP `-J` / Content-Disposition · **Platforms:** Windows, Linux
- **Mock:** an HTTP server answering `/u.bin` with `HTTP/1.1 200 OK\r\nContent-Disposition: attachment; filename=  sp.txt  \r\nContent-Length: 8\r\n\r\ncd-body\n`. Header variants: `attachment;filename= "c.txt"`, `inline; filename=  "e f.txt" ; x=1`, `attachment; filename=<TAB>tab.txt`.
- **Repro:** in an empty directory, `curl -sS -OJ http://127.0.0.1:P/u.bin -w "[%{filename_effective}]\n"`
- **Expected (System32 curl 8.23.0, Git for Windows 8.22.0, byo-curl 8.23.0):** blanks skipped: `[sp.txt]`, `[c.txt]`, `[e f.txt]`, `[tab.txt]`, and files with those names. (WSL curl 8.18 keeps the blanks; this changed after 8.18 and the port targets 8.23.0.)
- **Actual:** Windows: `[  sp.txt]` (file `  sp.txt`), `[ _c.txt_]`, `[  _e f.txt_]`, `[_tab.txt]`, all exit 0. Linux port: `[  sp.txt]` and `[ "q s.txt"]` (quotes kept).
- **Likely location:** `Hosts/Curl/Curl.Console/ContentDispositionFileName.cs`, the value reader after `filename=` (its `parse_filename` port): skip spaces and tabs before the value or its opening quote.
- **Acceptance check:** on Windows and Linux the repro writes `sp.txt`; `filename= "c.txt"` writes `c.txt`; `filename=  "e f.txt" ; x=1` writes `e f.txt`.

### STD-436: HTTP/2 GOAWAY with an error code and `last_stream_id` below the stream, after the response head: the port exits 56 with the Linux reset text; curl 8.23.0 exits 92

- **Severity:** Medium · **Confidence:** Confirmed (Windows and Linux, h2c and TLS) · **Area:** HTTP/2 (remainder of STD-426)
- **Server:** a raw-frame HTTP/2 mock (Python, `hpack`). `/goaway?when=hdr&last=0&code=2&close=fin` sends HEADERS `:status 200`, `content-length: 20`, then `GOAWAY(last_stream_id=0, INTERNAL_ERROR)`, then after 0.2 s a graceful FIN close (`shutdown(SHUT_WR)`, drain, close). `when=data` sends DATA `0123456789` without END_STREAM before the GOAWAY.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:<p>/goaway?when=hdr&last=0&code=2&close=fin" -o NUL -w "[%{http_code} %{size_download} %{exitcode}]\n"`; repeat with `when=data`, and over TLS with `-k --http2 https://…`.
- **Expected (curl 8.23.0 in byo-curl):** `curl: (92) HTTP/2 stream 1 reset by curl (error 0x2 INTERNAL_ERROR)`, `[200 0 92]` (`when=data`: `0123456789` then `[200 10 92]`).
- **Actual (Windows and Linux):** `curl: (56) Recv failure: Connection reset by peer` (the Linux errno text, also on Windows), `[200 0 56]` / `[200 10 56]`.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs`. `IsRefusal` treats a GOAWAY with `LastStreamId < streamId` as a refusal once `isFinalHeadReceived` is set, whatever the error code, and `Refused` uses `HttpTransferMessages.Http2GoAwayReceiveFailure` with exit 56. For a code other than NO_ERROR, fail with `CurlExitCode.Http2Stream` and `Http2StreamResetByCurl(streamId, code)`, as `GoAwayFailure` does before the head.
- **Acceptance check:** both repros exit 92 with `HTTP/2 stream 1 reset by curl (error 0x2 INTERNAL_ERROR)`; with `code=0` the output stays `(56) Failure when receiving data from the peer`.

### STD-437: HTTP/2 GOAWAY that covers the stream (`last_stream_id=1`), then a close before END_STREAM: the port exits 18; curl exits 16 (h2c) or 56 (TLS)

- **Severity:** Medium · **Confidence:** Confirmed (Windows and Linux) · **Area:** HTTP/2
- **Server:** the raw-frame mock of STD-436. `/goaway?when=hdr&last=1&code=0|2&close=fin` sends `:status 200`, `content-length: 20`, `GOAWAY(last=1, code)`, then a FIN close with no body.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:<p>/goaway?when=hdr&last=1&code=2&close=fin" -o NUL -w "[%{http_code} %{exitcode}]\n"`, also `code=0`; over TLS `curl -sSk -m 10 --http2 "https://127.0.0.1:<p>/goaway?when=hdr&last=1&code=2&close=fin" -o NUL -w "[%{http_code} %{exitcode}]\n"`.
- **Expected:** h2c, codes 0 and 2 (curl 8.23.0, WSL 8.18, winget 8.18): `curl: (16) Error in the HTTP2 framing layer`, `[200 16]`. TLS (no close_notify): exit 56 with the TLS EOF text.
- **Actual:** h2c: `curl: (18) Transferred a partial file`, `[200 18]`, both codes. TLS: code 2 gives `(18) Transferred a partial file`; code 0 gives `(56) schannel: server closed abruptly (missing close_notify)`. A plain close after the head without any GOAWAY correctly gives 18 in both.
- **Likely location:** `Http2StreamConnection.cs`: `GoAwayFailure` returns `Closed()` (PartialFile) when `isFinalHeadReceived`, and `ThrowIfClosed` also goes to `Closed()`. When a GOAWAY was received and the peer then closes with the stream open, fail with `CurlExitCode.Http2` and `Http2FramingError`; over TLS report the unclean-close receive error first.
- **Acceptance check:** the h2c repro prints `curl: (16) Error in the HTTP2 framing layer` and `[200 16]` for codes 0 and 2; the TLS repro exits 56 for both codes.

### STD-438: RTSP 1xx handling differs from curl 8.23.0 in four cases, one a silent success

- **Severity:** Medium · **Confidence:** Confirmed (Windows and Linux) · **Area:** RTSP (follow-up of STD-430)
- **Mock:** a Python TCP server that reads each request head, copies its `CSeq` value `<n>` into the reply and keeps the connection open about 6 s unless told to close. Variants:
  - (a) `RTSP/1.0 100 Continue\r\nCSeq: <n>\r\n\r\n`, then close.
  - (b) `RTSP/1.0 101 Foo\r\nCSeq: <n>\r\n\r\nRTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: 5\r\n\r\nhello`
  - (c) `RTSP/1.0 100 Continue\r\nCSeq: <n>\r\nContent-Length: 3\r\n\r\nabcRTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: 5\r\n\r\nhello`
  - (d) `RTSP/1.0 100 Continue\r\nCSeq: <n>\r\n\r\n` and nothing more, connection held open.
- **Repro:** `curl -sS -m 4 -w "[%{exitcode} %{response_code} %{size_download} %{size_header}]\n" rtsp://127.0.0.1:<port>/x`
- **Expected (byo-curl 8.23.0; WSL 8.18 agrees; System32 curl has RTSP off):** (a) `curl: (52) Empty reply from server`, `[52 100 0 34]`; (b) `curl: (52) Empty reply from server`, `[52 101 0 29]` (curl does not skip a 101); (c) `curl: (8) Invalid status line`, `[8 100 0 73]` (curl ignores a 1xx Content-Length); (d) `[28 100 0 34]`.
- **Actual:** (a) `[0 100 0 34]`, exit 0 — a silent success; (b) `hello[0 200 5 76]`; (c) `hello[0 200 5 100]`; (d) `[28 000 0 34]`. 102, 199 and two 100s already match.
- **Likely location:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspReplyReader.cs`: `ReadHeadAsync` returns the interim head with exit 0 when the read then gets nothing (should be 52); `IsFinalStatus` treats 101 as interim; a 1xx head's `Content-Length` is honoured; the interim status is not carried onto a timeout.
- **Acceptance check:** the four repros print exactly the expected lines above.

### STD-439: SMTP and IMAP have no server response timeout: a server that stops answering makes the port wait forever; curl exits 28 after 60 s

- **Severity:** Medium · **Confidence:** Confirmed (Windows: SMTP RCPT ×2, end-of-data ×2, IMAP SELECT, APPEND; Linux: end-of-data) · **Area:** SMTP, IMAP control connection
- **Mock:** a TCP server on `127.0.0.1:<p>`.
  - SMTP: `220 mock`; EHLO → `250-mock` / `250 AUTH PLAIN LOGIN`; MAIL → `250 OK`. Variant A: RCPT never answered, socket kept open. Variant B: RCPT `250 OK`, DATA `354 go ahead`, body read up to the `.` line, then no reply.
  - IMAP: `* OK mock`; CAPABILITY → `* CAPABILITY IMAP4rev1 AUTH=PLAIN`; `AUTHENTICATE PLAIN` → `+ ` then `<tag> OK`. Variant C: SELECT never answered. Variant D: APPEND answered `+ go`, the literal read, completion never sent.
- **Repro (no `-m`):**
  - `curl -sS --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h -w "[%{exitcode} %{response_code}]\n"` (A, B)
  - `curl -sS "imap://u:p@127.0.0.1:<p>/INBOX/;UID=1" -w "[%{exitcode}]\n"` (C)
  - `curl -sS -T mail.txt imap://u:p@127.0.0.1:<p>/INBOX -w "[%{exitcode}]\n"` (D)
- **Expected (System32 curl 8.23.0; WSL 8.18 the same):** after about 61 s, `curl: (28) server response timeout`, exit 28; `%{response_code}` 250 (A), 354 (B), 000 (C, D). This is libcurl's pingpong timeout (`PINGPONG_TIMEOUT_MS = 60*1000`, `lib/pingpong.h`, checked in `Curl_pp_statemach`).
- **Actual:** no output; still running when killed at 100 s, 150 s and 200 s. Related: variant B with `-Y 1 -y 2` exits after ~9 s with `(28) Operation too slow. Less than 1 bytes/sec transferred the last 2 seconds`, code 000; curl ignores the speed limit while waiting for the end-of-data reply and exits at ~61 s with `(28) server response timeout`, code 354.
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpControlChannel.cs`, `SmtpSession.cs`, `SmtpMailTransaction.cs`; `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapControlChannel.cs`, `ImapAppend.cs`. Reply reads have no deadline. FTP already has one (`FtpSession.ReadReplyWithinServerResponseTimeoutAsync`, `FtpTransferMessages.ServerResponseTimeout`); reuse that pattern. POP3 was not measured and probably has the same gap.
- **Acceptance check:** each repro exits 28 with `curl: (28) server response timeout` within 65 s; A prints `[28 250]`, B prints `[28 354]`.

### STD-440: an IMAP APPEND upload cut by a TCP reset exits 56 with a receive error; curl exits 55 "Send failure"

- **Severity:** Medium · **Confidence:** Confirmed (Windows ×2, Linux ×2) · **Area:** IMAP upload
- **Mock:** the IMAP mock of STD-439; APPEND is answered `+ go`; the server reads 1000 bytes, waits 0.3 s, then resets (`SO_LINGER` on with timeout 0, close).
- **Upload file:** 3 MB, made with `python -c "open('big.txt','wb').write((b'x'*999+b'\n')*3000)"`.
- **Repro:** `curl -sS -T big.txt imap://u:p@127.0.0.1:<p>/INBOX -w "[%{exitcode} %{response_code}]\n"`
- **Expected (System32 curl 8.23.0):** `curl: (55) Send failure: Connection was reset`, `[55 000]`. WSL 8.18: `(55) Send failure: Connection reset by peer`.
- **Actual:** Windows `curl: (56) Recv failure: Connection was reset`, `[56 000]`; Linux `curl: (56) response reading failed (errno: 115)` (the old STD-414 text on this path). SMTP in the same situation (reset after 354 during a 3 MB upload) correctly gives 55 on both.
- **Likely location:** `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapAppend.cs` `SendMessageAsync` → `ImapControlChannel.SendBytesAsync`: the send-side IOException is not mapped to exit 55 as SMTP does (`SmtpSendFailedException`); it surfaces on the next read through `ImapSessionMessages.cs:41`.
- **Acceptance check:** the repro prints `curl: (55) Send failure: Connection was reset` (Linux: `Connection reset by peer`) and exits 55 on both platforms.

### STD-441: Windows `-v` omits the Schannel `* ` error line on several HTTPS TLS failure paths

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platform:** Windows
- **Setup:** test PKI (root → intermediate → leaf, SAN localhost). Server 1: `openssl s_server -quiet -www -accept 127.0.0.1:P -cert ok.pem -key leaf.key -cert_chain int.pem`; server 2: the same plus `-Verify 1 -CAfile chain.pem`.
- **Repro, with the line System32 curl 8.23.0 prints just before `* closing connection #0`:**
  1. `curl -sSv -o NUL --cacert root.pem https://localhost:P/` against server 2 (also with `-k`, `--ssl-no-revoke`, and `--proxy-cacert root.pem -x https://localhost:P http://t.invalid/`): `* schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) - …`
  2. `… --cert cli.p12:wrong --cert-type P12 …`: `* schannel: Failed to import cert file cli.p12, password is bad`
  3. `… --cert nofile.p12:pw --cert-type P12 …`: `* schannel: Failed to get certificate location or file for nofile.p12`
  4. `… --cert cli.pem --key cli.key …`: `* schannel: Failed to import cert file cli.pem, last error is 0x80092002`
  5. `… --cert-type DER --cert cli.pem …`: `* schannel: certificate format compatibility error for cli.pem`
  6. `curl -sSv -o NUL -k --tls-max 1.2 --ciphers NOPE https://localhost:P/`: `* schannel: disabled automatic use of client certificate`, then `* schannel: Failed setting algorithm cipher list`
  7. `… --cacert root.pem --tlsv1.3 --ciphers AES128-SHA …`: `* schannel: disabled automatic use of client certificate`, then `* schannel: TLS 1.3 is not supported with a cipher list; remove the cipher list or allow a lower TLS version`
  8. `--cacert badb64.pem` (a PEM block whose body is `AAAA!!!!`): `* ALPN: curl offers http/1.1`, then `* schannel: failed to extract certificate from CA file 'badb64.pem': Cannot find the requested object.`
  9. `--cacert noend.pem` (BEGIN line, no END): `* ALPN: …`, then `* schannel: CA file 'noend.pem' is not correctly formatted`
- **Actual:** the same exit codes (56, 58, 59, 35, 77) and final `curl: (N) …` line, but these `* ` lines are missing. Over STARTTLS the port does print the 58 and 59 echoes.
- **Likely location:** the HTTPS/SslStream and hand-built TLS callers of `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`: echo the failure as a verbose line as curl's `failf` does.
- **Acceptance check:** each repro's `-v` stderr equals curl's line for line, ignoring port numbers and the ALPN offer list.

### STD-442: Windows `-v` over STARTTLS (IMAP, POP3, SMTP) prints the certificate failure line twice

- **Severity:** Low · **Confidence:** Confirmed (2 runs × 3 protocols) · **Area:** TLS verbose output, STARTTLS · **Platform:** Windows
- **Mock:** a Python STARTTLS server (IMAP `STARTTLS`, POP3 `STLS`, SMTP `250 STARTTLS`, then TLS) presenting a revoked leaf (CRL served over HTTP) or the normal leaf.
- **Repro:** `curl -sv -u u:p --ssl-reqd "imap://localhost:P/INBOX/;UID=1"` (no `--cacert`: untrusted); `curl -sv -u u:p --cacert root.pem --ssl-reqd pop3://localhost:P/1` (revoked); `curl -sv --cacert root.pem --ssl-reqd --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://localhost:P/h` (revoked); the SMTP form with `--resolve zz.example:P:127.0.0.1 smtp://zz.example:P/h` (name mismatch); IMAP STARTTLS with `--pinnedpubkey sha256//AAAA`.
- **Expected (System32 curl 8.23.0):** one line, e.g. `* schannel: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.`, `* schannel: trust for this certificate … has been revoked`, `* schannel: CertGetNameString() failed to match …`, `* SSL: public key does not match pinned public key`.
- **Actual:** the same line twice in a row. Exit codes (60, 90) match. `imaps://`, `pop3s://`, `smtps://` and `https://` print it once.
- **Likely location:** the STARTTLS upgrade path of the mail protocols logs the failure, then the generic TLS failure echo logs it again.
- **Acceptance check:** each repro prints the line once.

### STD-443: Windows `-v` prints an extra `* SSL peer certificate or SSH remote key was not OK` when an IP host matches none of the certificate's IP SANs

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platform:** Windows
- **Server:** `openssl s_server -www` with a leaf whose SAN has `IP:::1`, `IP:127.0.0.2` and DNS names, not 127.0.0.1.
- **Repro:** `curl -sSv -o NUL --cacert root.pem https://127.0.0.1:P/`, also with `--ssl-no-revoke`.
- **Expected (System32 curl 8.23.0):** after `* schannel: added 1 certificate(s) from CA file 'root.pem'` comes `* closing connection #0`, then `curl: (60) SSL peer certificate or SSH remote key was not OK`.
- **Actual:** an extra `* SSL peer certificate or SSH remote key was not OK` line before `* closing connection #0`. Exit 60 matches.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, `SchannelIpAddressNotAmongAlternativeNames`: curl has no failf here, only the generic code text, so the message must not be echoed as an info line.
- **Acceptance check:** the repro's stderr equals curl's.

### STD-444: Windows SslStream route: a server's fatal `certificate_revoked` alert (44) gives "failed to receive handshake" instead of curl's CRYPT_E_REVOKED text

- **Severity:** Low (exit 35 matches) · **Confidence:** Confirmed · **Area:** TLS errors · **Platform:** Windows
- **Mock:** reads the ClientHello, sends `bytes.fromhex("1503030002022c")` (also `1503010002022c`), then closes.
- **Repro:** `curl -sS -o NUL -k https://localhost:P/`; also `--cacert root.pem --ssl-no-revoke`, and `-k --tlsv1.2 --tls-max 1.2`.
- **Expected (System32 curl 8.23.0):** `curl: (35) schannel: next InitializeSecurityContext failed: CRYPT_E_REVOKED (0x80092010) - The certificate is revoked.`
- **Actual:** `curl: (35) schannel: failed to receive handshake, SSL/TLS connection failed`. The hand-built routes (`--cacert root.pem`, `-k --curves X25519`) already match.
- **Likely location:** `TlsFailureMessages.SchannelSslConnectError(Exception, bool)`: with no `Win32Exception` it falls to `SchannelHandshakeNotReceived`; map a received alert 44 through `SchannelReceivedAlertStatuses`, as the hand-built path does.
- **Acceptance check:** all three repros print curl's CRYPT_E_REVOKED line.

### STD-445: Windows `-v` never prints `* schannel: did not add any certificates from CA file '<f>'`

- **Severity:** Low · **Confidence:** Confirmed (4 files × 2) · **Area:** TLS verbose output · **Platform:** Windows
- **Repro:** `curl -sSv -o NUL --cacert X https://localhost:P/` where X is an empty file, a file holding `junk`, a private-key PEM, or a `.p12` file (server: any `s_server -www` with a localhost leaf).
- **Expected (System32 curl 8.23.0):** `* schannel: did not add any certificates from CA file 'X'`, then `* schannel: the certificate chain is incomplete`, exit 60.
- **Actual:** the "did not add" line is missing; the rest matches.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/SchannelVerificationText.cs`, `CaCertificateLines`: it emits only when `CaCertificateCount > 0`; add the zero-count line when `CaCertificateFile` is set.
- **Acceptance check:** the four repros print that line.

### STD-446: Windows `-v`: `-k --cacert <file>` prints `* schannel: reusing certificate store from cache` in each TLS 1.3 renegotiation block; curl does not

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platform:** Windows
- **Server:** TLS 1.3 `openssl s_server -quiet -www` with a localhost leaf.
- **Repro:** `curl -sSv -o NUL -k --cacert root.pem https://localhost:P/`; also with an empty file or a no-END PEM file in place of `root.pem`.
- **Expected (System32 curl 8.23.0):** each block is `remote party requests renegotiation` / `renegotiating SSL/TLS connection` / `SSL/TLS connection renegotiated`, with no store line — the same as plain `-k`.
- **Actual:** `* schannel: reusing certificate store from cache` is added to both blocks.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/SchannelRenegotiationText.cs`, `RenegotiationLines`: it checks only `handshake.CaCertificateFile is null`; also require peer verification to be on.
- **Acceptance check:** `-k --cacert root.pem` gives `-v` identical to plain `-k`.

### STD-447: Windows hand-built TLS route presents an explicit `--cert` store certificate whose legacy-CSP key Schannel declines to use

- **Severity:** Low · **Confidence:** Confirmed (cause Probable) · **Area:** TLS client certificates · **Platform:** Windows
- **Setup:** a `CurrentUser\MY` certificate whose private key is in the legacy "Microsoft Enhanced Cryptographic Provider v1.0" CSP (here an EFS certificate: EKU Encrypting File System only, RSA 2048).
- **Server:** `openssl s_server -quiet -www -cert ok.pem -key leaf.key -cert_chain int.pem -verify 1 -CAfile chain.pem` (or without `-CAfile`).
- **Repro:** `curl -sS --cacert root.pem --cert "CurrentUser\MY\<thumbprint>" https://localhost:P/`; `curl -sS -k --curves X25519 --cert "CurrentUser\MY\<thumbprint>" https://localhost:P/`; `curl -sS --proxy-cacert root.pem --proxy-cert "CurrentUser\MY\<thumbprint>" -x https://localhost:P http://t.invalid/`.
- **Expected (System32 curl 8.23.0):** the page shows `no client certificate available`, exit 0 (Schannel sends an empty Certificate message).
- **Actual:** the page shows `Client certificate` with that certificate, exit 0. The `-k` and `--cacert --ssl-no-revoke` routes (SslStream) match curl; CNG-key certificates are sent by both.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HandBuiltTlsProvider.cs` client-certificate path (`ClientCertificateLoader`): send no certificate when the key's provider is a legacy CSP that cannot do the negotiated signature scheme.
- **Acceptance check:** the three repros show `no client certificate available`; CNG-key certificates are still sent.

### STD-448: Linux `-v` labels the ServerHello of a TLS 1.2 connection `TLSv1.2`; curl prints `TLSv1.3`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output (OpenSSL dialect) · **Platform:** Linux
- **Repro:** `openssl s_server -accept 22506 -www -quiet -tls1_2 -cert leaf.pem -key leaf.key`; then `curl -v -s -o /dev/null --cacert ca.pem https://localhost:22506/`.
- **Expected (curl 8.18 and 8.23.0):** `* TLSv1.3 (IN), TLS handshake, Server hello (2):` (OpenSSL labels it with the version offered in the ClientHello); the lines after it say `TLSv1.2`.
- **Actual:** `* TLSv1.2 (IN), TLS handshake, Server hello (2):`. Every other line matches.
- **Likely location:** the hand-built TLS provider's message events (`Transfer/Networking/Curl.Networking.UnitLibrary/HandBuiltTlsProvider*`) as formatted by `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslMessageText.cs`: label the ServerHello with the client's offered maximum version.
- **Acceptance check:** the repro prints `* TLSv1.3 (IN), TLS handshake, Server hello (2):` followed by `* TLSv1.2 (IN), TLS handshake, Certificate (11):`.

### STD-449: Linux `-v` omits the `*  CRLfile: <file>` trust-anchor line and prints an extra `Certificate level 1` when the CRL check fails

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output, `--crlfile` · **Platform:** Linux
- **Repro:** `openssl s_server -accept 22509 -www -quiet -cert rev.pem -key rev.key` (a leaf revoked in `rev.crl.pem`); `curl -v -s -o /dev/null --cacert ca.pem --crlfile rev.crl.pem https://localhost:22509/` (exit 60 in both).
- **Expected (curl 8.18 and 8.23.0):** after `*   CAfile: ca.pem` comes `*  CRLfile: rev.crl.pem`; the `Server certificate:` block has only `Certificate level 0`.
- **Actual:** no `CRLfile:` line; both `Certificate level 0` and `Certificate level 1` are printed. A wrong-CA failure correctly prints only level 0.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslTrustText.cs`, `TrustAnchorSources` (no CRL entry); the level list in `OpenSslHandshakeText.cs` should list only the chain OpenSSL has at a revocation failure.
- **Acceptance check:** the repro's `-v` has `*  CRLfile: rev.crl.pem` right after the CAfile line, and exactly one `Certificate level` line.

### STD-450: Linux `-v` never prints the 5-byte TLS record-header lines `} [5 bytes data]` / `{ [5 bytes data]`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platform:** Linux
- **Repro:** `openssl s_server -accept 22501 -www -quiet -cert leaf.pem -key leaf.key`; `curl -v -s -o /dev/null --cacert ca.pem https://localhost:22501/ 2>&1 | grep -c '\[5 bytes data\]'`.
- **Expected (curl 8.18 and 8.23.0):** `4` — before `Client hello (1)`, before `Server hello (2)`, before `> GET / HTTP/1.1`, and before the first `Newsession Ticket (4)`.
- **Actual:** `0` (13 `[N bytes data]` lines against curl's 17).
- **Likely location:** the OpenSSL-dialect TLS trace in `Transfer/Networking/Curl.Networking.UnitLibrary/` and `VerboseTransferEventWriter`. The unit test `VerboseTransferEventWriterOpenSslTlsTests.cs` (lines 66–107) expects these lines, so the networking layer probably does not raise the record-header events in the real binary.
- **Acceptance check:** the repro prints `4`, at the same positions as curl 8.23.0.

### STD-451: Linux `-v` omits curl's `* <error>` line for client-certificate, key, CA-file and CRL-file load failures; a bad CA or CRL file also loses the ALPN and Client hello lines

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platform:** Linux
- **Server:** `openssl s_server -accept 22502 -www -quiet -cert leaf.pem -key leaf.key -Verify 1 -CAfile ca.pem`.
- **Repro:** `curl -v -sS -m5 -o /dev/null --cacert ca.pem <opts> https://localhost:22502/` with each of: `--cert cli.pem --key leaf.key` (exit 43); `--cert cli.pem --key cli-enc.key --pass wrong` (43); `--cert nocert.pem` (58); `--cacert leaf.key` in place of the CA (77); `--crlfile leaf.key` (82).
- **Expected (curl 8.18 and 8.23.0):** e.g. `* unable to set private key file: 'leaf.key' type PEM`, `* closing connection #0`, `curl: (43) unable to set private key file: 'leaf.key' type PEM`; `* could not load PEM client certificate from …` for 58. For a bad CA or CRL file: `* ALPN: curl offers h2,http/1.1`, `* TLSv1.3 (OUT), TLS handshake, Client hello (1):`, `* SSL Trust Anchors:`, then `* error adding trust anchors from file: leaf.key` (or `* error loading CRL file: …`), no `CAfile:` line, and the block repeats once per address tried.
- **Actual:** only `* closing connection #0` and the `curl: (NN)` line. For a bad CA or CRL file: `* SSL Trust Anchors:` and `*   CAfile: leaf.key`, with no ALPN, Client hello or error line. Exit codes and the final line match.
- **Likely location:** where TLS setup failures are raised (`Transfer/Networking/Curl.Networking.UnitLibrary/ServerCertificateVerification*.cs`, client-certificate loading, `TlsFailureMessages.cs`): curl's `failf` also writes the message as a `* ` line. The same mechanism likely explains the missing lines still open under STD-401.
- **Acceptance check:** each repro's `-v` stderr, without the resolve and connect lines, equals curl 8.23.0's.

### STD-452: Linux HTTP Negotiate: GSS error lines differ from curl 8.23.0, and the port never calls `gss_acquire_cred` / never removes NTLMSSP from SPNEGO's mechanisms

- **Severity:** Low · **Confidence:** Confirmed for the messages; Probable (from curl's source) for the mechanism difference · **Area:** HTTP Negotiate (Kerberos) · **Platform:** Linux
- **Servers:** `curlreview/krb5-kdc:1` (realm TEST.LOCAL, KDC published on 22088) and `curlreview/apache-gssapi:1` (`/negotiate/`, published on 22080), on one Docker network as in the review workspace's `docker/apache-gssapi/README.md`. Client `krb5.conf` with `kdc = 127.0.0.1:22088`; ticket from `kinit test` (password `test`).
- **Repro:**
  - (a) `KRB5CCNAME=FILE:/tmp/none curl -sS -v --resolve web.test.local:22080:127.0.0.1 --negotiate -u : http://web.test.local:22080/negotiate/ -o /dev/null`
  - (b) valid ticket, `--service-name bogus`, same URL.
  - (c) valid ticket, `-L` on `http://web.test.local:22080/negotiate` (301 to `/negotiate/` on the reused connection).
- **Expected (curl 8.23.0):** (a) `* gss_acquire_cred() failed: No credentials were supplied, or the credentials were unavailable or inaccessible. No Kerberos credentials available (default cache: FILE:/tmp/none).` twice, then 401. (b) `* gss_init_sec_context() failed: Server bogus/web.test.local@TEST.LOCAL not found in Kerberos database.`, then 401. (c) `* Curl_output_negotiate, no persistent authentication: cleanup existing context` before the second request (8.18 prints it too).
- **Actual:** (a) `* gss_init_sec_context() failed: No credentials were supplied, or the credentials were unavailable or inaccessible. SPNEGO cannot find mechanisms to negotiate.` (the 8.18 wording). (b) `* gss_init_sec_context() failed: Unspecified GSS failure.  Minor code may provide more information.` (c) the cleanup line is missing. HTTP and exit codes match 8.23.0.
- **Behaviour note:** curl 8.23.0 (`lib/vauth/spnego_gssapi.c`, `HAVE_GSS_SET_NEG_MECHS`) acquires default credentials and calls `gss_set_neg_mechs` to exclude NTLMSSP (OID 1.3.6.1.4.1.311.2.2.10). With gss-ntlmssp installed, the port's SPNEGO could negotiate NTLM where curl would not (not tested).
- **Likely location:** `Security/Kerberos/Curl.Kerberos.UnitLibrary/` (SPNEGO context) and `Transfer/Engine/Curl.Engine.UnitLibrary/NegotiateFailureRecordingTransferEvents.cs`; for (c) see curl `lib/http_negotiate.c`.
- **Acceptance check:** (a), (b) and (c) produce 8.23.0's lines exactly; a unit test asserts that the SPNEGO mechanism set excludes the NTLMSSP OID.

### STD-453: `-v` omits the `* <error>` line curl writes when it rejects a response head, a chunked trailer or a content encoding

- **Severity:** Low · **Confidence:** Confirmed (Windows; Linux for a, c, j) · **Area:** HTTP/1.1 `-v`
- **Mock:** answers `GET /raw` with these exact bytes, then closes:
  - (a) `HTTP/1.1 200 OK\r\nNoColonHere\r\nContent-Length: 2\r\n\r\nok`
  - (b) `HTTP/1.1 200 OK\r\nContent-Length: 2\r\nContent-Length: 3\r\n\r\nokk` (also `Content-Length: -1`)
  - (c) `HTTP/1.2 200 OK\r\nContent-Length: 2\r\n\r\nok` (also `HTTP/1.1 20 Short`)
  - (d) `HTTP/1.1 099 Low\r\nContent-Length: 2\r\n\r\nok`
  - (e) `HTTP/1.1 200 OK\r\nX: a\x00b\r\nContent-Length: 2\r\n\r\nok`
  - (f) `HTTP/1.1 301 M\r\nLocation: /a\r\nLocation: /b\r\nContent-Length: 0\r\n\r\n`
  - (g) 306 headers of 1000 bytes each
  - (h) a chunked body whose trailer is folded: `…0\r\nT-A: x\r\n y\r\n\r\n`
  - (i) with `--compressed`: `Content-Encoding: xx`
  - (j) with `--compressed`: six stacked `gzip` encodings
- **Repro:** `curl -v -sS [--compressed] http://127.0.0.1:P/raw -o NUL`
- **Expected (System32 curl 8.23.0), the line just before `* closing connection #0`:** (a) `* Header without colon`; (b) `* Invalid Content-Length: value`; (c) `* Unsupported HTTP/1 subversion in response`; (d) `* Unsupported response code in HTTP response`; (e) `* NUL byte in header`; (f) `* Multiple Location headers`; (g) `* Too large response headers: 308159 > 307200`; (h) `* Header without colon` then `* Malformed encoding found in chunked-encoding`; (i) `* Unrecognized content encoding type`; (j) `* Reject response exceeding limit of 5 content encodings`.
- **Actual:** the `*` line is missing; `* closing connection #0`, the final `curl: (N) …` line, exit code, stdout and `-w` match. (`Too many response headers` already prints its line.)
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpTransferException.cs`: `InfoLines` defaults to empty and only the too-many-headers path fills it. Throwers: `HttpResponseHeadReader.cs`, `HttpResponseHeadBuilder.cs`, `HttpStatusLine.cs`, the chunked decoder, the content decoders. Write the failure message as an info line by default, as `failf` does.
- **Acceptance check:** in each case the line just before `* closing connection #0` is the matching curl message above.

### STD-454: `-v` lacks `* HTTP 1.0, assume close after body` for an `HTTP/2.0` status line on an HTTP/1.x connection

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/1.1 `-v`
- **Mock:** answers `HTTP/2.0 200 OK\r\nContent-Length: 2\r\n\r\nok` and keeps the connection open.
- **Repro:** `curl -v -sS http://127.0.0.1:P/raw http://127.0.0.1:P/echo -o NUL -o NUL -w "[%{http_version} %{num_connects}]\n"`
- **Expected (System32 curl 8.23.0):** `* HTTP 1.0, assume close after body` right after `* Request completely sent off`; `-w` prints `[1 1]` then `[1.1 1]`.
- **Actual:** the line is missing; `-w` is the same and the connection is still closed.
- **Likely location:** `HttpStatusLine.cs` / `HttpConnectionPersistence` (Original/Protocols/Http).
- **Acceptance check:** the repro's `-v` contains that line.

### STD-455: `%{http_code}` and `%{http_connect}` are wrong when `-L` leaves a `-p` tunnel or the redirect's CONNECT fails

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** write-out, `-p -L`
- **Mock proxy on `127.0.0.1:PX`:** CONNECT `ok.example` → `HTTP/1.1 200 Connection established`, relayed to an HTTP server that answers `/redir?loc=X` with `302`, `Location: X` (keep-alive); CONNECT `ka407.example` → `HTTP/1.1 407 P`, `Proxy-Authenticate: Basic realm="p"`, `Content-Length: 3`, body `abc`; CONNECT `deny.example` → `HTTP/1.1 403 Forbidden`, `Content-Length: 4`; CONNECT `garbage.example` → `garbage line\r\n\r\n`.
- **Repro:** `curl -s -p -L -x http://127.0.0.1:PX --noproxy 127.0.0.1 "http://ok.example/redir?loc=<LOC>" -o NUL -w "[%{http_code} %{http_connect} %{num_connects} %{num_redirects} %{exitcode}]\n"` with `<LOC>` = (a) `http://ka407.example/echo`, (b) `http://deny.example/echo`, (c) `http://garbage.example/`, (d) `http://127.0.0.1:P/echo`.
- **Expected (System32 and byo-curl 8.23.0):** (a) `[000 407 2 1 7]` (b) `[000 403 2 1 7]` (c) `[000 200 2 1 8]` (d) `[200 200 2 1 0]`.
- **Actual:** (a) `[302 407 2 1 7]` (b) `[302 403 2 1 7]` (c) `[302 000 2 1 8]` (d) `[200 000 2 1 0]`. Curl resets the response code to 000 when the redirect's CONNECT fails, and keeps the earlier CONNECT code when the new reply is invalid or the next hop goes direct.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTransferInfo.cs` (`HttpConnectCode = report.ProxyConnectResponseCode`) and the engine's carry-over of the response code after `ConnectResult.Failed` on a follow hop.
- **Acceptance check:** the four repros print the expected values exactly.

### STD-456: a folded header in a CONNECT reply is written raw by `-D` and `-i`, and counted 2 bytes larger in `%{size_header}`

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** HTTP proxy CONNECT
- **Mock proxy:** answers CONNECT with `HTTP/1.1 200 OK\r\nX: a\r\n b\r\n\r\n`, then relays to an HTTP server.
- **Repro:** `curl -sS -p -x http://127.0.0.1:PX http://hdrfold.example/echo -o NUL -D - -w "[%{size_header}]\n"`
- **Expected (System32 and byo-curl 8.23.0):** `-D` shows `X: a b` on one line, and `[66]`.
- **Actual:** `-D` and `-i` show `X: a` and ` b` on two lines, and `[68]`. (The `-v` line was fixed by STD-394; an origin server's folded header already matches.)
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnel.cs`, where the CONNECT header bytes reach header output and `ProxyConnectHeaderBytes`: unfold them as the origin head reader does.
- **Acceptance check:** the repro prints `X: a b` and `[66]`.

### STD-457: a failed CONNECT (non-2xx or invalid reply) leaves `%{remote_ip}`, `%{remote_port}`, `%{local_ip}` and `%{local_port}` empty

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** write-out with `-p`
- **Proxy:** the mock proxy of STD-455 (407, 403 and `garbage line` replies), or squid `ubuntu/squid:6.6-24.04_edge` with auth required and no `-U`.
- **Repro:** `curl -sS -p -x http://127.0.0.1:PX http://ka407.example/echo -o NUL -w "[%{remote_ip} %{remote_port} %{local_ip} %{http_connect} %{exitcode}]\n"`
- **Expected (System32 and byo-curl 8.23.0):** `[127.0.0.1 PX 127.0.0.1 407 7]` (403: `… 403 7`; garbage: `… 000 8`). (WSL curl 8.18 leaves them empty; this changed after 8.18.)
- **Actual:** `[ -1  407 7]`, and the same for 403, garbage and squid's 407; `%{json}` has `remote_ip ''`, `remote_port -1`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.ProxyTunnelFailure.cs` (`TunnelFailure`) returns `ConnectResult.Failed(...)` without `.WithEndPointsBeforeFailure(dialed.LocalEndPoint, dialed.RemoteEndPoint)`, which `TcpConnector.HttpProxyTunnel.cs:273` and `TcpConnector.TlsHandshake.cs` already add.
- **Acceptance check:** the repro prints `[127.0.0.1 PX 127.0.0.1 407 7]`, and likewise for 403 and the garbage reply.

### STD-458: with `--proxy-digest` or `--proxy-anyauth` and no tunnel, `-L` gets a fresh 407 on every redirect hop; curl authenticates each hop at once

- **Severity:** Low · **Confidence:** Confirmed (Windows; Linux for the squid `--proxy-digest` case) · **Area:** proxy auth with redirects
- **Servers:** squid `ubuntu/squid:6.6-24.04_edge` with the review workspace's `docker/squid/squid.conf` (Basic and Digest, `proxyuser:proxypass`) on `127.0.0.1:PS`; `mccutchen/go-httpbin:2.26.0` on `HB`; gost `gogost/gost:3.3.3 -L "http://pu:pp@:8080"` on `PG`.
- **Repro:** `curl -sS -x http://127.0.0.1:PS -L -U proxyuser:proxypass --proxy-digest http://HB/redirect/2 -o NUL -w "[%{http_code} %{num_redirects} %{size_header}]\n"`; the same with `--proxy-anyauth`; `curl -sS -x http://127.0.0.1:PG -U pu:pp --proxy-anyauth -L http://HB/redirect/2 -o NUL -w "[%{http_code} %{num_redirects} %{num_connects}]\n"`.
- **Expected (System32 8.23.0, byo-curl 8.23.0, WSL 8.18):** squid `[200 3 1386]`; gost `[200 3 4]`; in `-v` only the first request gets a 407 and every later hop carries `Proxy-Authorization: Digest … nonce=<same nonce>`.
- **Actual:** squid `[200 5 2446]` (Windows and Linux); gost on Windows 6 connections and 5 redirects; in `-v` every hop is sent first without `Proxy-Authorization`, gets a 407, and is resent with a new nonce (so the proxy also sees every URL twice). The tunnel form (`-p -L`) and origin `--digest -L` / `--anyauth -L` match.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.FirstAuthorization.cs` / `HttpProtocolHandler.AuthorizationRetry.cs`: the chosen proxy scheme and its Digest state are not carried to the next request of a `-L` chain.
- **Acceptance check:** the squid repro prints `[200 3 1386]`, gost prints `[200 3 4]`, and `-v` shows one 407 only.

### STD-459: HTTP/2 upload: the server sends a complete response, then RST_STREAM(CANCEL): the port exits 0; curl exits 92

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux; byo-curl 8.23.0 twice) · **Area:** HTTP/2 upload
- **Server:** a raw-frame HTTP/2 mock. On a request HEADERS without END_STREAM for `/early?code=8&status=413`, it answers at once with HEADERS `:status 413`, `content-length: 4`, DATA `nope` with END_STREAM, then `RST_STREAM(error=8 CANCEL)`.
- **Repro:** `curl -sS -m 20 --http2-prior-knowledge -T up1m.bin "http://127.0.0.1:<p>/early?code=8&status=413" -w " [%{http_code} %{exitcode}]\n"` (1 MB random file); also `status=200`.
- **Expected (curl 8.23.0):** body `nope`, then `curl: (92) HTTP/2 stream 1 reset by server (error 0x8 CANCEL)`, `[413 92]`. With `code=0` (NO_ERROR) curl exits 0.
- **Actual:** `nope [413 0]`, no error.
- **Likely location:** `Http2StreamConnection.cs`, the path where `isResponseEnded` is set while the request body is still being sent: an RST_STREAM with an error other than NO_ERROR before the upload finished should fail as for `rst?when=done` (already 92).
- **Acceptance check:** the repro prints `HTTP/2 stream 1 reset by server (error 0x8 CANCEL)` and exits 92; `code=0` still exits 0.

### STD-460: HTTP/2 upload cut short by the server: `%{size_upload}` reports the whole file, not the bytes sent

- **Severity:** Low · **Confidence:** Confirmed (Windows ×3, Linux ×2) · **Area:** HTTP/2 upload, `-w`
- **Server:** the mock of STD-459 with `/early?code=0&status=413`; it logs every DATA frame received after the early response.
- **Repro:** `curl -sS -m 20 --http2-prior-knowledge -T up1m.bin "http://127.0.0.1:<p>/early?code=0&status=413" -w " [%{http_code} %{size_upload} %{exitcode}]\n"`
- **Expected (curl 8.23.0; winget and WSL 8.18 print 130947):** `nope [413 130944 0]`. The mock received 65535 body bytes (the initial stream window) from each client.
- **Actual:** `nope [413 1000000 0]`; the port also sent only 65535 bytes.
- **Likely location:** the HTTP/2 request-body pump in `Http2StreamConnection.cs`, or the upload counter: it counts the file as uploaded when the stream ends rather than the bytes framed and sent.
- **Acceptance check:** the repro prints a `size_upload` below 200000 (curl prints 130944).

### STD-461: HTTP/3: a server CONNECTION_CLOSE before any response byte is read gives "Failure when receiving data from the peer"; curl prints ERR_DRAINING

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux, 4 server variants) · **Area:** HTTP/3
- **Server:** an aioquic 1.9.3 mock: `/closenow?code=258` closes the connection (`error_code=0x102`) with no response; `/close?code=256` sends headers then closes at once; `/partial?n=100000` sends headers and half the body, then CONNECTION_CLOSE 0x100.
- **Repro:** `curl -sSk -m 10 --http3-only "https://127.0.0.1:<p>/closenow?code=258" -w " [%{http_code} %{exitcode}]\n"`; repeat with `closenow?code=256`, `close?code=258`, `partial?n=100000`.
- **Expected (curl 8.23.0 and winget 8.18):** `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_DRAINING`, `[000 56]`.
- **Actual:** `curl: (56) Failure when receiving data from the peer`, `[000 56]`. A close 0.5 s after the body (`/closelater`) correctly prints ERR_DRAINING.
- **Likely location:** `Wire/Quic/Curl.Quic.UnitLibrary/QuicConnection.cs`, `ReadFailure`: it uses `QuicHandshakeFailures.DrainingMessage` only when `isServerClose && stream.HasBeenRead`; drop the `HasBeenRead` condition.
- **Acceptance check:** all four repros print `ngtcp2_conn_writev_stream returned error: ERR_DRAINING`.

### STD-462: Windows WebSocket `-T` upload that the server cuts off with a TCP reset loses all data the server had already echoed

- **Severity:** Low (data on a failure path that exits 56 either way) · **Confidence:** Confirmed (3 runs per size) · **Area:** ws upload · **Platform:** Windows (Linux matches WSL curl)
- **Server:** a raw-socket WebSocket echo mock in Python: 101 handshake, then reads masked frames and echoes each with a blocking `sendall`; once the payload received reaches `cut=N` bytes it calls `close()` without a close frame (unread data makes it a reset).
- **Repro:** `curl -sS -m 15 -T up1mi.bin "ws://127.0.0.1:<p>/x?cut=300000" -o out.bin -w "[%{size_download} %{size_upload} %{exitcode}]\n"` (1 MiB random file); also `cut=70000` and `cut=140000`.
- **Expected (System32 curl 8.23.0):** `curl: (56) Recv failure: Connection was reset`; `[262184 458850 56]`, `[65546 262200 56]`, `[131092 327750 56]`; the echoed frames are in `out.bin`.
- **Actual:** the same error, but `[0 655500 56]`, `[0 393300 56]`, `[0 524400 56]`; nothing of the echo is written. The port writes ahead of reading, and Windows discards the unread receive buffer on the reset.
- **Likely location:** the ws `-T` upload pump (the code changed for STD-422): drain readable data before each write, as curl does.
- **Acceptance check:** on Windows the `cut=300000` repro reports `size_download` 262184 and `out.bin` holds the echoed bytes.

### STD-463: RTSP `%{size_header}` is 0 when the reply is refused for its Content-Length

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** RTSP write-out
- **Mock:** replies `RTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: -1\r\n\r\n`; variants `RTSP/1.0 404 Nope\r\nCSeq: <n>\r\nContent-Length: abc\r\n\r\n` and `RTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: 5\r\nContent-Length: 3\r\n\r\nhello`.
- **Repro:** `curl -sS -m 4 -w "[%{exitcode} %{response_code} %{size_header}]\n" rtsp://127.0.0.1:<port>/x`
- **Expected (curl 8.23.0 and 8.18):** `[8 200 26]`, `[8 404 28]`, `[8 200 45]`.
- **Actual:** `[8 200 0]`, `[8 404 0]`, `[8 200 0]`; stderr and exit match.
- **Likely location:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspProtocolHandler.cs` (around line 272): the failure report built from `RtspTransferException` carries only `ResponseCode`; add the header bytes read (came in with the STD-431 fix).
- **Acceptance check:** the repros print `[8 200 26]`, `[8 404 28]`, `[8 200 45]`.

### STD-464: Linux TELNET `%{size_download}` is twice the written bytes instead of the raw bytes received plus the bytes written

- **Severity:** Low · **Confidence:** Confirmed (mock and real telnetd) · **Area:** TELNET write-out · **Platform:** Linux (remainder of STD-432)
- **Mock:** sends `\xff\xfd\x18\xff\xfb\x01\xff\xfd\x1fhi\xff\xffthere\r\n` (9 negotiation + 11 data bytes = 20 raw; 10 bytes are written), reads until 2 s of client silence, closes.
- **Repro:** `curl -sS -m 5 -T t.txt -w "[%{exitcode} %{size_download} %{size_upload}]\n" telnet://127.0.0.1:<port>`, with `t.txt` = `ping\nexit\n` (10 bytes). Real server: `curlreview/telnetd:1` (`telnetd -F -p 23 -l /bin/sh`) with input `cat /home/test/hello.txt\nexit\n`.
- **Expected (curl 8.23.0 and 8.18):** mock `[0 30 10]`; telnetd `[0 18 30]`.
- **Actual:** mock `[0 20 10]` (`-m 2`: `[28 20 10]`); telnetd `[0 6 30]`. Windows already matches.
- **Likely location:** `Original/Protocols/Telnet/Curl.Original.Protocol.Telnet.UnitLibrary/TelnetProtocolHandler.cs`, `WithCurlsSizes`: it uses `BytesTransferred * 2`; use raw bytes received (IAC sequences included) plus bytes written.
- **Acceptance check:** on Linux the mock repro prints `[0 30 10]` and the telnetd repro `[0 18 30]`.

### STD-465: TELNET `%{size_request}` is 0; curl reports the bytes it sent

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** TELNET write-out
- **Mock:** sends `hello\r\n`, reads until 2 s of silence, closes. Input `t.txt` = `ping\nexit\n` (10 bytes).
- **Repro:** `curl -sS -m 5 -T t.txt -w "[%{exitcode}|%{size_request}]\n" telnet://127.0.0.1:<port>`; also with stdin (`< t.txt`, no `-T`), and with `-m 2` against a server that keeps reading.
- **Expected (System32 8.23.0, WSL 8.18, byo-curl 8.23.0):** `[0|10]`; timeout `[28|10]`.
- **Actual:** `[0|0]` and `[28|0]` on both platforms.
- **Likely location:** `TelnetProtocolHandler.WithCurlsSizes` replaces the whole `TransferReport` with `new TransferReport { DownloadSize, UploadSize, UploadSizeIsFinal }`, dropping the request size; merge into the existing report and set the request size to the bytes sent.
- **Acceptance check:** the repro prints `[0|10]` on Windows and Linux.

### STD-466: RTSP closes the connection after a reply with a body; curl 8.23.0 keeps it and reuses it

- **Severity:** Low · **Confidence:** Confirmed · **Area:** RTSP connection reuse
- **Mock:** answers each request on the same connection with `RTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: 5\r\n\r\nhello` and keeps it open.
- **Repro:** `curl -sv -m 5 rtsp://127.0.0.1:<port>/x rtsp://127.0.0.1:<port>/y -w "[%{num_connects}]\n"`
- **Expected (byo-curl 8.23.0):** `* Connection #0 to host … left intact` after the first transfer; the second request goes on the same connection (with `CSeq: 0`); prints `[1]` then `[0]`. (WSL 8.18 behaves like the port; this changed after 8.18.)
- **Actual:** `* shutting down connection #0`, a new `Trying`, `[1]` `[1]`. Replies without a body already reuse the connection.
- **Likely location:** `RtspVerboseLines.LeavesIntact` and `RtspProtocolHandler.ReportConnectionEnd` (Original/Protocols/Rtsp): they encode the older rule "keep unless a reply body was read"; re-measure against 8.23.0, including its `CSeq` on the reused connection.
- **Acceptance check:** the repro shows `left intact` after the first transfer and prints `[1]` then `[0]`.

### STD-467: RTSP `--anyauth`: `%{num_redirects}` is 0 after the auth retry, and the retry's `-v` lines are missing

- **Severity:** Low · **Confidence:** Confirmed (Windows ×3, Linux ×1) · **Area:** RTSP auth
- **Mock:** without `Authorization` answers `RTSP/1.0 401 Unauthorized\r\nCSeq: <n>\r\nWWW-Authenticate: Basic realm="r"\r\nContent-Length: 0\r\n\r\n`; with it, `200 OK` and body `ok`.
- **Repro:** `curl -sv -m 5 --anyauth -u a:b rtsp://127.0.0.1:<port>/x -w "[%{response_code} %{num_connects} %{num_redirects}]\n"`
- **Expected (curl 8.23.0; 8.18 the same):** `[200 1 1]`; `-v` contains `* Ignoring the response-body`, `* setting size while ignoring`, `* Connection #0 … left intact`, `* Issue another request to this URL: '…'`, `* Reusing existing rtsp: connection with host …`, `* Server auth using Basic with user 'a'`.
- **Actual:** `[200 1 0]`; none of those lines; it ends with `shutting down connection #0`. The requests themselves are correct (CSeq 1, then CSeq 2 with `Authorization: Basic YTpi`).
- **Likely location:** `RtspProtocolHandler.cs`, the 401 challenge retry path: count the retry as a follow and report its verbose lines as the HTTP handler does.
- **Acceptance check:** the repro prints `[200 1 1]` and its `-v` has the "Issue another request" and "Reusing existing rtsp: connection" lines.

### STD-468: with `-m`, a stall waiting for the SMTP end-of-data reply or the IMAP APPEND completion gives "Operation timed out" instead of curl's "server response timeout"

- **Severity:** Low · **Confidence:** Confirmed (Windows ×2, Linux ×1) · **Area:** SMTP, IMAP
- **Mock:** variants B (SMTP: no reply after the end-of-data `.`) and D (IMAP: APPEND literal read, completion never sent) of STD-439.
- **Repro:** `curl -sS -m 3 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h -w "[%{exitcode} %{response_code}]\n"`; `curl -sS -m 3 -T mail.txt imap://u:p@127.0.0.1:<p>/INBOX -w "[%{exitcode}]\n"`.
- **Expected (System32 curl 8.23.0; WSL 8.18 the same):** `curl: (28) server response timeout`, `[28 354]` (SMTP) and `[28]` (IMAP).
- **Actual:** `curl: (28) Operation timed out after 300x milliseconds with 0 bytes received`, `[28 000]` (SMTP) and `[28]` (IMAP). A stall before the transfer (RCPT, SELECT) correctly prints `Operation timed out after …` in both.
- **Likely location:** the done-phase reply read in `SmtpMailTransaction.cs` and `ImapAppend.cs` (`ReadResponseAsync(acceptsContinuation: false)` after `SendMessageAsync`).
- **Acceptance check:** both repros print `curl: (28) server response timeout`; SMTP prints `[28 354]`.

### STD-469: SMTP `%{response_code}` becomes 000 when the transfer ends in a timeout or on a NUL byte in the EHLO reply; curl keeps the last reply code

- **Severity:** Low · **Confidence:** Confirmed (Windows ×2 per case, Linux ×1) · **Area:** SMTP write-out (includes the remainder of STD-414)
- **Mock:** the SMTP mock of STD-439, stopping at EHLO, MAIL, RCPT or end-of-data; and a variant whose EHLO reply is `250-mo\0ck`.
- **Repro:** `curl -sS -m 2 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h -w "[%{exitcode} %{response_code}]\n"`
- **Expected (System32 curl 8.23.0):** stall at EHLO `[28 220]`, MAIL `[28 250]`, RCPT `[28 250]`, end-of-data `[28 354]`; NUL in EHLO `[8 220]`.
- **Actual:** `[28 000]` in every stall case; NUL in EHLO `[8 000]`.
- **Likely location:** the timeout/cancellation path that builds the failure report in `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSession.cs` / `SmtpMailTransaction.cs`, and the `SmtpNulByteInReplyException` path: carry `channel.LastReplyCode` as the RecvError path at `SmtpSession.cs:99` does.
- **Acceptance check:** the four stalls print `[28 220]`, `[28 250]`, `[28 250]`, `[28 354]`; NUL in EHLO prints `[8 220]`.

### STD-470: an SMTP NTLM login that fails with exit 94 reports `%{response_code}` 000; curl reports 334

- **Severity:** Low · **Confidence:** Confirmed (Windows ×2) · **Area:** SMTP SASL NTLM · **Platform:** Windows
- **Server:** `curlreview/exim:1` (Exim 4.98.2), port 25 mapped to `<p>`. Its NTLM type-2 message has no target info, so Windows SSPI refuses it and both clients exit 94.
- **Repro:** `curl -sS -u test:test --login-options AUTH=NTLM --mail-from test@test.local --mail-rcpt test@test.local -T mail.txt smtp://127.0.0.1:<p>/c.test -w "[%{exitcode} %{response_code}]\n"`
- **Expected (the NTLM reference, Git for Windows curl 8.22.0):** `curl: (94) An authentication function returned an error`, `[94 334]`.
- **Actual:** the same message, `[94 000]`; with `-v` the port also prints an extra `* An authentication function returned an error` line.
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSaslAuthentication.cs`: the 94 path does not attach `lastReplyCode` (the 67 path does).
- **Acceptance check:** the repro prints `[94 334]`, with no extra `-v` line. Linux NTLM against Exim and Cyrus still exits 0, as WSL curl does.

### STD-374 (NOT FIXED): Linux file options accept a dangling symlink or a symlink loop; curl refuses it as "does not exist" with exit 2

- **Severity:** Low · **Confidence:** Confirmed · **Area:** command line, file options · **Platform:** Linux
- **Repro:** `ln -s /nonexistent dangle.pem; curl --cacert dangle.pem https://127.0.0.1:1/ -w "[%{exitcode}]\n"`. Also `--crlfile`, `--proxy-cacert`, `--proxy-crlfile`, `--knownhosts`, `--netrc-file`, and `--netrc-optional --netrc-file dangle.pem`. Symlink loop: `ln -s l1 l2; ln -s l2 l1; curl --cacert l1 https://127.0.0.1:1/` (also `--crlfile l1`).
- **Expected (curl 8.18 and 8.23.0):** exit 2, `curl: The file 'dangle.pem' provided to --cacert does not exist` (`'l1'` for the loop).
- **Actual:** exit 7 (connect failure against the closed port) for the five TLS/SSH options and the loop; `--netrc-file` gives `curl: (26) .netrc error: no such file`.
- **Root cause found:** `Hosts/Curl/Curl.Console/CurlCommandRunner.CommandLineParsing.cs`, line 25, passes `Path.Exists` to `CommandLineParser.Parse`. The new link-following check (`PathExistsOnDisk` → `PathExistsFollowingLinks`, `CommandLineParser.cs` lines 786–823) is used only by the `Parse(arguments)` overload, which the binary never calls; `Path.Exists` is true for a broken link on Unix.
- **Likely location / fix:** pass `CommandLineParser`'s link-following check from the console runner (make `PathExistsOnDisk` public), and add an integration test that runs the console runner with a real dangling link.
- **Acceptance check:** on Linux every repro exits 2 with `The file '<name>' provided to --<option> does not exist`.

### STD-400 (PARTLY FIXED): Linux `%{ssl_verify_result}` is 0 when the server ends the handshake with an alert before verification; curl reports 1

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS write-out · **Platform:** Linux
- **Fixed part:** a junk, empty, directory or DER `--cacert` now gives 1.
- **Repro:** (a) `openssl s_server -accept 22501 -www -quiet -cert leaf.pem -key leaf.key` (RSA leaf); `curl -sS -o /dev/null --cacert ca.pem --sigalgs ecdsa_secp256r1_sha256 https://localhost:22501/ -w 'vr=%{ssl_verify_result}\n'`. (b) `openssl s_server … -status_file /dev/null`; `curl -sS -o /dev/null --cacert ca.pem --cert-status https://localhost:<p>/ -w 'vr=%{ssl_verify_result}\n'` (exit 35, `tlsv1 alert internal error`).
- **Expected (curl 8.18 and 8.23.0):** `vr=1` in both.
- **Actual:** `vr=0` in both. When the client fails locally before sending (`--tls13-ciphers` with no usable cipher), the port gives 1; when the server sends an alert it gives 0. (A `--ciphers` mismatch gives 1 without `-v` and 0 with `-v`; that part is STD-434.)
- **Likely location:** the OpenSSL-dialect TLS path in `Transfer/Networking/Curl.Networking.UnitLibrary/` that sets the verify result: record 1 (X509_V_ERR_UNSPECIFIED) whenever the handshake ends before the certificate was verified.
- **Acceptance check:** both repros print `vr=1`.

### STD-401 (PARTLY FIXED): Linux `-v` TLS trace on a verification failure and after a post-handshake `certificate_required` alert still differs from curl

- **Severity:** Low · **Confidence:** Confirmed (curl 8.23.0, 2 runs) · **Area:** TLS verbose output · **Platform:** Linux
- **Fixed part:** TLS 1.2 client certificate required and none sent; ALPN and trust-anchor order; TLS 1.3 client certificate CERT verify/Finished; no extra TLS 1.2 IN change-cipher line; close notify; `TLS alert, unknown (628)`.
- **Repro:** `openssl s_server -accept 22501 -www -quiet -cert leaf.pem -key leaf.key`; `curl -v -s -o /dev/null https://localhost:22501/` with a wrong CA (`--cacert other-ca.pem`), and also: a CRL-revoked leaf with `--crlfile`, a host-name mismatch (a certificate that does not name `localhost`), a `--pinnedpubkey sha256//AAAA…` mismatch, `--cert-status` with no staple. Second: a TLS 1.3 server that requests a client certificate after the handshake (post-handshake authentication) when no `--cert` is given (exit 56).
- **Expected (curl 8.23.0):** on the failures, `(IN) CERT verify (15)`, `(IN) Finished (20)`, `(OUT) Change cipher spec (1)` and `(OUT) Finished (20)` lines; `* SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)` (or `certificate revoked (23)`); `* SSL: no alternative certificate subject name matches target hostname 'localhost'` for the mismatch; no `SSL connection using …` line. After the post-handshake alert: `* OpenSSL SSL_read: OpenSSL/x: error:0A00045C:SSL routines::tlsv13 alert certificate required, errno 0`.
- **Actual:** the port prints `SSL connection using TLSv1.3 / TLS_AES_256_GCM_SHA384 / [blank] / UNDEF`, omits the four handshake lines and the two verify lines (it prints `* OpenSSL verify result: 14` or `17` instead), and omits the `SSL_read` line after the alert.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslHandshakeText.cs`, `OpenSslMessageText.cs`, and the failure echo described in STD-451.
- **Acceptance check:** each repro's `-v` stderr equals curl 8.23.0's, ignoring ports.

### STD-421 (PARTLY FIXED): HTTP/3 malformed response field after a valid `:status 200`: `%{http_code}` is 000; curl reports 200

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** HTTP/3
- **Fixed part:** all malformed fields (transfer-encoding, uppercase, connection, keep-alive, upgrade, proxy-connection, missing or non-numeric `:status`) now exit 56 with `ngtcp2_conn_writev_stream returned error: ERR_CLOSING` and no body.
- **Server:** an aioquic 1.9.3 HTTP/3 mock whose `/hdrs?h=name:value` adds that field after `:status 200`.
- **Repro:** `curl -sSk -m 10 --http3-only "https://127.0.0.1:<p>/hdrs?h=connection:close" -o NUL -w "[%{http_code} %{exitcode}]\n"`; also `h=X-Upper:1` and `h=transfer-encoding:chunked`.
- **Expected (curl 8.23.0 and winget 8.18):** `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_CLOSING`, `[200 56]`.
- **Actual:** the same message, `[000 56]`. The port's HTTP/2 path already reports 200 here.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http3StreamConnection.cs`, `ReceiveHeaders`: it throws `RejectMalformedFields` before recording `:status`; record a valid status first.
- **Acceptance check:** each repro prints `[200 56]`; with a missing or non-numeric `:status` it stays `[000 56]`.

---

## Part B — .NET extended protocols and extension options

Part B is judged against the port's own documentation (`curl --extended-help`, `Documentation/`, ADRs), its specs, and consistency with how the port handles original protocols. It is never compared with C curl.

### EXT-201: `--connect-to` sends the OAuth2 client secret over plain http to a non-loopback host, bypassing the loopback-only exception

- **Severity:** Medium · **Confidence:** Confirmed (Windows ×2, Linux ×2; re-verified by the orchestrator) · **Area:** `--oauth2-client-credentials`, `--oauth2-device`, `--oauth2-client-secret`
- **Security:** leaks credentials — the client secret goes in clear text to a host that is not loopback.
- **Setup:** a TCP listener on a non-loopback address of the machine (a LAN or WSL adapter IP, `<IP>`), port 27030, that prints what it receives:
  `python3 -c "import socket;s=socket.socket();s.bind(('0.0.0.0',27030));s.listen(1);c,a=s.accept();print(c.recv(4000).decode())"`
- **Repro:** `curl -sS --connect-to 127.0.0.9:27098:<IP>:27030 --oauth2-client-credentials http://127.0.0.9:27098/token --oauth2-client-id offhost --oauth2-client-secret OFFHOSTSECRET http://127.0.0.1:27012/echo`
- **Expected:** ADR-1563 allows plain `http` with a secret only for a loopback IP literal because "such a request never leaves the machine", and refuses `localhost` because "`--resolve` or the resolver can send it anywhere". `--connect-to` sends it elsewhere in the same way. The command should exit 2 with `--oauth2-client-credentials needs an https URL when a client secret is sent, …` (as `http://<IP>:27030/token` and `http://localhost:…/token` already do), or the exception should require that the connection really goes to loopback.
- **Actual:** the listener on `<IP>` receives `POST /token HTTP/1.1`, `Host: 127.0.0.9:27098`, `Authorization: Basic b2ZmaG9zdDpPRkZIT1NUU0VDUkVU` (`offhost:OFFHOSTSECRET`) and `grant_type=client_credentials`. The transfer fails only because the listener sends no valid token; against a real server it would succeed.
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2Configuration.cs`, `IsLoopbackAddressLiteral(endpoint)` (around line 102): it checks only the URL host. Also refuse when a `--connect-to` entry (or `--resolve` entry) matches the endpoint's host and port and its target is not a loopback literal.
- **Acceptance check:** the repro exits 2 with the "needs an https URL" message and the listener receives nothing; `--oauth2-client-credentials http://127.0.0.1:<p>/token` without `--connect-to` still works.

### EXT-202: the OAuth2 token and device requests and the `--otel-endpoint` export ignore `-x`, `HTTPS_PROXY` and `ALL_PROXY` and connect directly

- **Severity:** Medium · **Confidence:** Confirmed (Windows ×3, Linux ×3) · **Area:** `--oauth2-*`, `--otel-endpoint`
- **Security:** weakens security / silent wrong operation — traffic (including the client secret and telemetry) bypasses the proxy the user selected; behind a proxy-only network the token fetch fails and the export is silently lost.
- **Setup:** a plain-HTTP server on `127.0.0.1:27012` that logs each request line, used as the proxy.
- **Repro:**
  1. `curl -sS -x http://127.0.0.1:27012 --otel-endpoint http://otel.example:27096/v1/traces http://example.invalid/k4 -o o.txt`
  2. `curl -sS -x http://127.0.0.1:27012 --oauth2-client-credentials https://tok.example/token --oauth2-client-id pxn --oauth2-client-secret S http://example.invalid/echo`
  3. Control: `curl -sS -x http://127.0.0.1:27012 http://127.0.0.9:27096/loopcheck` is proxied (the proxy logs `GET http://127.0.0.9:27096/loopcheck`).
- **Expected:** ADR-1134 says the OTel export goes "through curl's own connector … through the proxy curl's options give": the proxy should log `POST http://otel.example:27096/v1/traces`. For OAuth2, ADR-1546 says no extended feature connects directly when a proxy is selected (storage schemes honour it per ADR-1297): the proxy should receive `CONNECT tok.example:443`.
- **Actual:** step 1: the proxy logs only `GET http://example.invalid/k4`; the export is attempted directly, fails silently, exit 0. Step 2: `curl: (6) Could not connect to tok.example: Could not resolve host: tok.example`, and the proxy receives nothing. With a reachable token endpoint (`https://127.0.0.1:27011/token`), the POST goes straight to it under both `-x` and `HTTPS_PROXY`.
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Http/OAuth2HttpClient.cs` and `Extended/Features/OpenTelemetry/Curl.Extension.OpenTelemetry.UnitLibrary/Otlp/OtlpHttpExporter.cs`: their `ConnectTarget` carries no proxy.
- **Acceptance check:** step 1's proxy logs `POST http://otel.example:27096/v1/traces`; step 2's proxy logs `CONNECT tok.example:443`; `--noproxy '*'` restores the direct connection.

### EXT-203: stomp sends messages non-persistent, so a SEND that exited 0 is lost when the broker restarts

- **Severity:** Medium · **Confidence:** Confirmed (2 restarts; RabbitMQ and Artemis; Windows and Linux) · **Area:** `stomp`, `stomps`
- **Impact:** data loss after a reported success.
- **Setup:** `rabbitmq:4.4.0-alpine` with `enabled_plugins` = `[rabbitmq_stomp,rabbitmq_amqp1_0].`, STOMP 61613 published on `127.0.0.1:28613`, AMQP 5672 on `127.0.0.1:28672`. `apache/activemq-artemis:2.44.0-alpine` with `ARTEMIS_USER=au ARTEMIS_PASSWORD=apw ANONYMOUS_LOGIN=false`, STOMP on `127.0.0.1:28562`, and `artemis queue create --name sq --address sq --anycast --durable --auto-create-address --user au --password apw --silent`.
- **Repro:**
  1. `curl -sS -u guest:guest stomp://127.0.0.1:28613/queue/sp -d st1 -w "[%{exitcode}]\n"` → `[0]`
  2. `curl -sS -u au:apw stomp://127.0.0.1:28562/sq -d s1 -w "[%{exitcode}]\n"` → `[0]`
  3. For comparison: `curl -sS -u guest:guest "amqp://127.0.0.1:28672/%2F/dq" -d keep1`
  4. `rabbitmqctl list_queues name messages messages_persistent` → `sp … 0` persistent, `dq` all persistent; Artemis `queue stat` → `sq` has the message.
  5. `docker restart` both brokers and list again.
- **Expected:** the port made amqp (delivery-mode 2) and amqp1 (`durable=true`) durable "so a message the broker accepted survives its restart" (ADR-1580). stomp now waits for the broker's RECEIPT, so a SEND that exits 0 should be just as durable: send the STOMP header `persistent:true`, which RabbitMQ and Artemis honour.
- **Actual:** after the restart RabbitMQ shows `sp 0 0` and Artemis `sq` 0; the amqp/amqp1 messages in the same brokers survive. `-H "persistent: true"` does not help: only `host` is passed through. `StompClientFlow.SendFrame` builds only `destination`, `content-length`, `content-type` and `receipt`.
- **Likely location:** `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompClientFlow.cs`, `SendFrame` (around line 58).
- **Acceptance check:** after the repro, `rabbitmqctl list_queues name messages_persistent` shows `sp 1`; after `docker restart`, `curl -u guest:guest "amqp://127.0.0.1:28672/%2F/sp"` prints `st1`; Artemis still shows `sq` with 1 message after a restart.

### EXT-204: amqp and amqp1 receive acknowledge the message before writing it, so a failed write (exit 23) loses the message

- **Severity:** Medium · **Confidence:** Confirmed (Windows, Linux; RabbitMQ and Artemis) · **Area:** `amqp`/`amqps` (basic.get), `amqp1`/`amqp1s` (receive)
- **Impact:** data loss — the error is reported, but the message is gone from the queue.
- **Setup:** RabbitMQ as in EXT-203 (AMQP on `127.0.0.1:28672`); Artemis AMQP 5672 on `127.0.0.1:28561` with a durable anycast queue `q1`.
- **Repro (Windows):**
  1. `curl -sS -u guest:guest "amqp://127.0.0.1:28672/%2F/wq" -d precious1` and `curl -sS -u guest:guest "amqp1://127.0.0.1:28672/%2Fqueues%2Fwq" -d precious2` → `list_queues` shows `wq 2`.
  2. `curl -sS -u guest:guest "amqp://127.0.0.1:28672/%2F/wq" -o nodir/sub/f.txt` → `curl: (23) client returned ERROR on write of 9 bytes`; `wq` drops to 1.
  3. `curl -sS -u guest:guest "amqp1://127.0.0.1:28672/%2Fqueues%2Fwq" -o nodir/sub/f.txt` → exit 23; `wq` drops to 0.
- **Repro (Linux):** the same with `> /dev/full` (`curl: Failed writing body`, exit 23) and `-o /nonexistent/x`. On Artemis, `amqp1://127.0.0.1:28561/q1 -o /nonexistent/x` exits 23 and the queue's acknowledged count rises by 1.
- **Expected:** `--extended-help` says these protocols get or receive "one message" and write its body; a transfer that fails to write must not consume it. AMQP 0-9-1: `basic.get` with `no-ack=false`, `basic.ack` after the write, `basic.reject requeue=true` on failure. AMQP 1.0: settle `accepted` after the write, `released`/`modified` on failure. The publish side already works this way (confirm mode, ADR-1568).
- **Actual:** `Amqp0ClientFlow.GetAsync` sends `new Amqp0BasicGet(queue, NoAck: true)`; `Amqp1ClientFlow` settles the delivery `accepted` and then writes its body.
- **Likely location:** `Extended/Protocols/Amqp0/Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientFlow.cs` (`GetAsync`, around line 165); `Extended/Protocols/Amqp1/Curl.Extended.Protocol.Amqp1.UnitLibrary/Client/Amqp1ClientFlow.cs` (receive path).
- **Acceptance check:** after steps 2 and 3, `rabbitmqctl list_queues name messages` still shows `wq 2`; then `curl -u guest:guest "amqp://127.0.0.1:28672/%2F/wq"` prints `precious1`, exits 0, and leaves `wq 1`.

### EXT-205: `--log-file` writes credential query values in the redirect lines

- **Severity:** Low · **Confidence:** Confirmed (Windows ×2, Linux ×1) · **Area:** `--log-level`, `--log-file`
- **Security:** leaks credentials to the log file.
- **Repro:** any server that answers `/redir?to=X` with `302`, `Location: X`:
  `curl -sS --log-level verbose --log-file L7.log -L "http://127.0.0.1:27012/redir?to=/k9%3Faccess_token%3DREL_AT_SECRET" -o o.bin`, then `grep SECRET L7.log`.
- **Expected:** ADR-0222 decision 7: a credential is never logged. The request line already leaves out the query (`[http] GET /k1 sent` for `/k1?access_token=…`), and ADR-1595 redacts `access_token`, `client_secret`, `api_key` and similar in `url.full`. The redirect lines should redact them too (or leave out the query).
- **Actual:** `[verbose] [http] header received Location: /k9?access_token=REL_AT_SECRET` and `[info] [redirect] following 302 to https://127.0.0.1:27011/k9?access_token=REL_AT_SECRET, method kept`; a `token=REDIRQSECRET` value is shown too. User info is redacted (`https://REDACTED:REDACTED@…`).
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/RedirectDiagnosticLog.cs` and the `Location` value in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpExchangeLog.cs`; reuse `OtlpHttpClientSpan.CredentialQueryKeys`.
- **Acceptance check:** `grep SECRET L7.log` prints nothing, and both lines show `access_token=REDACTED`.

### EXT-206: Linux `--har` files and `--record` exchanges are created world-readable (644/755) and hold cookie and API-key values

- **Severity:** Low · **Confidence:** Confirmed (Linux ×2) · **Area:** `--har`, `--record`
- **Security:** leaks credentials to other local users.
- **Repro (umask 022; a server whose `/setcookie` answers `Set-Cookie: sess=SETCOOKIESECRET` and `X-Session-Token: RESPTOKENSECRET`):**
  - `curl -sS --har h.har -H "X-Api-Key: HARAPIKEY" -b sid=HARCOOKIE http://127.0.0.1:27022/setcookie -o o.txt`
  - `curl -sS --record rec1 -H "X-Api-Key: RECAPIKEY" http://127.0.0.1:27022/setcookie -o o.txt`
  - `stat -c "%a %n" h.har rec1 rec1/*`
- **Expected:** consistent with `--log-file` (0600, ADR-1595 decision 4), the OAuth2 token cache (0600, ADR-1034) and `--cache-dir` (0700/0600, ADR-1594, "so the request lines it holds are unreadable to other local users"): `h.har` 600, `rec1` 700, each `*.exchange` 600.
- **Actual:** `644 h.har`, `755 rec1`, `644 rec1/<sha>.exchange`. `h.har` contains `HARAPIKEY`, `HARCOOKIE`, `SETCOOKIESECRET` and `RESPTOKENSECRET`; the exchange contains `SETCOOKIESECRET` and `RESPTOKENSECRET`.
- **Likely location:** `Extended/Features/Har/Curl.Extension.Har.UnitLibrary/HarTransferHook.cs` (or `HarDocument.cs`) and `Extended/Features/RecordReplay/Curl.Extension.RecordReplay.UnitLibrary/ExchangeDirectory.cs`: use `UnixCreateMode` 0600/0700 as `RunDiagnosticLog.LogFileCreateMode` and `CacheDirectory` do.
- **Acceptance check:** the stat shows `600 h.har`, `700 rec1` and `600` for each exchange; Windows is unchanged.

### EXT-207: the OTel span's `url.full` keeps `key=`, `token=`, `code=`, `secret=` and `Access-Token=` query values

- **Severity:** Low · **Confidence:** Confirmed (Windows; same code path as the redaction confirmed on Linux) · **Area:** `--otel-endpoint`
- **Security:** leaks credentials to the telemetry collector.
- **Repro:** with a plain-HTTP OTLP sink on `127.0.0.1:27012` and an HTTPS server on `127.0.0.1:27011` trusted through `ca.pem`:
  `curl -sS --cacert ca.pem --otel-endpoint http://127.0.0.1:27012/v1/traces "https://127.0.0.1:27011/k1?ACCESS_TOKEN=U&Access-Token=D&code=C&key=K&token=T&secret=S"`
- **Expected:** ADR-1595 decision 3 redacts OAuth and API-key query values. Google APIs take their API key as `key=`, OAuth authorization codes arrive as `code=`, many APIs use `token=` or `secret=`: these should be `REDACTED` too, and the match should be case- and separator-insensitive.
- **Actual:** `url.full` = `…?ACCESS_TOKEN=REDACTED&Access-Token=D&code=C&key=K&token=T&secret=S`.
- **Likely location:** `Extended/Features/OpenTelemetry/Curl.Extension.OpenTelemetry.UnitLibrary/Otlp/OtlpHttpClientSpan.cs`, `CredentialQueryKeys`.
- **Acceptance check:** the span's `url.full` shows `code`, `key`, `token`, `secret` and `Access-Token` as `REDACTED`.

### EXT-208: the plugin protocol fetches an OAuth2 token before refusing it, and the refusal names an option the user did not give

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** plugin protocol (`curl-proto-<scheme>`) with `--oauth2-client-credentials`, `--oauth2-device` or `--oauth2-pkce`
- **Setup:** a helper `curl-proto-r7ok` on `PATH` (Windows: a `.cmd` running a Python script; Linux: an sh wrapper) that answers `capabilities` with `get`, `put` and an empty line, then `ok` and a body; an HTTPS token server at `https://127.0.0.1:27011/token`, trusted through `--cacert ca.pem`, that logs requests.
- **Repro:** `curl -sS --cacert ca.pem --oauth2-client-credentials https://127.0.0.1:27011/token --oauth2-client-id c --oauth2-client-secret OCS r7ok://host/p -w "[%{exitcode}]"`
- **Expected:** ADR-1552 (EXT-199 addendum) refuses before the helper starts and names the option the user gave: exit 4 naming `--oauth2-client-credentials`, before any network request.
- **Actual:** the token server logs `POST /token` with `Authorization: Basic YzpPQ1M=` (the secret is sent and a token issued for nothing); then `curl: (4) r7ok:// cannot take -H "Authorization: ...": a curl-proto helper cannot be handed an authorization`. The user gave no `-H`.
- **Likely location:** `Extended/Protocols/Plugin/Curl.Extended.Protocol.Plugin.UnitLibrary/HelperProtocolHandler.cs`, `BearerRefusal`: it only sees the Authorization header the OAuth2 hook already added; check the `--oauth2-*` flow options themselves.
- **Acceptance check:** exit 4, a message naming `--oauth2-client-credentials`, and no `POST /token` at the server.

### EXT-209: the plugin protocol silently drops other credential headers and cookies

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** plugin protocol
- **Impact:** silent wrong operation — credentials are dropped with exit 0.
- **Setup:** the helper of EXT-208.
- **Repro:** each exits 0 and the helper receives only `get r7ok://host/p`: `curl -sS -H "X-Api-Key: K" r7ok://host/p -w "[%{exitcode}]"`; `curl -sS -H "Proxy-Authorization: Basic X" r7ok://host/p`; `curl -sS -b s=1 r7ok://host/p`.
- **Expected:** ADR-1552 and its EXT-199 addendum refuse what the helper "cannot be handed", so nothing the user asked for is dropped; ADR-1571 treats every request header not on its known-safe list as a possible credential and says a session cookie "authenticates as a key does". Any `-H` header off that list, and `-b`, should exit 4 as `Authorization` does.
- **Actual:** exit 0 with the helper's body; the headers and cookie are dropped.
- **Likely location:** `HelperProtocolHandler.cs` (`BearerRefusal`, `OptionRefusal`).
- **Acceptance check:** each repro exits 4 with a message naming the header or `-b`; `-H "Accept: x"` still runs.

### EXT-210: `--cache-dir` serves one `-b` session's `private` response to another `-b` session and to anonymous requests, while `-H "Cookie: …"` is keyed

- **Severity:** Low · **Confidence:** Confirmed (Windows ×2, Linux ×2) · **Area:** `--cache-dir` with `-b`
- **Impact:** silent wrong operation; another session's response is served. Only when the server sends no `Vary: Cookie` (with it, each session got its own response).
- **Setup:** an HTTPS server, trusted through `ca.pem`, whose `/cache/private` answers `Cache-Control: private, max-age=600`, `ETag: "c1"`, no `Vary`.
- **Repro:**
  1. `curl -sS --cacert ca.pem --cache-dir cd2 -b s=1 https://127.0.0.1:27011/cache/private -o o1`
  2. the same with `-b s=2`
  3. the same with no `-b`
  4. contrast: `-H "Cookie: s=1"` then `-H "Cookie: s=2"` on `/cache/p2`
  5. cookie jars: `-b jar1.txt` then `-b jar2.txt`
- **Expected:** ADR-1571 says "a session cookie authenticates as a key does" and keys a `-H` `Cookie`; ADR-1541 reuses a response stored with credentials only for the same credentials. A `-b name=value` string is the same `Cookie` header chosen for this request. Steps 2 and 3 (and the jar2 run) should each reach the origin.
- **Actual:** steps 2 and 3 and the jar2 run are answered from the cache (0 origin hits; the origin only ever saw `Cookie: s=1`). The `-H` variant reaches the origin twice. (ADR-1541 excludes cookie-engine cookies; this finding is the inconsistency with ADR-1571 and the cross-session reuse.)
- **Likely location:** `Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/CacheableRequest.cs`, `CredentialMaterialOf`: add the `-b` string cookies and the jar cookies that match the request.
- **Acceptance check:** steps 1–3 give 3 origin hits; repeating step 1 gives 0.

### EXT-211: an xmpp message to a domain the server cannot reach exits 0; the server's bounce arrives after the port has closed

- **Severity:** Low · **Confidence:** Confirmed (3 runs, Windows and Linux) · **Area:** `xmpp`, `xmpps`
- **Impact:** silent wrong operation (message lost, exit 0).
- **Setup:** `prosodyim/prosody:13.0` with `PROSODY_VIRTUAL_HOSTS=localhost`, `c2s_direct_tls_ports = { 5223 }` at the top of `prosody.cfg.lua`, a localhost certificate at `/etc/prosody/certs/localhost.{crt,key}`, 5222 published on `127.0.0.1:28222`, and `prosodyctl register alice localhost apw`.
- **Repro:** `curl -sS --cacert ca.pem -u alice:apw xmpp://localhost:28222/x@unreachable.invalid -d lost2 -w "[%{exitcode}]\n"`
- **Expected:** the port already fails a message the server refuses while the stream is open (`nosuch@localhost` → `curl: (8) XMPP stanza error: service-unavailable`; `a@b@c` → `jid-malformed`). For consistency, a message the server cannot route should also fail — wait a bounded time for a `<message type='error'>` before closing, or use an XEP-0184 receipt or an `<iq>` round trip — or the help should state that remote delivery is not confirmed.
- **Actual:** `[0]` after about 0.4 s. The Prosody log then shows `Sending error replies for 1 queued stanzas because of failed outgoing connection to unreachable.invalid` after the port disconnected.
- **Likely location:** `Extended/Protocols/Xmpp/Curl.Extended.Protocol.Xmpp.UnitLibrary/Client/XmppClientFlow.cs`, `RunAsync` (sends the message, then `StreamClose` and `DrainUntilClosedAsync` at once).
- **Acceptance check:** the repro exits non-zero naming `remote-server-not-found` (or `--extended-help` documents that remote delivery is not confirmed); `xmpp://localhost:28222/bob@localhost -d hi` still exits 0.

### EXT-212: webtransport fails a `--pinnedpubkey` mismatch with exit 60; every other TLS variant gives 90

- **Severity:** Low · **Confidence:** Confirmed (Windows against two servers, Linux once) · **Area:** `webtransport`
- **Setup:** `martenseemann/webtransport-go-interop:v0.14.0` run with `--entrypoint sh … -c 'mkdir -p /logs /downloads && cd /webtransport-go && exec ./server'`, `TESTCASE=transfer PROTOCOLS=p1`, `/certs/cert.pem` and `priv.key` (a localhost/127.0.0.1 certificate from a test CA), `/www/ep1/hello.txt`, UDP 443 published on `127.0.0.1:28443`.
- **Repro:** `curl -sS --cacert ca.pem --pinnedpubkey "sha256//AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=" webtransport://127.0.0.1:28443/ep1 -d "GET hello.txt" -w "[%{exitcode}]\n"` (Windows also `--ssl-no-revoke`: the test CA has no CRL).
- **Expected:** exit 90, `SSL: public key does not match pinned public key`, as for mqtt5s, stomps, amqps, amqp1s, natss, xmpps, smbs, grpcs, kafkas, signalrs, socketios, mcps and coaps (all checked).
- **Actual:** `curl: (60) SSL: public key does not match pinned public key`, then the certificate-help paragraph, `[60]`. The correct pin gives exit 0.
- **Likely location:** `Extended/Protocols/WebTransport/Curl.Extended.Protocol.WebTransport.UnitLibrary/Session/TlsProviderCertificateVerifier.cs` (the pin verdict maps to PeerFailedVerification). The same class under `Extended/Features/EncryptedDns/…/DnsOverQuic/` probably has the same problem (not tested).
- **Acceptance check:** the repro prints `curl: (90) SSL: public key does not match pinned public key` and `[90]` on Windows and Linux.

### EXT-213: `%{response_code}` is always 000 for coap, though `-i` and `-f` use the CoAP response code

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** `coap`/`coaps` write-out
- **Setup:** `curlreview/coap:1`, UDP 5683 published on `127.0.0.1:28683`.
- **Repro:** `curl -sS -i coap://127.0.0.1:28683/smoke -w "[%{exitcode} %{response_code}]\n"` (resource missing); `curl -sS -f coap://127.0.0.1:28683/smoke -w "[%{exitcode} %{response_code}]\n"`; `curl -sS coap://127.0.0.1:28683/ -o /dev/null -w "%{response_code}"`.
- **Expected:** `Documentation/Conformance/Extended/Coap.md` (Coap:RFC7252-5.9-1) treats a 4.xx or 5.xx "as it does an HTTP error status", and `-f` already says `returned error: 4.04`. `%{response_code}` should carry the code (class × 100 + detail: 404, 205, 201), as HTTP and RTSP fill it.
- **Actual:** `CoAP/1.0 4.04 … Not Found[0 000]`; `curl: (22) The requested URL returned error: 4.04[22 000]`; 2.05 and 2.01 also give `000`.
- **Likely location:** `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Client/CoapProtocolHandler.cs`, `WriteResponseCodeAsync` (around line 238): the code is written for `-i` but not reported to the transfer info.
- **Acceptance check:** the first repro prints `[0 404]`, the `-f` repro `[22 404]`, the GET of `/` prints `205`.

### EXT-214: `--http-file` adds `Content-Type: application/x-www-form-urlencoded` to a request body that declares no Content-Type

- **Severity:** Low · **Confidence:** Confirmed (Windows) · **Area:** `--http-file`
- **Repro:** a `.http` file `t.http` with the lines `### third`, `PUT http://127.0.0.1:27012/echo/three HTTP/1.1`, `X-A: 1`, a blank line, `line1`, `line2`; any echo server on 27012; `curl -sS --http-file t.http`.
- **Expected:** the REST Client contract is to send the request as written; no `Content-Type` that the file does not give.
- **Actual:** the server receives `Content-Type: application/x-www-form-urlencoded`.
- **Likely location:** the `--http-file` expansion (ADR-1073) that maps the body to `-d`: use `--data-binary` with `-H "Content-Type:"` when the file gives no Content-Type.
- **Acceptance check:** the echo shows no `Content-Type` for that request; requests that declare one keep it.

### EXT-197 (PARTLY FIXED): Windows `webtransport://` to an IP literal with a closed UDP port exits 56 "Connection was reset"; Linux, dns and coap exit 7

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `webtransport` · **Platform:** Windows
- **Fixed part:** `dns://localhost:28053/a.example.test` and `webtransport://localhost` now move to the next address; a closed UDP port exits 7 for dns on both platforms and for webtransport on Linux.
- **Repro:** `curl -sS -m 5 webtransport://127.0.0.1:<closed UDP port>/x -d hi -w "[%{exitcode}]\n"`
- **Expected:** consistent with the port's coap and dns on Windows and with webtransport on Linux: `curl: (7) …` connect failure, `[7]`.
- **Actual:** `curl: (56) Recv failure: Connection was reset`, `[56]`.
- **Likely location (not confirmed in the source):** the webtransport QUIC connect path (`Extended/Protocols/WebTransport/…`): map the Windows ICMP port-unreachable (`WSAECONNRESET` on a UDP socket) during the handshake to a connect failure, as coap does.
- **Acceptance check:** the repro prints `[7]` on Windows.

### EXT-198 (PARTLY FIXED): `%{size_upload}` after a refused publish still depends on `-d` vs `-T` for mqtt5, stomp, redis and kafka

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** write-out, messaging extended protocols
- **Fixed part:** nats, amqp and amqp1 (`-d` `up=6`, `-T` `up=7` for the same 6-byte body plus the file's newline).
- **Repro (brokers as in TestServers.md; `t.txt` holds `hello1\n`):**
  - mqtt5 with an ACL that refuses topic `ro/a`: `curl -sS -d hello1 mqtt5://127.0.0.1:<p>/ro/a -w "[%{exitcode} up=%{size_upload}]\n"` vs `-T t.txt`
  - stomp, queue with no receipt: `[28 up=0]` vs `[28 up=7]`
  - redis with an ACL user lacking the command (NOPERM): `[8 up=0]` vs `[8 up=7]`
  - kafka with a record over `max.message.bytes`: `[8 up=0]` vs `[8 up=2097152]`
- **Expected:** the same `size_upload` for the same body whichever way it is given, as nats, amqp and amqp1 now do (the bytes sent).
- **Actual:** mqtt5 `[8 up=0]` vs `[8 up=7]`; the others as listed. Also, an mqtt5 `-T` of 5000 bytes refused by the client before sending (over the broker's Maximum Packet Size) reports `up=5000` although nothing was sent (nats reports 0).
- **Likely location:** the publish paths of `Extended/Protocols/Mqtt5/…`, `Stomp/…`, `Redis/…` and `Kafka/…`: report the body bytes actually written, as the BL-6669 change does for nats and amqp.
- **Acceptance check:** each pair prints the same `up=` value (the bytes sent), and the client-refused mqtt5 `-T` prints `up=0`.
