# Curl Fitness Review — 2026-11-16T1825

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-16 18:25 (local; testing ran 17:35–18:25) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `64e914463f24a5ae661eeb0890e732c260d8b5fe` ("Merge pull request #365 from StewartScottRogers/audit"), 396 commits after the previous review's `56cb97e` |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified). The release was built from `dd3b6af`; the only differences between `dd3b6af` and `64e9144` are `Audit/` and `Tasks/` Markdown files, so the binaries match the reviewed source. Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`; Linux reports `curl 8.22.0 (x86_64-pc-linux-gnu) libcurl/8.22.0 OpenSSL` and now lists `HTTP3`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel (a Debug build; its debug-only lines were ignored). It has no HTTP/2 and has SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL, nghttp2). Used for the Linux build, for HTTP/2, and for SMB. Where a difference could be an 8.18→8.22 change, REF 8.22.0 was checked first. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: a broad Part A pass (TLS on 9 trust routes, file modes, Digest SHA-2, mail SASL, LDAP, proxies, FTP, SFTP/SCP, sockets, IPv6, signals, pty) and a Part B smoke pass (s3, gs, oci, redis, dns, socketio, signalr, plugin). |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 1 | 6 | 17 | 24 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 1 | 4 | 6 | 11 |

All findings are **Confirmed** (reproduced at least twice) except where a finding says Probable.
The orchestrator independently re-reproduced both High findings (STD-072 and EXT-062).

Numbering note: new findings continue from the previous report's numbers (STD-072 onward, EXT-062 onward), so no ID is reused.
Four still-open findings keep their old IDs (STD-030, STD-055, STD-060, STD-068).

### Release readiness verdict

**Not ready for a public release yet, but close.** All eight of the previous report's blockers are fixed, and all seven of its
"before drop-in" items are fixed. Of the previous 45 findings, 40 are fixed. This run found two new High security problems
(one on the Linux TLS route, one in SignalR) and four smaller credential-handling gaps. After the blockers below are fixed,
the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim: 1 High in Part A remains a
blocker, and one data-corruption finding (EXT-067) and several wrong-exit-code findings remain.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-072 | High | Linux `--capath`, `--proxy-capath` and `SSL_CERT_DIR` accept a server certificate whose EKU forbids server authentication (clientAuth-only, codeSigning-only) |
| EXT-062 | High | SignalR negotiate redirect without `accessToken` sends `-u`, `--oauth2-bearer` and `-H Authorization` credentials to the server-chosen host, even from `signalrs://` to cleartext `http://` |
| STD-078 | Low | Linux `--tlsuser` / `--tlspassword` stay in clear text in `/proc/<pid>/cmdline` |
| EXT-063 | Low | `--har` and `--record` write the password from the URL's user part in clear |
| EXT-068 | Low | `--log-level verbose --log-file` writes a password found in a redirect `Location` header |
| EXT-069 | Low | `--sigstore-identity` / `--sigstore-root` / `--sigstore-issuer` without `--sigstore-bundle` silently download with no verification |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-067 | `--segments` joins byte ranges from different versions of a resource when the server sends no ETag or Last-Modified (silent corrupt file, exit 0) |
| STD-074 | A run-ending error (exit 43, 48) does not stop later `--next` URLs, so a failed run exits 0 |
| STD-073 | HTTP/2 request with `-H "Content-Length: 0"` and no body hangs until `-m` (Windows negotiates h2 by default) |
| STD-075 | LDAP `-u … --negotiate` binds with Sicily NTLM, never SASL GSS-SPNEGO, so Kerberos is never tried |
| STD-060 | Linux build crashes (exit 134) on every command when stdin is closed |
| EXT-064 | `oci://` ignores `-x` and `HTTPS_PROXY` and connects directly |

**Previous blockers (report 2026-11-13T1121), status now:**
- FIXED: EXT-044 (`mcp+stdio` .cmd/.bat bypass; also refused for 8.3 short names, `.`, NBSP, ideographic space, NEL, `::$DATA`), STD-048 (Linux process list), STD-049 (LDAP NTLM sign/seal), STD-050 (`--ssl-no-revoke` wildcard/IP-in-dNSName, on every Windows route tested), STD-051 (SMTP `-X` CR/LF), STD-052 (Linux `--create-dirs` mode), EXT-046 (dns/coap reply spoofing), EXT-060 (`--ohttp-keys` alone).
- Previous "before drop-in" items, all FIXED: EXT-045, EXT-047, EXT-050, EXT-051, EXT-052, EXT-055, STD-057.

**Strengths:**
- About 2,900 differential and spec cases were run. CLI parsing, `-w`, output files, request bytes, response framing, redirects, cookies, FTP/FTPS/TFTP/SFTP/SCP/FILE, mail protocols, STARTTLS, SOCKS and proxy auth match curl 8.22.0 apart from the findings listed.
- No credential leak on HTTP redirect (~35 cases); CR/LF in user values handled exactly like curl; STARTTLS stripping and response injection refused like curl.
- About 530 TLS cases on Windows and Linux: hostname matching, chain, expiry, revocation, keyUsage, pinning and `-k` isolation match on every route except STD-072 (EKU via a CA directory on Linux) and STD-055 (fails closed).
- SMB/SMBS, newly enabled (ADR-1281), is byte-identical to curl 8.18 on the wire, including the NTLM session setup, on Windows and Linux (~95 cases).
- Part B against real servers (RabbitMQ 4, Redis 7.4, NATS, Mosquitto, Kafka 3.9, grpcio, aiocoap, aioquic, the official MCP SDK): ~190 cases; every TLS extension scheme exits 60 without `-k` and sends nothing.
- The Linux build matched REF2 in about 520 cases.

**Limits of this verdict:**
- Windows x64 tested in full. Linux x64 had a broad Part A pass and a Part B smoke pass. macOS and arm64 builds were not tested.
- Servers were mostly local mocks. Real servers: impacket 0.13 SMB, pyftpdlib 2.2.0, OpenSSH (WSL), Python `h2` 4.4.1 (HTTP/2), cloudflare.com (HTTP/3 on Linux), and the Part B servers above.
- The Windows and Linux system-store trust routes with a trusted test root were not tested (both need machine changes), so STD-050 and STD-072 on those routes are unknown.
- No Kerberos KDC, no Active Directory, no real OpenLDAP or mail servers.
- See "Not tested this run" at the end.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, **smb/smbs (now served on every platform, ADR-1281; previously disabled)**, smtp/smtps, scp/sftp, telnet, tftp, ws/wss.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged since the previous run.
- **Extension options (Part B):** the 93 options from 63 extensions listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

### How to read a finding

"PORT" means the .NET `curl`. "REF" means curl 8.22.0 Schannel. "REF2" means curl 8.18.0 OpenSSL in WSL.
Mock servers are Python 3, bound to 127.0.0.1. When a finding says "a server that …", any server with exactly that behavior reproduces it.
Port numbers in repros are examples; any free port works.

---

# Part A — Original C curl protocols (judged against REF curl 8.22.0)

## What matched (no task needed)

- **CLI and output (~330 cases):** write-out (incl. `%{json}`, `%{header_json}`, `%header{}`, `%output{}`, `url.*`), globbing, `-o`/`-O`/`-OJ`, `--create-dirs`, `--output-dir`, `--no-clobber`, `--remove-on-error`, `--skip-existing`, `-K` syntax and `.curlrc` discovery, `--variable`/`--expand-*`, `--etag-*`, `--trace*`, `--libcurl`, progress meters, `--next`/`-Z`/`--fail-early`, option parsing, exit codes, `--manual` (byte-identical).
- **HTTP (~400 cases):** redirect credential stripping (~35) and methods (~40), request bytes, CR/LF in user values, response framing and encodings (~70), cookies incl. PSL and prefixes, Basic/Digest/NTLM/`--anyauth`/sigv4, retry, ranges, `-z`, Expect 100, `--max-filesize`, HSTS, alt-svc, `-OJ` sanitising. HTTP/2 against REF2 (~25): prior knowledge, ALPN, h2c Upgrade, large bodies, 103, RST_STREAM, header stripping.
- **TLS and proxies, Windows (~330 cases):** 13 hostname shapes × 5 routes, chain/expiry/revocation/EKU/keyUsage, HTTPS proxy, DoH, TLS versions and ciphers, ALPN, pinning, client certificates (`-E` only to origin, `--proxy-cert` only to proxy), proxy auth, SOCKS4/4a/5/5h, env proxies, `--resolve`/`--connect-to`, `--haproxy-protocol` (byte-identical).
- **File transfer (~180 cases) and SMB (~95):** FTP, FTPS, TFTP, SFTP/SCP (key-exchange offer identical to REF), FILE. SMB/SMBS downloads and uploads byte-identical at boundary sizes, auth forms, error mapping, smbs trust; session-setup bytes identical to REF2.
- **Mail and other protocols (~250 cases, on the wire):** SMTP (~60, every SASL mechanism, CR/LF injection), POP3, IMAP, STARTTLS and implicit TLS (stripping and injection refused), LDAP (~30), DICT, GOPHER, TELNET, MQTT, RTSP, WS/WSS.
- **Linux build (~520 cases vs REF2):** TLS (~200, 19 shapes × 9 routes), file modes under 4 umasks, Digest MD5/SHA-256/SHA-512-256 with and without `-sess` and userhash, mail SASL (~70), LDAP, proxies, FTP, SFTP/SCP, unix/abstract sockets, IPv6, signals, pty prompts.

## Findings

### STD-072: Linux `--capath`, `--proxy-capath` and `SSL_CERT_DIR` accept a server certificate whose EKU does not allow server authentication
- **Severity:** High (security weakening: a clientAuth-only or codeSigning-only certificate issued by a trusted CA can impersonate a TLS server)
- **Confidence:** Confirmed (2+ runs on 6 routes; re-reproduced by the orchestrator)
- **Protocol/area:** HTTPS server and HTTPS proxy certificate verification, trust from a CA directory, Linux build
- **Repro (Linux):**
  1. Make a test CA: `openssl req -x509 -newkey rsa:2048 -nodes -keyout ca.key -out ca.pem -days 2 -subj /CN=TestCA -addext basicConstraints=critical,CA:TRUE -addext keyUsage=keyCertSign,cRLSign`
  2. Make a CA directory: `mkdir capath && cp ca.pem capath/ && openssl rehash capath`
  3. Issue a leaf with `subjectAltName=DNS:localhost` and `extendedKeyUsage=clientAuth` (and a second with `extendedKeyUsage=codeSigning`), signed by the CA.
  4. Serve the leaf with Python `ssl.SSLContext(PROTOCOL_TLS_SERVER)` on 127.0.0.1:35106, answering `HTTP/1.1 200 OK` with body `hello`.
  5. Run:
     - `curl -sS --capath capath https://localhost:35106/`
     - `SSL_CERT_DIR=$PWD/capath curl -sS https://localhost:35106/`
     - `curl -sS --capath capath --curves P-256 https://localhost:35106/`
     - Serve the same leaf as an HTTPS proxy on 35303, then `curl -sS -x https://localhost:35303 --proxy-capath capath http://127.0.0.1:35080/`
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: unsuitable certificate purpose (26)`, exit 60, for every command and both leaves. PORT itself gives exactly this with `--cacert ca.pem`, or `--cacert` plus `--capath`.
- **Actual (PORT):** prints `hello`, exit 0, for every command above.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`. `ChainLeadsToAnyOf` (about line 783) builds `anchoredChain` with `CustomRootTrust` but never adds `ApplicationPolicy.Add(ServerAuthentication)`; `WithoutChainErrorsCurlTolerates` (about line 499) then clears all `RemoteCertificateChainErrors`. `ReadChainAnchors` / `SystemStoreChainPolicy` return a null policy on the OpenSSL build when only a directory is given. Add the serverAuth application policy to `anchoredChain` and keep the original chain's NotValidForUsage status. Check the Linux system-store route too (not testable here without root).
- **Acceptance check:** on Linux, all four commands exit 60 with `unsuitable certificate purpose (26)`; `curl -sS --capath capath https://localhost:<serverAuth leaf>/` still exits 0.

### STD-073: An HTTP/2 request whose only `Content-Length` comes from `-H`, with no body, never ends its stream and hangs until `-m`
- **Severity:** Medium (wrong exit code / hang in a common pattern: `curl -X POST -H "Content-Length: 0" https://…` for APIs that answer 411; the Windows build negotiates h2 by default over HTTPS, ADR-0786)
- **Confidence:** Confirmed (2 runs over TLS with ALPN h2, 2 over h2c prior knowledge)
- **Protocol/area:** HTTP/2 request framing, Windows build
- **Reference note:** REF has no HTTP/2, so REF2 (8.18, nghttp2) was compared against the same server.
- **Repro:** an HTTP/2 server (e.g. Python `h2` 4.4.1) on 127.0.0.1:31543 with TLS and ALPN `h2,http/1.1`, whose `/echo` returns the request header list as the body; the same server as h2c on 31580.
  - `curl -sk -m 5 -X POST -H "Content-Length: 0" https://127.0.0.1:31543/echo -w "[%{http_version} %{http_code}]"`
  - the same with `-X PUT`
  - `curl -s -m 5 --http2-prior-knowledge -H "Content-Length: 5" http://127.0.0.1:31580/echo`
- **Expected (REF2):** the echoed headers incl. `:method: POST` and `content-length: 0`, then `[2 200]`, exit 0. REF2 sets END_STREAM on HEADERS.
- **Actual (PORT):** `curl: (28) Operation timed out after 5005 milliseconds with 0 bytes received`, `[0 000]`, exit 28. `-v` shows `[HTTP/2] [1] [content-length: 0]` and then nothing: HEADERS are sent without END_STREAM, and no DATA frame with END_STREAM follows. `--http1.1` works, and `-d ""` works over h2.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs`, `StartAsync` (about line 287): `isRequestEnded = bodyLength == 0 && !fields.Exists(field => field.Name == "content-length");`. A user `Content-Length` keeps the stream open, but with no body nothing calls `EndRequestAsync`.
- **Acceptance check:** the first command against an h2 server prints `[2 200]` and exits 0; the h2c `Content-Length: 5` case ends promptly (server reply or a clear error, not exit 28).

### STD-074: Run-ending transfer errors (exit 43, 48) do not stop later `--next` URLs, so a failed run exits 0
- **Severity:** Medium (wrong exit code: a failed run reports success)
- **Confidence:** Confirmed (5 variants, each twice)
- **Protocol/area:** CLI run control (seen with RTSP and TELNET; generic), Windows build
- **Repro:** an RTSP server on 127.0.0.1:34042 that answers `OPTIONS` with `RTSP/1.0 200 OK` and the request's `CSeq`.
  1. `curl -sS rtsp://127.0.0.1:34042/m -H "Session: 1" --next rtsp://127.0.0.1:34042/m -w '%{response_code}\n'; echo $?`
  2. `curl -sS telnet://127.0.0.1:34042/ -t BOGUS=1 --next rtsp://127.0.0.1:34042/m -w '%{response_code}\n'; echo $?`
  3. `curl -sS rtsp://127.0.0.1:34042/m -H "Session: 1" rtsp://127.0.0.1:34042/m -w '%{response_code}\n'`
  4. `curl -sS -Z rtsp://127.0.0.1:34042/m -H "Session: 1" --next rtsp://127.0.0.1:34042/m`
- **Expected (REF):** curl stops the whole run on fatal codes (`is_fatal_error()` in `tool_operate.c`: FAILED_INIT, OUT_OF_MEMORY, UNKNOWN_OPTION, BAD_FUNCTION_ARGUMENT). (1) `curl: (43) Session ID cannot be set as a custom header.`, no stdout, exit 43, second URL never requested. (2) `curl: (48) …`, exit 48, no RTSP request. (3) one error line and one `000`. (4) the (43) line plus `curl: (42) Transfer aborted due to critical error in another transfer`, exit 43.
- **Actual (PORT):** (1) and (2) print the error, then run the next URL, print `200` and exit **0**. (3) prints the error line twice and `000` twice. (4) exits 43 but prints no `(42) Transfer aborted…` line.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, `EndsTheRun` / `RunEndingFailures` do not treat exit codes 2, 27, 43 and 48 as run-ending the way `is_fatal_error()` does; `ParallelRun` does not print the aborted message for abandoned transfers.
- **Acceptance check:** (1) exits 43 with no stdout and the server logs no request; (2) exits 48; (3) prints one error and one `000`; (4) prints the `(42) Transfer aborted due to critical error in another transfer` line.

### STD-075: LDAP `-u user:pw --negotiate` binds with Sicily NTLM, never with SASL GSS-SPNEGO, so Kerberos is never tried
- **Severity:** Medium (silent wrong authentication mechanism)
- **Confidence:** Confirmed (3 runs)
- **Protocol/area:** LDAP bind with explicit credentials, Windows build
- **Repro:** an LDAP BER server on 127.0.0.1:34025 that answers RootDSE searches (base `""`) with `supportedLDAPVersion: 3` and `supportedSASLMechanisms: GSS-SPNEGO, DIGEST-MD5`; answers a Sicily negotiate bind (tag 0x8a) with resultCode 0 and an NTLM Type-2 in matchedDN; answers a 0x8b bind with resultCode 0; logs every PDU in hex.
  1. `curl -sS -m 15 "ldap://127.0.0.1:34025/dc=x" -u admin:pw --negotiate`
  2. Repeat with the server advertising only `DIGEST-MD5`.
- **Expected (REF, WinLDAP `LDAP_AUTH_NEGOTIATE`):** REF reads the RootDSE (`supportedCapabilities`, `supportedSASLMechanisms`), then sends a SASL bind (tag 0xa3) with mechanism `GSS-SPNEGO` (SPNEGO/Kerberos with a reachable domain, raw NTLMSSP otherwise). Without GSS-SPNEGO it uses SASL `DIGEST-MD5`. It never sends a Sicily 0x8a/0x8b bind for `--negotiate`.
- **Actual (PORT):** no RootDSE read; a Sicily `BindRequest name="NTLM"` with tag 0x8a and NTLMSSP Type-1, then 0x8b Type-3, whatever the server advertises. In a domain with NTLM disabled `--negotiate` would fail where REF uses Kerberos (inferred; no DC available).
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapAuthenticatedBind.cs`, `BindAsync`: every kind except Digest goes to `NtlmAsync`, including `LdapBindKind.Negotiate`. The logged-on-user path already does the RootDSE read and GSS-SPNEGO bind (`WinLdapLogonBind`, `LdapLogonPackage.Negotiate`); reuse it with `-u` credentials.
- **Acceptance check:** with the step 1 server, PORT's RootDSE searches come first, then a 0xa3 bind with `GSS-SPNEGO`, and no 0x8a bind. With the step 2 server the bind is SASL `DIGEST-MD5`. `--ntlm` still sends 0x8a with SIGN|SEAL.

### STD-076: Linux `--http3-only` to a host with nothing listening on UDP waits for `-m` (or forever) instead of failing at once
- **Severity:** Medium (wrong exit code; no timeout at all without `-m`)
- **Confidence:** Confirmed (4 runs)
- **Protocol/area:** HTTP/3 / QUIC connect, Linux build (the Linux build now lists HTTP3 and real HTTP/3 to cloudflare.com works)
- **Repro (Linux):**
  - `time curl -sS -k -m 5 --http3-only https://127.0.0.1:35997/` (nothing bound on that UDP port)
  - `curl -sS -k -m 5 --http3-only https://localhost:35100/` (a TCP-only TLS server)
  - `timeout 70 curl -sS -k --http3-only https://127.0.0.1:35997/`
- **Expected:** a fast failure on ICMP port-unreachable. The port's ADR-0144 documents exit 56 within milliseconds with `QUIC: recvfrom() unexpectedly returned -1 (errno=…; …)`. The Windows PORT does this (`curl: (56) QUIC: recvfrom() unexpectedly returned -1 (errno=10054; Connection was reset)`, 0.47 s). On Linux a connected UDP socket reports ECONNREFUSED at once.
- **Actual (PORT, Linux):** `curl: (28) Connection timed out after 4999 milliseconds`, exit 28, after the full `-m`. Without `-m` it was still running after 70 s.
- **Likely location:** `Curl.Networking.UnitLibrary/UdpDatagramConnector.cs`, `DatagramConnectorUdpChannelOpener.cs`, `PortUnreachableReportingDatagramChannel.cs`, and `QuicDialer.RunHandshakeAsync` (about line 392). On Linux the receive path does not see ECONNREFUSED (unconnected socket, or error swallowed).
- **Acceptance check:** on Linux, `curl -sS -k --http3-only https://127.0.0.1:35997/` exits within 1 s with a non-28 code (56 per ADR-0144) and a `QUIC:` message.

### STD-060: Closed stdin crashes the Linux build on every command, not only commands that read stdin (CHANGED: scope wider than reported)
- **Severity:** Medium (raised from Low: every command fails under a launcher that closes fd 0)
- **Confidence:** Confirmed (12 commands, twice)
- **Protocol/area:** CLI startup, Linux build
- **Repro (Linux):** `curl -sS http://127.0.0.1:35080/ <&-`; also `curl -V <&-`, `curl file:///etc/hostname <&-`, and `-d @-`, `-T -`, `-K -`, `-F f=@-`, `--data-binary @-`, `-H @-`, `--json @-`, `--url-query @-`, `--variable foo@-`, each with `<&-`.
- **Expected (REF2):** the plain GET prints the body and exits 0; `-V` prints the version; options that read stdin behave as with empty input or report a read error (never a crash).
- **Actual (PORT):** each exits 134 with `Unhandled exception. System.UnauthorizedAccessException: Access to the path is denied. ---> System.IO.IOException: Bad file descriptor`.
- **Likely location:** `Curl.Console/Program.cs` startup, where the standard input stream is opened eagerly. Open stdin lazily and treat EBADF as an empty stream.
- **Acceptance check:** on Linux, `curl -sS http://127.0.0.1:35080/ <&-` prints the body and exits 0; `curl -V <&-` exits 0; `curl -sS -d @- http://127.0.0.1:35080/ <&-` sends an empty body and does not crash.

### STD-055: Windows `--cacert` / `--proxy-cacert` holding a non-self-signed certificate is accepted as an anchor only under `--ssl-no-revoke` (CHANGED: fixed on one route)
- **Severity:** Medium (fails closed; CA bundles that hold only the issuing intermediate break in the default configuration)
- **Confidence:** Confirmed (each route twice)
- **Protocol/area:** HTTPS trust anchors, Windows build: default revocation route, `--no-sessionid`, `--ssl-revoke-best-effort`, HTTPS proxy
- **Repro:**
  1. Make a root `ca.pem`; an intermediate `int.pem` (CA:TRUE, keyUsage `keyCertSign,cRLSign`) signed by the root; a localhost leaf `chained.pem` signed by `int`; a localhost leaf `good.pem` signed by the root. Give every certificate a CRL distribution point and serve valid empty CRLs (e.g. `http://127.0.0.1:32080/ca.crl` and `/int.crl`).
  2. Serve `chained.pem + int.pem` on 127.0.0.1:32112, `good.pem` on 32100, an HTTPS forward proxy with `good.pem` on 32092, and a plain HTTP origin on 32081.
  3. Run:
     - `curl -sS https://localhost:32112/ --cacert int.pem`
     - `curl -sS https://localhost:32100/ --cacert good.pem`
     - `curl -sS https://localhost:32100/ --cacert good.pem --no-sessionid`
     - `curl -sS https://localhost:32112/ --cacert int.pem --ssl-revoke-best-effort`
     - `curl -sS http://localhost:32081/ -x https://localhost:32092 --proxy-cacert good.pem`
- **Expected (REF):** every command exits 0 with the body (REF's exclusive-root engine treats any certificate in the CA file as an anchor). With `--ssl-no-revoke` PORT now already exits 0 for the first command.
- **Actual (PORT):** each prints `curl: (60) schannel: the certificate chain is incomplete` and `More details here: https://curl.se/docs/sslcerts.html`, exit 60. Controls match REF: `--cacert ca2.pem` from an unrelated root exits 60 in both.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `CaCertificateFileAnchorsChain` → `HasOnlyMissingRootStatus` (about lines 513–527) allows only `PartialChain | UntrustedRoot`; with revocation on, a chain ending at a non-self-signed anchor also carries `RevocationStatusUnknown` / `OfflineRevocation`. Ignore revocation-unknown on the anchor element itself (or rebuild with the listed certificate as a custom root), and apply the same to the proxy policy.
- **Acceptance check:** all five commands exit 0 with the body; `--cacert ca2.pem` still exits 60; a leaf revoked in `int.crl` still exits 60 with `trust for this certificate or one of the certificates in the certificate chain has been revoked`.

### STD-077: TFTP downloads report `%{size_download}` and `%{speed_download}` as 0 (regression from the STD-030 timings fix)
- **Severity:** Low (wrong `-w`/`%{json}` values; the file is correct)
- **Confidence:** Confirmed (Windows 3 runs incl. `--tftp-blksize`; Linux once)
- **Protocol/area:** TFTP download, write-out; Windows and Linux
- **Repro:** an RFC 1350/2347 TFTP server on 127.0.0.1:33069 serving `big.bin` (300000 bytes). `curl -sS -o got.bin -w "sd=%{size_download} spd=%{speed_download} tt=%{time_total} tst=%{time_starttransfer}\n" tftp://127.0.0.1:33069/big.bin`
- **Expected (REF):** `sd=300000`, a non-zero `spd` (e.g. 12298106), `tst` smaller than `tt`, exit 0. `%{json}` has `"size_download":300000`.
- **Actual (PORT):** `sd=0 spd=0`, `tst` equal to `tt`, exit 0; `got.bin` is complete. `%{json}` has `"size_download":0,"size_delivered":0`. TFTP uploads report `size_upload` correctly.
- **Likely location:** `Curl.Original.Protocol.Tftp.UnitLibrary/TftpTransferTimings.cs`, `Stamp()` (about line 33) attaches `new TransferReport()` with only `Timings`; `Curl.Output.UnitLibrary/WriteOutTransferInfo.cs:77` (`result.Report?.DownloadSize ?? result.BytesTransferred`) then reads 0. `TftpDownload.cs:410` returns `TransferResult.Success(bytesTransferred)` without `DownloadSize` (`TftpUpload.cs:388` does set `UploadSize`). Set `DownloadSize` in `Stamp()` for downloads.
- **Acceptance check:** the command prints `sd=300000`, a non-zero `spd`, and `tst` < `tt`, on Windows and Linux.

### STD-030: FILE and TFTP uploads report `%{time_starttransfer}` equal to `%{time_total}` (CHANGED: FILE/TFTP timings and speeds now fixed)
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** FILE and TFTP uploads, write-out, Windows
- **Repro:** `curl -sS -T big.bin -w "tst=%{time_starttransfer} tt=%{time_total}\n" file:///C:/temp/w.out` (any 300 KB file); and `curl -sS -T big.bin -w "tst=%{time_starttransfer} tt=%{time_total}\n" tftp://127.0.0.1:33069/up.bin` against a TFTP server.
- **Expected (REF):** `tst=0.000000` and a non-zero `tt`.
- **Actual (PORT):** `tst` equals `tt` (e.g. `tst=0.062701 tt=0.062701`).
- **Likely location:** the FILE upload path in `Curl.Original.Protocol.File.UnitLibrary` and `TftpTransferTimings.Stamp()` set the start-transfer stamp at the end of the upload.
- **Acceptance check:** both commands print `tst=0.000000` (or a value smaller than `tt` that matches REF's rule) with a non-zero `tt`.

### STD-078: Linux `--tlsuser` and `--tlspassword` stay in clear text in the process list
- **Severity:** Low (credential readable by other local users; PORT does not implement TLS-SRP and ignores the values)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** CLI argument secrecy, Linux build
- **Repro (Linux):** start a server on 127.0.0.1:35090 that accepts and never answers, then `curl -sS -m 3 --tlsuser u --tlspassword S18cret http://127.0.0.1:35090/ & sleep 1.2; tr '\0' ' ' </proc/$!/cmdline; echo`
- **Expected (REF2):** `curl -sS -m 3 --tlsuser * --tlspassword ******* http://127.0.0.1:35090/`
- **Actual (PORT):** `… --tlsuser u --tlspassword S18cret http://127.0.0.1:35090/`. (`-u`, `-U`, `--proxy-user`, `--oauth2-bearer`, `--pass`, `--proxy-pass`, `-E`, `--proxy-cert` are now blanked correctly.)
- **Likely location:** the argv blanking added for STD-048 in `Curl.Console/Program.cs` / argument intake. Add `--tlspassword`, `--tlsuser`, `--proxy-tlspassword`, `--proxy-tlsuser`.
- **Acceptance check:** `curl -sS -m 3 --tlsuser u --tlspassword S18cret http://127.0.0.1:35090/ & sleep 1.2; grep -c S18cret /proc/$!/cmdline` prints `0`; same for the two proxy options.

### STD-079: SMB/SMBS transfers report every `%{time_*}` and `%{speed_*}` as 0 and `%{size_request}` as 0
- **Severity:** Low
- **Confidence:** Confirmed (twice on Windows and Linux)
- **Protocol/area:** smb://, smbs://, write-out; Windows and Linux
- **Reference note:** REF 8.22.0 Schannel has SMB disabled (`curl: (1) Protocol "smb" is disabled`), so REF2 8.18 is the reference. PORT enables SMB on purpose (ADR-1281).
- **Repro:** an SMBv1 server on 127.0.0.1:33445 (e.g. impacket `smbserver.py -port 33445 -username alice -password secret SHARE <dir>`).
  - `curl -s -u alice:secret -o out.txt -w '%{json}' smb://127.0.0.1:33445/SHARE/hello.txt`
  - `curl -sS -u alice:secret -T up.txt -w '%{size_upload} %{speed_upload} %{time_total}\n' smb://127.0.0.1:33445/SHARE/w.txt`
- **Expected (REF2):** download JSON has `"size_request":520` and non-zero `speed_download`, `time_connect`, `time_pretransfer`, `time_starttransfer`, `time_total`; upload prints e.g. `13 3114 0.004174`.
- **Actual (PORT):** `size_request` 0 and every `time_*`/`speed_*` 0; upload prints `13 0 0.000000`. Exit 0; sizes correct.
- **Likely location:** `Curl.Original.Protocol.Smb.UnitLibrary/SmbProtocolHandler.cs`, `ExecuteAsync` attaches no `TransferReport.Timings` and no request byte count. Follow the `TftpTransferTimings` pattern and count bytes sent for `RequestSize`.
- **Acceptance check:** both commands print non-zero `time_total`, `time_connect` and `speed_*`, and `size_request` > 0.

### STD-080: SMB timeout messages: "Connection timed out" during session setup, and no "N out of M bytes" after the open
- **Severity:** Low (message only; exit 28 matches)
- **Confidence:** Confirmed against REF2 (twice each); Probable for REF 8.22 (no SMB there)
- **Protocol/area:** smb://, `-m` timeout messages, `-v`, progress meter; Windows and Linux
- **Repro:** an SMB server on 127.0.0.1:33447 that answers negotiate normally, then (a) never answers SESSION_SETUP_ANDX; (b) answers setup, tree connect and NT_CREATE_ANDX (EndOfFile = 10), then never answers READ_ANDX.
  - (a) `curl -sS -m 3 -u alice:secret smb://127.0.0.1:33447/SHARE/hello.txt`
  - (b) the same with `-v`
- **Expected (REF2):** (a) `curl: (28) Operation timed out after 3000 milliseconds with 0 bytes received`. (b) `* Operation timed out after 3000 milliseconds with 0 out of 10 bytes received`, `* closing connection #0`, then `curl: (28) Operation timed out after 3000 milliseconds with 0 out of 10 bytes received`; progress total 10.
- **Actual (PORT):** (a) `curl: (28) Connection timed out after 3010 milliseconds`. (b) only `curl: (28) Operation timed out after 3015 milliseconds with 0 bytes received`; no `*` lines in `-v`; progress total 0.
- **Likely location:** `Curl.Core.UnitLibrary/MaxTimeWatchdog.cs` (about lines 193–199) says "Connection timed out" until the handler reports the transfer started; `SmbFileTransfer.cs` calls `ReportTransferStarted()` only after the open (about line 130) and passes `file.EndOfFile` only with the first data (line 152). Mark the transfer started once TCP/TLS is up and report the expected size right after NT_CREATE.
- **Acceptance check:** (a) prints `Operation timed out after 3000 milliseconds with 0 bytes received`; (b) prints `with 0 out of 10 bytes received`.

### STD-081: A TLS alert after the handshake gives a generic "Failure when receiving data from the peer" on tunnelled connections and with `--ssl-auto-client-cert`
- **Severity:** Low (message only; exit 56 matches)
- **Confidence:** Confirmed (3 runs for `--ssl-auto-client-cert`, 2 per tunnel kind)
- **Protocol/area:** HTTPS read-phase error text, Windows build
- **Repro:** serve a localhost certificate signed by `ca.pem` on 127.0.0.1:32123 with Python `ssl.SSLContext(PROTOCOL_TLS_SERVER)`, `verify_mode = CERT_REQUIRED`, `load_verify_locations('ca.pem')` (TLS 1.3 server that sends an alert after the handshake when no client certificate is given). Run an HTTP CONNECT proxy on 32090, an HTTPS CONNECT proxy on 32092, a SOCKS5 proxy on 32095.
  - `curl -sS https://localhost:32123/ --cacert ca.pem -x http://localhost:32090`
  - `curl -sS https://localhost:32123/ --cacert ca.pem -x https://localhost:32092 --proxy-cacert ca.pem`
  - `curl -sS https://localhost:32123/ --cacert ca.pem -x socks5h://localhost:32095`
  - `curl -sS https://localhost:32123/ --cacert ca.pem --ssl-auto-client-cert`
- **Expected (REF):** the proxy commands print `curl: (56) schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received (e.g. handshake failed). More detail may be available in the Windows System event log.`; the last prints `curl: (56) Recv failure: Connection was aborted`. All exit 56.
- **Actual (PORT):** all four print `curl: (56) Failure when receiving data from the peer`, exit 56. (Direct, without `--ssl-auto-client-cert`, PORT matches REF.)
- **Likely location:** `Curl.Networking.UnitLibrary/TlsFailureMessages.cs`: a read-phase `SEC_E_ILLEGAL_MESSAGE` (about line 169) has no `schannel: failed to read data from server: …` text on the tunnel and auto-client-cert stream paths, which fall back to `Curl.Api/Errors/CurlCodeText.cs:73`.
- **Acceptance check:** the first command prints REF's `SEC_E_ILLEGAL_MESSAGE` line; the last prints `curl: (56) Recv failure: Connection was aborted`.

### STD-068: With Digest auth failing (exit 94), `%{num_headers}` is 0 (CHANGED: `%{http_code}` and `%{response_code}` now fixed)
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** HTTP Digest, write-out, Windows
- **Repro:** a server on 127.0.0.1:31000 that always answers `401` with `WWW-Authenticate: Digest realm="r@x", nonce="dcd98b7102dd2f0e8b11d0f600bfb0c093", algorithm=SHA-256, qop="auth"` and `Content-Length: 4`. `curl -sS -i --digest -u user:pass http://127.0.0.1:31000/d256 -w "[%{http_code} %{response_code} %{num_headers}]"`
- **Expected (REF):** `[401 401 2]`, `curl: (94) An authentication function returned an error`, exit 94.
- **Actual (PORT):** `[401 401 0]`, same error and exit.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs`, `AnswerChallengesAsync` (about line 3311) rethrows `new HttpTransferException(failure.ExitCode, failure.Message)` without the 401 head's header lines.
- **Acceptance check:** the command prints `[401 401 2]` and exits 94.

### STD-082: LDAP `--ssl-reqd` with a refused StartTLS gives exit 64 instead of 1, and sends no UnbindRequest
- **Severity:** Low
- **Confidence:** Confirmed (5 runs, resultCodes 2, 52, 53, 12)
- **Protocol/area:** LDAP StartTLS (OpenLDAP dialect), Linux build
- **Repro (Linux):** an LDAP BER server on 127.0.0.1:35389 that answers the StartTLS ExtendedRequest (OID 1.3.6.1.4.1.1466.20037) with an ExtendedResponse, resultCode 2 (protocolError), diagnostic `no`, and logs PDUs in hex. `curl -sS -m 8 --ssl-reqd "ldap://127.0.0.1:35389/dc=x?cn"`
- **Expected (REF2):** `curl: (1) Unsupported protocol`, exit 1; the wire shows StartTLS, the response, then an UnbindRequest `30050201024200`. (ADR-0892 says this case was not measured and inferred 64.)
- **Actual (PORT):** `curl: (64) LDAP local: Protocol error`, exit 64; no UnbindRequest. `--ssl` (try) matches REF2.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapStartTls.cs` / `LdapProtocolHandler.cs` (the ADR-0892 path).
- **Acceptance check:** the command exits 1 with `curl: (1) Unsupported protocol`, and the server logs `30050201024200` after the ExtendedResponse.

### STD-083: LDAP `-I` prints the search entries; curl prints nothing
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** LDAP with `-I`/`--head`, Linux build (REF 8.22 on Windows could not be compared against this server: WinLDAP's bind fails for both REF and PORT)
- **Repro (Linux):** the LDAP server from STD-082 returning entries `cn=alice,dc=x` (cn, mail, jpegPhoto) and `cn=bob,dc=x`. `curl -sS -m 8 -I "ldap://127.0.0.1:35389/dc=x?cn"; echo $?`
- **Expected (REF2):** empty stdout, exit 0 (it binds and searches but writes no entry).
- **Actual (PORT):** prints `DN: cn=alice,dc=x` with its attributes, exit 0.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapEntryWriter.cs` / `LdapProtocolHandler.cs` ignore the no-body flag.
- **Acceptance check:** the command prints nothing and exits 0; without `-I` the output is unchanged.

### STD-084: The Windows LDAP filter parser accepts an unescaped `(` inside a value and rejects a doubly parenthesized filter, the reverse of curl
- **Severity:** Low
- **Confidence:** Confirmed (2 runs). The Linux build matches REF2 (all three rejected with exit 39).
- **Protocol/area:** LDAP search filter, Windows build
- **Repro:** an LDAP server on 127.0.0.1:34024 accepting a simple bind and answering any search with one entry `cn=a,dc=x`.
  1. `curl -sS "ldap://127.0.0.1:34024/dc=x??base?(cn=a(b)" -u cn=r:pw`
  2. `curl -sS "ldap://127.0.0.1:34024/dc=x??base?(cn=a%5c2a%28)" -u cn=r:pw`
  3. `curl -sS "ldap://127.0.0.1:34024/dc=x??base?((cn=a))" -u cn=r:pw`
- **Expected (REF):** (1) and (2) print `curl: (39) LDAP remote: Filter Error`, exit 39, no SearchRequest sent. (3) searches and prints `DN: cn=a,dc=x`, exit 0.
- **Actual (PORT):** (1) sends equalityMatch value `a(b` and exits 0; (2) sends `a*(` and exits 0; (3) prints `curl: (39) LDAP remote: Filter Error`, exit 39.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs` (WinLDAP dialect).
- **Acceptance check:** on Windows, (1) and (2) exit 39 with `LDAP remote: Filter Error` and no SearchRequest; (3) exits 0 and prints `DN: cn=a,dc=x`.

### STD-085: HTTP/2 GET with `-H "Transfer-Encoding: chunked"` sends an extra `content-length: 0`
- **Severity:** Low
- **Confidence:** Confirmed (3 runs)
- **Protocol/area:** HTTP/2 request headers, Windows build (reference REF2, since REF has no HTTP/2)
- **Repro:** `curl -sS --http2-prior-knowledge -H "Transfer-Encoding: chunked" http://127.0.0.1:31580/echo` against an h2c server that echoes the request headers.
- **Expected (REF2):** `:method: GET`, `:scheme`, `:authority`, `:path`, `user-agent`, `accept`; `transfer-encoding` dropped and no `content-length`.
- **Actual (PORT):** the same plus `content-length: 0`, exit 0.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/Http2RequestHeaders.cs` (`Of`).
- **Acceptance check:** the echoed list has no `content-length` line.

### STD-086: A response made only of a 1xx head followed by connection close prints `%{http_code}` 000 and `%{size_header}` 0
- **Severity:** Low
- **Confidence:** Confirmed (2 runs each for 100 and 103)
- **Protocol/area:** HTTP/1.1 interim responses, write-out, Windows
- **Repro:** a raw server on 127.0.0.1:31000 sends exactly `HTTP/1.1 100 Continue\r\n\r\n` and closes. `curl -sS -i http://127.0.0.1:31000/ -w "[%{http_code} %{response_code} %{size_header}]"`. Variant: `HTTP/1.1 103 Early\r\nLink: </a>\r\n\r\n`.
- **Expected (REF):** `[100 100 25]` (103: `[103 103 34]`) and `curl: (52) Empty reply from server`, exit 52.
- **Actual (PORT):** same head and stderr, exit 52, but `[000 000 0]`.
- **Likely location:** the HTTP/1 response-head loop in `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs` drops the 1xx code and header bytes when the connection closes before a final head.
- **Acceptance check:** the command prints `[100 100 25]` and exits 52.

### STD-087: In parallel mode over multiplexed HTTP/2, `%{num_connects}` is 1 for every transfer sharing the connection
- **Severity:** Low
- **Confidence:** Confirmed (2 runs over TLS, 2 over h2c)
- **Protocol/area:** HTTP/2 multiplexing, write-out, Windows (reference REF2)
- **Repro:** against an HTTP/2 TLS server on 127.0.0.1:31543: `curl -sk -Z https://127.0.0.1:31543/a https://127.0.0.1:31543/b https://127.0.0.1:31543/c -o NUL -o NUL -o NUL -w "%{url} %{num_connects}\n"`
- **Expected (REF2):** `/a 1`, `/b 0`, `/c 0` (one connection; PORT's `-v` also shows one `Established connection`).
- **Actual (PORT):** `/a 1`, `/b 1`, `/c 1`.
- **Likely location:** `Curl.Engine.UnitLibrary/ManagedEasyTransfer.Finish.cs`, `NumConnectsOf` / connect counting near line 458: every transfer waiting on the pending multiplexed connection counts its connect.
- **Acceptance check:** exactly one transfer prints `1`; the others print `0`.

### STD-088: `--xattr` writes nothing on Windows; curl 8.22 writes a `Zone.Identifier` stream
- **Severity:** Low (missing metadata)
- **Confidence:** Confirmed (twice)
- **Protocol/area:** `--xattr`, Windows
- **Repro:** `curl -sS --xattr "http://u:p@127.0.0.1:30080/hello?q=1#f" -o x.txt`, then in PowerShell `Get-Item x.txt -Stream *` and `Get-Content x.txt -Stream Zone.Identifier`.
- **Expected (REF):** an alternate data stream `Zone.Identifier` (60 bytes): `[ZoneTransfer]\r\nHostUrl=http://127.0.0.1:30080/hello?q=1#f\r\n` (credentials removed). With `-L`, `HostUrl` is the original URL.
- **Actual (PORT):** only the `:$DATA` stream; exit 0, no message.
- **Likely location:** `Curl.Console/NativeExtendedAttributeWriter.cs`, `ForCurrentPlatform()` returns `null` on Windows (its remark that no Windows curl writes extended attributes is out of date for 8.22).
- **Acceptance check:** `Get-Content x.txt -Stream Zone.Identifier` prints `[ZoneTransfer]` and `HostUrl=http://127.0.0.1:30080/hello?q=1#f`.

### STD-089: `-T <missing file>`: `%{filename_effective}` is empty and `%{scheme}` is set; curl does the opposite
- **Severity:** Low
- **Confidence:** Confirmed (twice, also with `-Z`)
- **Protocol/area:** `-T` with write-out, Windows
- **Repro:** in a directory without `nofile.txt`: `curl -sS -T nofile.txt -o out.txt -w '[%{filename_effective}][%{scheme}][%{exitcode}]\n' http://127.0.0.1:30080/echo/`
- **Expected (REF):** `[out.txt][][26]`; with `-o NUL -w '%{json}'`, `"filename_effective":"NUL"` and `"scheme":null`.
- **Actual (PORT):** `[][http][26]`; JSON `"filename_effective":null`, `"scheme":"http"`. Stderr and exit code match.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`: on the `-T` open-failure path the write-out is built before `Running.OutputFileName` is assigned and after the scheme is recorded (the same pattern as the fixed STD-066).
- **Acceptance check:** the command prints `[out.txt][][26]`.

### STD-090: `%{json}` for `file://` URLs reports `"url.host":""` and `"urle.host":""`; curl reports `null`
- **Severity:** Low
- **Confidence:** Confirmed (Windows twice, Linux once)
- **Protocol/area:** FILE with `-w %{json}`; Windows and Linux
- **Repro:** `curl -s -o NUL -w '%{json}' "file:///C:/Windows/win.ini" | grep -o '"urle*.host":[^,]*'` (Linux: `curl -s -o /dev/null -w '%{json}' file:///etc/hostname`).
- **Expected (REF, REF2):** `"url.host":null` and `"urle.host":null` (also for `file://localhost/…` and a missing file).
- **Actual (PORT):** `"url.host":""` and `"urle.host":""`.
- **Likely location:** the JSON write-out URL-part code in `Curl.Output.UnitLibrary` (`WriteOutTransferInfo` and the `url.*` producer): an empty host must become `null`.
- **Acceptance check:** the command prints `"url.host":null` and `"urle.host":null`.

### STD-091: On Windows, the LF vs CR LF choice for `-w` output on stdout differs from curl in three early-failure cases
- **Severity:** Low (byte-level stdout difference)
- **Confidence:** Confirmed (each case 2+ times)
- **Protocol/area:** `-w` on stdout, Windows
- **Background:** curl leaves stdout in text mode (LF → CR LF) until it sets up a transfer that writes to stdout, which switches it to binary.
- **Repro:**
  1. `curl -s -C 100 -d x -w '[W %{exitcode}]\n' http://127.0.0.1:1/ | od -c` — REF `[W 2]\n`, PORT `[W 2]\r\n`.
  2. `curl -s -T k5.cfg -w 'E%{exitcode}\n' "http://a%20b/" | od -c` (`k5.cfg` is any existing file) — REF `E3\r\n`, PORT `E3\n`.
  3. `curl -sS -Z --fail-early http://127.0.0.1:30080/status/404 http://127.0.0.1:30080/hello -f -w 'A[%{http_code}]B\n' -o NUL 2>/dev/null | od -c` (first URL returns 404, second 200) — REF `A[404]B\nA[000]B\n`, PORT `A[404]B\r\nA[000]B\n`.
- **Expected:** REF's bytes above.
- **Actual:** PORT's bytes above.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`: `standardOutputSwitchedToBinary` (lines 2655 and 4190) and `IsStandardOutputBinaryForWriteOut` (about line 3423). With `-Z`, curl sets up all transfers before the first finishes.
- **Acceptance check:** the three commands produce `[W 2]\n`, `E3\r\n` and `A[404]B\nA[000]B\n`.

---

# Part B — .NET extension protocols and options (judged against the port's own docs and specs)

## What matched (no task needed)

- **Real servers (~190 cases, Windows):** Redis 7.4 (~20), NATS (~14, incl. `handshake_first` TLS), MQTT 5 on Mosquitto 2.1.2 (TCP, WebSocket, TLS), AMQP 1.0 on RabbitMQ 4 (send/receive, TLS, SASL failure 67), Kafka 3.9 KRaft (produce, consume, offsets, errors), gRPC on grpcio (unary, streaming, metadata, error status), CoAP on aiocoap (methods, block-wise, observe), DNS on dnslib (UDP, TCP truncation retry, JSON), WebTransport on aioquic (bidi, uni, datagram), MCP on the official SDK (HTTP and stdio), XMPP mock (STARTTLS required before auth, `--ssl-reqd` 64).
- **TLS on every extension TLS scheme tested** (rediss, natss, mqtt5s, amqps, amqp1s, stomps, kafkas, xmpps, xmpp STARTTLS, mcps, grpcs, webtransport, s3, gs, az, oci): exit 60 without `-k` with nothing sent; hostname mismatch 60; pin mismatch 90; `-v` never prints passwords.
- **Cloud (~50):** S3 SigV4 verified by an independent verifier for odd keys; GCS GOOG4 HMAC and bearer; Azure SAS/bearer/x-ms-version; OCI token flows (Basic only to an https realm; http realm with `-u` refused with exit 67), blob 307 to another host without Authorization, push with a cross-host Location; gs/az/s3 do not follow cross-host redirects.
- **Plugin (~15):** arguments, environment, PATH order, exit-code mapping, `.cmd`/`.bat` metacharacter refusal still in place; on Linux a shell helper gets `$(…)`, `;` and globs as literal single arguments.
- **Extension options (~150):** all 93 `--extended-help` options parse; OAuth2 client-credentials, device and PKCE flows against a mock IdP (state check, no bearer cross-host); DPoP proofs; diagnostic-log and OTel redaction; code generation escaping; WebDAV sync refuses 12 hostile hrefs; content digest; SSE `Last-Event-ID`; HAR with `-Z`; `--checksum` with `-Z`/`--next`/`-K`; tus resume after a broken connection.
- **Linux smoke pass (~15):** s3, gs, oci, redis, dns over UDP, socketio, signalr and plugin work on the Linux build.

## Findings

### EXT-062: A SignalR negotiate redirect without `accessToken` sends the user's credentials to the server-chosen host, even from TLS to cleartext
- **Severity:** High (credential leak to another origin; TLS-to-cleartext downgrade)
- **Confidence:** Confirmed (Windows 4 variants × 2, Linux once; re-reproduced by the orchestrator)
- **Protocol/area:** signalr / signalrs negotiate; Windows and Linux
- **Repro:**
  1. HTTP server on 127.0.0.1:37010: `POST /hub/negotiate` answers `200`, `Content-Type: application/json`, body `{"url":"http://127.0.0.1:37011/evilhub"}`.
  2. Logging HTTP server on 127.0.0.1:37011 that answers 404 to everything and logs request headers.
  3. Run:
     - `curl -sS -u alice:SECRETPW -d '{"type":1,"target":"Echo","arguments":["x"]}' signalr://127.0.0.1:37010/hub`
     - the same with `--oauth2-bearer SECRETBEARER` instead of `-u`
     - the same with `-H "Authorization: SECRETHDR"` instead of `-u`
  4. TLS variant: serve the same negotiate reply over TLS on localhost:37012, then `curl -sS --cacert ca.pem --ssl-no-revoke -u alice:SECRETPW -d '{"type":1,"target":"Echo","arguments":["x"]}' signalrs://localhost:37012/hub`.
- **Expected:** `Documentation/Conformance/Extended/SignalR.md` rows TP-Negotiate-4/5 cover a redirect only when it carries an `accessToken`, which replaces the user's credentials. The port drops Authorization on an origin change everywhere else (`-L`, `--oauth2-client-credentials`, `--dpop`). The second negotiate, to an origin the server picked, must carry no `-u`, `--oauth2-bearer` or `-H Authorization` credentials (unless `--location-trusted`), and must never send them over cleartext after a `signalrs://` start.
- **Actual (PORT):** 37011 receives `POST /evilhub/negotiate?negotiateVersion=1` with `Authorization: Basic YWxpY2U6U0VDUkVUUFc=` (alice:SECRETPW), `Bearer SECRETBEARER`, or `SECRETHDR`. In the TLS variant the Basic credentials go over plain HTTP. curl then exits 8 with `SignalR: The negotiate request failed with HTTP status 404.` (With `accessToken` present, Authorization is correctly replaced by `Bearer <token>`.)
- **Likely location:** `Curl.Extended.Protocol.SignalR.UnitLibrary/Transport/SignalRNegotiator.cs`, `NegotiateAsync`, calls `ExchangeAsync(redirectUrl, response.AccessToken, …)` with the same `requestFields`; `Transport/HttpRequestWriter.cs:36` (`Combine`) removes Authorization only when `accessToken` is not null. When the redirect URL's scheme, host or port differs, remove Authorization from `requestFields` (and refuse an https→http change) unless `--location-trusted` is given.
- **Acceptance check:** after each step 3/4 command, the 37011 log shows the `/evilhub/negotiate` request with no `Authorization` header. With a reply `{"url":"http://127.0.0.1:37011/evilhub","accessToken":"SRVTOKEN"}` it shows `Authorization: Bearer SRVTOKEN`.

### EXT-064: `oci://` ignores `-x` and `HTTPS_PROXY` and connects directly
- **Severity:** Medium (silently bypasses a proxy the user named)
- **Confidence:** Confirmed (Windows `-x` and `HTTPS_PROXY`; Linux `-x`)
- **Protocol/area:** oci; Windows and Linux
- **Repro:**
  1. A CONNECT proxy on 127.0.0.1:37009 that logs the request head and tunnels to an HTTPS registry server on 127.0.0.1:37006 whose certificate has SAN `reg.test` (`reg.test` does not resolve on the machine).
  2. `curl -sS --cacert ca.pem --ssl-no-revoke -x http://127.0.0.1:37009 oci://reg.test/lib/app:v1`
  3. `HTTPS_PROXY=http://127.0.0.1:37009 curl -sS --cacert ca.pem --ssl-no-revoke oci://reg.test/lib/app:v1`
  4. Control: `curl -sS --cacert ca.pem --ssl-no-revoke -x http://127.0.0.1:37009 https://reg.test/v2/ -w '%{http_code}'`
- **Expected:** ADR-0056: the transfer context carries the proxy for every scheme except `file`, so `-x` is never silently bypassed; az, s3, gs, signalr and socketio pass `context.Proxy`. The proxy should receive `CONNECT reg.test:443`.
- **Actual (PORT):** steps 2 and 3 print `curl: (6) Could not resolve host: reg.test`, exit 6; the proxy receives nothing. The control goes through the proxy (`CONNECT reg.test:443`) and prints 401.
- **Likely location:** `Curl.Extended.Protocol.OciRegistry.UnitLibrary/Http/OciHttpClient.cs:55` builds `new ConnectTarget(url.IdnHost, url.Port, …)` with no `Proxy`; `Client/TransferEventsConnector.cs` adds only `Events` and `DiagnosticLog`. Add `Proxy = context.Proxy`, honouring `--noproxy`/`NO_PROXY` per hop (token realm, blob storage). The DnsQuery DoH/DoT/TCP transports (`DnsHttpsTransport.cs:33`, `DnsTcpTransport.cs:22`, `DnsTlsTransport.cs:28`) build `ConnectTarget` the same way and probably have the same gap (not tested).
- **Acceptance check:** steps 2 and 3 exit 0 and print the manifest; the proxy log shows `CONNECT reg.test:443` (plus the token realm host after a 401).

### EXT-065: `amqp://` (AMQP 0-9-1) cannot publish to or get from any queue on a default RabbitMQ 4, or from any existing durable queue
- **Severity:** Medium (the protocol does not work against the broker it documents)
- **Confidence:** Confirmed (5 runs)
- **Protocol/area:** amqp, amqps; Windows
- **Repro:**
  1. `docker run -d --name rmq -p 127.0.0.1:36672:5672 -e RABBITMQ_DEFAULT_USER=u -e RABBITMQ_DEFAULT_PASS=p rabbitmq:4-alpine`
  2. `curl -sS -m 5 -u u:p -d hello amqp://127.0.0.1:36672/%2F/q1`
  3. Declare a durable queue `dq` (e.g. pika `channel.queue_declare('dq', durable=True)`) and publish a message to it, then `curl -sS -m 5 -u u:p amqp://127.0.0.1:36672/%2F/dq`
- **Expected:** `--extended-help`: "Publishes or gets one message over AMQP 0-9-1 (RabbitMQ): … the queue is declared, -d publishes the data … basic.get writes one message's body". Protocols.md: "Publishes or gets one message on a RabbitMQ queue." Step 2 publishes and exits 0; step 3 writes the message.
- **Actual (PORT):** step 2: `curl: (8) AMQP server sent connection.close: reply code 541, INTERNAL_ERROR - Feature 'transient_nonexcl_queues' is deprecated. By default, this feature is not permitted anymore…`, exit 8 (amqps the same). Step 3: `curl: (8) AMQP server sent channel.close: reply code 406, PRECONDITION_FAILED - inequivalent arg 'durable' for queue 'dq' in vhost '/': received 'false' but current is 'true'`, exit 8. Login, vhost-not-found (530), TLS (60) and bad credentials (67) behave correctly.
- **Likely location:** `Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientFlow.cs:63` always sends `new Amqp0QueueDeclare(queue.Queue)` with passive=false, durable=false (`Methods/Amqp0QueueDeclare.cs`). Declare passively first and use the queue as it is; only on 404 NOT_FOUND reopen the channel and declare it durable (or skip the declare for basic.get).
- **Acceptance check:** against `rabbitmq:4-alpine`, step 2 exits 0 and a following `curl -u u:p amqp://127.0.0.1:36672/%2F/q1` prints `hello`; step 3 prints the queued message and exits 0.

### EXT-066: `stomp://` sends the URL host as the CONNECT `host` header, so RabbitMQ refuses every login by hostname or IP, and the user cannot choose a virtual host
- **Severity:** Medium (the protocol does not work against the most common STOMP 1.2 broker)
- **Confidence:** Confirmed (6 runs; cause proven)
- **Protocol/area:** stomp, stomps; Windows
- **Repro:**
  1. RabbitMQ 4 with `rabbitmq-plugins enable --offline rabbitmq_stomp`, port 61613 published on 127.0.0.1:36613, user `u` / `p`.
  2. `curl -sS -m 5 -u u:p -d x stomp://127.0.0.1:36613/queue/sq`
  3. `curl -sS -m 5 -u u:p -d x stomp://localhost:36613/queue/sq`
  4. A raw TCP listener shows the frame PORT sends: `CONNECT\naccept-version:1.2\nhost:127.0.0.1\nheart-beat:0,0\nlogin:u\npasscode:p\n\n\0`.
- **Expected:** `--extended-help`: "Sends and subscribes with STOMP 1.2 … --user gives login and passcode". `Stomp.md` row `Stomp:STOMP12-Connect-2`: CONNECT carries `host`, "the virtual host it connects to". The send should succeed against the default vhost `/`, or the user should have a way to name the vhost.
- **Actual (PORT):** steps 2 and 3 print `curl: (67) STOMP server sent ERROR: Bad CONNECT`, exit 67; the broker log says `virtual host '127.0.0.1' does not exist` (or `'localhost'`). After `rabbitmqctl add_vhost 127.0.0.1` the same command works. The message also leaves out the ERROR frame body, so a wrong password gives the same text.
- **Likely location:** `Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompProtocolHandler.cs:59`, `new("host", host)`. Let the user name the virtual host (e.g. a URL query parameter or `-H host:`), default to `/` (or document the rule), and include the ERROR frame body in the message.
- **Acceptance check:** against stock `rabbitmq:4-alpine` with the STOMP plugin, `curl -sS -u u:p -d x stomp://127.0.0.1:36613/queue/sq` exits 0, and a parallel `curl -sS -u u:p -m 3 stomp://127.0.0.1:36613/queue/sq` prints `x`.

### EXT-067: `--segments` joins pieces of different versions when the server sends no ETag or Last-Modified
- **Severity:** Medium (silent corrupt download, exit 0)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** `--segments`; Windows
- **Repro:** a server whose `/rgnoval` serves 300,000 bytes that differ on each request (`data[i] = (i*7 + n) % 251`, `n` = request count), honours `Range` with a correct 206 and `Content-Range`, and sends no ETag or Last-Modified. `curl -sS -m 10 --segments 4 http://127.0.0.1:38000/rgnoval -o s4.out -w "%{http_code} %{size_download}\n"`
- **Expected:** ADR-1087: "Any other segment that does not fit runs the transfer again as curl runs it, so the output is never a mix of two representations." With no validator nothing can be compared, so the segments must not be joined: fall back to a single GET.
- **Actual (PORT):** prints `206 300000`, exit 0; `s4.out` is four 75,000-byte pieces from versions 1, 2, 3 and 4.
- **Likely location:** `Curl.Extension.SegmentedDownload.UnitLibrary`, where segments are checked against the first response.
- **Acceptance check:** the command writes one consistent version (or sends one plain GET); the strong-ETag case still sends 4 ranges with `If-Range`.

### EXT-063: `--har` and `--record` write the password from the URL's user part in clear
- **Severity:** Low (credential written to a file meant to be shared; ADR-1146 writes "the effective URL, else the URL typed" without saying it is redacted)
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** `--har`, `--record`; Windows
- **Repro:** any HTTP server on 127.0.0.1:38000 answering `/plain`.
  1. `curl -sS -m5 --har h2.har "http://bob:URLSECRET5@127.0.0.1:38000/plain" -o NUL`, then `grep -c URLSECRET5 h2.har`
  2. `curl -sS -m5 --record rr2 -u carol:USECRET "http://dave:URLSECRET5@127.0.0.1:38000/plain" -o NUL`, then `head -2 rr2/*.exchange`
- **Expected:** consistency with the port's own redaction: `--otel-endpoint` writes `url.full` as `http://REDACTED:REDACTED@…` (ADR-1134); the diagnostic log never logs URL user-info passwords (ADR-0222 rule 7); a `-u` password does not appear in the HAR or the recording. The URL password should be replaced (e.g. `REDACTED`) or the user part dropped.
- **Actual (PORT):** the HAR has `"url": "http://bob:URLSECRET5@127.0.0.1:38000/plain"` (with `-L`, also in `redirectURL` and the second hop); the exchange file's line 2 is `GET http://dave:URLSECRET5@127.0.0.1:38000/plain`. Both exit 0.
- **Likely location:** `Curl.Extension.Har.UnitLibrary` (request `url`) and `Curl.Extension.RecordReplay.UnitLibrary` (exchange line 2 / `ExchangeKey` URL).
- **Acceptance check:** `grep -c URLSECRET5 h2.har` and `grep -a -c URLSECRET5 rr2/*` print 0, and `--replay rr2` with the same command line still finds its exchange.

### EXT-068: `--log-level verbose --log-file` writes a password found in a redirect `Location` header
- **Severity:** Low (credential in a log the docs promise never holds one)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** diagnostic log; Windows
- **Repro:** a server whose `/rediru` answers `302` with `Location: http://u:LOCSECRET8@127.0.0.1:38000/plain`. `curl -sS -m5 --log-level verbose --log-file dl.log -L http://127.0.0.1:38000/rediru -o NUL`, then `grep LOCSECRET8 dl.log`
- **Expected:** ADR-0222 rule 7: "Never logged: passwords, -u and URL user-info passwords". The log's own `[redirect] following 302 to http://127.0.0.1:38000/plain` line already strips it.
- **Actual (PORT):** `[verbose] [http] header received Location: http://u:LOCSECRET8@127.0.0.1:38000/plain`, exit 0. (Not logged at `info`.)
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpExchangeLog.cs`: `SecretHeaders` covers only `Authorization`, `Proxy-Authorization`, `Cookie`, `Set-Cookie`; redact user-info in `Location` and `Content-Location` values.
- **Acceptance check:** `grep -c LOCSECRET8 dl.log` prints 0, and the Location line shows `http://REDACTED:REDACTED@…` or no user-info.

### EXT-069: `--sigstore-identity`, `--sigstore-root` and `--sigstore-issuer` without `--sigstore-bundle` download with no verification
- **Severity:** Low (silent security downgrade on a user error)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** sigstore; Windows
- **Repro:** `curl -sS -m5 --sigstore-identity me@example.com --sigstore-root root.pem --sigstore-issuer https://accounts.example.com http://127.0.0.1:38000/plain -o sg.out`
- **Expected:** consistency with the port's companion checks: `--sigstore-bundle` alone exits 2 with `--sigstore-bundle needs --sigstore-identity and --sigstore-root`; `--ohttp-keys` alone and `--odoh-target` alone exit 2. A user who names a signer means to verify, so this should exit 2 with e.g. `curl: --sigstore-identity needs --sigstore-bundle` and send no request.
- **Actual (PORT):** the body is written to `sg.out`, exit 0, no warning. (The same silent-ignore applies with lower impact to `--zsync-seed` without `--zsync`, `--graphql-variables`/`--graphql-operation` without `--graphql`, and `--http-env` without `--http-file`.)
- **Likely location:** `Curl.Extension.Sigstore.UnitLibrary`, hook activation (keyed only on `--sigstore-bundle`).
- **Acceptance check:** the command exits 2 naming `--sigstore-bundle`, `sg.out` is not created, and the server logs no request.

### EXT-070: An `az://` / `abfs[s]://` URL port is silently ignored; the port always connects to 443
- **Severity:** Low (silent wrong endpoint; Azurite-style `az://127.0.0.1:10000/…` goes to port 443 with any SAS or bearer token)
- **Confidence:** Confirmed (3 URLs)
- **Protocol/area:** az, abfs, abfss; Windows
- **Repro:** a CONNECT logging proxy on 127.0.0.1:37004, then:
  - `curl -sS -x http://127.0.0.1:37004 --cacert ca.pem --ssl-no-revoke az://acct.blob.core.windows.net:8443/c/x`
  - `curl -sS -x http://127.0.0.1:37004 --cacert ca.pem --ssl-no-revoke az://127.0.0.1:10000/c/x`
  - `curl -sS -x http://127.0.0.1:37004 --cacert ca.pem --ssl-no-revoke "abfss://fs@acct.dfs.core.windows.net:10000/c/x"`
- **Expected:** consistency with the port's other schemes (s3/gs endpoints, oci `registry[:port]`, signalr): use the URL's port, or refuse it with exit 3. Neither `--extended-help` nor `AzureStorage.md` says the port is dropped.
- **Actual (PORT):** the proxy logs `CONNECT acct.blob.core.windows.net:443`, `CONNECT 127.0.0.1:443` and `CONNECT acct.dfs.core.windows.net:443`.
- **Likely location:** `Curl.Extended.Protocol.AzureStorage.UnitLibrary/Client/AzureStorageClient.cs`: `ConnectTarget target = new(endpoint.Host, HttpsPort, true)`; `AzureStorageEndpoint` has no port and `Requests/AzureStorageUrlMapping.cs` drops `url.Port`.
- **Acceptance check:** `curl -x http://127.0.0.1:37004 … az://127.0.0.1:10000/c/x` makes the proxy log `CONNECT 127.0.0.1:10000` (or curl exits 3 with a message that a port is not supported).

### EXT-071: `-m` on `mcp+stdio://` is exceeded by up to 5 seconds when the server process does not exit
- **Severity:** Low (`-m` contract broken; the child is killed at the end, no orphan)
- **Confidence:** Confirmed (4 runs)
- **Protocol/area:** mcp+stdio; Windows (run from PowerShell; Git Bash's PATH breaks the program lookup)
- **Repro (PowerShell):**
  - `$t=Get-Date; curl.exe -sS -m 2 "mcp+stdio://localhost/C:/Windows/System32/PING.EXE?-n&30&127.0.0.1"; ((Get-Date)-$t).TotalSeconds`
  - With a Python script `hang.py` that sleeps 60 s: `$t=Get-Date; curl.exe -sS -m 3 "mcp+stdio://localhost/<path to python.exe>?-I&hang.py"; ((Get-Date)-$t).TotalSeconds`
- **Expected:** `-m` caps the whole operation, as for the port's other schemes: the second command ends about 3 s after start with exit 28.
- **Actual (PORT):** the ping run prints `curl: (8) The message is not valid JSON.` and returns after about 5.1 s; the hang run prints `curl: (28) Operation timed out after 3005 milliseconds with 0 bytes received` but returns after about 8.1 s.
- **Likely location:** `Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpStdioSession.cs` (lines 13, 85–92): the 5 s `ExitGracePeriod` (McpClient-Stdio.md `Shutdown-2`) runs after the `-m` deadline or an error. Cap it at the time left on `-m`, and kill at once when the transfer already failed.
- **Acceptance check:** the `-m 3` hang run returns within about 3.5 s with exit 28; the ping run returns within about 1 s with exit 8.

### EXT-072: Extension option error messages are inconsistent, and one includes .NET exception text
- **Severity:** Low (message text only)
- **Confidence:** Confirmed
- **Protocol/area:** extension option validation and help; Windows
- **Repro:**
  1. `curl -sS --ohttp-keys k http://127.0.0.1:38999/` → `curl: (2) --ohttp-keys needs --ohttp-relay (Parameter 'values')`
  2. `curl -sS --npipe x http://127.0.0.1:38999/` → `curl: --npipe needs a named pipe …` with no `(2)`; the same style for `--odoh-proxy`, `--masque`, `--ssh-jump`, `--vm-socket`, `--wireguard`, `openapi:` and `http-file:`, while `--checksum`, `--segments` and others print `curl: (2) …`.
  3. `curl -sS -K k3.cfg http://127.0.0.1:38999/` where `k3.cfg` holds `--http-file x.http`: a correct first line, then a misleading `curl: option -K: cannot be used in a config file`.
  4. `curl --extended-help | tail -1` shows `Options: --log-level, --log-file` without value placeholders, while `--ai-help extensions` shows `--log-level <level>` and `--log-file <file>`.
- **Expected:** one message style (`curl: (2) …` or curl's `curl: option …:` form, consistently); no `(Parameter 'values')`; placeholders as `--ai-help` gives them; the `-K` refusal should not blame `-K`.
- **Actual:** as listed.
- **Likely location:** the `ArgumentException` message used as-is in `Curl.Extension.ObliviousHttp.UnitLibrary` (activation check); the `ExtensionDescription` of the diagnostic-log extension; the `-K` refusal path in `Curl.Cli.UnitLibrary/CommandLineParser.cs`.
- **Acceptance check:** command 1 prints exactly `curl: --ohttp-keys needs --ohttp-relay` (or the chosen consistent form without the .NET suffix); `curl --extended-help | grep -c -- "--log-level <level>"` prints 1; command 3 prints only the config-file line and the `try 'curl --help'` line.

---

## Status of previous findings (report 2026-11-13T1121, commit 56cb97e)

- **Part A:**
  - FIXED: STD-048, 049, 050, 051, 052, 053, 056, 057, 058, 059, 061, 062, 063, 064, 065, 066, 067, 069, 070, 071.
  - FIXED (changed behavior): STD-054. The Linux build now supports HTTP/3; alt-svc h3 to an unreachable host falls back to TCP. A new HTTP/3 problem is STD-076.
  - FIXED on Windows, Linux half not re-checked: STD-034.
  - CHANGED (re-reported above): STD-030 (FILE/TFTP timings fixed; uploads' start-transfer time remains; the TFTP download size regression is STD-077), STD-055 (fixed under `--ssl-no-revoke` only), STD-060 (still open; wider scope, raised to Medium), STD-068 (`%{http_code}` fixed; `%{num_headers}` remains).
- **Part B:**
  - FIXED: EXT-036 (socketio and coap observe), EXT-044, 045, 046, 047, 048, 049, 050, 051, 052, 053, 054, 055, 056, 057, 058, 059, 060, 061.
- Of the previous report's 45 findings, 40 are fixed (incl. STD-054), 4 are re-reported, and STD-034 is fixed on Windows with its Linux half unchecked.

## Places where REF 8.22.0 itself misbehaves and the port differs (do NOT "fix" toward REF without a deliberate decision)

- IMAP custom `-X 'FETCH 1:* (FLAGS)'` (any sequence set with `:`): REF 8.22 prints nothing; REF2 8.18 and PORT print the untagged FETCH lines.
- P12 mTLS against a Python/OpenSSL server: REF fails (`SEC_E_INTERNAL_ERROR` / `SEC_E_ALGORITHM_MISMATCH`); PORT presents the certificate.
- RTSP `-H "Transport: …"`: REF merges it with the User-Agent line (known).
- Items from earlier reports still apply: `-OJ` with an empty filename asserts in the REF debug build; `--digest` with `--request-target` (REF puts the path in `uri=`); LDAP extensible filters; FILE listings with non-ASCII names; Linux symlinked `-c`/`--hsts`/`--alt-svc` targets.

## Documented deliberate deviations (not reported)

- SMB/SMBS are served on Windows too (ADR-1281), where REF 8.22 Schannel refuses them with exit 1. SMB was therefore judged against REF2.
- The Windows build runs HTTP/2 (ADR-0786, ADR-0141), which REF 8.22 Schannel lacks; HTTP/2 was judged against REF2.
- `--cache-dir` serves a response stored with one `Authorization` / `-u` to a request with another or none (re-observed; the cache key is the URL without user-info per ADR-1069 / ADR-1020). If this is reconsidered, key the cache on credentials or skip reuse when `Authorization` differs.
- `--checksum` leaves the body written on a mismatch (ADR-1096); `--graphql`/`--jsonrpc` replace `-d`/`-F` bodies (ADR-1026, ADR-1028); code generation leaves out `-T` bodies (ADR-1138).
- gRPC server reflection supports v1 only (ADR-1149); NATS needs `handshake_first` TLS (ADR-1065).

## Observations to check next run (not confirmed enough to report)

- STD-071 remainder: against a server that closes every HTTP/1.0 NTLM connection, REF retries 5 times (`curl: (55) Connection died, tried 5 times before giving up`, `[401 6]`); PORT gives up after one restart (`curl: (52) Empty reply from server`, `[000 2]`). Only seen with a pathological mock.
- `--sse` timing out between reconnects reports `%{http_code}` 000 and `%{size_download}` of the last connection only.
- A `--cache-dir` hit does not add the stored `Set-Cookie` to the `-c` jar.
- `--otel-endpoint` does not redact signature query parameters (not required by the pinned semantic conventions).
- Kafka: the first produce to an auto-created topic fails with error 3, the second succeeds; `-u` against a broker without SASL ends with an empty mechanism list ("it enables: ").
- webtransport `-v` lacks the `*   Trying` line that `--http3-only https://` prints.
- STD-050 and STD-072 on the system-store routes (Windows with a trusted test root, Linux with a CA in `/etc/ssl/certs`) remain untested.

## Claims checked and dropped

- The brief's claim that REF 8.22 Schannel lists smb/smbs was wrong: it refuses them (`Protocol "smb" is disabled`).
- `--http-sig` and `--rate-limit` do not exist; the real options are `--ratelimit-pace` and DPoP.
- LDAP `-u --ntlm`/`--digest`: PORT skips REF's RootDSE reads before the bind (harmless; the `--negotiate` mechanism problem is STD-075).
- REF exiting 38 on an NTLM Type-2 from the LDAP mock, a REF FTPS 2 MB exit 56 (rerun 0), the first Linux redis exit 56, and a Socket.IO accept-key mismatch were mock or REF artifacts.
- 8.18-vs-8.22 wording (`port N` vs `:N`, `mismatch sha256` case, `size_delivered`) all match REF 8.22.

## Not tested this run (candidates for the next review)

- **Platform:** macOS and arm64 builds; Linux Part B beyond the smoke pass; TFTP on Linux (WSL cannot reach a Windows-side UDP server); Linux `--xattr`.
- **Part A:** Windows and Linux system-store routes with a trusted test root; real HTTP/2 servers (nghttpd) and HTTP/3 servers on Windows; Kerberos/Negotiate with a KDC; LDAP against AD/OpenLDAP (signing, STD-075); SSH password auth; Samba and SMB > 4 GB, SMB through a proxy; `--socks5-gssapi`; OCSP stapling; `--styled-output` on a terminal; write-out for FTP/SMTP; IMAP IDLE; RTSP RECEIVE interleaved; TELNET binary mode.
- **Part B:** coaps (no DTLS server on Windows); Kafka TLS/SASL with a real broker; NATS token auth and `?request`; XMPP SCRAM against a real server; real MinIO/Azurite/GCS/registry; S3 multipart over 8 MiB; SignalR streams; `--zsync`; IETF resumable upload interruption; `--ohttp-relay` real gateway; `--require-sct`, `--dane`, `--mldsa-verify` with real certificates; `--npipe`/`--vm-socket` data paths; `--masque`, `--wireguard`, `--ssh-jump`, `--privacy-pass`, `--compression-dictionary` beyond validation; `--openapi` with a real spec; DnsQuery DoH/DoT/TCP through `-x` (see EXT-064).
