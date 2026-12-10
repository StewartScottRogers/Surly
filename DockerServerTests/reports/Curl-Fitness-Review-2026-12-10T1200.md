# Curl Fitness Review — 2026-12-10T1200

An outside fitness review of the .NET curl port against the original C curl, run as a deep, adversarial pass.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-10 12:00 (local); testing ran 2026-12-10 morning |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `3e981616e147306dd4fb420e37917438abfa49d6` (merge of PR #480, 2026-12-10 03:47 -0700), 111 commits after `d0dfcd3` (report 2026-12-08T2149). `master` had moved on to `7b56646` by the time of the review; the clone was pinned to `3e98161` so the source matches the binaries. |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `3e98161`). Windows `-V`: `curl 8.23.0 (Windows) libcurl/8.23.0 Schannel zlib/1.3.2 WinIDN WinLDAP`. |
| Target version | curl 8.23.0 (ADR-1528, `Gap/Baselines/target.json`), unchanged. |
| Primary reference (Part A) | Windows' own `C:\Windows\System32\curl.exe` 8.23.0 (Schannel, WinLDAP, WinIDN). It has no brotli, zstd, scp/sftp, PSL, NTLM, HTTP/2 or HTTP/3, and RTSP is off at runtime. |
| Secondary references | Git for Windows `curl.exe` 8.22.0 (Schannel, Debug build) for SFTP/SCP, NTLM, PSL, brotli and zstd. **winget curl 8.18.0** (LibreSSL 4.2.1, nghttp2, ngtcp2) for Windows HTTP/2 and HTTP/3: Git for Windows curl has neither. WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2, MIT krb5) for the Linux build. Every 8.18-vs-8.23 difference was checked against curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`, which is also the deciding HTTP/2, HTTP/3, RTSP and TELNET reference. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS, LDAP, Kerberos/Negotiate, DoH, HTTP/1.1 and proxies, HTTP/2, HTTP/3, WebSocket, FTP/SFTP/SCP/TFTP/gopher/RTSP/TELNET, mail, and — **for the first time — Part B** (storage, extension options, messaging and UDP extended protocols). |
| Test servers | Pinned real servers from the review workspace's `TestServers.md`: OpenLDAP 1.5.0, MIT KDC + apache-gssapi, CoreDNS 1.15.0, go-httpbin, squid, gost, go-socks5-proxy, nghttp2, Caddy (HTTP/2, HTTP/3 behind a UDP loss proxy), jmalloc/echo-server, vsftpd, pyftpdlib, ProFTPD, asyncssh, openssh-server, dropbear, dictd, Gophernicus, geomyidae, telnetd, live555, mosquitto 2.1.2 (ACL, TLS, WebSocket), Dovecot 2.4.5, Cyrus 3.10.2, Exim 4.98.2, s3proxy 4.3.0, Azurite 3.38.0, a TLS `registry:2.8.3` behind `cesanta/docker_auth:1.14.0`, RabbitMQ 4.4.0 (AMQP 0-9-1, AMQP 1.0, STOMP, STOMP over TLS), Artemis 2.44.0, Kafka 4.4.0, NATS 2.15.3, Redis 7.4.12, Prosody 13, Samba 4.23.8, libcoap, gripmock, MCP, SignalR, Socket.IO and webtransport-go images. Python mocks: `openssl s_server` 3.5.9 PKIs with CRL and OCSP responders, a 35-payload malformed-TLS-record server, raw HTTP/1.1, CONNECT-proxy, HTTP/2 (hyper-h2), HTTP/3 (aioquic 1.9.3), WebSocket, FTP, TFTP, RTSP, POP3/IMAP/SMTP, DNS, storage, OAuth2, OTLP and `curl-proto-*` helper mocks. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 0 | 12 | 36 | 48 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 3 | 12 | 15 |

Part A counts include five earlier findings that are partly fixed or not fixed (STD-343, STD-374, STD-376, STD-383, STD-387); Part B counts include three partly fixed ones (EXT-182, EXT-184, EXT-186). All are Low.

About 7,200 differential and spec cases were run by 8 parallel reviewers (Windows TLS ~2,300, Linux TLS/LDAP/Kerberos/DoH ~850, HTTP/1.1/CLI/proxies ~950, HTTP/2/HTTP/3/WebSocket ~600 across four clients, file transfer and simple protocols ~1,270, mail ~580, storage and extension options ~330, messaging and UDP extended protocols ~350). Every finding of report 2026-12-08T2149 was re-checked. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced the Part B credential finding EXT-189 on Windows: without `-k` the port exits 60; with `-k` the untrusted token server logged `Authorization: Basic Y2lkOlVOVkVSSUZJRURTRUNSRVQ=` (`cid:UNVERIFIEDSECRET`).

### Protocols

- **Original (C curl) protocols, Part A:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`, `ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss` (`ipfs`/`ipns` are rewritten into HTTP gateway requests).
- **Extended (.NET-only) protocols, Part B:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`, `grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`, `natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`, `stomps`, `webtransport`, `xmpp`, `xmpps`, and the plugin protocol (any scheme served by a `curl-proto-<scheme>` helper on `PATH`). Part B also covers the extension options listed by `curl --extended-help` (`--cache-dir`, `--oauth2-*`, `--otel-*`, `--log-file`, `--har`, `--record`, `--segments`, `--checksum`, `--content-digest`, `--dpop`, `--ratelimit-pace`, `--webdav-*`, `--ws-repl`, …). The list is unchanged since the last report.

### Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: one Medium and four Low security blockers in Part B, and two data-loss findings. Fix the blockers and the port is fit for a public preview.** Part B has no Critical or High finding. All three Part B blockers of report 2026-12-08T2149 are fixed, and Part B now passes on Windows **and** Linux.

**Blockers — fix before any release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-189 | Medium | `-k` for the transfer also disables certificate checks on the OAuth2 token and device endpoints, so the client secret is sent to an unverified server |
| EXT-191 | Low | `-k` for the transfer also disables certificate checks on the `--otel-endpoint` collector |
| EXT-192 | Low | `--log-file` writes `X-Api-Key`, `Ocp-Apim-Subscription-Key` and `X-Auth-Token` values; `--otel-endpoint` exports `access_token` and `client_secret` query values |
| EXT-193 | Low | Linux `--cache-dir` folder and entries are world-readable (755/644), exposing cached authenticated responses to other local users |
| EXT-200 | Low | the plugin protocol's `-u` refusal tells users to put credentials in the URL, which then lands on the helper's command line (visible in the process list) |

**Before claiming ready for release — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-194 | an `mqtt5` publish the broker refuses (ACL) exits 0 and the message is lost |
| EXT-196 | amqp1 (and by the source, amqp) messages are sent non-durable: a publish that exited 0 is gone after a broker restart (Probable) |
| EXT-190 | the OAuth2 token cache ignores the grant type: a device-flow run silently uses an application token, and the reverse (wrong identity) |
| EXT-195 | stomp sends `/name` as the destination, so a plain-named queue cannot be reached and the message lands elsewhere with exit 0 |
| EXT-199 | the plugin protocol silently drops `--oauth2-bearer` and `-H "Authorization: …"` |

**Earlier reports, status now:**
- Report 2026-12-08T2149 (`reports/Done/`). Its Part B blockers EXT-177, EXT-178 and EXT-179 are **all FIXED** (Windows and Linux). Of its "before release" items, EXT-180 and EXT-181 are FIXED, and EXT-182 is PARTLY FIXED: a refused stomp SEND no longer exits 0 (so no silent loss), but without `-m` it now waits forever. Of its other Part B findings, EXT-183, EXT-185, EXT-187 and EXT-188 are FIXED; EXT-184 and EXT-186 are PARTLY FIXED. Its Part A findings: 26 of 33 FIXED (STD-388 by documenting the deviation in ADR-1588); STD-379 is fixed as filed, but the fix broke the Unicode-entry case (STD-390); STD-361 is **withdrawn** (the Windows exit 56 is byte-identical to winget curl 8.18, the only HTTP/3 curl on Windows); STD-343, STD-374, STD-376, STD-383 and STD-387 remain open.
- Reports 2026-12-07T0124 and earlier: their blockers stayed fixed; the areas touching them (redirect credentials, OCSP, cache keys, CONNECT-UDP, storage hashes) were re-exercised without regressions.

**Strengths:**
- **Part B, fixes held up on both platforms:** the OAuth2 flows refuse plain-http token and device endpoints; `--cache-dir` keys on TLS trust, every `-H` field, netrc, Digest and bearer credentials, and stores nothing for storage schemes; s3, gs, az, abfs and abfss refuse tampered `Content-MD5`, `x-amz-checksum-sha256`, `x-goog-hash` and MD5 ETags with no file left (multipart ETags cause no false failure); a nacked amqp publish exits 55.
- **Part B, security:** TLS certificate and host-name checks hold on amqps, amqp1s, stomps (first tested over TLS), rediss, mqtt5s, coaps, grpcs, mcps, signalrs, socketios, webtransport and `--ws-repl` over wss. Storage requests never follow a redirect to another host or to http; oci blob redirects carry no `Authorization`; DPoP proofs are correct; `--har`, `--record` and `--log-file` keep no `-u`, URL password, bearer token, storage key, SAS or client secret; `--webdav-sync` refuses every traversal tried. stomp, nats and redis resist injection; mcp, signalr and socketio honour a proxy with no direct fallback.
- **Part B, data:** real s3proxy, Azurite and registry + docker_auth uploads and downloads are byte-exact (empty, stdin, 16 MiB, 20 MB multipart); large binary payloads round-trip on amqp, smb, coap blockwise and webtransport; broker refusals map to clear exit codes on amqp, amqp1, stomp, kafka, nats, redis, smb, grpc, signalr, socketio and mcp.
- **Part A:** 26 of the last report's 33 Part A findings are fixed. Kerberos/Negotiate (~190 cases, all ccache types, delegation by policy) and the Windows TLS chain, revocation and version matrix (~2,300 cases) match curl; HTTP/3 downloads under 5–15% loss with reordering are hash-correct on all four clients; 140 WebSocket frame-level cases match exactly.

**Limits of this verdict:**
- **Platforms:** Windows x64 and Linux x64 (WSL Ubuntu). No macOS, no Linux arm64.
- **Real servers vs mocks in Part B:** gs and Azure Data Lake were tested against mocks only; amqp 0-9-1 durability was read from the source (RabbitMQ would not restart later in the session); smbs, kafkas, natss and xmpps were not re-run against a trusted CA this time; Kafka SASL, HiveMQ, mcp+stdio against a real server, `--zsync`, `--resumable-upload`, `--sigstore-*`, `--compression-dictionary`, the PKCE flow, refresh-token rotation, `--user-from-keychain`, `--http-file` and `--openapi` were not tested.
- **Not tested in Part A:** NTLM against a real HTTP server; PSL with a real public suffix; KCM ccaches; Windows `--negotiate` with a real KDC (non-domain PC); `--proxy-http2`; HTTP/3 0-RTT and HTTP/3 through a proxy; mid-transfer TLS 1.2 renegotiation; MQTTS; TFTP block-number wraparound; mail NTLM and XOAUTH2.
- **Observed, not reported:**
  - xmpp to an unreachable remote domain exits 0: Prosody reports `remote-server-not-found` only after the stream closed (asynchronous, like an SMTP bounce).
  - `%{response_code}` is `000` for coap (undocumented either way); malformed `-d` bodies exit 43 on mcp but 2 on socketio and grpc.
  - Windows ignores h2/h3 Alt-Svc entries without a version option (ADR-1313, matches System32 curl).
  - No curl (port, System32, 8.23.0) checks `Sec-WebSocket-Accept`.
  - `ldaps://` to a non-LDAP TLS server: System32 curl ignored `-m 6` and hung; the port exits 38.
  - When a URL is rejected with `Bad hostname`, `-w %{url_effective}` prints the URL on the port and nothing on curl (seen once, outside the reviewer's area).

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, 0 High, on Windows **and** Linux — the platform part of the bar is met for the first time — but two data-loss findings remain (EXT-194, EXT-196 Probable), plus five security blockers.

---

## Part A — Original C curl protocols

Compared with C curl (references above). Newest findings first by severity; earlier findings that remain open are at the end.

### STD-390: `--connect-to` written with a Unicode host no longer matches a URL with the same Unicode host (regression from the STD-379 fix)

- **Severity:** Medium · **Confidence:** Confirmed · **Area:** HTTP, `--connect-to` · **Platforms:** Windows, Linux
- **Repro** (any HTTP server on `127.0.0.1:P`):
  `curl -sS -m 5 -o out -w "%{http_code} %{exitcode}\n" --connect-to "bücher.example::127.0.0.1:P" http://bücher.example/echo`
  (the entry `bücher.example:80:127.0.0.1:P` behaves the same).
- **Expected** (System32 curl 8.23.0 and curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`): `200 0`; the server receives `Host: xn--bcher-kva.example`.
- **Actual:** `curl: (6) Could not resolve host: xn--bcher-kva.example`, prints `000 6`. These cases still match curl: punycode entry with a Unicode URL gives 200; Unicode entry with a punycode URL gives exit 6; `BÜCHER.example` entry gives exit 6.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ConnectToMappings.cs`, `IdnFormWhenAlsoUnicode` (commit 29f7d870a). The requested host already arrives in punycode, so `Ascii.IsValid(requested)` is true for a Unicode URL and the Unicode entry is compared raw. Pass the host as the user wrote it, or carry a flag that it was Unicode.
- **Acceptance check:** the repro prints `200 0` on Windows and Linux, and `--connect-to "bücher.example::127.0.0.1:P" http://xn--bcher-kva.example/` still exits 6.

### STD-392: an auth retry of `-T -` with stdin redirected from a regular file resends an empty body with exit 0; curl rewinds stdin and resends the whole file

- **Severity:** Medium (silent wrong upload, exit 0) · **Confidence:** Confirmed · **Area:** HTTP auth retry with upload · **Platforms:** Windows (bash `<`, `cmd /c` `<`), Linux
- **Mock** on `127.0.0.1:P`: reads the whole request body (chunked or Content-Length). Without `Authorization` it answers `401` with `WWW-Authenticate: Basic realm="x"`, keep-alive. With `Authorization` it answers `200` with body `ok len=<received body length>`.
- **Repro** (`25.txt` holds 25 bytes): `curl -sS -m 15 -u u:p --anyauth -T - http://127.0.0.1:P/read401 -w "[%{http_code} %{size_upload} %{exitcode}]\n" < 25.txt` (on Windows also `cmd /c "curl ... < 25.txt"`).
- **Expected** (System32 curl 8.23.0; byo-curl 8.23.0 on Linux): body `ok len=25`, `[200 36 0]`; the server logs a second, authorised PUT carrying all 25 bytes (curl's `lseek` of stdin succeeds on a regular file).
- **Actual** (both builds): `ok len=0`, `[200 5 0]`; the authorised PUT carries a 0-byte chunked body. The pipe form (`type 25.txt | curl …`) correctly matches curl.
- **Likely location:** `Hosts/Curl/Curl.Console/StandardInputUploadStream.cs` (`CanRewind`, `SeekOfStandardInputSucceeds`; ADR-1579 says such stdin "is not rewound"). When stdin is a seekable regular file, seek it to 0 for the resend.
- **Acceptance check:** the repro prints `ok len=25` and `[200 36 0]` on Windows and Linux; the pipe form keeps `ok len=0` on Windows and exit 65 on Linux.

### STD-403: Windows `--ssl-auto-client-cert` on the `--cacert` route presents a personal certificate the server's CA list did not ask for

- **Severity:** Medium (discloses the user's client certificate, an identity, to any server that requests one) · **Confidence:** Confirmed (2 runs × 3 forms) · **Area:** TLS client certificates · **Platforms:** Windows
- **Setup:** `CurrentUser\MY` holds at least one certificate with a private key, no EKU or clientAuth, **not** issued by the test CA (typical of developer machines).
- **Server:** `openssl s_server -quiet -www -accept 127.0.0.1:P -cert ok.pem -key leaf.key -cert_chain int.pem -verify 1 -CAfile chain.pem` where `chain.pem` holds only the test root and intermediate, so the CertificateRequest names those two CAs. The `-www` page shows `Client certificate` or `no client certificate available`.
- **Repro:**
  - `curl -sS --cacert root.pem --ssl-auto-client-cert https://localhost:P/`
  - `curl -sS --cacert root.pem --curves X25519 --ssl-auto-client-cert https://localhost:P/`
  - `curl -sS -k --curves X25519 --ssl-auto-client-cert https://localhost:P/`
  - `curl -sS --proxy-cacert root.pem --proxy-ssl-auto-client-cert -x https://localhost:P http://t.invalid/` (s_server with `-Verify 1 -CAfile chain.pem`)
- **Expected** (System32 curl 8.23.0): `no client certificate available` for every form (Schannel's automatic credential offers only a certificate whose chain reaches a CA the request names); the proxy form exits 56 `schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE …`.
- **Actual:** the page shows `Client certificate` with the user's unrelated personal certificate, exit 0; the proxy form exits 0. Plain `-k --ssl-auto-client-cert` and `--cacert --ssl-no-revoke --ssl-auto-client-cert` (SslStream route) correctly send nothing. With a server that names no CAs, both send a certificate.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HandBuiltTlsProvider.cs` (~line 788) calls `ClientCertificateLoader.Load(..., now)`, which uses `AutomaticClientCertificate.Choose` (the first qualifying certificate, picked before the CertificateRequest is seen). The SslStream route already uses `AutomaticClientCertificate.FirstAcceptedBy(certificates, issuers)`. Defer the choice to the CertificateRequest and filter with `IsAcceptedBy` against its `certificate_authorities`.
- **Acceptance check:** all four repros show `no client certificate available` (proxy form exit 56); against an s_server without `-CAfile` both still send a certificate.

### STD-404: Windows IDN: capital sharp s `ẞ` (U+1E9E) is mapped to `ß` and punycoded; curl 8.23.0 (WinIDN) maps it to `ss` (gap in the STD-367 fix)

- **Severity:** Medium (a different registrable host is contacted, exit 0) · **Confidence:** Confirmed · **Area:** URL host names · **Platforms:** Windows
- **Repro:** a server on `127.0.0.1:P` that echoes the `Host` header; `curl -sS --connect-to ::127.0.0.1:P http://ẞ.example/p`; also `ẞẞ.example`, `xẞy.example`, and `-x http://127.0.0.1:P` instead of `--connect-to`.
- **Expected** (System32 curl 8.23.0): `Host: ss.example`, `ssss.example`, `xssy.example`.
- **Actual:** `Host: xn--zca.example`, `xn--zcaa.example`, `xn--xy-gia.example`, exit 0.
- **Likely location:** `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CurlUrlHostNameMapping.cs`, `AppendMapped`: the transitional deviation map (`ß`→`ss`, `ς`→`σ`) is checked only against the input character; U+1E9E is table-mapped to `ß` and the deviation is never applied to the result. Apply the deviations after table mapping (ADR-1570).
- **Acceptance check:** the three repros log `ss.example`, `ssss.example`, `xssy.example` on Windows; Linux unchanged.

### STD-411: SMTP, IMAP and POP3: a server that never answers QUIT or LOGOUT makes the port wait 120 s past `-m`, and on failure the real exit code is replaced by 28

- **Severity:** Medium · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** mail connection shutdown · **Platforms:** Windows, Linux
- **Mock** (TCP on `127.0.0.1:<p>`): SMTP greets `220 mock\r\n`, answers EHLO `250-mock\r\n250 AUTH PLAIN LOGIN\r\n`, MAIL and RCPT `250 OK`, DATA `354 go ahead`, `250 OK queued` after the `.` line, then reads QUIT and never replies, keeping the socket open. IMAP variant: `* OK mock`, CAPABILITY `* CAPABILITY IMAP4rev1`, every tagged command `<tag> OK`, LOGOUT never answered. POP3 variant: `+OK mock`, AUTH PLAIN `+ ` then `+OK`, RETR returns a short message ending `.\r\n`, QUIT never answered.
- **Repro:**
  - `curl -sS -m 10 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h -w "[%{exitcode}]\n"`
  - failure variant: RCPT answered `550 no such user`; same command with and without `-m 10`
  - `curl -sS -m 10 imap://u:p@127.0.0.1:<p>/` and `curl -sS -m 10 pop3://u:p@127.0.0.1:<p>/1`; IMAP failure variants SELECT `NO` (67), UID FETCH `NO` (78), `-X FOO` answered `NO` (21), APPEND refused (25); POP3 RETR `-ERR` (8)
- **Expected** (System32 curl 8.23.0; WSL 8.18 the same): success prints `[0]` and the process exits within about 1 s; the RCPT failure prints `curl: (55) RCPT failed: 550`, exit 55, in about 1 s; the IMAP/POP3 failures exit 67, 78, 21, 25, 8 at once.
- **Actual:** success prints `[0]` at once but the process does not exit for 120 s, even with `-m 10`. Failure with `-m 10`: `curl: (28) Operation timed out after 10xxx milliseconds with 0 bytes received`, exit 28 (the real code is lost). Failure without `-m`: no output, still running after 170 s.
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpKeptConnection.cs` (`QuitReplyTimeout = 120 s`, `ShutDownAsync`), `SmtpControlChannel.cs` (`QuitAsync`/`QuitOrKeepAsync`); `Original/Protocols/Imap/…/ImapKeptConnection.cs` (`LogoutReplyTimeout = 120 s`), `ImapSession.cs` (`LogoutAndFailAsync`, `LogoutOrKeepAsync`); `Original/Protocols/Pop3/…/Pop3KeptConnection.cs`, `Pop3Session.cs:420`. Bound the QUIT/LOGOUT wait (curl waits about 1 s), respect `-m`, and never replace the transfer's own exit code.
- **Acceptance check:** the success repro exits 0 within 2 s; the failure repro prints `curl: (55) RCPT failed: 550` and exits 55 within 2 s with and without `-m 10`; the IMAP and POP3 variants exit 0, 67, 78, 21, 25, 8 within 2 s.

### STD-412: POP3 RETR cut by a TCP reset exits 0 with a truncated message; curl exits 56

- **Severity:** Medium (silent truncated download) · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** POP3 · **Platforms:** Windows, Linux
- **Mock:** greets `+OK mock`, CAPA `+OK\r\nUSER\r\nSASL PLAIN LOGIN\r\n.\r\n`, AUTH PLAIN `+ ` then `+OK`; to RETR sends `+OK\r\npartial body\r\n`, waits 0.3 s, then resets (`SO_LINGER` on, timeout 0, close) without the `.` terminator.
- **Repro:** `curl -sS -m 10 pop3://u:p@127.0.0.1:<p>/1 -w "\n[%{exitcode}]\n"`
- **Expected** (System32 curl 8.23.0): `partial body`, then `curl: (56) Recv failure: Connection was reset`, exit 56 (Linux: `Connection reset by peer`, 56).
- **Actual:** `partial body`, `[0]`, exit 0, nothing on stderr.
- **Likely location:** `Original/Protocols/Pop3/Curl.Original.Protocol.Pop3.UnitLibrary/Pop3ControlChannel.cs`: `TryFillAsync` catches `IOException` and returns end of stream, so a reset reads like a clean close. (A clean FIN without `.` correctly exits 0 in both.)
- **Acceptance check:** the repro exits 56 with `curl: (56) Recv failure: Connection was reset`; the same mock closing with a FIN still exits 0.

### STD-419: HTTP/2 GOAWAY with an error code before the response: the port re-sends the request 5 times (POST included); curl 8.23.0 sends it once and exits 92

- **Severity:** Medium (a non-idempotent POST is sent six times) · **Confidence:** Confirmed (3 error codes × h2c and TLS, both platforms) · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** a raw-frame h2 mock (hyper-h2) that, after the request HEADERS, sends SETTINGS, SETTINGS ACK, then `GOAWAY(last_stream_id=0, error=PROTOCOL_ERROR (1) | INTERNAL_ERROR (2) | ENHANCE_YOUR_CALM (11))`, waits 0.2 s and closes; it logs each request.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge -d x=1 "http://127.0.0.1:<p>/goaway?when=pre&last=0&code=1" -o NUL -w "[%{exitcode}]\n"`; also `code=11`, `code=2`, and over TLS with `-k --http2`.
- **Expected** (curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`): one request, then `curl: (92) HTTP/2 stream 1 reset by curl (error 0x1 PROTOCOL_ERROR)` (or `0xb ENHANCE_YOUR_CALM`, `0x2 INTERNAL_ERROR`), exit 92. (Only curl 8.18 retries.)
- **Actual:** the mock logs 6 requests, each with the POST body, then `curl: (56) Connection died, tried 5 times before giving up`, exit 56.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs`, `IsRefusal`: any GOAWAY with `LastStreamId < streamId` is treated as a refused stream whatever its error code; only `NO_ERROR` should be retried.
- **Acceptance check:** the repro logs exactly 1 request and exits 92 with curl's line for codes 1, 2, 11; `code=0` still gives 6 requests and `Connection died, tried 5 times before giving up`.

### STD-420: HTTP/2 GOAWAY with an error code that still covers the stream cuts its body short (exit 18); curl finishes the stream

- **Severity:** Medium (data loss) · **Confidence:** Confirmed (3 runs per platform, h2c and TLS) · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** the h2 mock sends `:status 200`, `content-length: 20`; DATA `0123456789` without END_STREAM; `GOAWAY(last_stream_id=1, error=INTERNAL_ERROR)`; DATA `abcdefghij` with END_STREAM; closes.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:<p>/goaway?when=data&last=1&code=2" -w " [%{http_code} %{size_download} %{exitcode}]\n"`; also `code=1`, `code=11`.
- **Expected** (curl 8.23.0 and 8.18): `0123456789abcdefghij [200 20 0]`.
- **Actual:** `0123456789` then `curl: (18) Transferred a partial file`, `[200 10 18]`. With `code=0` the port matches.
- **Likely location:** `Http2StreamConnection.cs`, `GoAwayFailure()` ("a GOAWAY with an error: exit 18 once the final head is in (STD-315)"): a stream at or below `last_stream_id` must keep reading until END_STREAM.
- **Acceptance check:** the repro prints all 20 bytes and `[200 20 0]` for codes 1, 2, 11.

### STD-421: HTTP/3 accepts malformed response fields and applies chunked decoding to an HTTP/3 body

- **Severity:** Medium (silently wrong output) · **Confidence:** Confirmed (2 runs per case, both platforms) · **Area:** HTTP/3 · **Platforms:** Windows, Linux
- **Server:** an aioquic 1.9.3 HTTP/3 mock whose `/hdrs?h=name:value&body=…` adds that field to a `:status 200` response and sends `body` as DATA.
- **Repro:**
  1. `curl -sSk -m 10 --http3-only "https://127.0.0.1:<p>/hdrs?h=transfer-encoding:chunked&body=5%0D%0Ahello%0D%0A0%0D%0A%0D%0A" -w " [%{http_code} %{size_download} %{exitcode}]\n"`
  2. the same with `h=X-Upper:1`, `h=connection:close`, `h=keep-alive:5`, `h=upgrade:foo`, `h=proxy-connection:x`
  3. `/hdrs?nostatus=1` and `/hdrs?status=abc`
- **Expected** (curl 8.23.0): cases 1 and 2 `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_CLOSING`, `[200 0 56]`, no body (RFC 9114 §4.2: connection-specific fields and uppercase names make the message malformed); case 3 `[000 0 56]` with the same text.
- **Actual:** case 1 prints `hello`, `[200 5 0]` (chunked decoding applied to an HTTP/3 body); case 2 exit 0 with the body; case 3 `curl: (95) HTTP/3 stream 0 reset by server (error 0x10e MESSAGE_ERROR)`, though the client sent the reset. The port's HTTP/2 path already rejects all of these with exit 92.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http3StreamConnection.cs`, `ReceiveHeaders`: it checks only `:status`; add the field checks of `Http2StreamConnection.InvalidHeaderFieldReceived`, and never select chunked decoding on HTTP/3.
- **Acceptance check:** all cases exit 56 with `[200 0 56]` (case 3: `[000 0 56]`) and no body, on both platforms.

### STD-422: Windows `ws://` / `wss://` upload (`-T`) stalls against a server that echoes with back-pressure; curl completes

- **Severity:** Medium · **Confidence:** Confirmed (5 runs, 2 servers) · **Area:** WebSocket upload · **Platforms:** Windows (the Linux port matches curl)
- **Server:** an echo server on the Python `websockets` library (`serve(echo, '127.0.0.1', <p>, max_size=None)`, handler `async for m in ws: await ws.send(m)`); a raw-socket echo mock that answers each frame with a blocking `sendall` behaves the same (`jmalloc/echo-server:v0.3.7` was also used).
- **Repro:** `curl -sS -m 15 -T up5m.bin ws://127.0.0.1:<p>/ -o out.bin -w "[%{http_code} %{size_download} %{size_upload} %{exitcode}]\n"` (5 MB random); against the raw mock 1 MB is enough, `ws` or `wss`.
- **Expected** (System32 curl 8.23.0; curl 8.23.0 on Linux): `websockets` server `[101 5000764 5001072 28]` (the whole echo arrives; the timeout is only because the server never closes); raw mock `[101 1048736 1048800 0]`.
- **Actual** (Windows port): `[101 0 0 28]`; against the raw mock, after 4 frames of 64 KB, `curl: (55) Send failure: Connection was reset`. The port does not read while uploading, so both sides block on full socket buffers; `%{size_upload}` is also 0 although 256 KB reached the server.
- **Likely location:** the ws `-T` upload pump (`Original/Protocols/Ws/Curl.Original.Protocol.Ws.UnitLibrary/` or the tool's ws transfer): interleave reads with writes on Windows as on Linux, and count bytes sent in `size_upload`.
- **Acceptance check:** on Windows the repro gives `size_download` 5000764 and `size_upload` 5001072; the raw mock gives `[101 1048736 1048800 0]`.

### STD-429: Windows `--ftp-ssl-ccc` hangs after CCC: the plain-text reply to PWD is never read (exit 28 where curl exits 0)

- **Severity:** Medium · **Confidence:** Confirmed (5 runs; passive and active CCC mode; `127.0.0.1` and `localhost`) · **Area:** FTP explicit TLS, CCC · **Platforms:** Windows (the Linux build passes)
- **Server:** `docker run -d --name x-proftpd -e FTPUSER_PASS=secret -e PASV_MIN_PORT=<D1> -e PASV_MAX_PORT=<D8> -p 127.0.0.1:<P>:21 -p 127.0.0.1:<D1>-<D8>:<D1>-<D8> curlreview/proftpd:1` (ProFTPD 1.3.9e, mod_tls; AUTH TLS allowed, CCC accepted; `hello.txt` holds `hello from proftpd`).
- **Repro:** `curl -sS --ssl-reqd --ftp-ssl-ccc -k --ssl-no-revoke -u ftpuser:secret -m 10 -w "[%{exitcode}]\n" ftp://127.0.0.1:<P>/hello.txt` (adding `--ftp-ssl-ccc-mode active` gives the same).
- **Expected** (System32 curl 8.23.0): `hello from proftpd`, `[0]`; `-v` shows CCC, `200 Clearing control channel protection`, both close_notify alerts, `PWD`, `257 "/home/ftpuser" is the current directory`, EPSV, TYPE, SIZE, RETR, 226.
- **Actual:** `-v` shows `> CCC`, `< 200 Clearing control channel protection`, `schannel: shutting down SSL/TLS connection`, `server close notification received (close_notify)`, `> PWD`, then nothing until `curl: (28) Operation timed out after 10012 milliseconds with 0 bytes received`, exit 28. A logging TCP relay shows the port's bytes equal curl's up to `PWD\r\n`; the server answers the plain-text `257 …\r\n` within 1 ms, and the port never reads it.
- **Likely location:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `ClearControlTlsAsync` (`control.SwitchTo(plaintext)`), and the Windows TLS route's `ClearTlsAsync` in `Transfer/Networking/Curl.Networking.UnitLibrary/HandBuiltTlsConnection.cs`: the reply is probably read through the old TLS reader, or bytes buffered past close_notify are lost. (Same feature as the old STD-007, which failed with exit 81.)
- **Acceptance check:** on Windows the repro prints `hello from proftpd` and `[0]` for both `--ftp-ssl-ccc-mode` values.

### STD-430: RTSP: a 1xx interim reply is taken as the final reply, so the real status and body are lost (exit 0)

- **Severity:** Medium (silently wrong output) · **Confidence:** Confirmed (Windows 5 runs, Linux 2) · **Area:** RTSP · **Platforms:** Windows, Linux
- **Mock:** reads one request and replies `RTSP/1.0 100 Continue\r\nCSeq: <n>\r\n\r\nRTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: 5\r\n\r\nhello` (`<n>` copied from the request), keeping the connection open 5 s.
- **Repro:** `curl -sS -m 4 -w "[%{exitcode} %{response_code} %{size_download}]\n" rtsp://127.0.0.1:<port>/x`; also with `-i`.
- **Expected** (curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`; WSL 8.18 agrees): `hello[0 200 5]`; with `-i` both header blocks (`100 Continue`, then `200 OK`).
- **Actual:** `[0 100 0]`, exit 0; the 200 head and `hello` are never read; with `-i` only the 100 block is printed.
- **Likely location:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspProtocolHandler.cs` (~line 411) calls `RtspReplyReader.ReadHeadAsync` once, with no loop that skips 1xx heads as curl's header parser does.
- **Acceptance check:** the repro prints `hello[0 200 5]`; with `-i` the output has `RTSP/1.0 100 Continue` and `RTSP/1.0 200 OK` before the body.

### STD-391: `%{method}` is PUT or POST when the transfer fails before it starts; curl reports GET (regression from the STD-387 change)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out · **Platforms:** Windows, Linux
- **Repro** (HTTP server on `127.0.0.1:P`; `nonexist.txt` does not exist; `small.txt` exists):
  - `curl -s -T nonexist.txt -w "%{method}/%{exitcode}\n" http://127.0.0.1:P/echo/`
  - `curl -s -F f=@nonexist.txt -w "%{method}/%{exitcode}\n" http://127.0.0.1:P/echo/`
  - `curl -s -T small.txt -w "%{method}/%{exitcode}\n" "http://a b/"`
- **Expected** (System32 curl 8.23.0, byo-curl 8.23.0): `GET/26`, `GET/26`, `GET/3`.
- **Actual:** `PUT/26`, `POST/26`, `PUT/3`.
- **Likely location:** `CurlCommandRunner.RequestMethodOf` in `Hosts/Curl/Curl.Console/CurlCommandRunner.WriteOut.cs`. When no transfer was started, libcurl never set a method, so the fallback must stay GET; use the options-derived method only once a request was set up and then failed (connect or DNS failure, see STD-387).
- **Acceptance check:** the three repros print `GET/26`, `GET/26`, `GET/3`, while `curl -s -T small.txt http://127.0.0.1:1/ -w "%{method}/%{exitcode}\n"` prints `PUT/7`.

### STD-393: `%{http_connect}` is 000 after `-L` follows a redirect inside a reused CONNECT tunnel; curl keeps 200

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out with `-p` · **Platforms:** Windows, Linux
- **Mock proxy** on `127.0.0.1:PX`: answers CONNECT with `HTTP/1.1 200 Connection established` and relays to an HTTP server that answers `/redir` with `302`, `Location: /echo`, Content-Length, keep-alive. (Squid shows the same with `-p -L … /redirect/2` on go-httpbin.)
- **Repro:** `curl -sS -p -L -x http://127.0.0.1:PX "http://ok.example/redir?code=302&loc=/echo" -o out -w "[%{http_code} %{http_connect} %{num_connects}]\n"`
- **Expected** (System32, byo-curl 8.23.0): `[200 200 1]`. **Actual:** `[200 000 1]`.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTransferInfo.cs:56` (`HttpConnectCode = report.ProxyConnectResponseCode`): the follow-up request's report on the reused tunnel has no CONNECT code; carry the connection's CONNECT response code over.
- **Acceptance check:** the repro prints `[200 200 1]`.

### STD-394: `-v` prints an obsolete-folded response header as two lines; curl prints it joined

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP headers, CONNECT replies · **Platforms:** Windows, Linux
- **Mock:** answers `HTTP/1.1 200 OK\r\nX-A: 1\r\n folded\r\nContent-Length: 2\r\n\r\nok`. Proxy variant answers CONNECT with `HTTP/1.1 200 OK\r\nX: a\r\n b\r\n\r\n`.
- **Repro:** `curl -v -sS -o out http://127.0.0.1:P/hdr` and `curl -v -sS -p -x http://127.0.0.1:PX http://hdrfold.example/echo -o out`
- **Expected** (System32, byo-curl 8.23.0): `< X-A: 1 folded` (and `< X: a b`).
- **Actual:** `< X-A: 1` then `<  folded` on its own line. `-D`, `-i`, `%header{x-a}` and `%{header_json}` already match curl.
- **Likely location:** the verbose header writer in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpResponseHeadReader.cs` and `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnel.cs`: write the unfolded header to `-v` as `-D` already does.
- **Acceptance check:** both repros show a single `< X-A: 1 folded` / `< X: a b` line.

### STD-395: `-v` lacks `* Ignore 3 bytes of response-body` for a CONNECT 407 that is not retried

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP proxy CONNECT · **Platforms:** Windows, Linux
- **Mock proxy:** answers CONNECT with `HTTP/1.1 407 P\r\nProxy-Authenticate: Basic realm="p"\r\nContent-Length: 3\r\n\r\nabc`; one variant adds `Connection: close`, the other stays keep-alive.
- **Repro** (no `-U`): `curl -v -sS -m 8 -p -x http://127.0.0.1:PX http://ka407.example/echo -o out`
- **Expected** (System32, byo-curl 8.23.0): `* Ignore 3 bytes of response-body` before `* CONNECT tunnel failed, response 407`.
- **Actual:** no Ignore line; exit 7 is correct. With `-U a:b --proxy-anyauth` the line does appear (the STD-377 fix).
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ConnectTunnelVerboseLines.ReportIgnoredBody` is reached only on the retry path of `HttpProxyTunnel.cs`; call it whenever a 407 body is read or skipped.
- **Acceptance check:** `-v` of the repro has the Ignore line for both variants.

### STD-396: `-v` omits the lines curl writes when it refuses an HTTP/0.9 reply

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/1.1 · **Platforms:** Windows, Linux
- **Mock:** answers any request with `HELLOHTTP/1.1 200 OK\r\n\r\n` and closes (the same bytes after a CONNECT 200 with `Content-Length: 5` and body `HELLO` behave the same).
- **Repro:** `curl -v -sS http://127.0.0.1:P/h09`
- **Expected** (System32, byo-curl 8.23.0): `* Received HTTP/0.9 when not allowed`, `< HELLOHTTP/1.1 200 OK`, `* Invalid response header`, then `curl: (1) Received HTTP/0.9 when not allowed`.
- **Actual:** only the final `curl: (1) …` line; the exit code is correct.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpStatusLine.cs` and the head reader (`HttpTransferMessages.Http09NotAllowed`).
- **Acceptance check:** `-v` of the repro shows the three lines before the error.

### STD-397: a redirect `Location` with a non-canonical IPv4 host (decimal, hex, %-encoded) is not normalised in `%{redirect_url}` / `%{url_effective}`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** redirects, write-out · **Platforms:** Windows, Linux
- **Mock:** answers `302` with `Location: http://2130706433:P2/echo`; variants `http://0x7f.1:P2/x` and `http://127.0.0.%31:P2/echo`.
- **Repro:** `curl -sS -o out -w "%{redirect_url}\n" http://127.0.0.1:P/r1` and `curl -sS -L -o out -w "%{url_effective}\n" http://127.0.0.1:P/r1`
- **Expected** (System32, byo-curl 8.23.0): `http://127.0.0.1:P2/echo` (and `http://127.0.0.1:P2/x`).
- **Actual:** `http://2130706433:P2/echo`, `http://0x7f.1:P2/x`, `http://127.0.0.%31:P2/echo`. The request itself is right (`Host: 127.0.0.1:P2`), and a URL typed on the command line is normalised.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpRedirectLocation.cs`: build the reported URL from the parsed, normalised host.
- **Acceptance check:** both repros print `http://127.0.0.1:P2/…` for all three forms.

### STD-398: `-L` through a 304 that carries a Content-Length body opens a new connection; curl reuses it

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/1.1 connection reuse · **Platforms:** Windows, Linux
- **Mock:** `HTTP/1.1 304 R\r\nLocation: /echo\r\nContent-Length: 5\r\n\r\nmoved`, keep-alive; `/echo` answers 200.
- **Repro:** `curl -sS -L -o out -w "[%{num_connects}]\n" "http://127.0.0.1:P/redir?code=304&loc=/echo"`
- **Expected** (System32, byo-curl 8.23.0): `[1]`; `-v` shows `setting size while ignoring`, `Connection #0 … left intact`, then `Reusing existing http: connection`.
- **Actual:** `[2]`; `-v` shows `shutting down connection #0` then a new `Trying`.
- **Likely location:** `HttpConnectionPersistence.KeepsAlive` and `HttpProtocolHandler.IgnoredBody.cs` (Original/Protocols/Http): the 304 body is read as ignored but the connection is then closed.
- **Acceptance check:** the repro prints `[1]`.

### STD-399: Linux: after the failed rewind of an `--anyauth -T -` pipe upload, `%{num_redirects}` is 0; curl reports 1

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out · **Platforms:** Linux
- **Mock:** reads the whole request body; without `Authorization` answers `401` with `WWW-Authenticate: Basic realm="x"` (keep-alive); with it answers `200 ok len=<n>`.
- **Repro:** `cat 25.txt | curl -sS -u u:p --anyauth -T - http://127.0.0.1:P/read401 -w "[%{http_code} %{num_redirects} %{exitcode}]\n"`
- **Expected** (byo-curl 8.23.0): `[401 1 65]`. **Actual:** `[401 0 65]`. A successful auth retry already reports 1 on both.
- **Likely location:** the `RewindForResend` failure path in `HttpProtocolHandler` (Original/Protocols/Http): count the follow before the seek fails.
- **Acceptance check:** the repro prints `[401 1 65]`.

### STD-400: Linux `%{ssl_verify_result}` is 0 when the CA file cannot be loaded or the handshake fails before verification; curl reports 1

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS write-out · **Platforms:** Linux
- **Server:** `openssl s_server -accept <p> -www -cert leaf.pem -key leaf.key` (RSA leaf for localhost signed by `ca.pem`).
- **Repro:** `curl -sS -m5 -o /dev/null -w "%{ssl_verify_result}\n" <opts> https://localhost:<p>/` with `<opts>` one of:
  - (a) `--cacert junk.pem` (also an empty file, a DER file, a directory, `CURL_CA_BUNDLE=nope.pem`, `SSL_CERT_FILE=nope.pem`), exit 77;
  - (b) `--cacert ca.pem --sigalgs ecdsa_secp256r1_sha256` against the RSA certificate, exit 35;
  - (c) `--cacert ca.pem --cert-status` against `s_server -status_file /dev/null`, exit 35.
- **Expected** (curl 8.18 and 8.23.0): `1` in every case. **Actual:** `0` in (a), (b), (c); exit codes and stderr match. A `--ciphers` mismatch already gives `1`.
- A script reading `ssl_verify_result=0` concludes the certificate was verified.
- **Likely location:** `Transfer/Engine/Curl.Engine.UnitLibrary/TlsVerifyResultRecordingTransferEvents.cs` / `EngineTransferState.cs`: start the value at 1 when the TLS connect starts and change it only when verification has actually run.
- **Acceptance check:** (a), (b), (c) print `1`; a verified connection prints `0`; `-k` against a bad certificate still prints the OpenSSL code.

### STD-401: Linux `-v` TLS trace differs from curl: verify-result lines missing, `[blank] / UNDEF` on refused handshakes, a false "verified" block on a client-cert failure, and line order

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TLS verbose output (OpenSSL dialect) · **Platforms:** Linux
- **Server:** `openssl s_server -accept <p> -www -quiet -cert leaf.pem -key leaf.key` (RSA leaf for localhost signed by `ca.pem`); variants `-tls1_2`, `-Verify 1 -CAfile ca.pem`, `-Verify 1 -CAfile ca.pem -tls1_2`, `-cert expired.pem`.
- **Repro:** `curl -v -s -o /dev/null --cacert <ca> https://localhost:<p>/`
- **Expected** (curl 8.23.0, same in 8.18) vs **Actual**:
  - (a) Verification failure (wrong CA `--cacert ca2.pem`, expired certificate, name mismatch, `--pinnedpubkey` mismatch, `--cert-status`): curl prints `* SSL connection using TLSv1.3 / TLS_AES_256_GCM_SHA384 / X25519MLKEM768 / RSASSA-PSS` and `* SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)` (or `certificate has expired (10)`), and 8.23.0 also `* OpenSSL verify result: 14`. The port prints `… / [blank] / UNDEF`, omits both verify-result lines, and omits `(IN) CERT verify (15)`, `(IN) Finished (20)`, `(OUT) Change cipher spec`, `(OUT) Finished (20)`.
  - (b) TLS 1.2 server that requires a client certificate, none sent (handshake-failure alert, exit 35): curl prints only the alert line and `TLS connect error`. The port first prints `SSL connection using TLSv1.2 / ECDHE-RSA-AES256-GCM-SHA384 / [blank] / UNDEF`, the whole `Server certificate:` block, `OpenSSL verify result: 0` and `SSL certificate verified via OpenSSL.`, which wrongly suggests the handshake completed.
  - (c) Order: curl prints `* ALPN: curl offers h2,http/1.1` before `Client hello (1)` and `* SSL Trust Anchors:` / `CAfile:` after it; the port prints ALPN after the whole handshake trace and Trust Anchors before Client hello.
  - (d) TLS 1.3 client certificate sent: curl prints `(OUT) CERT verify (15)` and `(OUT) Finished (20)`; the port omits both. TLS 1.2: the port adds `* TLSv1.2 (IN), TLS change cipher, Change cipher spec (1):`, which curl never prints. Server close after the response: curl prints `* TLSv1.x (IN), TLS alert, close notify (256):`; the port omits it. TLS 1.3 post-handshake `certificate_required` (exit 56): curl prints `* TLSv1.3 (IN), TLS alert, unknown (628):` and `* OpenSSL SSL_read: …`; the port omits both.
- **Likely location:** (a), (b) `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslHandshakeText.cs` (`ConnectionLine`, null group/signature rendered as `[blank] / UNDEF`; `AddCertificateLines` skips `VerifyResult` when `CertificateRefused`); (c) the ALPN offer line comes from the handshake summary (search `curl offers` in `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.TlsHandshake.cs`); (d) the OpenSSL-dialect record trace in `Transfer/Networking/Curl.Networking.UnitLibrary/`.
- **Acceptance check:** for each case, the `-v` lines matching `^\* (SSL|TLS|ALPN|Cipher|  |OpenSSL)` (dates removed) equal curl 8.23.0's, in the same order; (a) and (b) print no `[blank] / UNDEF` and no "verified via OpenSSL" when verification failed.

### STD-402: Linux `ldap://` URL with a `#fragment` ignores the fragment and succeeds; curl's OpenLDAP backend keeps it in the URL and fails

- **Severity:** Low · **Confidence:** Confirmed · **Area:** LDAP · **Platforms:** Linux (the Windows build matches System32 WinLDAP curl, which also ignores the fragment)
- **Server:** `osixia/openldap:1.5.0` on `localhost:<p>`, admin `cn=admin,dc=example,dc=org` / `admin`.
- **Repro:** `curl -sS -m10 -u cn=admin,dc=example,dc=org:admin "<url>"` for:
  - `ldap://localhost:<p>/dc=example,dc=org??base#frag`: curl 8.18 and 8.23.0 `curl: (3) LDAP local: bad or missing scope`; port prints the entry, exit 0.
  - `ldap://localhost:<p>/dc=example,dc=org#frag`: curl `curl: (39) LDAP remote: search failed No such object`; port prints the entry, exit 0.
  - `ldap://localhost:<p>/dc=example,dc=org?cn?sub?(uid=alice)#x`: curl `curl: (39) LDAP local: ldap_search_ext Bad search filter`; port prints alice's `cn`, exit 0.
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/` (URL parsing, `LdapProtocolHandler.cs`): in the OpenLDAP dialect keep the fragment on the last present LDAP URL part, as curl's openldap.c does when it hands the URL to `ldap_url_parse`; leave the WinLDAP dialect as it is.
- **Acceptance check:** on Linux the three URLs exit 3, 39, 39 with the messages above; on Windows they still return the entries.

### STD-405: Windows IDN: host names WinIDN refuses are accepted and contacted (exit 0 instead of 3)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** URL host names · **Platforms:** Windows
- **Repro:** host-echo server on `127.0.0.1:P`; `curl -sS -m 5 --connect-to ::127.0.0.1:P -w "[%{exitcode}]" "http://<host>/p"` for each host below.
- **Expected** (System32 curl 8.23.0): `curl: (3) URL using bad/illegal format or missing URL`, exit 3, no connection, for every host.
- **Actual** (exit 0; `Host:` sent): `⒈.example` (U+2488) → `xn--tsh.example`; `a․b.example` (U+2024) → `xn--ab-l3t.example`; `a᠎b.example` → `ab.example`; `x\U000E0001.example` → `xn--x-u011m.example`; `münchen..example` → `xn--mnchen-3ya..example`; `.münchen.example` → `.xn--mnchen-3ya.example`; `a。.example` → `a..example`. Pure-ASCII `a..example` and `.a.example` are accepted by both, so only labels that went through IDN conversion differ.
- **Likely location:** `CurlUrlHostNameMapping.cs` (its summary says "Disallowed characters stay as they are"): on Windows refuse disallowed code points, empty labels after mapping, and leading empty labels with exit 3, as `IdnToAscii` does.
- **Acceptance check:** each repro exits 3 with that message and the server sees no request.

### STD-406: Windows `-J`: reserved device names with superscript digits (`COM¹`, `LPT³`, …) are not renamed

- **Severity:** Low · **Confidence:** Confirmed · **Area:** `-J` output naming · **Platforms:** Windows
- **Mock:** answers with `Content-Disposition: attachment; filename="COM\xc2\xb9"` (UTF-8 `COM¹`) and a 4-byte body `body`; variants `COM²`, `COM³`, `LPT¹`, `lpt³.txt`, `com¹.log`, `COM¹ .txt`.
- **Repro** (empty folder): `curl -sS -OJ -w "%{filename_effective}|%{exitcode}\n" http://127.0.0.1:P/d/1`, then again with `--output-dir od` (folder exists).
- **Expected** (System32 curl 8.23.0): `_COM¹|0` writing `_COM¹`; `lpt³.txt` → `lpt³_txt`, `com¹.log` → `com¹_log`, `COM¹ .txt` → `COM¹ _txt`; with `--output-dir od`: `od/_COM¹`.
- **Actual:** `curl: (23) client returned ERROR on write of 51 bytes`, `COM¹|23`, no file (the device was opened); with `--output-dir od`: exit 0 and a file literally named `od\COM¹`; extension cases keep the dot. ASCII `COM1`, `LPT9`, `CON`, `NUL.txt`, `clock$` already match.
- **Likely location:** `Hosts/Curl/Curl.Console/WindowsOutputFileNameSanitizer.cs` (`ReservedDeviceNames`) and `Transfer/Core/Curl.Core.UnitLibrary/Globbing/WindowsOutputFileNameSanitizer.cs` (`ReservedDeviceNameLength`) accept only `'1'..'9'`; add U+00B9, U+00B2, U+00B3.
- **Acceptance check:** the repro prints `_COM¹|0` and writes `_COM¹`; `lpt³.txt` is saved as `lpt³_txt`.

### STD-407: Windows: more malformed server records and alerts get a different Schannel status than curl (same family as STD-370)

- **Severity:** Low (error text; exit 35 matches) · **Confidence:** Confirmed (two full runs, identical 26 differing cases) · **Area:** TLS errors · **Platforms:** Windows
- **Mock:** accepts, reads the ClientHello, `sendall(bytes.fromhex(HEX))`, closes.
- **Repro:** `curl -sS -o NUL <route> https://localhost:P/` with the route named in each row. Lines are `curl: (35) schannel: next InitializeSecurityContext failed: <status>` unless shown.
  - `15090900020228` (alert, record version 0x0909), every route (`--cacert root.pem`, `-k`, `--ssl-no-revoke`, `-k --curves X25519`, `--proxy-cacert`, `-k --tlsv1.0`, `-k --tlsv1.2 --tls-max 1.2`, `--cacert --tlsv1.3`): curl `SEC_E_ILLEGAL_MESSAGE (0x80090326)`; port `SEC_E_INVALID_PARAMETER (0x8009035d)`.
  - `16090900040200000000` (handshake, version 0x0909), `-k --tlsv1.2 --tls-max 1.2`: curl `SEC_E_ILLEGAL_MESSAGE`; port `SEC_E_INVALID_PARAMETER`.
  - `1603030000` (zero-length handshake record), `--cacert`, `-k --curves X25519`, `--proxy-cacert`, `-k --tlsv1.0`, `--cacert --tlsv1.3`: curl `schannel: failed to receive handshake, SSL/TLS connection failed`; port `SEC_E_ILLEGAL_MESSAGE`.
  - `15030300020928` (alert level 9), `--cacert`, `-k --curves X25519`, `--proxy-cacert`, `--cacert --tlsv1.3`: curl `SEC_E_INVALID_TOKEN (0x80090308)`; port `SEC_E_ILLEGAL_MESSAGE`.
  - `8003010001` (SSLv2-format record), `-k`, `--cacert --ssl-no-revoke`, `-k --tlsv1.2 --tls-max 1.2`: curl `SEC_E_INVALID_TOKEN`; port `failed to receive handshake, SSL/TLS connection failed`.
  - `1503030003020a00`, `150303000102` (alert of wrong length), `16020000040e000000` (record version 0x0200), `-k --tlsv1.0`: curl `SEC_E_ILLEGAL_MESSAGE`; port `SEC_E_INVALID_TOKEN`.
  - `15030300020278` (alert 120), `-k --tlsv1.0`: curl `Unknown error (0x80090367) - No common application protocol exists…`; port `SEC_E_ILLEGAL_MESSAGE`.
  - `15030300020100` (warning close_notify), `-k --tlsv1.0`: curl `SEC_E_ILLEGAL_MESSAGE`; port `SEC_I_CONTEXT_EXPIRED (0x00090317)`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`: lines ~372 and ~620 (`ServerRecordVersionAboveTlsException ? SchannelInvalidParameter`) apply the BL-6594 version rule to alert records too; curl gives INVALID_PARAMETER only for a handshake record and not under `--tls-max 1.2`. The other rows need the hand-built record classifier, the `--tlsv1.0` alert mapping (`SchannelReceivedAlertStatuses`), and the SslStream mapping of an SSLv2 header.
- **Acceptance check:** each row prints curl 8.23.0's text.

### STD-408: Windows hand-built route: a TLS 1.3 server that requires a client certificate, when none is sent, gives a socket error text instead of curl's Schannel text

- **Severity:** Low (text; exit 56 matches) · **Confidence:** Confirmed · **Area:** TLS errors · **Platforms:** Windows
- **Server:** `openssl s_server -quiet -www -accept 127.0.0.1:P -cert ok.pem -key leaf.key -cert_chain int.pem -Verify 1 -CAfile chain.pem`
- **Repro:** `curl -sS -o NUL --cacert root.pem https://localhost:P/` and `curl -sS -o NUL --proxy-cacert root.pem -x https://localhost:P http://t.invalid/`
- **Expected:** `curl: (56) schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received (e.g. handshake failed). More detail may be available in the Windows System event log.`
- **Actual:** `curl: (56) Recv failure: Connection was aborted`. The `-k` and `--ssl-no-revoke` routes match.
- **Likely location:** the hand-built read path surfaces the post-handshake certificate_required alert as `SocketError.ConnectionAborted` (`TlsFailureMessages.cs` ~line 257).
- **Acceptance check:** both repros print curl's line.

### STD-409: Windows `-v` host-name lines name the first SAN instead of the matched one, and omit curl's "did not match" and IP lines

- **Severity:** Low (`-v` text) · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platforms:** Windows
- **Server certificate:** SAN `DNS:a.example, DNS:*.b.example, DNS:localhost, IP:127.0.0.1`, served by `openssl s_server`.
- **Repro:** `curl -sv -o NUL --cacert root.pem https://localhost:P/`; `https://127.0.0.1:P/`; `--resolve x.b.example:P:127.0.0.1 https://x.b.example:P/`; `--resolve cn.example:P:127.0.0.1 https://cn.example:P/` (fails).
- **Expected** (System32 curl 8.23.0): `schannel: connection hostname (localhost) did not match against certificate name (a.example)`, the same for `(*.b.example)`, then `… validated against certificate name (localhost)`; for an IP host `schannel: connection hostname (127.0.0.1) matched cert's IP address!`; on a failed match one "did not match" line per name before `CertGetNameString() failed to match …`.
- **Actual:** one `… validated against certificate name (a.example)` (always the first DNS SAN), the same for IP hosts, and no "did not match" lines on failure.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/SchannelVerificationText.cs` (`HostNameLines`/`Lines` use `GetNameInfo(DnsName)` and emit nothing for failed handshakes).
- **Acceptance check:** the four repros print curl's lines exactly.

### STD-410: Windows `-v` prints `schannel: added 1 certificate(s) from CA file` for an MD5-signed server certificate refused during the handshake

- **Severity:** Low (`-v` text) · **Confidence:** Confirmed · **Area:** TLS verbose output · **Platforms:** Windows
- **Server:** an MD5-signed leaf under a test intermediate, `openssl s_server … -cipher DEFAULT@SECLEVEL=0`.
- **Repro:** `curl -sv -o NUL --cacert root.pem https://localhost:P/`; also with `--ssl-revoke-best-effort`, `--tls-max 1.2`, `--curves X25519`.
- **Expected** (System32 curl 8.23.0): no "added … from CA file" line (curl fails in InitializeSecurityContext before loading the file).
- **Actual:** the line is printed before the same `SEC_E_INVALID_TOKEN` error. `--ssl-no-revoke` matches.
- **Likely location:** `SchannelVerificationText.Lines` prints the CA line for every failed handshake; skip it when the failure came before certificate verification.
- **Acceptance check:** the repros' `-v` has no "added" line.

### STD-413: IMAP FETCH literal cut by a TCP reset exits 18; curl exits 56

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** IMAP · **Platforms:** Windows, Linux
- **Mock:** `* OK mock`, CAPABILITY `* CAPABILITY IMAP4rev1`, LOGIN and SELECT OK; to `UID FETCH` sends `* 1 FETCH (BODY[] {50}\r\nhello`, waits 0.3 s, then resets.
- **Repro:** `curl -sS -m 10 "imap://u:p@127.0.0.1:<p>/INBOX/;UID=1" -w "\n[%{exitcode}]\n"`
- **Expected** (System32 curl 8.23.0): `hello`, then `curl: (56) Recv failure: Connection was reset`, exit 56.
- **Actual:** `hello`, then `curl: (18) end of response with 45 bytes missing`, exit 18. A FIN at the same point gives 18 in both, correctly.
- **Likely location:** the IMAP literal reader in `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapSession.cs` / `ImapControlChannel.cs` treats the reset `IOException` as end of stream.
- **Acceptance check:** the repro exits 56 with `Recv failure: Connection was reset`; the FIN variant still exits 18.

### STD-414: a reset on a mail control connection prints "response reading failed (errno: 0)" and loses `%{response_code}`; curl prints "Recv failure: Connection was reset"

- **Severity:** Low (message text) · **Confidence:** Confirmed · **Area:** SMTP, IMAP, POP3 · **Platforms:** Windows, Linux
- **Mocks:** a greeting that is just a reset; IMAP reset on LOGIN; POP3 reset on CAPA; SMTP reset on EHLO, after `354`, or on VRFY.
- **Repro:** `curl -sS -m 10 imap://u:p@127.0.0.1:<p>/` and `curl -sS -m 10 --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h -w "[%{exitcode} %{response_code}]\n"`
- **Expected** (System32 curl 8.23.0): `curl: (56) Recv failure: Connection was reset` (Linux: `Connection reset by peer`); the SMTP reset on EHLO prints `[56 220]`.
- **Actual:** `curl: (56) response reading failed (errno: 0)` on Windows, `(errno: 115)` on Linux; the SMTP EHLO reset prints `[56 000]`. A NUL byte in the EHLO reply also gives `000` where curl gives `220`.
- **Likely location:** `SmtpSessionMessages.cs:33`, `ImapSessionMessages.cs:34`, `Pop3SessionMessages.cs:33` (`response reading failed (errno: …)`): map a `SocketException` with `ConnectionReset` to curl's `Recv failure: <OS text>`, and keep the greeting's code in `%{response_code}`.
- **Acceptance check:** each repro prints `curl: (56) Recv failure: Connection was reset` (Linux: `Connection reset by peer`); the SMTP EHLO case prints `[56 220]`.

### STD-415: after a mail reply holding a NUL byte (after the greeting), curl 8.23.0 sends QUIT or LOGOUT; the port closes without it

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs) · **Area:** SMTP, IMAP, POP3 · **Platforms:** Windows (the Linux reference 8.18 has no NUL check)
- **Mocks** (logging the commands they receive): SMTP `MAIL` answered `250 o\x00k` (or `-X FOO` answered `250 a\x00b`, or end-of-data `250 o\x00k`); IMAP `-X FOO` answered `* FOO a\x00b` (or SELECT `* 1 EXI\x00STS`, or a tagged `O\x00K` after a literal); POP3 RETR status `+OK a\x00b`.
- **Repro:** `curl -sS --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h`; `curl -sS -X FOO imap://u:p@127.0.0.1:<p>/`; `curl -sS pop3://u:p@127.0.0.1:<p>/1`
- **Expected** (System32 curl 8.23.0): exit 8 `NUL byte in server response line`, and the mock logs a final `QUIT` (SMTP, POP3) or `A00n LOGOUT` (IMAP).
- **Actual:** exit 8 with the same text, but no QUIT or LOGOUT is sent.
- **Likely location:** `SmtpControlChannel.cs` (`SmtpNulByteInReplyException` path) and `SmtpCommandTransfer.cs:35`, whose comment says "a reply line holding a NUL byte exit 8, none with QUIT" (measured on 8.21; 8.23.0 sends it); the NUL paths in `ImapSession.cs` and `Pop3Session.cs`.
- **Acceptance check:** each mock's log ends with `QUIT` or `LOGOUT`, still with exit 8.

### STD-416: IMAP `-X` custom command answered with a `+` continuation fails with exit 8; curl ignores the continuation

- **Severity:** Low · **Confidence:** Confirmed · **Area:** IMAP custom requests · **Platforms:** Windows
- **Repro** (Dovecot 2.4.5, user `u`, password `pass`):
  - `curl -sS -m 5 -X IDLE "imap://u:pass@127.0.0.1:<p>/INBOX" -w "[%{exitcode}]\n"`
  - `curl -sS -m 5 -X "APPEND INBOX {5}" "imap://u:pass@127.0.0.1:<p>/" -w "[%{exitcode}]\n"`
  - Mock: after LOGIN, `A003 FOO` is answered `+ more please\r\nA003 OK\r\n`; `curl -sS -X FOO imap://u:p@127.0.0.1:<p>/`
- **Expected** (curl 8.23.0, which ignores continuations when a custom request is set: `imap_endofresp` checks `!imap->custom`): Dovecot `curl: (28) Operation timed out after 5xxx milliseconds…`, exit 28; mock exit 0, then LOGOUT.
- **Actual:** `curl: (8) Unexpected continuation response`, exit 8, in all three, and no LOGOUT.
- **Likely location:** `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapSession.cs` / `ImapResponse.cs` (`ImapSessionMessages.UnexpectedContinuation`) on the custom-request path. Ignore `+` when `-X` is set, or record the deviation in an ADR as ADR-1588 did.
- **Acceptance check:** the mock repro exits 0 and sends LOGOUT and the Dovecot `-X IDLE` repro exits 28; or an ADR records the deviation.

### STD-417: `%{method}` for mail transfers is GET with `-d` or `-I`, and wrong for failures before the transfer starts

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out, IMAP, POP3, SMTP · **Platforms:** Windows
- **Repro:**
  - `curl -sS -d x "imap://u:pass@127.0.0.1:<p>/INBOX/;UID=1" -w "%{method}\n"` (Dovecot); `curl -sS -d x pop3://u:pass@127.0.0.1:<p>/1 -w "%{method}\n"`
  - `curl -sS -I pop3://u:pass@127.0.0.1:<p>/1 -w "%{method}\n"`; `curl -sS -I smtp://127.0.0.1:<p>/h -w "%{method}\n"` (Exim)
  - `curl -s -T nonexist.eml smtp://127.0.0.1:1/h -w "%{method}/%{exitcode}\n"`
  - `curl -s -F "=<nonexist" smtp://127.0.0.1:1/h -w "%{method}/%{exitcode}\n"`
  - `curl -s -F "=(;type=multipart/alternative" -F "=)" smtp://127.0.0.1:1/h -w "%{method}/%{exitcode}\n"`
- **Expected** (System32 curl 8.23.0): `POST`, `POST`, `HEAD`, `HEAD`, `GET/26`, `GET/26`, `POST/7`.
- **Actual:** `GET`, `GET`, `GET`, `GET`, `PUT/26`, `POST/26`, `GET/7`. Mail failures after connecting (SMTP 535, 550; IMAP APPEND `NO`) also print `GET` where curl prints `PUT`.
- **Likely location:** `Hosts/Curl/Curl.Console/CurlCommandRunner.WriteOut.cs`, `ReportWriteOutInfo` / `RequestMethodOf`: the mail handlers' reports carry `Method = "GET"` even for `-d`, `-I` and `-T`, so the options fallback never runs; a transfer the tool abandons before it starts (unreadable `-T` or `-F` file) should report `GET`. (The HTTP side is STD-387 and STD-391.)
- **Acceptance check:** the commands print `POST`, `POST`, `HEAD`, `HEAD`, `GET/26`, `GET/26`, `POST/7`.

### STD-418: `%{scheme}` is set when `--disallow-username-in-url` rejects the URL; curl leaves it empty

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out · **Platforms:** Windows
- **Repro:** `curl -sS --disallow-username-in-url pop3://u:p@127.0.0.1:1/ -w "[%{exitcode} s=%{scheme}]\n"` (also `imap://`, `http://`)
- **Expected** (System32 curl 8.23.0): `[67 s=]`. **Actual:** `[67 s=pop3]` (and `imap`, `http`).
- **Likely location:** `Hosts/Curl/Curl.Console/CurlCommandRunner.WriteOut.cs`, `ReportWriteOutInfo`: `HasNoConnectionSchemeOrReferer` is not set for this early rejection.
- **Acceptance check:** the repro prints `[67 s=]` for each scheme.

### STD-423: HTTP/2 WINDOW_UPDATE overflow, PING on a stream, or SETTINGS on a stream exit 16; curl exits 92 with its invalid-frame line

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** the raw-frame mock, after the request, sends (a) `WINDOW_UPDATE` on stream 1 with increment 0x7fffffff, (b) `PING` (8 bytes, not ACK) on stream 1, or (c) `SETTINGS {MAX_CONCURRENT_STREAMS=10}` on stream 1; waits 0.3 s; answers normally.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge http://127.0.0.1:<p>/wuover -o NUL -w "[%{exitcode}]\n"`; likewise `/pingsid`, `/badsettings?kind=sid`.
- **Expected** (curl 8.23.0 and 8.18): (a) `curl: (92) [HTTP2] [1] received invalid frame: FRAME[WINDOW_UPDATE, incr=2147483647], error -524: Flow control error`; (b) `curl: (92) [HTTP2] [1] received invalid frame: FRAME[PING, len=8, ack=0], error -505: Protocol error`; (c) `curl: (92) [HTTP2] [1] received invalid frame: FRAME[SETTINGS, len=6], error -505: Protocol error`.
- **Actual:** (a) `curl: (16) nghttp2 shuts down connection with error 3: FLOW_CONTROL_ERROR`; (b), (c) `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`.
- **Likely location:** the HTTP/2 frame reader under `Wire/Http2/` and the invalid-frame path `Http2StreamConnection.cs` gained for STD-339; route these three violations there.
- **Acceptance check:** each repro prints the matching curl line and exits 92.

### STD-424: HTTP/2 HEADERS without `:status` exits 8; curl 8.23.0 exits 92

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** the mock answers with a HEADERS frame (END_HEADERS) without `:status`, then DATA.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:<p>/hdrs?nostatus=1" -o NUL -w "[%{exitcode}]\n"`
- **Expected** (curl 8.23.0): `curl: (92) [HTTP2] [1] received invalid frame: FRAME[HEADERS, len=0, hend=1, eos=0], error -532: Violation in HTTP messaging rule`.
- **Actual:** the same text with `curl: (8)` and exit 8.
- **Likely location:** the missing-`:status` branch in `Http2StreamConnection.cs`.
- **Acceptance check:** the repro exits 92.

### STD-425: HTTP/2 CONTINUATION interrupted by a DATA frame: `%{http_code}` is 000; curl reports 200

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** the mock sends HEADERS (no END_HEADERS) with the first 10 bytes of the `:status 200` block, then DATA `oops`, then CONTINUATION with the rest.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge http://127.0.0.1:<p>/contbad -o NUL -w "[%{http_code} %{exitcode}]\n"`
- **Expected** (curl 8.23.0 and 8.18): `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`, `[200 16]`. **Actual:** same message, `[000 16]`.
- **Likely location:** header-block assembly in `Http2StreamConnection.cs`: as in the STD-362 fix, record `:status` from the decoded part before failing.
- **Acceptance check:** the repro prints `[200 16]`.

### STD-426: HTTP/2 GOAWAY(NO_ERROR, last 0) after the response head, then a normal close: the port prints the Linux reset text; curl prints "Failure when receiving data from the peer"

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** the mock sends `:status 200`, `content-length: 20`, then GOAWAY(NO_ERROR, last_stream_id 0), waits 0.2 s, closes.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:<p>/goaway?when=hdr&last=0&code=0" -o NUL -w "[%{http_code} %{exitcode}]\n"`
- **Expected** (curl 8.23.0; winget 8.18 on Windows): `curl: (56) Failure when receiving data from the peer`, `[200 56]`.
- **Actual:** `curl: (56) Recv failure: Connection reset by peer` (Linux errno wording, also on Windows), `[200 56]`.
- **Likely location:** `HttpTransferMessages.Http2GoAwayReceiveFailure`, used by `Http2StreamConnection.Refused` and `GoAwayFailure`.
- **Acceptance check:** the repro prints `Failure when receiving data from the peer`.

### STD-427: HTTP/2 header block of about 100 KB in CONTINUATION frames exits 100; curl exits 56

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2 · **Platforms:** Windows, Linux
- **Server:** the mock answers `:status 200` plus `x-big: <100×1024 'a'>`, HPACK-encoded and split into 16384-byte HEADERS/CONTINUATION frames, then DATA.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge "http://127.0.0.1:<p>/bighdrc?kb=100" -o NUL -w "[%{http_code} %{exitcode}]\n"`
- **Expected** (curl 8.23.0, h2c and TLS): `curl: (56) Error receiving HTTP2 header: 100(A value or data field grew larger than allowed)`, `[200 56]`.
- **Actual:** `curl: (100) A value or data field grew larger than allowed`, `[200 100]`. At `kb=200` both give exit 16 COMPRESSION_ERROR.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpResponseHeadBuilder.cs:177` throws `CurlExitCode.TooLarge` for HTTP/2; map it to `RecvError` with curl's `Error receiving HTTP2 header: 100(...)` prefix.
- **Acceptance check:** the repro prints curl's text and `[200 56]`.

### STD-428: HTTP/3 connect-failure messages differ from curl 8.23.0

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/3, QUIC TLS · **Platforms:** Windows, Linux
- **Server:** the aioquic mock, and `caddy:2.11.9-alpine` reached by IP (no SNI).
- **Repro, expected (curl 8.23.0) and actual:**
  - (a) `curl -sSk -m 10 --http3-only --curves secp521r1 https://127.0.0.1:<p>/`: curl `curl: (7) Failed to connect to 127.0.0.1:<p> after N ms: Could not connect to server`; port `curl: (7) The server closed the QUIC connection with TLS alert HandshakeFailure (ClientHello has no supported key share).`
  - (b) `--curves bogus123` and (c) `--tls13-ciphers TLS_BOGUS` (with `--http3-only`): curl `curl: (59) Failed to connect to 127.0.0.1:<p> after N ms: Could not use specified SSL cipher`; port `failed setting curves list: 'bogus123'` and `failed setting TLS 1.3 cipher suite: TLS_BOGUS` (these match 8.18 and the TCP path, not 8.23.0's QUIC path).
  - (d) a server that closes with TLS alert InternalError (Caddy by IP): curl `Could not connect to server`; port `The server closed the QUIC connection with TLS alert InternalError.`
  - (e) `--http3 --tls-max 1.2` to a UDP-only port: curl `(35) ... Could not connect to server`; port `(35) ... SSL connect error`.
- **Likely location:** `Wire/Quic/Curl.Quic.UnitLibrary/QuicHandshakeFailures.cs`, and `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs` (`CurvesListRefused`, ~line 1068) when the dial is QUIC.
- **Acceptance check:** (a)–(e) print curl 8.23.0's text with the same exit codes.

### STD-431: RTSP `%{response_code}` is 000 instead of the parsed status when Content-Length is invalid

- **Severity:** Low · **Confidence:** Confirmed · **Area:** RTSP · **Platforms:** Windows, Linux
- **Mock:** replies `RTSP/1.0 200 OK\r\nCSeq: <n>\r\nContent-Length: -1\r\n\r\n`.
- **Repro:** `curl -sS -m 4 -w "[%{exitcode} %{response_code}]\n" rtsp://127.0.0.1:<port>/x`
- **Expected** (byo-curl 8.23.0): exit 8, `[8 200]`. **Actual:** same exit and stderr, `[8 000]`.
- **Likely location:** `RtspReplyHeadParser.cs` / `RtspReplyReader.ReadHeadAsync` (Original/Protocols/Rtsp): pass the status code on when the head is rejected for its Content-Length.
- **Acceptance check:** the repro prints `[8 200]`.

### STD-432: TELNET `%{size_upload}` and `%{size_download}` differ from curl on each platform

- **Severity:** Low · **Confidence:** Confirmed · **Area:** TELNET write-out · **Platforms:** Windows, Linux
- **Mocks:** "close" sends `hello\r\n`, reads until the client is silent for 2 s, then closes; "hold" sends `hello\r\n` and keeps reading for 10 s. Input `t.txt` = `ping\nexit\n` (10 bytes).
- **Repro:** `curl -sS -m <s> -T t.txt -w "[%{exitcode} %{size_download} %{size_upload}]\n" telnet://127.0.0.1:<port>` with `-m 5` against "close" and `-m 2` against "hold".
- **Expected vs actual:** Windows timeout ("hold"): System32 8.23.0 `[28 7 0]`, port `[28 7 10]`. Linux success ("close"): WSL 8.18 and byo-curl 8.23.0 `[0 14 10]`, port `[0 7 0]`. Linux timeout: byo-curl 8.23.0 `[28 14 10]`, port `[28 7 10]`. Windows success matches (`[0 7 0]`). (curl's 14 counts the 7 received bytes twice.)
- **Likely location:** `Original/Protocols/Telnet/Curl.Original.Protocol.Telnet.UnitLibrary/TelnetProtocolHandler.cs`, the counters reported when the transfer ends.
- **Acceptance check:** each case prints curl's values on that platform, or an ADR records reporting the true byte counts as a deliberate deviation.

### STD-343 (PARTLY FIXED): Windows `-v` prints the close_notify line in the wrong place on TLS 1.3

- **Severity:** Low · **Confidence:** Confirmed (6/6 runs on TLS 1.3; TLS 1.2 is racy in curl itself) · **Area:** TLS verbose output · **Platforms:** Windows
- **Fixed part:** `--ssl-no-revoke` now matches.
- **Server:** `openssl s_server -quiet -www -accept 127.0.0.1:P -cert ok.pem -key leaf.key -cert_chain int.pem` (TLS 1.3).
- **Repro:** `curl -sv -o NUL --cacert root.pem https://localhost:P/` and `curl -sv -o NUL -k https://localhost:P/`
- **Expected** (System32 curl 8.23.0, both forms): `Request completely sent off`, two "remote party requests renegotiation … renegotiated" blocks, `* schannel: server close notification received (close_notify)`, `< HTTP/1.0 200 ok`.
- **Actual:** with `--cacert` the close_notify line comes right after `Request completely sent off`, before both renegotiation blocks; with `-k` it comes after `{ [4553 bytes data]`, just before `server indicated shutdown in a prior call`.
- **Likely location:** the hand-built read path in `HandBuiltTlsProvider` logs close_notify when the record is buffered, ahead of earlier post-handshake records; the SslStream route logs it when the application reads past the body.
- **Acceptance check:** both repros print close_notify immediately before `< HTTP/1.0 200 ok`.

### STD-374 (NOT FIXED): Linux file options accept a dangling symlink; curl refuses it as "does not exist" with exit 2 (now also 5 more options)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** command line · **Platforms:** Linux
- The fix commit b270da45d is in the reviewed build, but the binary still accepts the link.
- **Repro:**
  ```
  ln -s /nonexistent/x.pem dangle.pem
  curl -sS -m5 --cacert dangle.pem https://localhost:1/
  ```
  Also `--crlfile dangle.pem`, `--proxy-cacert dangle.pem`, `--proxy-crlfile dangle.pem`, `--knownhosts dangle.pem`, `--netrc-file dangle.pem` (each with `https://localhost:<p>/`). A relative target (`ln -s nothere d3`) and an absolute link path behave the same.
- **Expected** (curl 8.18 and 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`), exit 2, no connection attempt:
  ```
  curl: The file 'dangle.pem' provided to --cacert does not exist
  curl: option --cacert: is badly used here
  curl: try 'curl --help' or 'curl --manual' for more information
  ```
  (the same for each option named).
- **Actual:** the option is accepted and the transfer runs: `--cacert` gives `(7) Failed to connect` with no server and `(77) error adding trust anchors from file: dangle.pem` with one; `--crlfile` gives `(82) error loading CRL file`; `--netrc-file` gives `(26) .netrc error: no such file`; `--proxy-cacert`, `--proxy-crlfile` and `--knownhosts` succeed with 200, exit 0. A missing regular file is refused correctly.
- **Likely location:** `CommandLine/Cli/Curl.Cli.UnitLibrary/CommandLineParser.cs`, `PathExistsFollowingLinks` / `FinalLinkTargetOnDisk` (about lines 786–813). `Path.Exists` is true for a broken link on Unix, and `FileInfo.ResolveLinkTarget(returnFinalTarget: true)` likely returns something it still sees. `FitnessStd374Tests` injects a fake resolver and never touches the real file system. Check with a `stat()` that follows links, and route the other five options through the same check.
- **Acceptance check:** on Linux each of the six options with `dangle.pem` prints the three lines above and exits 2; an integration test uses a real symlink.

### STD-376 (PARTLY FIXED): `-v` omits the reply line of a CONNECT response whose first line is not a valid status line

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP proxy CONNECT · **Platforms:** Windows, Linux
- **Fixed part:** all five modes now exit 8 with `Invalid response header`.
- **Mock proxy:** answers CONNECT with one of `SSH-2.0-OpenSSH\r\n`, `garbage line\r\n\r\n`, `HTTP/2 200\r\n\r\n`, `HTTP/0.9 200 OK\r\n\r\n`, `HTTP/1.1 2000 OK\r\n\r\n`, then closes.
- **Repro:** `curl -v -sS -m 8 -p -x http://127.0.0.1:PX http://garbage.example/ -o out`
- **Expected** (System32, byo-curl 8.23.0): `< garbage line` (or `< SSH-2.0-OpenSSH`, …), then `* Invalid response header`, `curl: (8) Invalid response header`.
- **Actual:** the same without the `< …` line.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnel.cs` (`ParseStatusCode`): write the received line as a header-in line before failing.
- **Acceptance check:** for all five modes `-v` has `< <line>` directly before `* Invalid response header`.

### STD-383 (PARTLY FIXED): `Expect: 100-continue` with a 102 reply: `-v` prints the 102 after the wait and upload lines; curl prints it when it arrives

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP Expect · **Platforms:** Windows
- **Fixed part:** a 417 to a user-supplied `Expect` is retried (`[417 47]` matches); the 102 no longer ends the wait early (about 1 s, `Done waiting for 100-continue`).
- **Mock:** on a request with `Expect`, sends `HTTP/1.1 102 Processing\r\n\r\n`, then reads the body and answers 200.
- **Repro:** `curl -v -sS -d @small.txt -H "Expect: 100-continue" http://127.0.0.1:P/102 -o out` (`small.txt` = 11 bytes)
- **Expected** (System32, byo-curl 8.23.0): `< HTTP/1.1 102 Processing`, `<`, `* Done waiting for 100-continue`, `* upload completely sent off: 11 bytes`, `< HTTP/1.1 200 OK`.
- **Actual:** `* Done waiting…`, `* upload completely sent off…`, then `< HTTP/1.1 102 Processing`, `< HTTP/1.1 200 OK`.
- **Likely location:** `HttpContinueWaitConnection.cs` (Original/Protocols/Http): report the interim head as soon as it is read during the wait.
- **Acceptance check:** the `-v` order of the repro matches curl's.

### STD-387 (NOT FIXED): `%{method}` is GET when an upload, POST or HEAD fails to connect; curl reports PUT, POST or HEAD

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out · **Platforms:** Windows, Linux
- **Repro:** `curl -s -T f http://127.0.0.1:1/x -w "%{method}/%{exitcode}\n"`; also `-d x`, `-F a=b`, `-I`, `-T` on `ftp://`, `smtp://`, `imap://`, `tftp://`, and a DNS failure (`http://nonexistent.invalid/`).
- **Expected** (System32 curl 8.23.0, byo-curl 8.23.0): `PUT/7`, `POST/7`, `POST/7`, `HEAD/7`, the upload method for each scheme, and `PUT/6` for a DNS failure with `-T`.
- **Actual:** `GET/7` (and `GET/6`) in every case. Commit 5081d8868 changed only the path where a transfer never starts, which is now wrong the other way (STD-391).
- **Likely location:** the failure report from the transfer engine carries `Method="GET"`, so `result.Report?.Method ?? RequestMethodOf(...)` in `Hosts/Curl/Curl.Console/CurlCommandRunner.WriteOut.cs:220` never falls back.
- **Acceptance check:** `curl -s -T f http://127.0.0.1:1/x -w "%{method}/%{exitcode}\n"` prints `PUT/7`; `-d x` prints `POST/7`; `-I` prints `HEAD/7`.

---

## Part B — .NET extended protocols and extension options

Judged against the port's own documentation (`Documentation/Protocols.md`, `Documentation/Conformance/Extended/*.md`, `curl --extended-help`, ADRs), the protocol specifications, and consistency with how the port treats original protocols. Never compared with C curl.

### EXT-189: `-k` given for the transfer also turns off certificate checks on the OAuth2 token and device endpoints, so the client secret goes to an unverified server

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs, Linux 2 runs; re-reproduced by the orchestrator) · **Area:** `--oauth2-client-credentials`, `--oauth2-device`, `--oauth2-device-url`, `--oauth2-client-secret` · **Platforms:** Windows, Linux
- **Security:** leaks credentials and weakens TLS.
- **Setup:** an HTTPS server on `127.0.0.1:27013` with a self-signed certificate the system does not trust; it logs each request's `Authorization` header and body, answers `POST /token` with `{"access_token":"AT","token_type":"Bearer","expires_in":3600}` and `POST /device` with a device-code JSON. Any plain-HTTP echo server on `127.0.0.1:27012`.
- **Repro:**
  1. `curl -sS --oauth2-client-credentials https://127.0.0.1:27013/token --oauth2-client-id cid --oauth2-client-secret UNVERIFIEDSECRET http://127.0.0.1:27012/echo -o o.json` gives exit 60 and nothing is sent (correct).
  2. The same command with `-k` added.
  3. `curl -sS -k --oauth2-device https://127.0.0.1:27013/token --oauth2-device-url https://127.0.0.1:27013/device --oauth2-client-id cid --oauth2-client-secret DEVK http://127.0.0.1:27012/echo`
- **Expected:** ADR-1563 requires TLS before the client secret is sent (RFC 6749 §2.3.1, §3.2); TLS without certificate checking does not protect it from an active attacker. `-k` names trust for the transfer's own server; curl keeps separate switches for its other endpoints (`--proxy-insecure`, `--doh-insecure`). Step 2 should exit 60 like step 1. If unverified token endpoints are wanted, they need their own explicit option (for example `--oauth2-insecure`).
- **Actual:** step 2 exits 0 and the server logs `POST /token` with `Authorization: Basic Y2lkOlVOVkVSSUZJRURTRUNSRVQ=` (`cid:UNVERIFIEDSECRET`); step 3 exits 0 and the secret reaches both `/device` and `/token`. Same on Schannel (Windows) and OpenSSL (Linux).
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Http/OAuth2HttpClient.cs` and `Flows/OAuth2TokenEndpoint.cs`: the client connects through curl's `IConnector` (ADR-1030), which carries the transfer's `-k`.
- **Acceptance check:** steps 2 and 3 exit 60 and the server logs nothing; the same commands with `--cacert <server CA>` instead of `-k` still succeed.

### EXT-190: the OAuth2 token cache key leaves out the grant type, so a device-flow run silently uses a client-credentials token and the reverse

- **Severity:** Medium · **Confidence:** Confirmed (Windows and Linux, both orders) · **Area:** `--oauth2-token-cache`, `--oauth2-client-credentials`, `--oauth2-device` · **Platforms:** Windows, Linux
- **Impact:** silent wrong operation: requests go out under the wrong identity (an application token where a user-delegated one was asked for, or the reverse).
- **Setup:** an HTTPS token server on `127.0.0.1:27011` trusted via `--cacert ca.pem`: `/token` answers `grant_type=client_credentials` with `AT-SECRET-123` and the device-code grant with `AT-DEVICE-777`; `/device` returns a device code. An echo server on `127.0.0.1:27012` shows the `Authorization` header it received.
- **Repro:**
  1. `curl -sS --cacert ca.pem --oauth2-token-cache gt --oauth2-client-credentials https://127.0.0.1:27011/token --oauth2-client-id app1 --oauth2-client-secret APPSECRET http://127.0.0.1:27012/echo` shows `Bearer AT-SECRET-123`.
  2. `curl -sS --cacert ca.pem --oauth2-token-cache gt --oauth2-device https://127.0.0.1:27011/token --oauth2-device-url https://127.0.0.1:27011/device --oauth2-client-id app1 --oauth2-client-secret APPSECRET http://127.0.0.1:27012/echo`
  3. With an empty cache, run step 2 first, then step 1.
- **Expected:** ADR-1034 keys the cache so that "the same command line finds its own token and a different scope or client never borrows one". A device or PKCE token is delegated by a user; a client-credentials token is the application's own; one must not stand in for the other even with the same endpoint and client ID (common with Entra ID or Keycloak clients that allow both flows). Step 2 runs the device flow and sends `AT-DEVICE-777`.
- **Actual:** step 2 sends `Bearer AT-SECRET-123` with no device flow and no sign-in prompt; in the reverse order the client-credentials run sends the user's `AT-DEVICE-777`. The key is only (token endpoint, client ID, scope).
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Cache/OAuth2TokenCacheKey.cs` (add the grant/flow) and `Flows/OAuth2CachedTokenSource.cs`; update ADR-1034.
- **Acceptance check:** step 2 posts to `/device`, then `/token` with the device-code grant, and sends `Bearer AT-DEVICE-777`; the reverse order sends `AT-SECRET-123`; repeating step 1 still hits the cache.

### EXT-194: an `mqtt5` publish the broker refuses exits 0 and the message is lost

- **Severity:** Medium · **Confidence:** Confirmed (Windows 3 runs, Linux 3 runs) · **Area:** `mqtt5`, `mqtt5s`, `mqtt5+ws` · **Platforms:** Windows, Linux
- **Impact:** data loss (silent, exit 0).
- **Setup:** `eclipse-mosquitto:2.1.2-alpine`, TCP listener 1883 published on `127.0.0.1:28883`, WebSocket listener 8080 on `127.0.0.1:28880`. `mosquitto.conf`: `per_listener_settings false`, `allow_anonymous false`, `password_file /m/passwd`, `acl_file /m/acl`, `listener 1883`, `listener 8080` + `protocol websockets`. User `mu`/`mupw` (`mosquitto_passwd -b`). ACL: `user mu`, `topic readwrite ok/#`, `topic read ro/#`.
- **Repro:** with `mosquitto_sub -V 5 -u mu -P mupw -t '#' -v` running:
  - `curl -sS -m 8 -u mu:mupw mqtt5://127.0.0.1:28883/ro/a -d refused -w "[%{exitcode}]\n"`
  - the same with topic `/other`, and with `mqtt5+ws://127.0.0.1:28880/ro/a`
- **Expected:** `curl --extended-help` says mqtt5 with `-d` "PUBLISHes the data" and that "a failure reason code is named in the error". The port already fails refused publishes on amqp (exit 55, publisher confirms, the EXT-181 fix), stomp (receipt, ADR-1565) and amqp1 (exit 55). MQTT 5 reports a refusal when the client publishes at QoS 1: PUBACK with reason code 0x87 Not authorized (MQTT 5.0 §3.4.2.1). A refused publish should fail, e.g. exit 8 with `MQTT 5 PUBACK reason code 0x87 NotAuthorized`.
- **Actual:** `[0]` every run. The mosquitto log shows `Denied PUBLISH from curl… (d0, q0, r0, m0, 'ro/a', ... (10 bytes))`; the subscriber receives only allowed topics. The client publishes at QoS 0 and sends DISCONNECT at once.
- **Likely location:** `Extended/Protocols/Mqtt5/Curl.Extended.Protocol.Mqtt5.UnitLibrary/Client/Mqtt5ClientFlow.cs` (`ExchangeAsync`, `BuildPublishOrSubscribe`); the conformance doc `CurlSurface-Transfer-MessagingStreams-Mqtt5.md` pins QoS 0.
- **Acceptance check:** the repro exits non-zero and names reason code 0x87 on `mqtt5://` and `mqtt5+ws://`; `-d x` to `ok/a` still exits 0 and the subscriber receives `x`.

### EXT-191: `-k` given for the transfer also turns off certificate checks on the `--otel-endpoint` export

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 2 runs) · **Area:** `--otel-endpoint` · **Platforms:** Windows, Linux
- **Security:** weakens TLS for telemetry (spans carry `url.full`, which can hold query values, see EXT-192).
- **Setup:** an OTLP sink at `https://127.0.0.1:27013/v1/traces` with an untrusted self-signed certificate; any plain-HTTP origin on `127.0.0.1:27012`.
- **Repro:**
  1. `curl -sS --otel-endpoint https://127.0.0.1:27013/v1/traces http://127.0.0.1:27012/k1 -o o.bin`: the sink receives 0 POSTs (correct).
  2. The same with `-k`.
- **Expected:** ADR-1134 says the export uses "curl's own connector (TLS for https…)". Like `--doh-insecure` and `--proxy-insecure` in curl, the collector's trust must not follow `-k` (the transfer here is plain HTTP, so `-k` has no other effect).
- **Actual:** step 2 delivers 1 POST with the span to the untrusted sink.
- **Likely location:** `Extended/Features/OpenTelemetry/Curl.Extension.OpenTelemetry.UnitLibrary/Otlp/OtlpHttpExporter.cs`.
- **Acceptance check:** step 2 sends no POST to the untrusted sink (a warning in `--log-file` is fine) and the transfer still exits 0.

### EXT-192: `--log-file` writes API-key header values, and `--otel-endpoint` exports `access_token` / `client_secret` query values

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** `--log-level`, `--log-file`, `--otel-endpoint` · **Platforms:** Windows, Linux
- **Security:** leaks credentials to a log file and to a telemetry collector.
- **Repro:**
  1. `curl -sS --cacert ca.pem --log-level verbose --log-file d.log -H "Authorization: Bearer A" -H "X-Api-Key: APIKEYSECRET3" -H "Ocp-Apim-Subscription-Key: OCPSECRET" -H "X-Auth-Token: XATSECRET" -H "Cookie: c=C" https://127.0.0.1:27011/k1 -o o.bin`, then `grep "header sent" d.log` (any HTTPS server trusted via `ca.pem`).
  2. With a plain-HTTP OTLP sink on `127.0.0.1:27012`: `curl -sS --cacert ca.pem --otel-endpoint http://127.0.0.1:27012/v1/traces "https://127.0.0.1:27011/k6?access_token=AT1SECRET&client_secret=CS1&sig=S"`, then look at the exported `url.full`.
- **Expected:** ADR-0222 decision 7: credentials are never logged ("A message may say a credential was sent, never what it was"). ADR-1571 already treats `X-Api-Key`, `Ocp-Apim-Subscription-Key`, `X-Auth-Token` and similar headers as credentials (cache keys). They should appear as `(value not logged)`, as `Authorization` and `Cookie` already do. The span's `url.full` should redact `access_token` (RFC 6750 §2.3), `client_secret` and `api_key` as it redacts signatures.
- **Actual:** the log has `header sent X-Api-Key: APIKEYSECRET3`, `header sent Ocp-Apim-Subscription-Key: OCPSECRET`, `header sent X-Auth-Token: XATSECRET` (Authorization and Cookie show `(value not logged)`); on Linux the log file is mode 0644. The span has `url.full=https://127.0.0.1:27011/k6?access_token=AT1SECRET&client_secret=CS1&sig=REDACTED`.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpExchangeLog.cs` (`SecretHeaders` holds only Authorization, Proxy-Authorization, Cookie, Set-Cookie; hide every header not on a known-safe list, mirroring ADR-1571's `UnkeyedHeaderFields`); `OtlpHttpClientSpan.SignatureQueryKeys` in `Extended/Features/OpenTelemetry/`.
- **Acceptance check:** the grep shows `(value not logged)` for the three API-key headers while `Host`, `User-Agent`, `Accept` are still shown; the span's `url.full` shows `access_token=REDACTED&client_secret=REDACTED`.

### EXT-193: Linux `--cache-dir` folder and entries are world-readable (755/644); the OAuth2 token cache is 0600

- **Severity:** Low · **Confidence:** Confirmed (Linux 2 runs; Windows inherits the profile ACL and is not affected) · **Area:** `--cache-dir` · **Platforms:** Linux
- **Impact:** other local users can read cached authenticated response bodies (no credential values).
- **Repro** (umask 022; HTTPS server trusted via `ca.pem`, `/cache/u1` answers `Cache-Control: max-age=600`, `/cache/private` answers `Cache-Control: private, max-age=600`):
  1. `curl -sS --cacert ca.pem --cache-dir cdk2 -u alice:PW https://127.0.0.1:27011/cache/u1 -o out`
  2. `curl -sS --cacert ca.pem --cache-dir cdk2 --oauth2-bearer B https://127.0.0.1:27011/cache/private -o out`
  3. `stat -c "%a %n" cdk2 cdk2/*`
- **Expected:** ADR-1541 caches responses to authenticated requests on purpose, keyed on their credentials; like the token cache (ADR-1034: 0600 "as tokens are secrets"), the folder should be created 0700 and entries 0600.
- **Actual:** folder `755`, each `.entry` `644`.
- **Likely location:** `Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/CacheDirectory.cs` (use `UnixCreateMode`).
- **Acceptance check:** step 3 shows `700` for the folder and `600` for each entry.

### EXT-195: stomp sends the URL path with its leading slash as the destination, so a plain-named destination cannot be reached and the message goes elsewhere with exit 0

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 forms, Linux 1) · **Area:** `stomp`, `stomps` · **Platforms:** Windows, Linux
- **Impact:** silent wrong operation (exit 0; the message lands on an address nobody consumes).
- **Setup:** `apache/activemq-artemis:2.44.0-alpine` with `ARTEMIS_USER=au`, `ARTEMIS_PASSWORD=apw`, `ANONYMOUS_LOGIN=false`, STOMP 61613 published on `127.0.0.1:28562`; `artemis queue create --user au --password apw --name sq --address sq --anycast --durable --silent`.
- **Repro:** `curl -sS -u au:apw stomp://127.0.0.1:28562/sq -d s1 -w "[%{exitcode}]\n"`; also paths `//sq` and `/%2Fsq`; then `artemis address show` and `artemis queue stat`.
- **Expected:** `--extended-help` says stomp "SENDs the data to the URL path's destination". The port's amqp1 takes the path without its leading slash (`amqp1://127.0.0.1:28561/q1` reaches `q1`). STOMP destinations are opaque, and Artemis (like many brokers) names them without a slash. Drop the slash as amqp1 does, or document a URL form for a destination without one.
- **Actual:** every form exits 0; queue `sq` stays at 0; Artemis auto-creates addresses `/sq` and `//sq` holding the messages. No URL form reaches `sq`.
- **Likely location:** `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompClientFlow.cs` (destination from the URL path); ADR-1059.
- **Acceptance check:** a documented URL form puts a message on Artemis queue `sq` (`queue stat` shows 1), and `stomp://…/queue/sq` still reaches RabbitMQ's `/queue/sq`.

### EXT-196: amqp1 (and by the source, amqp) messages are sent non-durable, so a publish that exited 0 is lost when the broker restarts

- **Severity:** Low · **Confidence:** Probable (amqp1 seen once on Artemis; amqp 0-9-1 from source) · **Area:** `amqp1`/`amqp1s`, `amqp`/`amqps` · **Platforms:** Windows
- **Impact:** data loss after a reported success.
- **Setup:** Artemis as in EXT-195 with the durable anycast queue `q1`; AMQP 5672 published on `127.0.0.1:28561`.
- **Repro:**
  1. `curl -sS -u au:apw amqp1://127.0.0.1:28561/q1 -d keep1` and `-d keep2` (both exit 0).
  2. `artemis producer --user au --password apw --destination queue://q1 --message-count 1 --message cli-durable`; `queue stat` shows 3 messages.
  3. `docker restart <artemis>`, then `curl -sS -u au:apw amqp1://127.0.0.1:28561/q1`.
- **Expected:** the port creates a missing amqp queue durable on purpose (`--extended-help`: "a missing one is created durable"); a transfer that exits 0 should leave a message that survives a broker restart, as Artemis's own producer's does. Set `durable=true` in the AMQP 1.0 header and delivery-mode 2 in the AMQP 0-9-1 basic properties, or document that messages are transient.
- **Actual:** after the restart only `cli-durable` is left. `Amqp0ClientFlow.PublishAsync` sends `Amqp0BasicProperties.None` (no delivery-mode, i.e. non-persistent).
- **Likely location:** `Extended/Protocols/Amqp0/Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientFlow.cs` (~line 129, `Amqp0BasicProperties.None`); the message sections in `Extended/Protocols/Amqp1/Curl.Extended.Protocol.Amqp1.UnitLibrary/Client/Amqp1ClientFlow.cs`.
- **Acceptance check:** messages from step 1 survive the restart; on RabbitMQ, `rabbitmqctl list_queues name messages_persistent` counts the port's amqp messages as persistent.

### EXT-197: `dns://` and `webtransport://` do not try a host name's next address; `coap://` does

- **Severity:** Low · **Confidence:** Confirmed (Windows 2+ runs, Linux 6 runs) · **Area:** `dns`, `webtransport` · **Platforms:** Windows, Linux
- **Setup:** `coredns/coredns:1.15.0` with UDP/TCP 53 published on `127.0.0.1:28053` and a hosts entry `1.2.3.4 a.example.test`; for comparison `curlreview/coap:1` on `127.0.0.1:28683/udp`; a webtransport-go server on `127.0.0.1:28433`.
- **Repro:** `curl -sS -m 5 dns://localhost:28053/a.example.test -w "[%{exitcode}]\n"`; the same with `127.0.0.1`; `curl -v coap://localhost:28683/`; `curl -sS webtransport://localhost:28433/echo`; `curl -sS -m 5 dns://127.0.0.1:28499/x` (closed port).
- **Expected:** consistency with the port's coap, whose `-v` shows `::1` refused, then `127.0.0.1`, exit 0. A refused or unreachable address moves on to the next one, as for every curl connection; a closed UDP port fails at once with exit 7.
- **Actual:** Windows dns: `curl: (7) Failed to connect to localhost:28053`, never tries 127.0.0.1. Linux dns: `Established connection to localhost (::1 port 28053)` then `curl: (28) Operation timed out`; the closed port also times out (coap exits 7 at once). Windows webtransport to `localhost`: `curl: (56) Recv failure: Connection was reset` (the server answers on 127.0.0.1). Linux webtransport to a closed port: exit 28. Both protocols work against `127.0.0.1`.
- **Likely location:** the UDP query socket under `Extended/Protocols/DnsQuery/`; `Extended/Protocols/WebTransport/Curl.Extended.Protocol.WebTransport.UnitLibrary/Session/WebTransportQuicDialer.cs`. Compare the coap transport, which walks the address list and treats a refused datagram as a connect failure.
- **Acceptance check:** `dns://localhost:28053/a.example.test` prints `1.2.3.4` and exits 0 on both platforms; a closed UDP port exits 7 for dns and webtransport.

### EXT-198: `%{size_upload}` after a refused publish depends on whether the body came from `-d` or `-T`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** nats, amqp, amqp1 write-out on failure · **Platforms:** Windows, Linux
- **Setup:** `nats:2.15.3-alpine --user nu --pass npw` on `127.0.0.1:28422`; a 2 MiB file `2m.bin`.
- **Repro:** `curl -sS -u nu:npw nats://127.0.0.1:28422/foo -T 2m.bin -w "[%{exitcode} up=%{size_upload}]\n"`, then the same with `--data-binary @2m.bin`.
- **Expected:** `%{size_upload}` is the bytes actually sent, the same for either way of supplying the body.
- **Actual:** both end `curl: (63) NATS payload of 2097152 bytes is larger than the server's max_payload of 1048576` and send nothing; `-T` reports `up=2097152`, `--data-binary` `up=0`. On amqp and amqp1, where the body is sent and then refused (basic.nack, `amqp:resource-limit-exceeded`), `-T` reports `up=400000` and `-d` `up=0`.
- **Likely location:** the shared upload-progress reporting the extended protocols use for `-T` versus `-d` bodies (each handler's upload counter).
- **Acceptance check:** both NATS commands print `up=0`; a nacked amqp publish reports the same `up` for `-d @file` and `-T file`.

### EXT-199: the plugin protocol drops `--oauth2-bearer` and `-H "Authorization: …"` without a message, while it refuses `-u`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** plugin protocol (`curl-proto-<scheme>`) · **Platforms:** Windows, Linux
- **Impact:** silent wrong operation (credentials dropped, exit 0).
- **Setup:** a helper `curl-proto-r8ok` on PATH (a `.cmd` wrapping Python on Windows, sh on Linux) that reads `capabilities`, prints `get`, `put` and an empty line, reads the command, and answers `ok` plus a body.
- **Repro:** `curl -sS --oauth2-bearer TOKEN123 r8ok://host/p -w "[%{exitcode}]\n"` and `curl -sS -H "Authorization: Bearer X" r8ok://host/p`
- **Expected:** ADR-1552 refuses `-u` (exit 4) because "a helper cannot be handed" credentials, and refuses a selected proxy (exit 97), so nothing the user asked for is dropped. A bearer token cannot be carried either and should be refused the same way (exit 4, naming `--oauth2-bearer` or the `Authorization` header).
- **Actual:** exit 0; the helper gets only `get r8ok://host/p`. `--netrc-file` credentials are refused with exit 4.
- **Likely location:** `Extended/Protocols/Plugin/Curl.Extended.Protocol.Plugin.UnitLibrary/HelperProtocolHandler.cs` (the ADR-1552 refusal checks).
- **Acceptance check:** the first repro exits 4 with a message naming `--oauth2-bearer`; a transfer without it still exits 0.

### EXT-200: the plugin `-u` refusal tells users to put credentials in the URL, and the URL with its password becomes the helper's command-line argument

- **Severity:** Low · **Confidence:** Confirmed · **Area:** plugin protocol · **Platforms:** Windows, Linux
- **Security:** credentials reach the process list, readable by other local users.
- **Setup:** the helper from EXT-199, logging its argv.
- **Repro:** `curl -sS -u bob:s3cret r8ok://host/p` prints `curl: (4) r8ok:// cannot take -u credentials: a curl-proto helper cannot be handed them; put them in the URL if the helper reads them there`. Then `curl -sS "r8ok://bob:URLPASS@host/p"`: the helper's argv is `r8ok://bob:URLPASS@host/p` (also on stdin as `get r8ok://bob:URLPASS@host/p`).
- **Expected:** ADR-1552: "Credentials never go on the helper's command line, where a process list shows them to other users." The refusal must not recommend that route. Pass the URL to the helper without its password (full URL only on stdin), or refuse a URL password like `-u`, and reword the message.
- **Actual:** the message recommends the URL, and the password reaches the helper's argv on both platforms.
- **Likely location:** `Extended/Protocols/Plugin/Curl.Extended.Protocol.Plugin.UnitLibrary/HelperProtocolHandler.cs` (refusal text and helper start).
- **Acceptance check:** the refusal no longer suggests the URL route; with `r8ok://bob:URLPASS@host/p` the helper's argv does not contain `URLPASS`.

### EXT-182 (PARTLY FIXED): a stomp SEND the broker refuses without a receipt or ERROR hangs forever without `-m`, and never says why

- **Severity:** Low · **Confidence:** Confirmed · **Area:** `stomp`, `stomps` · **Platforms:** Windows, Linux
- **Fixed part:** SEND now asks for a receipt (ADR-1565); a refused SEND is no longer reported as sent. A permission-refused SEND exits 8, a good SEND exits 0 (RabbitMQ and Artemis).
- **Setup:** `rabbitmq:4.4.0-alpine` with STOMP, a queue `lim` with policy `max-length 1`, `overflow reject-publish`, already holding one message. RabbitMQ sends neither RECEIPT nor ERROR for such a SEND (a raw client waited 15 s and got nothing).
- **Repro:** `curl -sS -u guest:guest stomp://127.0.0.1:<p>/amq/queue/lim -d s1 -m 10 -w "[%{exitcode}]\n"`, then the same without `-m`.
- **Expected:** a bounded failure that names the cause, for example a receipt timeout of its own (a few seconds, independent of `-m`) ending with a message such as `STOMP broker sent no receipt for the SEND: the message may not have been stored`, and a non-zero exit.
- **Actual:** with `-m 10`: `curl: (28) Operation timed out`, exit 28, with no word about the missing receipt. Without `-m`: never ends (stopped after 45 s). ADR-1565 accepts this stall.
- **Likely location:** `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompClientFlow.cs` (receipt wait); ADR-1565.
- **Acceptance check:** the repro without `-m` ends within a bounded time with a non-zero exit and a message naming the missing receipt; a good SEND still exits 0.

### EXT-184 (PARTLY FIXED): storage transfers that fail after writing data still report `size_download=0`

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux, all schemes) · **Area:** `s3`, `gs`, `az`, `abfs`, `abfss` · **Platforms:** Windows, Linux
- **Fixed part:** gs, az, abfs and abfss now end a short body with exit 18, as s3 and https do.
- **Setup:** an HTTPS mock on `127.0.0.1:27011` trusted via `--cacert ca.pem` (add `--ssl-no-revoke` on Windows) that answers `GET …/shortclean` with `Content-Length: 1000`, 100 bytes, then a clean TLS close, and serves a listing whose continuation marker repeats (`same`).
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:27011 curl -sS --cacert ca.pem s3://bkt/shortclean -o o.bin -w "rc=%{exitcode} sd=%{size_download}\n"`
  - the same for `STORAGE_EMULATOR_HOST=https://127.0.0.1:27011 … gs://bkt/shortclean`, `az://127.0.0.1:27011/acct/ctr/shortclean`, and `--connect-to acct.dfs.core.windows.net:443:127.0.0.1:27011 abfss://fs@acct/shortclean`
  - `curl -sS --cacert ca.pem az://127.0.0.1:27011/acct/ctr/loop/ -o l.txt -w "rc=%{exitcode} sd=%{size_download}\n"`
- **Expected:** like the https control, `rc=18 sd=100`; commit c4d067ace says "every storage failure reports the bytes written". The listing: `rc=8` with `sd` equal to the size of `l.txt` (24).
- **Actual:** `curl: (18) transfer closed with 900 bytes remaining to read`, `rc=18 sd=0` with 100 bytes in `o.bin` (without close_notify `rc=56 sd=0`); the listing `rc=8 sd=0` with 24 bytes written.
- **Likely location:** `S3ProtocolHandler.cs`, `GcsProtocolHandler.cs`, `AzureStorageProtocolHandler.cs`: `TransferResult.Failure(code, msg, output.BytesWritten) with { Report = headReporter.Report }` replaces the byte count with the head reporter's; the success path uses `headReporter.ReportWith(downloaded)`.
- **Acceptance check:** every download repro prints `rc=18 sd=100`; the listing prints `rc=8 sd=24`.

### EXT-186 (PARTLY FIXED): OTel spans for `gs` report `server.address=bkt` and `server.port=-1`

- **Severity:** Low · **Confidence:** Confirmed (Windows 1 run, Linux 2) · **Area:** `--otel-endpoint` with `gs` · **Platforms:** Windows, Linux
- **Fixed part:** s3 (`server.address=127.0.0.1`, `server.port=<port>`), abfss (`url.full=abfss://myfilesystem@acct/k1`, `server.address=acct.dfs.core.windows.net`, `server.port=443`), az and oci are correct.
- **Repro:** with a plain-HTTP OTLP sink on `127.0.0.1:27012` and a gs mock on `https://127.0.0.1:27011`: `STORAGE_EMULATOR_HOST=https://127.0.0.1:27011 curl -sS --cacert ca.pem --otel-endpoint http://127.0.0.1:27012/v1/traces gs://bkt/k1 -o o.bin`
- **Expected** (ADR-1587): `server.address=127.0.0.1`, `server.port=27011` (or `storage.googleapis.com` / `443` without an emulator).
- **Actual:** `server.address=bkt`, `server.port=-1`.
- **Likely location:** `GcsProtocolHandler.cs` never calls the head reporter's `ReportServer(host, port)` (S3 does at `S3ProtocolHandler.cs:45`), so `OtlpHttpClientSpan.ServerHostOf` falls back to the URL host.
- **Acceptance check:** the gs span shows `server.address=127.0.0.1` and `server.port=27011`.
