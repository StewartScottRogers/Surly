# Curl Fitness Review — 2026-12-18T1524

An outside fitness review of the .NET curl port against the original C curl, run as a deep, adversarial pass.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-18 15:24 (local); testing ran 2026-12-18, 12:30–15:20 |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `ba57f4cce5eb0d6d39974906382b062e37ee0769` (merge of PR #504, 2026-12-17 22:25 -0700), 468 commits after `ff1554e` (report 2026-12-10T2143). `master` was already at `ec80f78` when the run started; the review covers `ba57f4c` because that is the commit the official `preview` release was built from. |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `ba57f4c`, equal to the cloned commit). Windows `-V`: `curl 8.24.0 (x86_64-w64-mingw32) libcurl/8.24.0 Schannel zlib/1.4 brotli/1.2.1 zstd/1.6.0 WinIDN libpsl/0.23.3 libssh2/1.11.1 WinLDAP`. |
| Target version | **curl 8.24.0** (ADR-1641, `Gap/Baselines/target.json`). It moved from 8.23.0 since the last report, and the references moved with it. |
| Primary reference (Part A) | **Official curl 8.24.0 for Windows** (`curl-8.24.0_1-win64-mingw` from curl.se: LibreSSL 4.4.1, brotli, zstd, libpsl, libssh2 1.11.1, nghttp2, ngtcp2/nghttp3, WinIDN, WinLDAP). It has no NTLM: curl 8.24.0 dropped it. |
| Secondary references | Windows' own `C:\Windows\System32\curl.exe` 8.23.0 (Schannel) for Schannel-only text, checked against 8.24.0 so an 8.23→8.24 change is never reported as a port fault. Git for Windows `curl.exe` 8.22.0 as tie-breaker only. Linux: curl 8.24.0 in `i81b4u/byo-curl:8.24.0-2026121601` (OpenSSL 4.1.1, libssh, HTTP/3, GSS-API, OpenLDAP 2.7) and `curlimages/curl:8.24.0` (OpenSSL 3.5.10, libssh2). `i81b4u/byo-curl:8.23.0-2026120101` and WSL Ubuntu curl 8.18 only to tell upstream changes apart. |
| Platforms | Windows 11 x64 (all areas). Linux x64: the Linux port under WSL Ubuntu and, where WSL could not reach a mock, inside `curlreview/debian-curl:1` (glibc) on the servers' Docker network. |
| Test servers | Real servers from the review workspace's `TestServers.md`: OpenLDAP 2.6, MIT KDC + apache-gssapi, `openssl s_server` (alpine/openssl 3.5.9), Caddy 2.11.9 (h1/h2/h3), nghttp2, gost 3.3.3, vsftpd, pyftpdlib, ProFTPD, openssh-server 10.3, dropbear, tftp-hpa, dictd, gopher, geomyidae, telnetd, live555, mosquitto 2.1.2, Dovecot 2.4.5, Cyrus, Exim, OpenSMTPD, RabbitMQ 4.4.0 (AMQP 0-9-1, AMQP 1.0, STOMP, TLS), Artemis 2.44.0, Kafka 4.4.0 (PLAIN, SCRAM-256/512, SSL), NATS 2.15.3, Redis 7.4.12, Prosody 13, Samba 4.23.8, gripmock, podinfo, libcoap, CoreDNS 1.15.0, webtransport-go, SignalR, Socket.IO and MCP images, s3proxy 4.3.0, Azurite 3.38.0, floci-gcp 0.13.0, registry 2.8.3, zsync, dufs 0.47.0. Python mocks for edge cases: malformed TLS records, raw HTTP/1.1 and CONNECT proxies, raw-frame HTTP/2, aioquic 1.9.3 HTTP/3, raw WebSocket, FTP, TFTP, RTSP, TELNET, MQTT, SMTP/IMAP/POP3, OAuth2, OTLP, SOCKS5, NTLM and `curl-proto-*` helpers. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 0 | 17 | 34 | 51 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 1 | 4 | 10 | 15 |

Part A counts include five earlier findings that are not or only partly fixed: STD-433 (Medium), STD-434, STD-442, STD-444 and STD-448 (Low). Part B counts include the remainder of EXT-205 (Low). The remainders of EXT-202, EXT-204 and STD-465 are filed under new IDs (EXT-220, EXT-217, STD-506) because they are new code paths.

About 4,300 differential and spec cases were run by 7 parallel reviewers: Windows and Linux TLS, LDAP, Kerberos and DoH (~880); HTTP/1.1, command line and proxies (~850); HTTP/2, HTTP/3 and WebSocket (~175 scripted batches); file transfer and simple protocols (~1,150); mail (~790); extension options and storage (~190); extended messaging, RPC and UDP protocols (~240). Every finding of report 2026-12-10T2143 was re-checked. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable. The orchestrator re-reproduced the High finding EXT-215 and the credential leak EXT-216 on Windows itself (details in each finding).

### Protocols

- **Original (C curl) protocols, Part A:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`, `ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss` (`ipfs`/`ipns` are rewritten into HTTP gateway requests). This is exactly curl 8.24.0's protocol list.
- **Extended (.NET-only) protocols, Part B:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`, `grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`, `natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`, `stomps`, `webtransport`, `xmpp`, `xmpps`, and the plugin protocol (any scheme served by a `curl-proto-<scheme>` helper on `PATH`). The scheme list is unchanged since the last report.
- **Part B also covers** the extension options listed by `curl --extended-help`. **New this run:** `ntlm` (`--ntlm`, `--proxy-ntlm`, `--no-proxy-ntlm`) is now an extension, because curl 8.24.0 dropped NTLM; `CURL_EXTENSIONS=0` switches it off, as it does `smb`/`smbs` (dropped in curl 8.23.0).

### Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: one High data-loss finding, one Medium client-secret leak, and two more Medium data-loss findings in Part B. Fix those and the port is fit for a public preview.** Part B has no Critical finding. Most of the last report's Part B blockers are fixed on Windows and Linux; what remains sits next to those fixes (a `--preproxy` path beside the fixed proxy check, environment proxies beside the fixed `-x` path, a flush-time write failure beside the fixed open-time one).

**Blockers — fix before any release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-216 | Medium | a remote `--preproxy` carries the OAuth2 client secret over plain http in clear text, bypassing the "plain http only when the request stays on this machine" rule (re-verified by the orchestrator) |
| EXT-220 | Low | the OAuth2 token request and the `--otel-endpoint` export pick `HTTPS_PROXY`/`http_proxy` by the main URL's scheme, so they connect directly when the user selected a proxy (rest of EXT-202) |
| EXT-205 | Low | `--log-file` still writes `key=`, `code=` and `Access-Token=` query values in the redirect lines |
| EXT-221 | Low | on Linux, `--csharp` and `--powershell` files holding `Authorization: Basic …` are created 644 |

**Before claiming ready for release — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-215 | **High:** `--resumable-upload` to a server without resumable-upload support empties the existing remote file, then exits 22 (re-verified by the orchestrator: 27 bytes → 0) |
| EXT-217 | amqp and amqp1 receive acknowledge the message before the output is flushed, so a write that fails at flush (exit 23) loses it (rest of EXT-204) |
| EXT-218 | a stomp subscribe uses `ack:auto`, so a failed write (exit 23) loses the queued message |
| EXT-220 | an `--otel-endpoint` export that should go through `http_proxy` goes direct and is dropped silently with exit 0 |

**Earlier reports, status now:**
- Report 2026-12-10T2143 (`reports/Done/`). Part B blockers: EXT-201 **FIXED** (`--connect-to`, `--resolve`, remote `-x`, `ALL_PROXY`, `http_proxy` and `--socks5-hostname` all refuse; the new `--preproxy` hole is EXT-216); EXT-202 **PARTLY FIXED** (`-x` is honoured; environment proxies are not, EXT-220); EXT-205 **PARTLY FIXED** (six of nine query names are redacted); EXT-206 **FIXED**; EXT-207 **FIXED**. "Before release" items: EXT-203 **FIXED** (stomp SENDs survive a broker restart); EXT-204 **PARTLY FIXED** (an output that cannot be opened keeps the message; a flush failure does not, EXT-217); EXT-209 **FIXED**; EXT-210 **FIXED**; EXT-211 **FIXED**. Also FIXED: EXT-197, EXT-198, EXT-208, EXT-212, EXT-213, EXT-214.
- Its Part A findings: 37 of 42 FIXED or no longer applicable under 8.24.0 (STD-468, STD-469 are fixed against 8.23.0 and superseded by 8.24.0 changes, filed as STD-514 and STD-515; STD-470 no longer applies because curl 8.24.0 dropped SMTP NTLM). STD-374, STD-400 and STD-401 (open since earlier reports) are FIXED. STD-433, STD-444 and STD-448 are **not fixed**; STD-434 and STD-442 are partly fixed; STD-465's remainder is STD-506.
- Reports 2026-12-10T1200 and earlier: their blockers stayed fixed; OAuth2, OTel, cache-dir, plugin and broker refusal paths were re-exercised without regressions.

**Strengths:**
- **Part B, security fixes hold on both platforms:** the OAuth2 plain-http secret rule now covers `--connect-to`, `--resolve` and every proxy form except `--preproxy`; `--har` files are 0600 and `--record` directories 0700 on Linux; OTel `url.full` redacts every listed query name; the plugin protocol refuses OAuth2 flows before fetching a token and refuses credential headers and cookies with exit 4; `--cache-dir` keys private responses per cookie, user and token.
- **Part B, brokers:** stomp SENDs are persistent; amqp and amqp1 keep a message when `-o` cannot be opened; xmpp reports `remote-server-not-found`; `%{size_upload}` after a refused publish is the bytes sent for mqtt5, stomp, redis and kafka; `--pinnedpubkey` gives exit 90 on every TLS variant including webtransport; coap `%{response_code}` is right.
- **Part B, features:** NTLM as an extension logs in over the same connection on Windows and Linux, and `--anyauth`/`--proxy-anyauth` never choose it. s3 (SigV4, multipart), az (Shared Key, SAS, blocks), gs, oci push and pull, `--webdav-sync` traversal refusal, `--zsync`, `--segments`, `--content-digest`, `--sse`, `--ratelimit-pace`, `--openapi`, `--client-hints` and `CURL_EXTENSIONS=0` (22 options, 8 schemes) all behaved as documented.
- **Part A:** the 8.24.0 retarget is broad and largely right: FTP `-r` exit 33, no QUIT, FTPS data-handshake `--connect-timeout`, SFTP `--ftp-create-dirs`, SCP `--crlf` exit 25, known_hosts `[name]:port` narrowing, file:// range checks, `--tls-max default`, HTTP/2 WINDOW_UPDATE sizes, WebSocket `--connect-timeout`, POP3 exit 18 and IMAP exit 8 all match curl 8.24.0. Windows TLS alert handling, malformed HTTP/1.x responses (35 forms), redirects (40 forms), alt-svc forms, cookies and `--variable` matched.

**Limits of this verdict:**
- **Platforms:** Windows x64 and Linux x64 (WSL Ubuntu and a Debian container). No macOS, no Linux arm64.
- **Real servers vs mocks in Part B:** real servers for every broker, s3, az, gs, oci, grpc, signalr, socketio, mcp, coap, webtransport, dns and smb. Mocks for OAuth2, OTLP, NTLM, the plugin helper, SOCKS and the resumable-upload negative case. Not tested: OAuth2 PKCE (needs a browser), the token-cache refresh path, `--replay` matching, NTLM against a real IIS or Samba web server, s3 `aws-chunked`, abfs/abfss against a real service, oci with token auth across a blob redirect, a tus server, `--sigstore`, `--privacy-pass`, Kafka OAUTHBEARER success and kafkas with SASL, NATS JetStream, EMQX, coaps PSK, signalrs/socketios proxy selection, mcp OAuth.
- **Not tested in Part A:** the FTP wildcard 100000-entry cap, CURL_PUSH_ERROROUT, TELNET read callbacks and RTSP `--crlf` with a body (all reachable only through libcurl, not the command line); the SMTP exit-120 case (needs an upload of `LLONG_MAX` bytes); `--proxy-negotiate`; Windows Negotiate (SSPI outside a domain); HSTS from a real HTTPS response; brotli truncation; HTTP/2 `--limit-rate`; SOCKS on Linux; Linux DoH with `--dns-servers` (the port refuses the option, as non-c-ares curl does). There is no Schannel build of curl 8.24.0, so Windows Schannel-only `-v` text was judged against 8.23.0 and 8.22.0.
- **Reference quirk:** the official curl 8.24.0 Windows build (LibreSSL) cannot download FTPS from vsftpd (exit 18 every time), so Windows FTPS was compared against ProFTPD.
- **Observed, not reported:**
  - `-V` of the official 8.24.0 build lists `HTTPSIG`, `HTTPSRR`, `NativeCA` and `proxy-HTTP3`; the port's lists none of them. Not investigated.
  - `--connect-timeout 1 ftp://<silent server>` prints `Operation timed out after N milliseconds with 0 bytes received`; curl 8.24.0 prints `server response timeout` (seen by the HTTP reviewer, outside its area, not investigated further).
  - Windows `--proxy-digest` with a control character in the user name: both exit 94, but the port lacks curl's SSPI `Issue another request` lines and reports `%{num_redirects}` 0 against 1.
  - WebSocket `-I` against a 101 server that stays open: curl 8.24.0 waits until `-m` (exit 28); the port ends at once with exit 52.
  - Linux SFTP `-Q "ln /a /b"`: the two 8.24.0 references disagree (libssh2 and libssh both exit 21; the port and Windows 8.24.0 exit 0).
  - The OAuth2 runs without `--oauth2-token-cache` wrote test tokens into the reviewer's default cache file `%APPDATA%\curl-oauth2-tokens.json` (by design, ADR-1034).

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, **1 High** (EXT-215), and **three data-loss findings** (EXT-215, EXT-217, EXT-218), on Windows and Linux alike, plus four security blockers.

---

## Part A — Original C curl protocols

Each finding compares the port with the reference curl named in it. Paths are relative to the Curl repository. `P` is a local port of the test server.

### STD-471: Linux: the port finishes the TLS handshake with a server whose certificate fails verification, sending its client certificate first; curl 8.24.0 aborts inside the handshake with an alert

- **Severity:** Medium · **Confidence:** Confirmed (TLS 1.3 and TLS 1.2, twice each, against both 8.24.0 builds) · **Area:** TLS certificate verification, client certificates · **Platform:** Linux
- **Server:** `openssl s_server -accept P -www -cert leaf.pem -key leaf.key -cert_chain int.pem -verify 1 -CAfile root.pem` (add `-tls1_2` for TLS 1.2). The leaf is for `localhost`, issued by an intermediate under a test root. `other-ca.pem` is an unrelated CA. `cli.pem`/`cli.key` is a client certificate issued by the test root.
- **Repro:**
  1. `curl -sS -o /dev/null --cacert other-ca.pem --cert cli.pem --key cli.key https://localhost:P/`, then read the server's log.
  2. `curl -v -sS -o /dev/null --cacert other-ca.pem https://localhost:P/`
  3. The same with an expired leaf, and with a revoked leaf plus `--crlfile`.
- **Expected (curl 8.24.0 in `curlimages/curl:8.24.0`, OpenSSL 3.5.10, and in `i81b4u/byo-curl:8.24.0-2026121601`, OpenSSL 4.1.1):** the client stops after the server's Certificate message and sends `* TLSv1.3 (OUT), TLS alert, unknown CA (560):` (`certificate expired (557)` for an expired leaf, `certificate revoked (556)` for a revoked one). The server logs `tlsv1 alert unknown ca … SSL alert number 48` and never receives a client certificate. `-v` shows no `CERT verify`, `Finished`, `SSL connection using` or `Server certificate:` lines, then `* SSL certificate problem: unable to get local issuer certificate`; the last line is `curl: (60) SSL certificate problem: unable to get local issuer certificate`.
- **Actual:** the handshake completes: `(IN) CERT verify`, `(IN) Finished`, `(OUT) Change cipher spec`, `(OUT) Finished`, `SSL connection using TLSv1.3 / …`, the `Server certificate:` block and `* OpenSSL verify result: 14`. The server logs `depth=0 CN=r1 client  verify return:1`: the port sent its client certificate to a server it then rejects. The last line is `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`. Exit 60 and `%{ssl_verify_result}` match. The same text difference shows for LDAPS and LDAP StartTLS (exit 60 and 64), IMAP STARTTLS, `--ca-native` and `--proxy-cacert`. WSL curl 8.18 and curl 8.23.0 behaved like the port, so this is an 8.24.0 change.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` and `ServerCertificateVerification.CaCertificates.cs` (the `"SSL certificate OpenSSL verify result: … (N)"` refusal texts): verification runs after the handshake instead of when the server's Certificate message arrives. Also `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslHandshakeText.cs`.
- **Acceptance check:** on Linux, repro 1 leaves the server log without `depth=0 CN=r1 client` and with `alert unknown ca`; repro 2 shows `(OUT), TLS alert, unknown CA (560)` right after the server's `Certificate (11)` line; both end with `curl: (60) SSL certificate problem: unable to get local issuer certificate`.

### STD-472: Windows LDAPS with `-k` accepts a server whose certificate does not name the host; every WinLDAP curl fails with exit 38

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** LDAPS, `-k` · **Platform:** Windows
- **Server:** `curlreview/openldap26:1` with a mounted leaf certificate for `localhost`/`127.0.0.1`, port 636 published on `127.0.0.1:P`.
- **Repro:** `curl -sS -u ":" -k --resolve zz.example:P:127.0.0.1 "ldaps://zz.example:P/uid=alice,ou=people,dc=example,dc=org?uid"`, also with `--ssl-no-revoke`.
- **Expected (official curl 8.24.0 with WinLDAP; System32 curl 8.23.0 and Git for Windows 8.22.0 the same):** `curl: (38) LDAP local: bind via ldap_win_bind Server Down`, exit 38. The same command against `ldaps://localhost:P/…` succeeds with `-k` in every build.
- **Actual:** exit 0, printing `DN: uid=alice,…` and `uid: alice`.
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs`, `ConnectAsync` (`winLdapChecksCertificate`): WinLDAP still checks the host name when `-k` is given; the port drops that check.
- **Acceptance check:** on Windows the repro exits 38 with `LDAP local: bind via ldap_win_bind Server Down`; `-k` against `ldaps://localhost:P/…` still exits 0.

### STD-473: `-J` with a Content-Disposition file name of only blanks (`filename=" "`) fails with exit 3 and saves nothing

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** HTTP `-J` · **Platform:** Windows, Linux
- **Server:** a mock answering `HTTP/1.1 200 OK\r\nContent-Disposition: attachment; filename=" "\r\nContent-Length: 8\r\n\r\ncd-body\n`; also with `filename="  "`.
- **Repro:** in an empty directory, `curl -sS -OJ http://127.0.0.1:P/u.bin -w "[%{filename_effective} %{exitcode}]\n"`
- **Expected:** official curl 8.24.0 on Windows: exit 0, the body saved under the URL's name, `[u.bin 0]`. curl 8.24.0 (byo-curl) on Linux: exit 0, the body saved in a file named ` ` (one space).
- **Actual (both platforms):** `curl: Failed to extract a filename from the URL to use for storage`, then `curl: (3) URL using bad/illegal format or missing URL`, exit 3, and no file is written.
- **Likely location:** `Hosts/Curl/Curl.Console/ContentDispositionFileName.cs` `ParseValue` returns `" "`; the caller then sets `RemoteHeaderNameWasBlank` (`RunningTransferState.cs`) and refuses the transfer.
- **Acceptance check:** the repro exits 0 and writes the body: under the URL's name on Windows, as a file named ` ` on Linux.

### STD-474: Linux: `-F name=@<directory>` uploads an empty part and exits 0; curl 8.24.0 fails with exit 26

- **Severity:** Medium · **Confidence:** Confirmed (port twice; byo-curl and curlimages 8.24.0) · **Area:** MIME `-F` · **Platform:** Linux
- **Server:** any HTTP server that echoes the request.
- **Repro:** `mkdir d; curl -sS -F f=@d http://127.0.0.1:P/echo -o /dev/null -w "[%{exitcode}]\n"`. Second case: a file with mode 000, `-F f=@noread.txt`.
- **Expected (curl 8.24.0, byo-curl and curlimages):** `curl: (26) read error getting mime data`, `[26]`. The mode-000 file gives the same message and exit 26. (WSL curl 8.18 sent an empty part and exited 0; this changed in 8.24.0.)
- **Actual:** a chunked POST with an empty `filename="d"` part, exit 0. The mode-000 file exits 26, but with `Failed to open/read local data from file/application`.
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/Multipart/MultipartFormBodyBuilder.cs`: `SendsDirectoryEmpty` defaults to `!OperatingSystem.IsWindows()` and is documented as the curl 8.18.0 behaviour; a file that cannot be opened uses `OpenFailedMessage` instead of `ReadFailedMessage`.
- **Acceptance check:** on Linux the directory repro prints `curl: (26) read error getting mime data` and `[26]`, and the mode-000 file prints the same message.

### STD-475: CONNECT with proxy credentials: a 407 whose body keeps arriving is drained until `-m` (exit 28); curl gives up at once with exit 7

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** HTTP proxy CONNECT · **Platform:** Windows, Linux
- **Server:** a mock proxy answering a CONNECT with `HTTP/1.1 407 Proxy Auth\r\nProxy-Authenticate: Basic realm="p"\r\nContent-Length: 100000\r\n\r\n`, then 10 bytes every 0.5 s.
- **Repro:**
  1. `curl -sS -p -x http://127.0.0.1:PX -U a:b -m 20 -o /dev/null -w "[%{http_connect} %{exitcode} %{time_total}]\n" http://slow407.example/`
  2. The same without `-U`, with `-m 2`.
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** 1: `curl: (7) CONNECT tunnel failed, response 407` and `[407 7 0.0016]`, at once. 2: exit 28 with `%{http_connect}` = 407.
- **Actual:** 1: `curl: (28) Connection timed out after 20002 milliseconds` and `[000 28 20.0…]`; without `-m` the port waits until the proxy ends the body. 2: exit 28 but `%{http_connect}` = `000`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.ProxyChallenge.cs` (`DiscardRejectedBodyAsync` → `HttpProxyTunnel.DiscardBodyAsync`): it drains the body even when no further auth round will follow, and the 407 is not kept when the drain times out.
- **Acceptance check:** repro 1 prints `[407 7 …]` in well under 1 s; repro 2 prints `[407 28]`.

### STD-476: CONNECT 407 with a Content-Length body cut short by the proxy: the port exits 7; curl exits 56 "Proxy CONNECT aborted"

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** HTTP proxy CONNECT · **Platform:** Windows, Linux
- **Server:** a mock proxy answering a CONNECT with `HTTP/1.1 407 P\r\nContent-Length: 10000\r\n\r\nabc` and then closing.
- **Repro:** `curl -sS -p -x http://127.0.0.1:PX -m 2 -w "[%{http_code} %{http_connect} %{num_connects} %{exitcode}]" http://h.example/`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** `curl: (56) Proxy CONNECT aborted`, `[000 407 1 56]`.
- **Actual:** `curl: (7) CONNECT tunnel failed, response 407`, `[000 407 1 7]`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnel.cs`, `DiscardBodyAsync`: its result for a body cut short is mapped to the 407 refusal instead of the abort.
- **Acceptance check:** the repro prints `curl: (56) Proxy CONNECT aborted` and `[000 407 1 56]`.

### STD-477: WebSocket: a server CLOSE frame does not end the transfer; the port waits for the TCP close and exits 28 (or 56), where curl 8.24.0 exits 0

- **Severity:** Medium · **Confidence:** Confirmed (Windows ws ×3, wss ×1; Linux ×2) · **Area:** ws/wss · **Platform:** Windows, Linux
- **Server:** a raw-socket WebSocket mock. `/greet?code=N&reason=because` sends the 101, a TEXT frame `hello`, and after 0.2 s a CLOSE frame (code N, the reason); it then blocks reading the client's next frame and keeps TCP open. `/splitclose` sends `msg`, then a CLOSE frame split over two TCP writes 0.5 s apart. `/frag` sends a fragmented message with a PING in the middle, then CLOSE; it never reads the client's PONG and closes the socket 0.3 s later.
- **Repro:**
  - `curl -sS -m 8 "ws://127.0.0.1:P/greet?code=1000&reason=because" -o NUL -w "[%{http_code} %{exitcode}]\n"` (`-o /dev/null` on Linux); also codes 1001, 1008 and 4000, `wss://` with `-k`, and with `-X POST`, `-d hi` or `--http2`.
  - `curl -sS -m 8 "ws://127.0.0.1:P/splitclose"`
  - `curl -sS -m 8 "ws://127.0.0.1:P/frag"`
- **Expected (official curl 8.24.0 Windows and byo-curl 8.24.0):** `[101 0]` within about 0.3 s; `-v` ends with `* shutting down connection #0` (curl closes TCP on the CLOSE frame without sending a CLOSE back). `/frag` writes `part1-part2-end…`, exit 0. System32 curl 8.23.0 still waits like the port: this is the 8.24.0 change "ws: set seen_close only after the whole CLOSE frame".
- **Actual:** `curl: (28) Operation timed out after 8010 milliseconds with 18 bytes received`, `[101 28]`, for every close code, over ws and wss, on both platforms. `/frag` exits 56 (`Recv failure: Connection was reset`; Linux `Connection reset by peer`). A server that waits for the client's CLOSE, as RFC 6455 allows, hangs every port transfer until `-m`.
- **Likely location:** `Original/Protocols/Ws/Curl.Original.Protocol.Ws.UnitLibrary/WsFrameReceiver.cs`; its remarks say "Measured against curl 8.21.0 (BL-581): a close frame is neither answered nor the end, so reading goes on until the connection closes". End the transfer with success once a whole CLOSE frame has arrived.
- **Acceptance check:** the `/greet?code=1000` repro prints `[101 0]` in under 1 s on Windows and Linux; `/frag` and `/splitclose` exit 0.

### STD-478: WebSocket: a 1xx head (100/102/103) before the 101 fails the upgrade with exit 22 "Refused WebSocket upgrade: 103"

- **Severity:** Medium · **Confidence:** Confirmed (Windows ×4, Linux ×1) · **Area:** ws upgrade · **Platform:** Windows, Linux
- **Server:** a WebSocket mock whose `/early1xx?code=N` sends `HTTP/1.1 N Info\r\nLocation: http://127.0.0.1:1/elsewhere\r\nLink: </a>\r\n\r\n`, then a valid `101 Switching Protocols` with the right `Sec-WebSocket-Accept`, then echoes frames.
- **Repro:** `curl -sS -m 6 "ws://127.0.0.1:P/early1xx?code=103" -o NUL -w "[%{http_code} %{exitcode}]\n"`; also `code=100`, `code=102`, and `-L -T up1mi.bin` (a 1 MiB file).
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0; System32 8.23.0 too):** the 1xx is skipped and the 101 accepted: `[101 28]` at `-m` (the connection stays open). With `-T up1mi.bin` the 1 MiB echo comes back (`%{size_download}` 1048736).
- **Actual:** `curl: (22) Refused WebSocket upgrade: 103`, `[103 22]` (100 and 102 the same); nothing is uploaded.
- **Likely location:** `Original/Protocols/Ws/Curl.Original.Protocol.Ws.UnitLibrary/WsUpgradeResponseReader.cs` reads a single head, and `WsProtocolHandler.cs` (around line 535) refuses any status but 101. BL-6857 made 1xx heads skip `Location` but does not read on to the next head.
- **Acceptance check:** the repro prints `[101 28]`, and the `-T` variant writes the 1 MiB echo.

### STD-479: Windows: a cached `h3` alt-svc entry is never used without a version option; curl 8.24.0 switches to HTTP/3

- **Severity:** Medium · **Confidence:** Confirmed (Windows ×4; the Linux port behaves correctly) · **Area:** alt-svc, HTTP/3 · **Platform:** Windows
- **Server:** `caddy:2.11.9-alpine` with `protocols h1 h2 h3`, `tls internal`, `file_server`, site `https://localhost:P` published on TCP and UDP; it answers `alt-svc: h3=":P"; ma=2592000`. `root.crt` is Caddy's internal root.
- **Repro:** run twice: `curl -sS --cacert root.crt --ssl-no-revoke --alt-svc as.txt https://localhost:P/hello.txt -o NUL -w "%{http_version}\n"`
- **Expected (official curl 8.24.0 Windows, which has HTTP3):** `2`, then `3`. The second run's `-v` shows `[HTTP/3] [0] OPENED stream` and `GET /hello.txt HTTP/3`.
- **Actual (Windows port):** `2`, `2`, `2` on every run, although `as.txt` holds `h2 localhost P h3 localhost P …` and `-v` prints `Added alt-svc: localhost:P over h3`. The port's `-V` lists `HTTP3`, and `--http3-only` to the same URL works. The Linux port moves to h3 on the second run.
- **Likely location:** `Transfer/Engine/Curl.Engine.UnitLibrary/AltSvcTransferCache.cs`: `NoVersionOptionDestinations(isWindows)` returns `SchannelBuildAlpns` (h1 only) on Windows, per ADR-1313, which modelled the System32 build that has no HTTP/2 or HTTP/3. With the 8.24.0 target and HTTP/3 on Windows, allow `EveryAlpn` there.
- **Acceptance check:** on Windows the second run prints `3`.

### STD-480: HTTP/2 response HEADERS without `:status`: the port exits 92; curl exits 8

- **Severity:** Medium · **Confidence:** Confirmed (Windows, Linux) · **Area:** HTTP/2 · **Platform:** Windows, Linux
- **Server:** a raw-frame HTTP/2 mock whose `/nostatus` answers HEADERS carrying only `content-length: 3` (END_HEADERS), then DATA `ok\n`.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:P/nostatus" -w " [%{http_code} %{exitcode}]\n"`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0; 8.23.0 the same):** `curl: (8) [HTTP2] [1] received invalid frame: FRAME[HEADERS, len=3, hend=1, eos=0], error -532: Violation in HTTP messaging rule`, ` [000 8]`.
- **Actual:** the same text with `(92)`, ` [000 92]`.
- **Likely location:** the HTTP/2 response-head validation in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs` (or `Http2Session.cs`): a head with no `:status` must map to `CurlExitCode.WeirdServerReply` (8).
- **Acceptance check:** the repro exits 8 with the same message.

### STD-481: HTTP/2 DATA on a stream before any HEADERS: the port exits 92 with a stream error; curl exits 16 with a connection PROTOCOL_ERROR

- **Severity:** Medium · **Confidence:** Confirmed (Windows, Linux) · **Area:** HTTP/2 · **Platform:** Windows, Linux
- **Server:** a raw-frame HTTP/2 mock whose `/datafirst` answers with `DATA(stream 1, "abc", END_STREAM)` and no HEADERS.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:P/datafirst" -w " [%{http_code} %{exitcode}]\n"`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0; 8.23.0 the same):** `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`, ` [000 16]`.
- **Actual:** `curl: (92) [HTTP2] [1] received invalid frame: FRAME[DATA, len=3, eos=1, padlen=0], error -505: Protocol error`, ` [000 92]`.
- **Likely location:** the HTTP/2 frame dispatcher (`Http2Session.cs` / `Http2StreamConnection.cs` in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/`): nghttp2 treats DATA on a stream still awaiting its response head as a connection error (GOAWAY PROTOCOL_ERROR), not a stream error.
- **Acceptance check:** the repro exits 16 with `nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`.

### STD-482: TFTP download of a zero-length file fails with exit 71; curl 8.24.0 succeeds

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** TFTP · **Platform:** Windows, Linux
- **Server:** `curlreview/tftpd:1` (tftp-hpa) with an empty `/srv/tftp/zero.txt` (`: > zero.txt; chmod 666 zero.txt`), reached from a container on the same Docker network. On Windows: a Python TFTP server on UDP `127.0.0.1:P` that answers RRQ options with OACK `blksize 512`, `tsize 0`, `timeout 6` (Docker Desktop does not route the UDP replies to Windows).
- **Repro:** `curl -sS tftp://<server>/zero.txt -w "[%{exitcode},%{size_download}]\n"`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0, curlimages 8.24.0):** `[0,0]`, empty stderr; `-v` shows `tsize parsed from OACK (0)`. curl 8.23.0 failed here, so this is an 8.24.0 change.
- **Actual:** `curl: (71) invalid tsize -::- value in OACK packet`, `[71,0]`, on both platforms.
- **Likely location:** `Original/Protocols/Tftp/Curl.Original.Protocol.Tftp.UnitLibrary/TftpOptionAcknowledgement.cs`, `ReadTransferSize`: it treats `transferSize == 0` as a failure. Accept 0 as a known size of 0.
- **Acceptance check:** the repro prints `[0,0]` with empty stderr on Windows and Linux.

### STD-483: Windows SFTP/SCP fails when the server's ECDSA key is the one in known_hosts or `--hostpubsha256`; official curl 8.24.0 for Windows succeeds

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** SFTP/SCP host key · **Platform:** Windows (Linux matches the reference)
- **Server:** `linuxserver/openssh-server:10.3_p1-r2-ls244` (`-p 127.0.0.1:P:2222`, `USER_NAME=test`, `USER_PASSWORD=test`, `PASSWORD_ACCESS=true`, with the review workspace's `docker/openssh-server/custom-cont-init.d`). It has RSA, ECDSA P-256 and Ed25519 host keys.
- **Repro:**
  1. Write `kh.txt` holding `[127.0.0.1]:P ecdsa-sha2-nistp256 <key>` (for example from `ssh-keyscan -p P -t ecdsa 127.0.0.1`).
  2. `curl -sS --knownhosts kh.txt -u test:test sftp://127.0.0.1:P/config/az.txt -w "[%{exitcode}]\n"`, and the same with `scp://`.
  3. `curl -sS --hostpubsha256 <base64 SHA-256 of the ECDSA host key> -u test:test sftp://127.0.0.1:P/config/az.txt -o NUL -w "[%{exitcode}]\n"`
- **Expected (official curl 8.24.0 win64, libssh2 1.11.1, `-v` says `libssh2 cryptography backend: openssl compatible`):** step 2 prints the file and `[0]`, also for the hashed form, the port-less form, a comma list, an uppercase name, and a file where the ECDSA line comes first. Step 3 prints `[0]`: the server's ECDSA key is agreed.
- **Actual:** step 2: `curl: (79) libssh2 method 'ecdsa-sha2-nistp256' failed: The requested method(s) are not currently supported`, `[79]`. Step 3: `curl: (60) Denied establishing ssh session: mismatch SHA256 fingerprint. Remote <RSA fingerprint>= is not equal to <ECDSA fingerprint>`: the port agrees the RSA key. On Linux all 23 known_hosts variants and the ECDSA pin match the reference.
- **Likely location:** `Wire/Ssh/Curl.Ssh.UnitLibrary/Negotiation/SshAlgorithmPreferences.cs`: `WindowsReference` copies the WinCNG libssh2 of Git for Windows curl (no ECDSA, RSA before Ed25519, ADR-1589), and `NarrowHostKeysTo` throws exit 79. The official 8.24.0 Windows build uses the OpenSSL-compatible libssh2 backend; the port's `-v` says `WinCNG`.
- **Acceptance check:** on Windows, steps 2 and 3 print the file (or nothing for `-o NUL`) and `[0]`, and `-v` names the same backend as official curl 8.24.0.

### STD-484: file:// download honours `--limit-rate` (curl ignores it), so `-m` gives exit 28 and a partial file, with inconsistent sizes

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** file:// · **Platform:** Windows, Linux
- **Server:** none. `big.bin` is a local file of 100000 random bytes.
- **Repro:**
  1. `curl -sS --limit-rate 10000 file:///<abs>/big.bin -o out.bin -w "[%{exitcode},%{size_download},%{time_total}]\n"`
  2. `curl -sS -m 1 --limit-rate 10 file:///<abs>/big.bin -o out.bin -w "[%{exitcode},%{size_download}]\n"`, then check the size of `out.bin`.
- **Expected (official curl 8.24.0 Windows, System32 8.23.0, byo-curl 8.24.0, curlimages 8.24.0):** 1: `[0,100000,0.00…]`. 2: `[0,100000]`, with all 100000 bytes in `out.bin`.
- **Actual:** 1: `[0,100000,10.0…]` — the rate limit is applied. 2: `curl: (28) Operation timed out after 1006 milliseconds with 0 bytes received`, `[28,1023]`, and `out.bin` holds 20 bytes (200 bytes with `-m 2 --limit-rate 100`). The message says 0 bytes, the write-out 1023, and the file has neither.
- **Likely location:** `Original/Protocols/File/Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`, the download loop: apply no download rate limit, as BL-6769 already does for uploads; also check how `size_download` is counted on a timeout.
- **Acceptance check:** repro 1 has `time_total` under 1 s; repro 2 prints `[0,100000]` and `out.bin` is 100000 bytes, on Windows and Linux.

### STD-485: `--speed-limit`/`--speed-time` (`-Y`/`-y`) fires while SMTP, IMAP and POP3 wait for command replies; curl applies it only to the data transfer

- **Severity:** Medium · **Confidence:** Confirmed (each case at least twice, the RCPT case 4 times) · **Area:** SMTP/IMAP/POP3 control phase · **Platform:** Windows, Linux
- **Server:** a Python mock that answers normally but delays one reply by 6 s (SMTP greeting, EHLO, MAIL, RCPT or DATA; IMAP greeting, CAPABILITY, LOGIN, SELECT or FETCH; POP3 greeting, CAPA, USER, PASS or RETR). A second variant delays the SMTP end-of-data `250` or the IMAP APPEND `OK` by 15 s.
- **Repro:**
  - `curl -sS -Y 1 -y 2 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h -w "[%{exitcode} %{response_code}]\n"` (RCPT reply delayed 6 s)
  - `curl -sS -Y 1 -y 2 "imap://u:p@127.0.0.1:P/INBOX/;MAILINDEX=1" -w "[%{exitcode}]\n"` (SELECT reply delayed)
  - `curl -sS -Y 1 -y 2 pop3://u:p@127.0.0.1:P/1` (RETR reply delayed)
  - the SMTP command with the end-of-data `250` delayed 15 s
- **Expected (official curl 8.24.0 Windows, byo-curl and curlimages 8.24.0, System32 8.23.0):** every case succeeds with exit 0: `[0 250]` for SMTP, the message for IMAP and POP3. Curl does not apply the low-speed limit while waiting for protocol replies.
- **Actual:** after about 2 s (4 s on Linux) `curl: (28) Operation too slow. Less than 1 bytes/sec transferred the last 2 seconds`, e.g. `[28 250]`, `[28 220]`. With the end-of-data reply delayed 15 s: `curl: (28) server response timeout`, `[28 354]` after 8–10 s, although the server accepts the message — a script that retries delivers the mail twice.
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/LowSpeedWatchdog.cs`, armed for the whole attempt by `Transfer/Engine/Curl.Engine.UnitLibrary/ManagedEasyTransfer.Parsed.cs:286` (`StartLowSpeedWatchdog`); its cancellation becomes `ServerResponseTimeoutException` in `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpMailTransaction.cs` (`ReadEndOfDataReplyAsync`) and in `ImapAppend.cs`. FTP may have the same gap (not tested).
- **Acceptance check:** each repro exits 0 with `[0 250]` (SMTP) or the message body (IMAP, POP3).

### STD-486: a DIGEST-MD5 challenge curl cannot use (no nonce, qop without `auth`, no algorithm) makes the port give up with exit 67; curl cancels with `*` and falls back

- **Severity:** Medium · **Confidence:** Confirmed (3 challenge variants × IMAP, POP3, SMTP) · **Area:** SASL DIGEST-MD5 (non-SSPI path) · **Platform:** Linux (on Windows the SSPI path makes both exit 94)
- **Server:** a Python mock offering only `AUTH=DIGEST-MD5` (IMAP), `SASL DIGEST-MD5` plus `USER` (POP3), or `AUTH DIGEST-MD5` (SMTP). The challenge is the base64 of `realm="r",nonce="n1",qop="auth-int",algorithm=md5-sess`, or the same without `nonce`, or without `algorithm`. It answers `*` with `<tag> BAD cancelled` / `-ERR cancelled` / `501 cancelled`.
- **Repro:**
  - `curl -sS "imap://user:pw@HOST:P/INBOX/;UID=1" -w "[%{exitcode}]\n"`
  - `curl -sS pop3://user:pw@HOST:P/1`
  - `curl -sS -u user:pw --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://HOST:P/h -w "[%{exitcode} %{response_code}]\n"`
- **Expected (curl 8.24.0, byo-curl):** IMAP sends `*`, then `A003 LOGIN user pw`, and gets the message (exit 0); with DIGEST-MD5 and PLAIN offered it sends `*` then `AUTHENTICATE PLAIN`. POP3 sends `*`, then `USER`/`PASS`, exit 0. SMTP sends `*`, then `curl: (67) Authentication cancelled`, `[67 501]`.
- **Actual (Linux port):** nothing is sent after the challenge; every case ends `curl: (67) Login denied`, SMTP `[67 334]`. The fallback is lost and the server is left mid-exchange. A challenge that is not valid base64 is cancelled correctly.
- **Likely location:** `Security/Authentication/Curl.Authentication.UnitLibrary/SaslDigestMd5.cs` `AnswerAsCurl` returns null (its doc: "which curl cancels and fails with exit 67"), and `SaslAuthenticator.cs` (around lines 222–245) gives a cancel reason only for an empty challenge, so a null answer is not turned into a `*` cancel.
- **Acceptance check:** the IMAP and POP3 repros exit 0 with `*` on the wire before LOGIN/USER; the SMTP repro prints `curl: (67) Authentication cancelled` and `[67 501]`.

### STD-433 (NOT FIXED): Windows IDN: a Unicode host with a misplaced hyphen is refused with exit 3; curl (WinIDN) accepts and contacts it

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** URL host names, IDN · **Platform:** Windows
- **Server:** any HTTP server on `127.0.0.1:P` that echoes the `Host` header.
- **Repro:** the official curl 8.24.0 Windows build is not a Unicode build, so give the URL through a UTF-8 config file: `cfg.txt` holding `url = "http://-ü.example/echo"`, then `curl -sS -m 5 --connect-to ::127.0.0.1:P -K cfg.txt -w "[%{exitcode}]"`. Also the hosts `ü-.example`, `ab--ü.example` and `ü.-a.example`.
- **Expected (official curl 8.24.0 and System32 8.23.0, WinIDN):** exit 0; the server sees `Host: xn----eha.example` (`xn----dha.example` for `ü-.example`, `xn--ab---3ra.example` for `ab--ü.example`, `xn--tda.-a.example` for `ü.-a.example`). WinIDN does no hyphen check.
- **Actual:** `curl: (3) URL using bad/illegal format or missing URL`, exit 3, no connection. Pure-ASCII `-a.example` and `a-.example` are accepted, as by curl.
- **Likely location:** `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CurlUrlHost.cs`, `ToAsciiLabel` → `HasMisplacedHyphen`: libidn2's rule, applied on Windows too. On Windows skip it, as `IdnToAscii` does.
- **Acceptance check:** on Windows the repro prints the echoed `Host: xn----eha.example` and `[0]`; the other three hosts send the names above. Linux behaviour is unchanged.

### STD-487: `-v` still prints `* using HTTP/1.x`; curl 8.24.0 no longer prints it

- **Severity:** Low · **Confidence:** Confirmed (found independently by two reviewers) · **Area:** HTTP/HTTPS `-v` · **Platform:** Windows, Linux
- **Server:** any HTTP/1.x server; `openssl s_server -www` for HTTPS.
- **Repro:** `curl -sv -o /dev/null http://127.0.0.1:P/`, `curl -sv -o /dev/null -k https://localhost:P/` (also `--http1.1`, and through `-x http://127.0.0.1:PX`).
- **Expected (official curl 8.24.0 Windows, byo-curl and curlimages 8.24.0):** no `* using HTTP/1.x` line. curl 8.23.0 and 8.18 still print it after `* Established connection…`; 8.24.0 dropped it.
- **Actual:** `* using HTTP/1.x` after `* Established connection to …` on every new HTTP/1 connection, origin and proxy, including the Negotiate and DoH paths.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.HeadExchange.cs`, `ReportProtocolChosen` (`HttpConnectionInfoLines.UsingHttp1`), and `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.OpenedConnection.cs`. The `using HTTP/2` and `using HTTP/3` lines were not checked.
- **Acceptance check:** neither repro's `-v` output has a `using HTTP/1.x` line, on Windows and Linux.

### STD-488: HTTP/1.1 `-v` lacks three lines curl 8.24.0 writes: `Invalid header termination`, `Failed to connect … Timeout was reached`, and a different HTTP/0.9 refusal tail

- **Severity:** Low · **Confidence:** Confirmed (a and b on both platforms, c on Windows) · **Area:** HTTP/1.1 `-v` · **Platform:** Windows, Linux
- **Server / repro:**
  - (a) a mock answering `HTTP/1.1 200 OK\r\n\rX-Bad: 1\r\nContent-Length: 2\r\n\r\nok` (also `HTTP/1.1 200 OK\r\nX-A: 1\r\n\r\r\nContent-Length: 2\r\n\r\nok`): `curl -sv -o o http://127.0.0.1:P/raw`
  - (b) `curl -sv --connect-timeout 1 http://10.255.255.1/` (an unroutable address)
  - (c) a mock answering only the bytes `hello world`: `curl -sv -o o http://127.0.0.1:P/raw`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** (a) `* Invalid header termination` just before `* closing connection #0` (exit 8). (b) `* Connection timeout after N ms`, `* Failed to connect to 10.255.255.1:80 after N ms: Timeout was reached`, `* closing connection #0`. (c) `< hello worldclosing connection #0`.
- **Actual:** (a) the line is missing. (b) the `Failed to connect…` line is missing. (c) `< hello worldReceived HTTP/0.9 when not allowed` then `* closing connection #0`. Exit codes and final messages match.
- **Likely location:** `HttpTransferMessages.InvalidHeaderTermination` is not written as an info line (`HttpLine.cs`, the `HttpTransferException` info lines); the connect-timeout path of `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector`; the HTTP/0.9 refusal in `HttpResponseHeadReader`.
- **Acceptance check:** each repro's `-v` tail equals the curl 8.24.0 text above.

### STD-489: `%{redirect_url}` reports a `Location` from a 1xx response

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out · **Platform:** Windows, Linux
- **Server:** a mock answering `HTTP/1.1 103 Early\r\nLocation: /nowhere\r\n\r\nHTTP/1.1 200 OK\r\nContent-Length: 2\r\n\r\nok`.
- **Repro:** `curl -sS -o o -w "[%{http_code} %{redirect_url}]" http://127.0.0.1:P/raw` (also `-w "%{json}"`).
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** `[200 ]`; `%{json}` has `"redirect_url":null`.
- **Actual:** `[200 http://127.0.0.1:P/nowhere]`. `-L` correctly does not follow; only the reported value is wrong.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.ResponseExchange.cs:72`: `HttpRedirectLocation.Find(context.Url, actedOn, …)` reads the 1xx head too.
- **Acceptance check:** the repro prints `[200 ]`.

### STD-490: `%{redirect_url}` and `%{url_effective}` rewrite Location values: unsupported schemes become `http://`, an uppercase scheme is normalized, fragment spaces become `%20`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out, redirects · **Platform:** Windows, Linux
- **Server:** a mock answering `302` with a given `Location`.
- **Repro:** `curl -sS -w "[%{redirect_url}]" http://127.0.0.1:P/raw` with these Locations: (a) `mailto:x@y`, (b) `foo:bar@127.0.0.1:P2/echo`, (c) `HTTP://Ex%41mple.COM:80/a/../b?x y`, (d) `/p?a b#c d`. Also `-L -w "%{url_effective}"` with (d) pointing at an echo path.
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** (a) `[mailto:x@y]`, (b) `[foo:bar@127.0.0.1:P2/echo]`, (c) the value verbatim, (d) `[http://127.0.0.1:P/p?a+b#c+d]`; with `-L`, `%{url_effective}` ends `?a+b#c+d`.
- **Actual:** (a) `[http://y/]`, (b) `[http://127.0.0.1:P2/echo]`, (c) `[http://Ex%41mple.COM:80/b?x y]`, (d) `…#c%20d`, and with `-L` `…#c%20d`. `-L` on (a)/(b) correctly fails with exit 1 `Unsupported URL scheme`. A script that fetches `%{redirect_url}` would contact a host the server never named.
- **Likely location:** `HttpRedirectLocation.Find` (`Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/`) and the URL fragment encoder.
- **Acceptance check:** the repros print exactly the expected values.

### STD-491: a URL that fails to parse: `%{url_effective}` prints the raw URL and `%{filename_effective}` is empty

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out · **Platform:** Windows, Linux
- **Repro:** `curl -sS -o o -w "[%{url_effective}|%{filename_effective}|%{url}]\n" "http://a b/"`; also `curl -sS --url-query "+a b=c" http://127.0.0.1:P/echo -w "[%{url_effective}]"`, and `-w "%{json}"`.
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0; System32 8.23.0 the same):** `curl: (3) URL rejected: Bad hostname` then `[|o|http://a b/]`; `%{json}` has `"filename_effective":"o","url_effective":null`; the `--url-query` case prints `[]`.
- **Actual:** `[http://a b/||http://a b/]`; `%{json}` has `"filename_effective":null,"url_effective":"http://a b/"`; the `--url-query` case prints `[http://127.0.0.1:P/echo?a b=c]`.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTransferInfo.cs` (url_effective and filename_effective for a URL rejected before the transfer).
- **Acceptance check:** the repro prints `[|o|http://a b/]`, and the `--url-query` case prints `[]`.

### STD-492: Linux `-v` writes `* allocate connect buffer` before a CONNECT; curl 8.24.0 does not

- **Severity:** Low · **Confidence:** Confirmed (byo-curl and curlimages 8.24.0 print none; WSL curl 8.18 prints it, so this changed upstream) · **Area:** HTTP proxy `-v` · **Platform:** Linux
- **Repro:** `curl -sv -p -x http://127.0.0.1:PX http://h.example/ -o /dev/null 2>&1 | grep -c "allocate connect buffer"` (any CONNECT proxy).
- **Expected (curl 8.24.0):** `0`.
- **Actual:** `1`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnelOptions.cs` (`MatchesSchannelBuild` defaults to OpenSSL-8.18 behaviour off Windows) and `ConnectTunnelVerboseLines.AllocateConnectBuffer`.
- **Acceptance check:** the repro prints `0` on Linux.

### STD-493: Linux `@<directory>` arguments: `-K dir` and `-H @dir` exit 26, and several options add an extra "Failed to open" line

- **Severity:** Low · **Confidence:** Confirmed · **Area:** command line, reading files · **Platform:** Linux
- **Repro:** `mkdir dir`, then each of: `curl -sS -K dir http://127.0.0.1:P/echo`; `curl -sS -H @dir http://127.0.0.1:P/echo`; `-d @dir`; `--data-urlencode a@dir`; `--variable v@dir`; `-w @dir` (each with the same URL).
- **Expected (byo-curl 8.24.0):** `-K dir` and `-H @dir` send the request, exit 0. `-d`, `--data-urlencode`, `--variable` and `-w` exit 26 with only `curl: option X: error encountered when reading a file` and the `--help` line.
- **Actual:** `-K dir`: `curl: cannot read config from 'dir'`, exit 26. `-H @dir`: `curl: Failed to open dir`, exit 26. The others add a first line `curl: Failed to open dir` (`--variable`: `curl: Failed to open dir: Permission denied`). Windows matches curl.
- **Likely location:** the command line's file-argument readers (config, header and data readers in `CommandLine/Cli`).
- **Acceptance check:** on Linux each repro's stderr and exit code equal curl 8.24.0's above.

### STD-494: Windows: a CONNECT resent on a connection the proxy closed after a 407 without a body length gives the wrong message

- **Severity:** Low · **Confidence:** Confirmed (Windows ×3; Linux matches) · **Area:** HTTP proxy CONNECT · **Platform:** Windows
- **Server:** a mock proxy answering the first CONNECT with `HTTP/1.1 407 Proxy Auth\r\nProxy-Authenticate: Basic realm="p"\r\n\r\nclosebody`, then closing.
- **Repro:** `curl -sS -p -x http://127.0.0.1:PX --proxy-anyauth -U u:p http://c407.example/echo`
- **Expected (official curl 8.24.0 Windows):** `curl: (56) Proxy CONNECT aborted` (also the last `-v` line).
- **Actual:** `curl: (56) Recv failure: Connection was aborted`.
- **Likely location:** `ConnectTunnelVerboseLines.ReportReplyFailure` and the `HttpProxyTunnel` reply reader (`Transfer/Networking/Curl.Networking.UnitLibrary/`): a reset or abort while reading the reply's first byte should map to `Proxy CONNECT aborted`, as it already does on Linux.
- **Acceptance check:** on Windows the repro prints `curl: (56) Proxy CONNECT aborted`.

### STD-495: Windows `-v` does not echo the certificate-info fields that curl's Schannel build prints when `-w` turns certificate info on

- **Severity:** Low · **Confidence:** Confirmed (System32 8.23.0 and Git for Windows 8.22.0, twice; no Schannel build of 8.24.0 exists) · **Area:** TLS `-v` · **Platform:** Windows
- **Server:** `openssl s_server -www` with a `localhost` leaf under `root.pem`, TLS 1.2.
- **Repro:** `curl --ssl-no-revoke -v -sS -o NUL --cacert root.pem https://localhost:P/ -w "%{http_code}\n"`. Any `-w` makes curl set CURLOPT_CERTINFO; the port does too (`GatherCertificateInfo = options.WriteOut is not null`).
- **Expected (System32 curl 8.23.0):** after `ALPN: server did not agree…` (and after each renegotiation): `*    Subject: CN=localhost`, `*    Issuer: …`, `*    Version: 2`, `*    Serial Number: …` through `*    Cert: -----BEGIN CERTIFICATE-----`, 13 `*    ` lines.
- **Actual:** no such lines. `%{certs}` on stdout matches.
- **Likely location:** the Schannel `-v` writer; `CommandLine/Output/Curl.Output.UnitLibrary/PeerCertificateText.cs` already formats these records (curl echoes them as info lines from `Curl_extract_certinfo`).
- **Acceptance check:** the repro prints the same `*    Label: value` block as System32 curl, at the same positions.

### STD-496: Linux HTTP Negotiate: after SPNEGO rejects the mechanism, the port keeps the connection and shortens the GSS message; curl 8.24.0 closes it

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP Negotiate · **Platform:** Linux
- **Server:** `curlreview/krb5-kdc:1` with `curlreview/apache-gssapi:1`, set up as in the review workspace's `docker/apache-gssapi/README.md`, after `kinit test`. Its `/ntlm/` path answers with an SPNEGO reject (`WWW-Authenticate: Negotiate oQcwBaADCgEC`).
- **Repro:** `curl -v -s --negotiate -u : http://web.test.local:P/ntlm/ http://web.test.local:P/hello.txt -o /dev/null -o /dev/null -w "%{http_code} %{num_connects}\n"`
- **Expected (curl 8.24.0, byo-curl):** `* gss_init_sec_context() failed: An unsupported mechanism was requested. SPNEGO failed to negotiate a mechanism.`, `* Negotiate failed after a token was sent, closing connection`, `* shutting down connection #0`, `401 1`, then a new connection `#1` and `200 1`.
- **Actual:** `* gss_init_sec_context() failed: An unsupported mechanism was requested.` (no SPNEGO minor text), no closing line, `Connection #0 … left intact`, `401 1`, and the second request reuses connection #0 (`200 0`).
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.NegotiatePersistence.cs`, and the GSS message text in `Security/Kerberos/Curl.Kerberos.UnitLibrary/`. This is curl 8.24.0's "negotiate: close connection on fail if auth was attempted" (the port's own plan lists test4702 as failing).
- **Acceptance check:** the repro prints both 8.24.0 lines, `shutting down connection #0`, and `200 1` for the second URL.

### STD-497: TLS errors from malformed server records name the wrong cause (Linux) or the wrong SSPI status (Windows)

- **Severity:** Low · **Confidence:** Confirmed (curlimages and byo-curl 8.24.0; System32 8.23.0) · **Area:** malformed TLS records · **Platform:** Windows, Linux
- **Server:** a Python TLS server. After a normal TLS 1.3 handshake and the HTTP request it writes (a) `17 03 03 00 20` plus 32 random bytes or (b) `17 03 03 48 01` plus 0x4801 zero bytes. Other modes answer the ClientHello with (c) a handshake record of length 0x4801, (d) the SSLv2-style bytes `80 03 00 00 00`, or (e) a warning `close_notify` alert. (f) sends `Content-Length: 100`, 4 body bytes, then closes TCP with no close_notify.
- **Repro:** `curl -sS -o /dev/null -k https://localhost:P/` for each mode (add `--ssl-no-revoke` on Windows).
- **Expected (curl 8.24.0, Linux):** (a) `(56) … error:0A000119:SSL routines::decryption failed or bad record mac`; (b) `(56) … error:0A000096:SSL routines::encrypted length too long`; (c) `(35) … error:0A000092:SSL routines::data length too long`; (d) `(35) … error:0A0000F4:SSL routines::unexpected message`; (e) `(35) TLS connect error: error:00000000:lib(0)::reason(0)`; (f) `curl: (56) Unexpected TLS EOF (missing close_notify)`. Windows (System32 8.23.0), (a) and (b): `(56) schannel: failed to read data from server: SEC_E_DECRYPT_FAILURE (0x80090330) - The specified data could not be decrypted.`
- **Actual:** (a), (b): `(56) OpenSSL SSL_read: OpenSSL/3.5.5: error:0A00045C:SSL routines::tlsv13 alert certificate required, errno 0` (no alert was sent). (c), (d): `error:0A000126:SSL routines::unexpected eof while reading`. (e): `SSL Handshake failed with OpenSSL error - SSL_ERROR_ZERO_RETURN.` (f): `OpenSSL SSL_read: … unexpected eof while reading, errno 0`. Windows (a), (b): `SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received …`. All exit codes match.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`: `OpenSslHandBuiltAlertReadFailure` appears to be the fallback for any read failure; `SchannelSslConnectError` and the read-failure mapping need the matching statuses.
- **Acceptance check:** each mode prints the 8.24.0 text above on Linux and System32's line on Windows.

### STD-498: a DoH server that accepts but never answers: "Resolving timed out" instead of curl 8.24.0's "Connection timeout"

- **Severity:** Low · **Confidence:** Confirmed (official 8.24.0 Windows; curlimages and byo-curl 8.24.0) · **Area:** DoH · **Platform:** Windows, Linux
- **Server:** an HTTPS server that completes TLS and never answers a POST (`openssl s_server -www`).
- **Repro:** `curl -sS --connect-timeout 3 --doh-insecure --doh-url https://localhost:P/dns-query http://target.test:Q/a`; also with no timeout option (300 s default).
- **Expected (curl 8.24.0):** `curl: (28) Connection timeout after 3001 ms` (`… after 300001 ms` with the default). With `-m 5` both say `Resolving timed out after 5001 milliseconds`, which the port matches.
- **Actual:** `curl: (28) Resolving timed out after 3012 milliseconds`. Exit 28 matches.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/DohDnsResolver.cs`: the text when the connect timeout (not `-m`) ends a DoH sub-transfer.
- **Acceptance check:** with `--connect-timeout` the repro prints `Connection timeout after N ms`; with `-m` it still prints `Resolving timed out after N milliseconds`.

### STD-499: Linux `-v` prints `* Cipher selection:` and `* TLS 1.3 cipher selection:` after the ALPN and Client hello lines; curl 8.24.0 prints them first

- **Severity:** Low · **Confidence:** Confirmed (4 cases) · **Area:** TLS `-v` · **Platform:** Linux
- **Repro:** `curl -v -sS -o /dev/null --cacert root.pem --tls-max 1.2 --ciphers AES128-SHA https://localhost:P/` (an `openssl s_server`); also `--tls13-ciphers TLS_AES_128_GCM_SHA256`, and `--tls13-ciphers TLS_AES_128_CCM_8_SHA256` alone.
- **Expected (curlimages and byo-curl 8.24.0):** `* Cipher selection: AES128-SHA` right after `Trying …`, before `* ALPN: curl offers h2,http/1.1`. In the CCM_8-only case also `} [5 bytes data]` before the internal-error alert and `* TLS connect error: error:0A0000B5:SSL routines::no ciphers available` before `closing connection`.
- **Actual:** the selection line comes after `Client hello (1)` (or after the alert); the CCM_8 case lacks the `[5 bytes data]` and `* TLS connect error` lines.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslTrustText.cs` and the event order of the hand-built TLS provider.
- **Acceptance check:** the repros' `-v` order equals curl 8.24.0's, ignoring ports and the ClientHello byte count.

### STD-500: Linux LDAP `-v` ends with `* Connection #0 to host … left intact`; curl prints `* shutting down connection #0`

- **Severity:** Low · **Confidence:** Confirmed (byo-curl 8.23.0 and 8.24.0) · **Area:** LDAP `-v` · **Platform:** Linux
- **Server:** `curlreview/openldap26:1`.
- **Repro:** `curl -sv "ldap://localhost:P/dc=example,dc=org?uid?sub?(uid=alice)" "ldap://localhost:P/dc=example,dc=org?uid?sub?(uid=bob)"`; also any `ldaps://` URL and `--ssl-reqd` StartTLS.
- **Expected:** `* shutting down connection #0` after each transfer; the second URL opens connection #1.
- **Actual:** `* Connection #0 to host localhost:P left intact` (and `#1`), although the connection is not reused.
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs`, `ReportConnectionEnd`, and `LdapVerboseLines`.
- **Acceptance check:** the repro prints `shutting down connection #0` and `#1`, and no `left intact` line.

### STD-501: HTTP/3 malformed response field or broken body framing: the port prints ERR_CLOSING; curl 8.24.0 prints ERR_CALLBACK_FAILURE

- **Severity:** Low · **Confidence:** Confirmed (Windows ×5 variants, Linux ×3) · **Area:** HTTP/3 · **Platform:** Windows, Linux
- **Server:** an aioquic 1.9.3 HTTP/3 mock. `/hdrs?h=name:value` adds that field after `:status 200`; `/clmis?cl=20&n=10` sends `content-length: 20` and 10 body bytes; `cl=5&n=10` sends 5 and 10.
- **Repro:** `curl -sSk -m 10 --http3-only "https://127.0.0.1:P/hdrs?h=connection:close" -o NUL -w "[%{http_code} %{exitcode}]\n"`; also `h=X-Upper:1`, `h=transfer-encoding:chunked`, `/clmis?cl=20&n=10`, `/clmis?cl=5&n=10`.
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_CALLBACK_FAILURE`, `[200 56]`; the `clmis` cases give `[200 10 56]` and `[200 0 56]` with `%{size_download}` added. byo-curl 8.23.0 printed ERR_CLOSING, so this is an 8.24.0 change.
- **Actual:** `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_CLOSING`, same codes and sizes.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpTransferMessages.cs`, `Http3HeaderTooLarge` (and `Http3MessageFramingBroken`, which aliases it).
- **Acceptance check:** every repro prints `ERR_CALLBACK_FAILURE`.

### STD-502: Linux: a TLS connection closed without close_notify during an HTTP/2 body prints the old OpenSSL text; curl 8.24.0 prints "Unexpected TLS EOF (missing close_notify)"

- **Severity:** Low · **Confidence:** Confirmed (Linux ×2) · **Area:** HTTP/2 over TLS · **Platform:** Linux
- **Server:** a raw-frame HTTP/2 mock over TLS (ALPN h2). `/goaway?when=hdr&last=1&code=2&close=fin` sends `:status 200` and `content-length: 20`, then GOAWAY, then a TCP FIN with no close_notify.
- **Repro:** `curl -sSk -m 10 --http2 "https://127.0.0.1:P/goaway?when=hdr&last=1&code=2&close=fin" -o /dev/null -w "[%{http_code} %{exitcode}]\n"`
- **Expected (curl 8.24.0 in byo-curl, OpenSSL 4.1.1, and curlimages, OpenSSL 3.5.10):** `curl: (56) Unexpected TLS EOF (missing close_notify)`, `[200 56]`. byo-curl 8.23.0 printed the old text.
- **Actual:** `curl: (56) OpenSSL SSL_read: OpenSSL/3.5.5: error:0A000126:SSL routines::unexpected eof while reading, errno 0`, `[200 56]`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, `OpenSslMissingCloseNotify`.
- **Acceptance check:** the repro prints `Unexpected TLS EOF (missing close_notify)`.

### STD-503: Windows `--http3-only` to a UDP port with nothing listening prints the recvfrom() text; curl 8.24.0 prints "Failed to connect to … Failure when receiving data from the peer"

- **Severity:** Low · **Confidence:** Confirmed (Windows ×4: two closed ports and a TCP-only server) · **Area:** HTTP/3 connect · **Platform:** Windows
- **Server:** nothing on the UDP port (or a TCP-only server such as nghttpd).
- **Repro:** `curl -sSk -m 15 --http3-only "https://127.0.0.1:P/" -w "[%{exitcode}]\n"`
- **Expected (official curl 8.24.0 Windows):** `curl: (56) Failed to connect to 127.0.0.1:P after 1 ms: Failure when receiving data from the peer`; `-v` logs `QUIC: recvfrom() unexpectedly returned -1 …` and `QUIC connect to … failed` as info lines.
- **Actual:** `curl: (56) QUIC: recvfrom() unexpectedly returned -1 (errno=10054; Connection was reset)`. The exit code matches.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/QuicDialer.cs`, `ReceiveFailure`: set `EndsWithFailedToConnect` with the receive-error text, as the refused branch does.
- **Acceptance check:** the repro prints `Failed to connect to 127.0.0.1:P after <n> ms: Failure when receiving data from the peer`.

### STD-504: Linux file:// upload whose write fails returns exit 23 "Failure writing output to destination" instead of 55

- **Severity:** Low · **Confidence:** Confirmed · **Area:** file:// upload · **Platform:** Linux (Windows not tested: it has no `/dev/full`)
- **Repro:** `t.txt` is 18 bytes. `curl -sS -T t.txt file:///dev/full -w "[%{exitcode},%{size_upload}]\n"`
- **Expected (byo-curl 8.24.0, curlimages 8.24.0; WSL 8.18 the same):** `curl: (55) Failed sending data to the peer`, `[55,0]`.
- **Actual:** `curl: (23) Failure writing output to destination`, `[23,18]`. A 100000-byte upload gives the expected `[55,0]`: only an upload small enough to stay in the buffer goes wrong, because the error appears when the file is closed.
- **Likely location:** `Original/Protocols/File/Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`, around line 1040 (`closeFailure` becomes `WriteError` with `FileTransferMessages.UploadCloseFailed`). The destination stream is buffered; curl writes each chunk at once, so a failing write is exit 55 with `size_upload` 0.
- **Acceptance check:** the repro prints `curl: (55) Failed sending data to the peer` and `[55,0]`.

### STD-505: TELNET `-m` with a non-empty `-T` file says "Time-out"; curl 8.24.0 says "Timeout was reached"

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TELNET · **Platform:** Windows, Linux
- **Server:** a Python mock that sends `hello\r\n` and then reads forever without closing. `tel.txt` holds `ping\nexit\n`.
- **Repro:** `curl -sS -m 2 -T tel.txt telnet://127.0.0.1:P`, and the same with `-v`.
- **Expected (official curl 8.24.0 Windows, byo-curl and curlimages 8.24.0):** `curl: (28) Timeout was reached`; `-v` ends with `* operation aborted by callback`, `* Time-out`, `* shutting down connection #0`. With an empty `-T` file curl 8.24.0 says `Time-out`. System32 8.23.0 says `Time-out` in every case, so this is an 8.24.0 change.
- **Actual:** `curl: (28) Time-out`, with no `operation aborted by callback` line. Standard input and the empty file already match.
- **Likely location:** `Original/Protocols/Telnet/Curl.Original.Protocol.Telnet.UnitLibrary/TelnetProtocolHandler.cs`, `TimedOutResult`: the branch for `upload.IsSizeKnownAndFullyRead` keeps `Time-out`; under 8.24.0 that text applies only to an empty upload or none.
- **Acceptance check:** the repro prints `curl: (28) Timeout was reached` and its `-v` contains `* operation aborted by callback`; with an empty file it still prints `Time-out`.

### STD-506: TELNET `%{size_request}` leaves out the option-negotiation bytes curl sends (the rest of STD-465)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TELNET write-out · **Platform:** Windows, Linux
- **Server:** (1) a mock that sends `\xff\xfd\x18\xff\xfb\x01\xff\xfd\x1fhi\xff\xffthere\r\n`, reads until 2 s of silence, then closes; (2) `curlreview/telnetd:1` (`telnetd -F -p 23 -l /bin/sh`) with the input `cat /home/test/hello.txt\nexit\n` (30 bytes).
- **Repro:** `curl -sS -m 5 -T tel.txt -w "[%{exitcode} %{size_download} %{size_upload} %{size_request}]" telnet://127.0.0.1:P`, with `tel.txt` = `ping\nexit\n` (10 bytes) for the mock.
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** the mock's line ends `40]`; telnetd gives `[0 146 30 60]`. Curl counts the negotiation replies it sends.
- **Actual:** the mock's line ends `10]`; telnetd gives `[0 146 30 30]`. A server that does no negotiation already matches.
- **Likely location:** `TelnetProtocolHandler.cs` (`Original/Protocols/Telnet/Curl.Original.Protocol.Telnet.UnitLibrary/`), where the transfer report is built: the request size counts only upload bytes; add the IAC negotiation bytes written to the socket.
- **Acceptance check:** the mock repro ends `40]` and the telnetd repro prints `[0 146 30 60]`, on both platforms.

### STD-507: FTP `-v` leaves out curl's closing lines when no data is transferred or the transfer fails, and orders active-mode lines differently on Linux

- **Severity:** Low · **Confidence:** Confirmed · **Area:** FTP `-v` · **Platform:** Windows, Linux (item 5 Linux only)
- **Server:** `curlreview/vsftpd:1` (`FTPS=off`, user `test`/`test`, a 26-byte `az.txt`, a `sub/` folder).
- **Repro and expected (official curl 8.24.0 Windows, byo-curl 8.24.0), each with `-sv -u test:test`:**
  1. `-I ftp://H/sub/`, `-C 26 ftp://H/az.txt`, `-r 26- ftp://H/az.txt`, `-Q PWD -I ftp://H/`: curl ends with `* Remembering we are in directory "…"` and `* Connection #0 to host H left intact`.
  2. `-r abc ftp://H/az.txt` (also `-r 7-3`, `-r ,`, `-r -0`): `* shutting down connection #0` before `curl: (33) …`.
  3. `--ftp-pret ftp://H/az.txt`: `* PRET command not accepted: 500` and `* shutting down connection #0` before `curl: (84) …`.
  4. `-Q "-DELE nosuch" ftp://H/az.txt`: `* QUOT string not accepted: DELE nosuch` and `* Connection #0 … left intact` before `curl: (21) …`.
  5. Linux, active mode `-P - ftp://H/az.txt`: `* Ready to accept data connection from server` and `* Connection accepted from server` come right after `> RETR`.
- **Actual:** cases 1–4 end without those lines (output and exit codes match). Case 5: the port prints them after `* Getting file with size: 26`, preceded by an extra `* Data conn was not available immediately`.
- **Likely location:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, the early-return paths (`-I`, an already complete download, a range not delivered, PRET and QUOT failures) return before the done/disconnect reporting of the normal RETR path.
- **Acceptance check:** the `-v` output of cases 1–5, with ports and timings masked, is identical to curl 8.24.0's.

### STD-508: FTPS: `-m` expiring during the data connection's TLS handshake gives the wrong message

- **Severity:** Low · **Confidence:** Confirmed · **Area:** FTPS · **Platform:** Windows, Linux
- **Server:** a Python FTP mock with AUTH TLS that answers EPSV, accepts the data TCP connection, sends `150`, and never does the TLS handshake on it.
- **Repro:** `curl -sS -k --ssl-reqd -m 3 -u u:x ftp://127.0.0.1:P/f.txt -w "[%{exitcode},%{response_code}]\n"`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** `curl: (28) connect timeout`; `-v` shows `* connect timeout` and `* shutting down connection #0`.
- **Actual:** `curl: (28) Operation timed out after 3014 milliseconds with 0 out of 5 bytes received`, with `* closing connection #0`. The `--connect-timeout 2` variant matches.
- **Likely location:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpDataConnectLimit.cs` and `FtpSession.cs`: when `-m` ends the transfer while the data connect phase is unfinished, report `FtpTransferMessages.DataConnectTimeout`.
- **Acceptance check:** the repro prints `curl: (28) connect timeout` on both platforms.

### STD-509: RTSP reconnects after the server closed a kept connection; curl 8.24.0 reuses it and fails

- **Severity:** Low · **Confidence:** Confirmed · **Area:** RTSP connection reuse · **Platform:** Windows, Linux
- **Server:** a Python mock that answers `RTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: 5\r\n\r\nhello` and then closes the socket.
- **Repro:** `curl -sv -m 4 rtsp://127.0.0.1:P/x rtsp://127.0.0.1:P/y -w "[%{exitcode},%{num_connects}]"`
- **Expected:** official curl 8.24.0 Windows: `hello[0,1]`, then `* Reusing existing rtsp: connection`, `> CSeq: 0`, `curl: (56) Recv failure: Connection was aborted`, `[56,0]`. byo-curl 8.24.0: the same, ending `curl: (52) Empty reply from server`, `[52,0]`.
- **Actual:** `* Connection 0 seems to be dead, terminating`, a new connection with `CSeq: 1`, `hello[0,1]`, exit 0.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/PoolingConnector.cs` (the dead-connection check, new in this build for HTTP/1.x), as used by `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspProtocolHandler.cs`.
- **Acceptance check:** the second URL prints `[56,0]` (Windows) or `[52,0]` (Linux), after a `Reusing existing rtsp: connection` line.

### STD-510: RTSP `-v` lines missing: "Server auth using" on the first request, and several reply-error lines

- **Severity:** Low · **Confidence:** Confirmed · **Area:** RTSP `-v` · **Platform:** Windows, Linux
- **Server:** Python RTSP mocks, one per port: (a) 401 Basic without `Authorization`, 200 with it; (b) `RTSP/1.0 101 Foo` followed by a 200 in the same write; (c) `RTSP/1.0 100 Continue` with `Content-Length: 3`, then `abc` and a 200; (d) `RTSP/1.0 100 Continue`, then silence.
- **Repro and expected (official curl 8.24.0 Windows, byo-curl 8.24.0):**
  1. `curl -sv -m 4 -u a:b rtsp://127.0.0.1:Pa/x` (and `--digest`): `* Server auth using Basic with user 'a'` (or `Digest`) before the first `> OPTIONS`.
  2. `curl -sv -m 4 rtsp://127.0.0.1:Pb/x`: `{ [52 bytes data]` before `* Empty reply from server`.
  3. `curl -sv -m 4 rtsp://127.0.0.1:Pc/x`: `< abcRTSP/1.0 200 OK` after `* Invalid status line`.
  4. `curl -sv -m 4 rtsp://127.0.0.1:Pd/x`: `* Operation timed out after N milliseconds with 0 bytes received` and `* closing connection #0` before the `curl: (28)` line.
  5. `--anyauth -u a:b` on (a): the blank `< ` line comes after `* setting size while ignoring`.
- **Actual:** the lines of 1–4 are missing; in 5 the port prints the blank `< ` line before `* Ignoring the response-body`. Exit codes and write-out match.
- **Likely location:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspProtocolHandler.cs` (around line 402 reports `ServerAuthUsing` only on the retry path), `RtspReplyReader.cs` (error paths b–d), `RtspVerboseLines.ReportIgnoredBody` (item 5's order).
- **Acceptance check:** the five `-v` outputs, ports and timings masked, equal curl 8.24.0's.

### STD-511: SSH `-v` start-up lines differ from curl 8.24.0

- **Severity:** Low · **Confidence:** Confirmed · **Area:** SFTP/SCP `-v` · **Platform:** Windows, Linux
- **Server:** `linuxserver/openssh-server:10.3_p1-r2-ls244` (user `test`/`test`), run from a folder with no `id_rsa`.
- **Repro:** `curl -sv -k -u test:test sftp://<host>:P/config/az.txt -o out.txt`
- **Expected:** official curl 8.24.0 Windows: `* SSH: private key file ''`, `* SSH: libssh2 cryptography backend: openssl compatible`, `* SSH: no knownhosts file configured`, …, `* SSH: publickey authentication denied: Unable to extract public key from private key file: Unable to open private key file`. curlimages 8.24.0 (Linux): the same first two lines. Curl 8.24.0 prints no `* SSH: user '…'` line; with `--key k` the first line is `* SSH: private key file 'k'`.
- **Actual:** Windows: `* SSH: libssh2 cryptography backend: WinCNG`, then `* SSH: user 'test'`, and `publickey authentication denied: Reason unknown (-1)`. Linux: `* SSH: user 'test'` and no backend line.
- **Likely location:** the SSH session's verbose start-up reporting in `Original/Protocols/Ssh` and `Wire/Ssh` (the `CryptographyBackend` property in `Wire/Ssh/Curl.Ssh.UnitLibrary/Negotiation/SshAlgorithmPreferences.cs`, ADR-0262).
- **Acceptance check:** the first three `* SSH:` lines and the publickey-denied line equal curl 8.24.0's on each platform.

### STD-512: Linux TLS certificate errors: wrong precedence and wrong text for a self-signed server certificate

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS on Linux (seen through gophers and FTPS; `https://` behaves the same) · **Platform:** Linux
- **Server:** `curlreview/geomyidae:1` (self-signed certificate, CN=localhost) as `r4-geo` on a Docker network; also `curlreview/vsftpd:1` with `FTPS=required`.
- **Repro:**
  1. `curl -sS gophers://r4-geo:70/0/hello.txt` (the name does not match the certificate)
  2. `curl -sS --connect-to localhost:70:r4-geo:70 gophers://localhost:70/0/hello.txt` (the name matches)
- **Expected (byo-curl 8.24.0, curlimages 8.24.0):** both print `curl: (60) SSL certificate problem: self-signed certificate`: curl reports the chain problem before the host name.
- **Actual:** 1: `curl: (60) SSL: no alternative certificate subject name matches target hostname 'r4-geo'`. 2: `curl: (60) SSL certificate OpenSSL verify result: self-signed certificate (18)`. The same for `ftp://… --ssl-reqd` and `https://localhost/`. Exit 60 matches.
- **Likely location:** the Linux certificate-verification error mapping (`Transfer/Networking/Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`): check the chain before the host name, and use curl's `SSL certificate problem: %s` text.
- **Acceptance check:** both repros print `curl: (60) SSL certificate problem: self-signed certificate`.

### STD-513: FTP reuse of a control connection the server closed gives a different receive-error message

- **Severity:** Low · **Confidence:** Confirmed · **Area:** FTP · **Platform:** Windows, Linux
- **Server:** a Python FTP mock that sends `226` after the first RETR and closes the control connection 0.2 s later.
- **Repro:** `curl -sS -u u:x ftp://127.0.0.1:P/f.txt ftp://127.0.0.1:P/g.txt -w "[%{exitcode}]"`
- **Expected:** official curl 8.24.0 Windows: the second transfer gives `curl: (56) Recv failure: Connection was reset`; byo-curl 8.24.0: `curl: (56) response reading failed (errno: 11)`. Both print `* shutting down connection #0` under `-v`. When the server closes instead of answering PWD, curl also prints the `* response reading failed …` and `* closing connection #0` info lines.
- **Actual:** Windows `curl: (56) response reading failed (errno: 0)`; Linux `… (errno: 115)`; no `shutting down` line, and no info lines in the PWD case.
- **Likely location:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, the control-connection read-failure path: map socket reset and would-block errors as curl's `Curl_GetFTPResponse` does.
- **Acceptance check:** the second transfer prints `curl: (56) Recv failure: Connection was reset` on Windows and `(errno: 11)` on Linux.

### STD-514: SMTP `%{response_code}` after a timeout before the message body is the last reply code; curl 8.24.0 reports 000

- **Severity:** Low · **Confidence:** Confirmed · **Area:** SMTP write-out · **Platform:** Windows, Linux
- **Server:** a Python SMTP mock that never answers EHLO, MAIL, RCPT, DATA or AUTH (keeping the socket open), one case each.
- **Repro:** `curl -sS -m 2 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h -w "[%{exitcode} %{response_code}]\n"` (plus `-u u:p` for the AUTH stall); also without `-m` at RCPT (exits after 60 s).
- **Expected (official curl 8.24.0 Windows, byo-curl and curlimages 8.24.0):** `[28 000]` in every case. The end-of-data stall keeps `[28 354]`, and a NUL byte in the EHLO reply keeps `[8 220]`. (curl 8.23.0 reported 220/250 here, which is what STD-469 asked for.)
- **Actual:** `[28 220]` at EHLO, `[28 250]` at MAIL, RCPT, DATA and AUTH, also without `-m`.
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSession.cs` and `SmtpMailTransaction.cs`: the timeout path carries `channel.LastReplyCode` (added for STD-469).
- **Acceptance check:** the five stalls print `[28 000]`; the end-of-data stall still prints `[28 354]` and NUL in EHLO `[8 220]`.

### STD-515: a stall waiting for the SMTP end-of-data reply or the IMAP APPEND completion prints "server response timeout"; curl 8.24.0 prints "Timeout was reached"

- **Severity:** Low · **Confidence:** Confirmed · **Area:** SMTP, IMAP · **Platform:** Windows, Linux
- **Server:** Python mocks that read the message (SMTP after `354`, IMAP after `+ go`) and then never reply.
- **Repro:** `curl -sS -m 3 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h -w "[%{exitcode} %{response_code}]\n"`; `curl -sS -m 3 -T mail.txt imap://u:p@127.0.0.1:P/INBOX -w "[%{exitcode}]\n"`; both also without `-m`.
- **Expected (official curl 8.24.0 Windows, byo-curl and curlimages 8.24.0):** `curl: (28) Timeout was reached`, with `[28 354]` / `[28]`, for `-m 1`, `-m 3`, `-m 8` and without `-m` (after about 62 s). System32 8.23.0 printed `server response timeout`.
- **Actual:** `curl: (28) server response timeout`, same codes. Other stalls (RCPT, SELECT, RETR, greeting) correctly keep `server response timeout`, as curl 8.24.0 does.
- **Likely location:** `SmtpMailTransaction.ReadEndOfDataReplyAsync` (`Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/`) and `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapAppend.cs`.
- **Acceptance check:** both repros print `curl: (28) Timeout was reached`, with and without `-m`.

### STD-516: SMTP with invalid login options (`AUTH=NTLM`, `AUTH=BOGUS`) prints an extra `* URL using bad/illegal format or missing URL` line under `-v`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** SMTP `-v` · **Platform:** Windows, Linux
- **Server:** `curlreview/exim:1`, port 25 published on `127.0.0.1:P`.
- **Repro:** `curl -v -u test:test --login-options AUTH=BOGUS --mail-from test@test.local --mail-rcpt test@test.local -T mail.txt smtp://127.0.0.1:P/c.test`
- **Expected (official curl 8.24.0 Windows, byo-curl 8.24.0):** only `curl: (3) URL using bad/illegal format or missing URL`, no `*` line for the error.
- **Actual:** an extra `* URL using bad/illegal format or missing URL` before `* closing connection #0`. IMAP and POP3 do not print it.
- **Likely location:** the SMTP login-option failure path in `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSaslAuthentication.cs` or `SmtpSession.cs`, which logs the failure as an info line.
- **Acceptance check:** the repro's stderr has no `* URL using` line, on Windows and Linux.

### STD-434 (PARTLY FIXED): Linux: `-v` or `--trace` still changes the TLS error text for server-side failures

- **Severity:** Low (was Medium; the cipher-list and `%{ssl_verify_result}` parts are fixed) · **Confidence:** Confirmed (twice) · **Area:** TLS · **Platform:** Linux
- **Server:** (1) a Python TLS mock that answers the ClientHello with a fatal alert 44 (`certificate_revoked`); (2) a server that answers plain HTTP on a TLS port; (3) a mock that sends a truncated handshake record.
- **Repro:** `curl -sS -k https://localhost:P/` against each, then the same with `-v` and with `--trace-ascii /dev/null`.
- **Expected (curl 8.24.0, curlimages and byo-curl):** the same error text with and without tracing: (1) `error:0A000414:SSL routines::ssl/tls alert certificate revoked`; (2) `wrong version number`; (3) under `-v` the line `* TLSv1.3 (OUT), TLS alert, decode error (562):`.
- **Actual:** without tracing the port matches. With `-v` or `--trace-ascii`: (1) `…::sslv3 alert certificate revoked`; (2) `error:0A0003F2 … sslv3 alert unexpected message`; (3) the `decode error (562)` line is missing. Exit codes match.
- **Likely location:** the TLS provider choice in `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.TlsHandshake.cs` and `HandBuiltTlsProvider*`: the provider used when tracing maps alerts and record errors differently.
- **Acceptance check:** each repro prints the same error text with and without `-v`/`--trace-ascii`, and (3) shows `decode error (562)` under `-v`.

### STD-442 (PARTLY FIXED): `-v` over IMAP STARTTLS prints the pinned-key failure line once more than curl

- **Severity:** Low · **Confidence:** Confirmed · **Area:** STARTTLS `-v` · **Platform:** Windows, Linux
- **Server:** an IMAP server with STARTTLS (Dovecot, or a Python mock).
- **Repro:** `curl -v -k --pinnedpubkey "sha256//AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=" "imap://u:p@localhost:P/INBOX" --ssl-reqd`
- **Expected:** `* SSL: public key does not match pinned public key` twice on Windows (System32 8.23.0) and once on Linux (curl 8.24.0). Exit 90.
- **Actual:** 3 times on Windows, 2 times on Linux. Exit 90 matches. The untrusted-certificate case (the original finding) is fixed.
- **Likely location:** the STARTTLS upgrade path shared by IMAP, POP3 and SMTP: the pin failure is logged by both the TLS layer and the protocol's STARTTLS wrapper.
- **Acceptance check:** the repro prints the line twice on Windows and once on Linux.

### STD-444 (NOT FIXED): Windows SslStream route: a server's fatal `certificate_revoked` alert (44) gives "failed to receive handshake"; curl names CRYPT_E_REVOKED

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS alerts · **Platform:** Windows
- **Server:** a Python mock that sends `1503030002022c` (or `1503010002022c`) after the ClientHello.
- **Repro:** `curl -sS -k https://localhost:P/`; also `--cacert root.pem --ssl-no-revoke`, and `-k --tlsv1.2 --tls-max 1.2`.
- **Expected (System32 curl 8.23.0):** exit 35 with an error line ending `CRYPT_E_REVOKED (0x80092010) - The certificate is revoked.` (the full text is in STD-444 of report 2026-12-10T2143).
- **Actual:** `curl: (35) schannel: failed to receive handshake, SSL/TLS connection failed`. `--cacert root.pem` with revocation checks on, and `-k --curves X25519`, match; alerts 48, 42, 40, 70, 120 and close_notify all match.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs` and the SslStream route's alert mapping: alert 44 must map to `CRYPT_E_REVOKED`.
- **Acceptance check:** the three repros print the `CRYPT_E_REVOKED (0x80092010)` line.

### STD-448 (NOT FIXED): Linux `-v` labels the ServerHello of a TLS 1.2 connection `TLSv1.2`; curl prints `TLSv1.3`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS `-v` · **Platform:** Linux
- **Server:** `openssl s_server -tls1_2 -accept P -www -cert leaf.pem -key leaf.key`.
- **Repro:** `curl -v -sS -o /dev/null --cacert root.pem https://localhost:P/`
- **Expected (curl 8.24.0, curlimages and byo-curl):** `* TLSv1.3 (IN), TLS handshake, Server hello (2):` (OpenSSL labels it with the version the client offered).
- **Actual:** `* TLSv1.2 (IN), TLS handshake, Server hello (2):`.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslHandshakeText.cs`, the record-version label of the ServerHello line.
- **Acceptance check:** the repro prints `TLSv1.3 (IN), TLS handshake, Server hello (2)`.

---

## Part B — .NET extended protocols and extension options

Each finding is judged against the port's own help text (`curl --extended-help`), its documentation and ADRs, the protocol's specification, and how the port handles its own other protocols. Never against C curl.

### EXT-215: `--resumable-upload` empties an existing file on a server that does not support resumable uploads, then fails with exit 22

- **Severity:** High (data loss) · **Confidence:** Confirmed (Windows ×3 by the reviewer and once by the orchestrator, Linux ×1) · **Area:** `--resumable-upload` · **Platform:** Windows, Linux
- **Server:** `docker run -d --name dufs -p 127.0.0.1:P:5000 --tmpfs /data:mode=1777 sigoden/dufs:v0.47.0 -A /data` (any plain WebDAV or PUT server behaves the same).
- **Repro:**
  1. `curl -T imp.txt http://127.0.0.1:P/keep.txt` (`imp.txt` = 27 bytes, `IMPORTANT-EXISTING-CONTENT\n`)
  2. `curl --resumable-upload -T up.bin http://127.0.0.1:P/keep.txt -w "[%{http_code} %{exitcode}]\n"` (`up.bin` = 20000 bytes)
  3. `curl -s http://127.0.0.1:P/keep.txt -o /dev/null -w "%{size_download}\n"` (`-o NUL` on Windows)
- **Expected:** `--extended-help` says the option "Uploads an HTTP -T body resumably, by tus 1.0 when the server's OPTIONS offers it and otherwise by draft-ietf-httpbis-resumable-upload". Against a server that supports neither, the existing resource must not be destroyed: either upload the body (the draft's optimistic upload, content in the creation request), or refuse before sending any request that overwrites the resource.
- **Actual:** the port sends `OPTIONS`, then `PUT /keep.txt` with `Upload-Complete: ?0`, `Upload-Length: 20000`, `Content-Length: 0` and no body. The server treats it as an ordinary PUT, truncates the file and answers 201 with no `Location`. The port prints `curl: (22) The server did not create an upload resource: its creation response had no Location, so no upload bytes were sent.` and `[000 22]`. Step 3 prints `0`: the 27-byte file is now empty, and the new body was not stored either. Without `--resumable-upload` the same `-T` stores all 20000 bytes. Orchestrator's Windows run: `before=27`, the same exit-22 message, `after=0`.
- **Likely location:** `Extended/Features/ResumableUpload/Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadTransferHook.cs`, the IETF-draft creation step (ADR-1103, "interop version 6": creation with no body). Either send the body in the creation request (`Upload-Complete: ?1`) when OPTIONS gave no sign of support, or use the draft path only when OPTIONS shows support and otherwise fall back to a plain `-T` upload.
- **Acceptance check:** after steps 1–3, step 3 prints `20000` (or `27` if the port refuses before sending), never `0`; step 2 exits 0, or exits non-zero having sent no PUT.

### EXT-216: a remote `--preproxy` carries the OAuth2 client secret over plain http in clear text, bypassing the plain-http secret refusal

- **Severity:** Medium (credential leak) · **Confidence:** Confirmed (Windows ×1 by the reviewer and once by the orchestrator; Linux ×2, client credentials and device flow) · **Area:** `--oauth2-client-credentials`, `--oauth2-device`, `--preproxy` · **Platform:** Windows, Linux
- **Server:** a SOCKS5 logger bound to a non-loopback address of the machine (`<IP>:PS`) that accepts any CONNECT, records the bytes and answers 500; an HTTP proxy address on `127.0.0.1:PX` (nothing needs to listen there).
- **Repro:** `curl -m 5 --preproxy socks5://<IP>:PS -x http://127.0.0.1:PX --oauth2-client-credentials http://127.0.0.1:P/token --oauth2-client-id offhost --oauth2-client-secret PREPROXYSECRET http://127.0.0.1:P/echo`
- **Expected:** the port's rule (ADR-1546, ADR-1621, the EXT-201 fix), which it already applies to `-x`, `ALL_PROXY`, `http_proxy` and `--socks5-hostname` pointing at a remote host: a client secret goes over plain http only when the request never leaves the machine. So: exit 2, `curl: (2) --oauth2-client-credentials needs an https URL when a client secret is sent, not "http://127.0.0.1:P/token".` The orchestrator confirmed that `-x socks5h://<IP>:PS` with the same token URL gives exactly this refusal.
- **Actual:** the SOCKS server at `<IP>` receives `CONNECT 127.0.0.1:PX`, then in clear text: `POST http://127.0.0.1:P/token HTTP/1.1`, `Authorization: Basic b2ZmaG9zdDpQUkVQUk9YWVNFQ1JFVA==` (`offhost:PREPROXYSECRET`), and `grant_type=client_credentials`. The command exits 8 (`The token endpoint gave an answer curl cannot use: 500 x`) only because the logger answered 500. The device flow (`--oauth2-device … --oauth2-device-url …`) leaks the same way.
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2Configuration.cs:123`, `ProxiedPlainHttpSecretRefusal(proxy, noProxy)`, called from `Options/OAuth2TransferHook.cs:192`: it looks only at `context.Proxy`. Also refuse when a pre-proxy is set whose host is not a loopback literal.
- **Acceptance check:** the repro exits 2 with the "needs an https URL" message and the SOCKS log stays empty; `--preproxy socks5://127.0.0.1:<p>` still works.

### EXT-217: amqp and amqp1 receive acknowledge the message before buffered output is flushed, so a write that fails at flush (exit 23) loses the message (rest of EXT-204)

- **Severity:** Medium (data loss) · **Confidence:** Confirmed (Linux 5 times on RabbitMQ and once on Artemis; Windows twice per protocol) · **Area:** `amqp`/`amqps` (basic.get), `amqp1`/`amqp1s` (receive) · **Platform:** Windows, Linux
- **Server:** `rabbitmq:4.4.0-alpine` with `enabled_plugins` = `[rabbitmq_stomp,rabbitmq_amqp1_0].`, port 5672 on `127.0.0.1:PA`. Also `apache/activemq-artemis:2.44.0-alpine` (`ARTEMIS_USER=au ARTEMIS_PASSWORD=apw ANONYMOUS_LOGIN=false`, AMQP on `127.0.0.1:PR`, durable anycast queue `q1`).
- **Repro (Linux):**
  1. `curl -sS -u guest:guest "amqp://127.0.0.1:PA/%2F/fq1" -d keepme1`; `rabbitmqctl list_queues name messages` shows `fq1 1`.
  2. `curl -sS -u guest:guest 'amqp://127.0.0.1:PA/%2F/fq1' > /dev/full; echo rc=$?` prints `curl: Failed writing body` and `rc=23`.
  3. `list_queues` now shows `fq1 0`.
  4. The same with `amqp1://127.0.0.1:PA/%2Fqueues%2Ffr1`: `rc=23`, `fr1` goes from 1 to 0.
  5. Artemis: `amqp1://127.0.0.1:PR/q1 > /dev/full` (with `-u au:apw`) gives `rc=23`; `artemis queue stat` shows q1 MESSAGE_COUNT 3 → 2 and MESSAGES_ACKED 0 → 1.
- **Repro (Windows, in a `.cmd` file):** publish with `curl -sS -u guest:guest "amqp://127.0.0.1:PA/%%2F/pw1" -d keep-a` and `curl -sS -u guest:guest "amqp1://127.0.0.1:PA/%%2Fqueues%%2Fpw1" -d keep-b`; then `curl.exe -sS -u guest:guest amqp://127.0.0.1:PA/%%2F/pw1 | ping -n 1 127.0.0.1 >nul` and the same with `amqp1://127.0.0.1:PA/%%2Fqueues%%2Fpw1`. Each prints `curl: Failed writing body`, and `pw1` goes from 2 to 0.
- **Expected:** `--extended-help`: amqp "basic.get writes one message's body"; amqp1 "receives one message … and writes its body". The EXT-204 fix (BL-6702, "write the received message before acknowledging it") keeps the message when `-o` cannot be opened. A write that fails at any point must do the same: amqp sends `basic.reject requeue=true`, amqp1 settles `released` — never ack or accept.
- **Actual:** the body goes into a buffered output stream, `WriteOutputAsync` succeeds, and the delivery is acked/accepted. The flush then fails at the end of the transfer, giving exit 23 after the broker has discarded the message. An `-o` naming a directory that does not exist fails at once and keeps the message (the part the EXT-204 fix covers).
- **Likely location:** `Extended/Protocols/Amqp0/Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientFlow.cs`: `WriteThenAcknowledgeAsync` (around line 180) and `WriteOutputAsync` (around line 308). `Extended/Protocols/Amqp1/Curl.Extended.Protocol.Amqp1.UnitLibrary/Client/Amqp1ClientFlow.cs`: `WriteOutputAsync` (around line 291) and the settle at line 242. Flush the output, and catch the flush failure, before `basic.ack` or settling `accepted`.
- **Acceptance check:** after Linux steps 2 and 4, `rabbitmqctl list_queues name messages` still shows `fq1 1` and `fr1 1`, each command still exits 23, and `curl -sS -u guest:guest "amqp://127.0.0.1:PA/%2F/fq1"` then prints `keepme1`. The Windows pipe repro leaves `pw1 2`.

### EXT-218: a stomp subscribe acknowledges with `ack:auto`, so a failed write (exit 23) loses the queued message

- **Severity:** Medium (data loss) · **Confidence:** Confirmed (Windows twice, Linux once) · **Area:** `stomp`/`stomps` subscribe · **Platform:** Windows, Linux
- **Server:** `rabbitmq:4.4.0-alpine` with the STOMP plugin, port 61613 on `127.0.0.1:PS`.
- **Repro:**
  1. `curl -sS -u guest:guest stomp://127.0.0.1:PS/queue/sw3 -d m3` exits 0; `rabbitmqctl list_queues name messages` shows `sw3 1`.
  2. `curl -sS -m 3 -u guest:guest stomp://127.0.0.1:PS/queue/sw3 -o nodir/x -w "[%{exitcode}]\n"` prints `curl: (23) client returned ERROR on write of 2 bytes` and `[23]` (Linux: `-o /nonexistent/x`).
  3. `list_queues` now shows `sw3 0`.
- **Expected:** consistency with the port's own fixes: amqp and amqp1 keep a message whose write fails (BL-6702), and stomp SENDs were made durable so a confirmed message is never lost (ADR-1612). A stomp subscribe should SUBSCRIBE with `ack:client-individual`, ACK only after the body is written, and NACK (or disconnect without ACK) when the write fails. `Documentation/Conformance/Extended/Stomp.md` row STOMP12-Ack-1 is today marked "n/a: curl subscribes with `ack:auto`".
- **Actual:** the SUBSCRIBE frame carries `ack:auto`, so the broker drops the message as soon as it is delivered, and the failed write loses it.
- **Likely location:** `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompClientFlow.cs`, line 54 (`new("ack", "auto")`).
- **Acceptance check:** after step 2, `list_queues` shows `sw3 1`; `curl -sS -m 3 -u guest:guest stomp://127.0.0.1:PS/queue/sw3` then prints `m3` and the queue goes to 0.

### EXT-219: `--http-file` cuts a request-line URL at the space inside `{{$processEnv NAME}}` and fails with exit 3

- **Severity:** Medium · **Confidence:** Confirmed (Windows ×2, Linux ×1) · **Area:** `--http-file` · **Platform:** Windows, Linux
- **Server:** any HTTP server that echoes the request line.
- **Repro:** `t3.http` holding these lines:
  ```
  ### h
  GET http://127.0.0.1:P/echo/h
  X-E: {{$processEnv R6VAR}}

  ### u
  GET http://127.0.0.1:P/echo/u?e={{$processEnv R6VAR}} HTTP/1.1
  ```
  then `R6VAR=envval curl -sS --http-file t3.http` (on Windows `set R6VAR=envval` first).
- **Expected:** `--extended-help`: "Runs the requests in a Visual Studio / VS Code REST Client .http file, with file variables, {{$processEnv}} …". In the REST Client, variables work in the URL as well as in headers, so the second request goes to `/echo/u?e=envval`.
- **Actual:** the header form works (the first request carries `X-E: envval`). The second request is never sent: `curl: (3) nested brace in position 34: http://127.0.0.1:P/echo/u?e={{$processEnv`, exit 3.
- **Likely location:** `Extended/Features/HttpFile/Curl.Extension.HttpFile.UnitLibrary/HttpFileParser.cs:103`, `ReadRequestLine`: `line.Split(' ', …)` runs before variable substitution. Substitute first, or split only on the method and a trailing `HTTP/x` token.
- **Acceptance check:** the repro's second request arrives as `GET /echo/u?e=envval`, and the command exits 0.

### EXT-220: the OAuth2 token request and the `--otel-endpoint` export pick environment proxies by the main URL's scheme, not their own (rest of EXT-202)

- **Severity:** Low (security: a selected proxy is bypassed; an export is lost silently) · **Confidence:** Confirmed (Windows ×2, Linux ×2) · **Area:** `--oauth2-*`, `--otel-endpoint` · **Platform:** Windows, Linux
- **Server:** a logging HTTP proxy on `127.0.0.1:PX`, an HTTPS token server on `127.0.0.1:PT` (certificate under `ca.pem`), an HTTP server on `127.0.0.1:P`.
- **Repro:**
  1. `HTTPS_PROXY=http://127.0.0.1:PX curl --oauth2-token-cache tc1 --cacert ca.pem --oauth2-client-credentials https://127.0.0.1:PT/token --oauth2-client-id pxn --oauth2-client-secret S http://127.0.0.1:P/echo -o o.txt`
  2. `http_proxy=http://127.0.0.1:PX curl --cacert ca.pem --otel-endpoint http://otel.example:PO/v1/traces https://127.0.0.1:PT/k7 -o o.txt`
- **Expected:** the EXT-202 fix (ADR-1546, ADR-1621): no extended feature connects directly when the user selected a proxy, and curl picks the environment proxy by the scheme of the URL being fetched. The https token request uses `HTTPS_PROXY` (the proxy logs `CONNECT 127.0.0.1:PT`); the http export uses `http_proxy` (the proxy logs `POST http://otel.example:PO/v1/traces`).
- **Actual:** 1: the proxy logs nothing; the token POST goes direct (exit 0). 2: the proxy logs nothing; the export goes direct, `otel.example` does not resolve, and the export is dropped silently with exit 0. Conversely, `http_proxy` alone with an http main URL tunnels the https token request through `http_proxy`. With `-x` both requests go through the proxy (that part of EXT-202 is fixed).
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2TransferHook.cs:215` (`Proxy = context.Proxy`) and `Extended/Features/OpenTelemetry/Curl.Extension.OpenTelemetry.UnitLibrary/Otlp/OtlpHttpExporter.cs:49`: both reuse the main transfer's resolved proxy. Resolve the environment proxy for the endpoint's own scheme and host (`-x` still wins).
- **Acceptance check:** in repro 1 the proxy logs `CONNECT 127.0.0.1:PT`; in repro 2 it logs `POST http://otel.example:PO/v1/traces`.

### EXT-205 (PARTLY FIXED): `--log-file` still writes `key=`, `code=` and `Access-Token=` query values in the redirect lines

- **Severity:** Low (credential leak into a log file) · **Confidence:** Confirmed · **Area:** `--log-file`, `--log-level` · **Platform:** Windows, Linux
- **Server:** an HTTP server whose `/redir?to=<path>` answers 302 with `Location: <path>`.
- **Repro:** `curl --log-level verbose --log-file L.log -L "http://127.0.0.1:P/redir?to=/k9%3Fkey%3DKEYSECRET%26code%3DCODESECRET%26access_token%3DATSECRET%26Access-Token%3DD"`, then `grep -n SECRET L.log`.
- **Expected:** the log hides credential query values, as the EXT-205 fix does for `access_token`, `token`, `secret`, `api_key`, `client_secret` and `sig`, and as the port's own OTel redaction list (`OtlpHttpClientSpan.cs`) does for `key`, `code` and separator and case variants.
- **Actual:** `access_token` is `REDACTED`, but `key=KEYSECRET`, `code=CODESECRET` and `Access-Token=D` appear in clear in both the `Location:` line and the `following 302 to …` line.
- **Likely location:** `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CredentialQueryRedactor.cs`: its list has no `key` or `code` and matches no separator variants. Share one list with `OtlpHttpClientSpan.cs`.
- **Acceptance check:** `grep SECRET L.log` prints nothing, and `Access-Token=` shows `REDACTED`, on Windows and Linux.

### EXT-221: `--csharp` and `--powershell` files that embed credentials are created world-readable (644) on Linux

- **Severity:** Low (credential exposure to other local users) · **Confidence:** Confirmed · **Area:** code generation · **Platform:** Linux
- **Server:** any HTTP server.
- **Repro:** with `umask 022`: `curl -sS --csharp gl.cs --powershell gl.ps1 -u u:CGSECRET http://127.0.0.1:P/echo -o /dev/null; stat -c "%a %n" gl.cs gl.ps1; grep Basic gl.cs`
- **Expected:** the protection the port now gives every other file that holds request secrets: `--har` 0600, `--record` 0700/0600, `--log-file` 0600, `--cache-dir` and the token cache 0600 (EXT-206 fix, ADR-1595 decision 4). ADR-1138 says the generated code carries `-u` as `Basic`, `--oauth2-bearer` as `Bearer` and every `-H`.
- **Actual:** `644 gl.cs`, `644 gl.ps1`; `gl.cs` holds `Authorization: Basic dTpDR1NFQ1JFVA==`.
- **Likely location:** `Extended/Features/CodeGeneration/Curl.Extension.CodeGeneration.UnitLibrary/CodeFile.cs`: create the file with `UnixCreateMode` 0600, as `HarTransferHook` does.
- **Acceptance check:** the `stat` prints `600` for both files. Windows is unchanged.

### EXT-222: plugin protocol refusals name options the user did not give (`--netrc-file` shown as `-u`, `--dpop` shown as `-H "DPoP: ..."`)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** plugin protocol `curl-proto-*` · **Platform:** Windows, Linux (shared code)
- **Setup:** a helper `curl-proto-r6ok` on `PATH` that answers `get` and `put`; `dpop.pem` any EC P-256 private key.
- **Repro:**
  1. `printf 'machine host login nu password NETRCSECRET\n' > nrc; curl --netrc-file nrc r6ok://host/p`
  2. `curl --dpop dpop.pem r6ok://host/p`
- **Expected:** ADR-1552 and the EXT-208 fix name the option the user gave (as EXT-208 now does for `--oauth2-client-credentials`): exit 4, naming `--netrc-file` (or `.netrc`), and naming `--dpop`.
- **Actual:** 1: `curl: (4) r6ok:// cannot take -u credentials: the curl-proto helper protocol has no channel for them`. 2: `curl: (4) r6ok:// cannot take -H "DPoP: ...": a curl-proto helper cannot be handed an authorization`. The exit code (4) is right in both, and nothing reaches the helper.
- **Likely location:** `Extended/Protocols/Plugin/Curl.Extended.Protocol.Plugin.UnitLibrary/HelperProtocolHandler.cs`, `OptionRefusal` and `UncarriableOption`.
- **Acceptance check:** the two messages name `--netrc-file` and `--dpop`.

### EXT-223: coap and dns exit 2 "Could not create the output file" for an `-o` that cannot be written; HTTP and the other extended protocols exit 23

- **Severity:** Low · **Confidence:** Confirmed · **Area:** `coap`/`coaps`, `dns` output · **Platform:** Windows, Linux
- **Server:** `curlreview/coap:1` (UDP 5683 on `127.0.0.1:PC`); `coredns/coredns:1.15.0` (53/udp+tcp on `127.0.0.1:PD`, zone `test.local`).
- **Repro:** `curl -sS coap://127.0.0.1:PC/ -o nodir/x -w "[%{exitcode}]\n"`; `curl -sS dns://127.0.0.1:PD/www.test.local -o nodir/x -w "[%{exitcode}]\n"` (Linux: `-o /nonexistent/x`).
- **Expected:** `curl: (23) client returned ERROR on write of N bytes` and `[23]`, as the port's own `http://`, redis, grpc, kafka, nats, stomp, signalr, smb, mqtt5 and amqp give for the same `-o`. Exit 2 means a failed initialisation, which a script would read wrongly.
- **Actual:** `curl: (2) Could not create the output file nodir/x.`, exit 2, and the `-w` output is not written. Writing to `/dev/full` instead exits 23, so the two failure paths disagree.
- **Likely location:** the coap and DnsQuery handlers (`Extended/Protocols/Coap/…/Client/CoapProtocolHandler.cs`, `Extended/Protocols/DnsQuery/…`): the `IOException` from `Hosts/Curl/Curl.Console/DeferredOutputFileStream.cs` `OpenAndWriteAsync` (line 334) is not mapped to `CurlExitCode.WriteError`, as `RedisClientFlow` does at line 165.
- **Acceptance check:** both repros print `curl: (23) client returned ERROR on write of …` and `[23]`, on Windows and Linux.

### EXT-224: `%{size_upload}` is 0 for grpc, signalr and mcp calls the server received and then refused

- **Severity:** Low · **Confidence:** Confirmed (Windows; Linux for all three) · **Area:** write-out for `grpc`/`grpcs`, `signalr`/`signalrs`, `mcp`/`mcps` · **Platform:** Windows, Linux
- **Server:** `ghcr.io/bavix/gripmock:3.23.8` with the review workspace's `docker/gripmock/proto` and `stubs` on `127.0.0.1:PG`; `curlreview/signalr:1` on `127.0.0.1:PSR`; `curlreview/mcp:1` on `127.0.0.1:PM`.
- **Repro:**
  - `curl -sS grpc://127.0.0.1:PG/review.v1.Greeter/SayHello -d '{"name":"alpha"}' -o /dev/null -w "[%{exitcode} up=%{size_upload}]\n"` → `[0 up=16]`; with `-d '{"name":"bad"}'` → `curl: (22) grpc-status 3 (INVALID_ARGUMENT): Validation failed` and `[22 up=0]` (the gripmock log shows the request arrived).
  - `curl -sS signalr://127.0.0.1:PSR/hub -d '{"type":1,"target":"Nope","arguments":[]}' -w "[%{exitcode} up=%{size_upload}]\n"` → `(22) … Method does not exist.` and `[22 up=0]` (a successful Echo gives `up=45`).
  - `curl -sS mcp://127.0.0.1:PM/mcp -d '{"name":"get-sum","arguments":{"a":"x"}}' -w "[%{exitcode} up=%{size_upload}]\n"` → `(22) MCP: the tool reported an error` and `[22 up=0]` (a successful call gives `up=44`).
- **Expected:** the bytes sent. The EXT-198 fix (BL-6715) made mqtt5, stomp, redis, kafka, nats, amqp and amqp1 report the body bytes they sent even when the server refuses them.
- **Actual:** `up=0` whenever the call fails after the request was sent.
- **Likely location:** the result paths of `Extended/Protocols/Grpc/…`, `Extended/Protocols/SignalR/…` and `Extended/Protocols/McpClient/…`, which report the upload size only on success.
- **Acceptance check:** the refused grpc call prints `[22 up=16]`, the signalr call `up=45` (the bytes of its invocation, as on success), and the mcp call the byte length of its request.

### EXT-225: kafka picks SCRAM-SHA-512 when the broker offers both SCRAM mechanisms, so a user with only SCRAM-SHA-256 credentials cannot log in

- **Severity:** Low · **Confidence:** Confirmed (Windows, Linux) · **Area:** `kafka`/`kafkas` SASL · **Platform:** Windows, Linux
- **Server:** `apache/kafka:4.4.0` in KRaft mode, formatted with `kafka-storage.sh format … --add-scram "SCRAM-SHA-256=[name=bob,password=bpw]" --add-scram "SCRAM-SHA-512=[name=carol,password=cpw]"`; a SASL_PLAINTEXT listener with `sasl.enabled.mechanisms=SCRAM-SHA-256,SCRAM-SHA-512` (JAAS `ScramLoginModule required;`) on `127.0.0.1:PK`.
- **Repro:**
  - `curl -sS -u bob:bpw kafka://127.0.0.1:PK/t1 -d x -w "[%{exitcode}]\n"`
  - `curl -sS --login-options "AUTH=SCRAM-SHA-256" -u bob:bpw kafka://127.0.0.1:PK/t1 -d x -w "[%{exitcode}]\n"`
  - `curl -sS -u carol:cpw kafka://127.0.0.1:PK/t1 -d x -w "[%{exitcode}]\n"`
- **Expected:** `--extended-help`: "With -u it logs in with SASL PLAIN, or with SCRAM-SHA-512 or SCRAM-SHA-256 when the broker does not enable PLAIN but offers one (the strongest offered)". Kafka stores SCRAM credentials per mechanism, so a SCRAM-SHA-256 user on a broker that enables both needs a way in: honour `--login-options AUTH=<mech>` (as the port does for IMAP, POP3 and SMTP) or retry with SCRAM-SHA-256 after a SCRAM-SHA-512 refusal.
- **Actual:** bob gets `curl: (67) Kafka SASL SCRAM-SHA-512 authentication failed: … invalid credentials with SASL mechanism SCRAM-SHA-512`, `[67]`, with or without `--login-options`. carol gets `[0]`.
- **Likely location:** `Extended/Protocols/Kafka/Curl.Extended.Protocol.Kafka.UnitLibrary/Client/KafkaClientFlow.cs`, the mechanism selection (comment at lines 36–37), which does not read the login options.
- **Acceptance check:** `curl -sS --login-options "AUTH=SCRAM-SHA-256" -u bob:bpw kafka://127.0.0.1:PK/t1 -d x` exits 0 and the record can be consumed (or, if the fallback is chosen, the plain `-u bob:bpw` command exits 0); carol still exits 0.

### EXT-226: after a `--pinnedpubkey` mismatch, direct-TLS extended protocols report every `%{time_*}` as 0

- **Severity:** Low · **Confidence:** Confirmed (Windows across 7 schemes; Linux for stomps and xmpps) · **Area:** write-out for `stomps`, `amqps`, `amqp1s`, `rediss`, `mqtt5s`, `xmpps`, `mcps` · **Platform:** Windows, Linux
- **Server:** `rabbitmq:4.4.0-alpine` with TLS listeners (5671 on `127.0.0.1:PAT`, 61614 on `127.0.0.1:PST`, certificate for `localhost` from a test CA); `redis:7.4.12-alpine` with `--tls-port`; mosquitto with a TLS listener; Prosody 13 with `c2s_direct_tls_ports`.
- **Repro:** `curl -sSk --pinnedpubkey "sha256//AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=" -u guest:guest stomps://localhost:PST/queue/x -d x -w "[%{exitcode} t=%{time_total} c=%{time_connect}]\n"`; the same against `amqps://localhost:PAT/%2F/x`, `rediss://…/0/PING`, `mqtt5s://…`, `xmpps://…` and `mcps://…`.
- **Expected:** the times measured so far, as the port gives for `https://` with the same bad pin (e.g. `[90 t=0.306034 c=0.048948]`) and for these same schemes when the certificate is untrusted (e.g. `[60 t=0.259538 c=0.004589]`).
- **Actual:** `[90 t=0.000000 c=0.000000]` for every one of these schemes. natss and xmpp STARTTLS do report times on a pin failure.
- **Likely location:** the shared TLS connect path of the extended protocols: the pin-mismatch exception skips the step that records the transfer timings.
- **Acceptance check:** the repro prints non-zero `t=` and `c=` for each scheme, on Windows and Linux.

### EXT-227: `%{time_appconnect}` is 0 after a successful TLS handshake for natss and for xmpp STARTTLS

- **Severity:** Low · **Confidence:** Confirmed (natss on Windows and Linux, xmpp on Windows) · **Area:** write-out for `natss`, `xmpp` STARTTLS · **Platform:** Windows, Linux
- **Server:** `nats:2.15.3-alpine --user bob --pass bpw --tls --tlscert … --tlskey …` on `127.0.0.1:PN`; Prosody 13 (c2s 5222 on `127.0.0.1:PX5`, a `localhost` certificate from a test CA `ca.pem`, user `alice`/`apw`).
- **Repro:** `curl -sSk -u bob:bpw natss://localhost:PN/a.b -d hi -w "[%{exitcode} a=%{time_appconnect}]\n"`; `curl -sS --ssl-no-revoke --cacert ca.pem -u alice:apw xmpp://localhost:PX5/bob@localhost -d hi -w "[%{exitcode} a=%{time_appconnect}]\n"`
- **Expected:** a non-zero `time_appconnect`, as stomps, amqps, rediss, mqtt5s and xmpps give (e.g. `a=0.335381`).
- **Actual:** `[0 a=0.000000]` for both.
- **Likely location:** the in-stream TLS upgrade paths in `Extended/Protocols/Nats/…` and `Extended/Protocols/Xmpp/…`, which do not record the app-connect time.
- **Acceptance check:** both repros print a non-zero `a=` value.

### EXT-228: mcp exits 43 for malformed `-d`; grpc, signalr and socketio exit 2 for the same mistake

- **Severity:** Low · **Confidence:** Confirmed · **Area:** `mcp`/`mcps`/`mcp+stdio` · **Platform:** Windows (shared code)
- **Server:** `curlreview/mcp:1` on `127.0.0.1:PM`.
- **Repro:** `curl -sS mcp://127.0.0.1:PM/mcp -d '{"name":' -w "[%{exitcode}]\n"`
- **Expected:** exit 2, as the port gives for malformed `-d` in its other extended protocols: grpc `(2) -d: the data is not a … message as JSON`, signalr `(2) SignalR: -d must be a JSON object …`, socketio `(2) Socket.IO: the data to emit must be a JSON array …`.
- **Actual:** `curl: (43) MCP: the data must be a JSON object with a string "name" and an optional object "arguments"`, `[43]`. Exit 43 is CURLE_BAD_FUNCTION_ARGUMENT, an internal libcurl error.
- **Likely location:** `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Client/McpProtocolHandler.cs`, line 39 (`CurlExitCode.BadFunctionArgument`).
- **Acceptance check:** the repro prints `[2]`.

---

## Appendix — servers and how this run differed

- **Linux port inside a container:** WSL could not reach mocks bound to Windows `127.0.0.1`, so the mail and file-transfer reviewers ran the Linux port in `curlreview/debian-curl:1` (glibc) with the binary mounted read-only, `--entrypoint` set to it, on the servers' Docker network or with `--add-host host.docker.internal:host-gateway`. Runs that could be done both ways matched.
- **Behaviour now observed that was not documented before:** Kafka SCRAM users can be created with `kafka-storage.sh format --add-scram …`; Kafka SSL works with `ssl.keystore.type=PEM`; the aioquic WebTransport server (`curlreview/webtransport:1`, draft-02 settings) is now refused by the port, which speaks draft-16 only (`SETTINGS_WT_ENABLED` 0x2c7cf000), so `martenseemann/webtransport-go-interop:v0.14.0` is the only working WebTransport server.
