# Curl Fitness Review — 2026-12-05T1410

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-05 14:10 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `5742d1e64cf09b6a9eec1273c676bcf1e4a37452`, 498 commits after `12af970` (report 2026-12-02T1448) and after `1082550` (report 2026-12-04T2128) |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `5742d1e`, equal to the cloned HEAD). Both report `curl 8.23.0` and list `Unicode` in `-V`. |
| Target version | curl 8.23.0 (ADR-1528, `Gap/Baselines/target.json`), unchanged. |
| Primary reference (Part A) | Windows' own `C:\Windows\System32\curl.exe` 8.23.0 (Schannel, WinLDAP, Unicode build). It has no brotli, zstd, scp/sftp, PSL, NTLM, HTTP/2 or HTTP/3. |
| Secondary references | Git for Windows `curl.exe` 8.22.0 (Schannel, Debug build; debug-only lines ignored), only where the primary lacks the feature (SFTP/SCP, RTSP, NTLM, zstd). WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2, MIT krb5) for the Linux build; every 8.18-vs-8.23 difference was checked against curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`, which is also the HTTP/3 reference. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS trust, CRLs, OCSP stapling, LDAP, Kerberos, DoH, HTTP/1.1 and proxies, HTTP/2, HTTP/3, FTP/FTPS, SFTP, TFTP, MQTT, mail, and Part B spot checks. |
| Test servers | Pinned real servers from the review workspace's `TestServers.md` (OpenLDAP, OpenDJ, Samba AD, apache-gssapi + MIT KDC, go-httpbin, httpbun, squid, gost, Caddy, Traefik, lighttpd, nghttpx, h2-negative, vsftpd, asyncssh, atmoz/sftp, mosquitto, live555, dictd, geomyidae, telnetd, Dovecot 2.4, Cyrus, Exim, s3proxy, gcpemu, Azurite, floci-az, registry + docker_auth, Samba, RabbitMQ, Strimzi + Keycloak, NATS, Redis, kvrocks, Qpid, Prosody, podinfo, step-ca, ghostunnel, webtransport-go and others), plus Python mocks for malformed replies, OCSP/CRL PKIs, an aioquic HTTP/3 sink and a hyper-h2 mock. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 2 | 6 | 19 | 27 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 4 | 5 | 9 |

About 2,550 differential and spec cases were run by 8 parallel reviewers (Windows TLS ~400, Linux TLS/LDAP/Kerberos/DoH ~470, HTTP/1.1/CLI/proxies ~450, HTTP/2/HTTP/3/WebSocket ~120, file transfer ~420, mail ~260, cloud storage and extension options ~170, messaging extended protocols ~230), and a ninth reviewer re-checked every finding of report 2026-12-04T2128. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced both High findings (STD-300, STD-301) and the `--cache-dir` credential finding (EXT-147).

Numbering: new findings continue from report 2026-12-04T2128 (STD-300 onward, EXT-153 onward). Partly fixed findings keep their old IDs (STD-253, STD-284, EXT-147).

### Release readiness verdict

**Not ready for a public release yet: four security blockers remain (one High). Every blocker and "before drop-in" item of report 2026-12-04 is fixed except EXT-147, which is partly fixed.** Of the 37 findings in that report, **34 are fixed** and 3 are partly fixed (STD-253, STD-284, EXT-147). Every finding of report 2026-12-02 is still fixed, apart from one remaining path of STD-247, now filed as STD-302.
As in earlier rounds, the new findings sit next to the last fixes: Windows revocation with stapled OCSP (STD-300, STD-303), credentials that hooks or proxies add after a redirect or cache lookup (STD-302, EXT-147), and curl 8.23.0 behaviour not yet carried over (LDAP text encoding STD-305/306, `-J` from Location STD-307). STD-301 is new ground: HTTP/3 uploads were first tested at size this round, now that STD-273 is fixed.
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim: STD-301 (High) and the items in the second table must be fixed too.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-300 | High | Windows: a good stapled OCSP answer for the leaf hides an intermediate whose revocation status is unknown (exit 0 where curl refuses with 60) |
| STD-302 | Medium | `--proxy-header` `Authorization`/`Cookie` still go into the CONNECT after a cross-host redirect (with `-p`, or a redirect to https) |
| EXT-147 | Medium | `--cache-dir` serves a response fetched with `--user-from-keychain` or an OAuth2 flow token to requests with no or other credentials |
| EXT-153 | Medium | `-x` / `ALL_PROXY` are silently ignored for coap, dns and webtransport: traffic goes direct |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-301 | Windows HTTP/3 uploads over ~1 MB fail, hang, or report the full upload while the server got only part of it |
| STD-304 | `--connect-to` with a Unicode host name is ignored: the transfer goes to the real host |
| STD-305 | Windows LDAP double-encodes non-ASCII URL text: searches silently find nothing, exit 0 |
| STD-306 | LDAP writes non-ASCII DNs raw (Windows: corrupted Windows-1252 bytes) instead of `DN:: <base64>` |
| STD-307 | `-O -J` without `-L` ignores the `Location` name: another file is written, exit 0 where curl exits 23 |
| EXT-154 | Windows `--ws-repl` sends piped UTF-8 lines as mojibake |

**Earlier reports, status now:**
- Report 2026-12-04T2128 (read from the .NET repo's `Documentation/Reviews/`; it is not in this workspace's `reports/` or git history). Blockers: STD-287 FIXED, STD-288 FIXED, EXT-150 FIXED, EXT-147 PARTLY FIXED (the `-u` case is fixed; keychain and OAuth2 credentials remain). "Before drop-in": EXT-141, EXT-146, EXT-148 and STD-286 all FIXED.
- Report 2026-12-02T1448 (`reports/Done/`). Blockers: STD-245, STD-246, STD-248, STD-249, EXT-133 and STD-259 still FIXED; STD-247 FIXED for forwarded requests, with the CONNECT path still open as STD-302. "Before drop-in": STD-275, EXT-134, EXT-135 and EXT-136 still FIXED.

**Strengths:**
- **Windows TLS (~400 cases):** every earlier OCSP, name-constraint and intermediate-anchor finding stays fixed. ~90 AIA OCSP cases below an intermediate anchor (responder kinds, RSA-PSS, SHA-1, Ed25519) and 33 name-constraint cases match Schannel, and so do pinning, cipher and version options and the HTTPS-proxy variants.
- **Linux TLS, LDAP, Kerberos and DoH (~470):** CRL scope, 28 OCSP-staple cases, client certificates and `--proxy-*` TLS options match OpenSSL curl. LDAP bind sequences now match WinLDAP exactly (no NTLM leak to non-AD servers), and the Kerberos AP-REQ requests mutual authentication.
- **HTTP/1.1, CLI and proxies (~450):** ~110 redirect credential cases leak nothing. Cookies, netrc, HSTS, alt-svc, `-J`/Content-Disposition, `--retry`, `-Z`, `--next`, 68 malformed replies and SOCKS/HTTP proxies all match.
- **HTTP/2, HTTP/3 and WebSocket (~120):**
  - HTTP/3 downloads now work up to 100 MB, with 30-way multiplexing.
  - Alt-Svc matches curl 8.23.0.
  - All h2-negative cases and 21 WebSocket cases match.
- **File transfer (~420) and mail (~260):** FTP/FTPS, SFTP/SCP, TFTP, MQTT, DICT, GOPHER, FILE and RTSP match byte for byte. The port never accepted an SSH host key the reference rejected. No `PASS` or SASL credential is sent in clear under `--ssl-reqd`, whether STARTTLS is refused, injected or followed by PREAUTH.
- **Part B (~400):**
  - Every 2026-12-04 Part B finding except EXT-147 is fixed.
  - Cloud-storage uploads and downloads are byte-exact.
  - TLS verification works on every TLS-capable extended protocol.
  - No credential reaches a wrong host on redirects, and malformed replies cause no crash or hang.
  - Kafka OAUTHBEARER works.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 for the areas in the run header (Part B and file transfer spot-checked on Linux). macOS and arm64 were not tested.
- STD-301 was seen on Windows only. Linux under packet loss (`tc netem`) was not tested, but the faulty resend code is shared.
- **Not tested:**
  - HTTP/3 0-RTT and brotli.
  - NTLM against an HTTP server.
  - Windows `--negotiate` with a real KDC, and LDAP SASL GSSAPI with a real KDC.
  - Windows client-certificate success paths: the reference cannot use a P12 here.
  - Real TLS brokers for kafkas, natss, rediss, stomps, mqtt5s and amqps (TLS checked against mocks).
  - xmpps against a real server.
  - The OAuth2 device flow, `--privacy-pass`, `--ohttp-relay`, and a full ODoH lookup through modoh.
- **Observed, not reported:**
  - `--otel-endpoint`'s `url.full` still exports query secrets such as `sig=` and `X-Amz-Signature=`. Semantic conventions 1.26.0, which ADR-1134 pins, require only user-information redaction.
  - The port prints `or 'curl --manual'` in usage hints where System32 curl, built without a manual, does not.
  - `--libcurl` prints `CURLOPT_INTERLEAVEDATA` where System32 curl does not. Every other 8.22/8.23 build prints it.
  - On Windows, TELNET `-T` sends the file at once, as Linux curl does; System32 curl waits first.
  - `-v` lacks the Schannel close_notify lines on one TLS 1.2 server.
  - A TFTP `-v` timeout line says `Total 9998` where curl says `Total 10000`.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Previous findings, status

**Report 2026-12-04T2128 (37 findings):**
- **FIXED (34):** STD-250, STD-269, STD-271, STD-279, STD-280, STD-281, STD-282, STD-283, STD-285, STD-286, STD-287, STD-288, STD-289, STD-290, STD-291, STD-292, STD-293, STD-294, STD-295, STD-296, STD-297, STD-298, STD-299, EXT-141, EXT-142, EXT-143, EXT-144, EXT-145, EXT-146, EXT-148, EXT-149, EXT-150, EXT-151, EXT-152.
- **PARTLY FIXED (3):** STD-253, STD-284, EXT-147. Updated below.

**Report 2026-12-02T1448, rechecked and still fixed:** STD-238, STD-245, STD-246, STD-248, STD-249, STD-250, STD-251, STD-252, STD-254, STD-255, STD-256, STD-257, STD-258, STD-259, STD-260, STD-261, STD-262, STD-263, STD-264, STD-265, STD-266, STD-267, STD-269, STD-270, STD-271, STD-272, STD-273, STD-274, STD-275, STD-276, STD-277, STD-278, EXT-133, EXT-134, EXT-135, EXT-136, EXT-137, EXT-138, EXT-139, EXT-140. STD-247 is fixed for forwarded requests, and its CONNECT path is filed as STD-302. STD-268 no longer applies (8.23.0 exits 60 without `known_hosts`, as the port does).

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. **Change:** smb/smbs left this list, because curl 8.23.0 dropped SMB.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, smb/smbs (**new here**: the port keeps SMB as an extended protocol, ADR-1528), socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

## Part A — Original C curl protocols

`curl-port` is the port's binary (`curl.exe` on Windows, `curl` on Linux); `curl-ref` is the reference named in each finding. `<work>/` is any scratch folder. Ports are examples; any free port works.

### STD-300: Windows, root anchor: a good stapled OCSP answer for the leaf hides an intermediate whose revocation status is unknown

- **Severity:** High · **Confidence:** Confirmed (reviewer 2 runs direct and 1 through a proxy; orchestrator re-ran it 2 more times direct and once through the proxy) · **Area:** HTTPS and HTTPS-proxy revocation, Windows build · **Flag:** weakens security (the intermediate's revocation check is skipped)
- **PKI (any tool; the review used Python `cryptography`):**
  - A self-signed `root.pem` issues the intermediate `intCrlDead`, whose CRL distribution point is `http://127.0.0.1:20996/int.crl` (nothing listens there).
  - `intCrlDead` issues the leaf `sx_dead`: SAN `localhost` and `127.0.0.1`, AIA OCSP `http://127.0.0.1:20997/static/sx_dead`.
  - `sx_dead.staple.der` is a "good" OCSP response for `sx_dead`, signed directly by `intCrlDead`, valid for a day.
- **Servers:**
  - `openssl s_server -quiet -accept 127.0.0.1:20320 -cert sx_dead.pem -key sx_dead.key -cert_chain intCrlDead.pem -status_file sx_dead.staple.der -www`
  - A twin on 20330, the same but without `-status_file`.
- **Repro:**
  - `curl-port -sS -o NUL --cacert root.pem https://localhost:20320/`
  - `curl-port -sS -o NUL --proxy-cacert root.pem -x https://localhost:20320 http://target.invalid/`
- **Expected (`C:\Windows\System32\curl.exe` 8.23.0):** `curl: (60) schannel: the revocation status is unknown`, exit 60, direct and through the proxy. The twin without a staple gives the same. An intermediate actually listed on a reachable CRL gives "…has been revoked" (the port already matches that).
- **Actual:** exit 0 with empty stderr, direct and through the proxy. The twin without a staple exits 60 as expected, so only the staple path is wrong. The same happens when the intermediate's CRL URL answers 404, and when the intermediate has no CDP at all.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `WithoutUnavailableRevocationAGoodStapleAnswers`. When the staple is Good and the chain shows only "revocation unavailable" flags, it clears the revocation error for the whole chain. A staple answers only for the leaf: clear only the leaf element's `RevocationStatusUnknown`/`OfflineRevocation`, and keep failing when any intermediate's status is unknown.
- **Acceptance check:** `curl-port -sS -o NUL --cacert root.pem https://localhost:20320/` exits 60 with `curl: (60) schannel: the revocation status is unknown`; the same command with `--ssl-revoke-best-effort` exits 0; a leaf issued directly by the anchor, with a good staple, still exits 0.

### STD-301: Windows: HTTP/3 uploads above about 1 MB fail with exit 56, hang, or do not deliver the whole body; lost STREAM data is resent as one oversized UDP datagram

- **Severity:** High · **Confidence:** Confirmed (reviewer more than 25 runs against three servers; orchestrator re-ran it: 3 of 4 runs failed) · **Area:** HTTP/3 uploads (`--data-binary`, `-T`), Windows build · **Flag:** partly a silent wrong operation (see Actual)
- **Servers:**
  - Caddy `caddy:2.11.9-alpine` with `protocols h1 h2 h3`, `tls internal`, and a route `handle /echo2 { reverse_proxy whoami:80 }` to `traefik/whoami:v1.12.0` (echoes the body). Published on `127.0.0.1:23130` tcp and udp; the site port equals the published port.
  - Traefik `traefik:v3.8.0` plus whoami, 443 tcp+udp on `127.0.0.1:23112`.
  - A host-native aioquic 1.2.0 HTTP/3 sink on `127.0.0.1:23160` that reads the whole body, answers `len=<n> sha256=<hex>`, and logs the largest UDP datagram it receives:
    ```python
    class P(QuicConnectionProtocol):
        def datagram_received(self, data, addr):
            global MAXD
            if len(data) > MAXD: MAXD = len(data); print("max datagram", MAXD, flush=True)
            super().datagram_received(data, addr)
        # H3Connection: on DataReceived hash and count; on stream end send 200 "len=%d sha256=%s"
    # serve("127.0.0.1", 23160, configuration=QuicConfiguration(is_client=False, alpn_protocols=H3_ALPN), create_protocol=P)
    ```
- **Repro (Windows; `up5m.bin` is 5,000,000 random bytes; run each 4–6 times):**
  - `curl-port -sS -k --http3-only --data-binary @up5m.bin -o o.bin -w "[%{exitcode} %{http_code} up=%{size_upload} dl=%{size_download}]\n" https://localhost:23130/echo2`
  - `curl-port -sS -k --http3-only -T up5m.bin -o o.bin -w "[%{exitcode} %{http_code} up=%{size_upload}]\n" https://127.0.0.1:23112/`
  - `curl-port -sS -k --http3-only --data-binary @up5m.bin https://127.0.0.1:23160/up`
- **Expected:** curl 8.23.0 (`i81b4u/byo-curl:8.23.0-2026120101`), 10/10 runs: `[0 200 up=5000000 dl=5000384]` (Caddy) and `[0 200 up=5000000 dl=5000467]` (Traefik). The port's own Linux build against the same servers: 8/8 runs succeed. (System32 curl has no HTTP/3.)
- **Actual (Windows), about 1 success in 4 at 5 MB:**
  - Exit 56, often within 0.13 s: `curl: (56) QUIC: the datagram channel failed: A message sent on a datagram socket was larger than the internal message buffer or some other network limit, or the buffer used to receive a datagram into was smaller than the datagram itself.`
  - Or a hang with no output (one process was still running after 5 minutes).
  - Or, after 60 s: `curl: (95) HTTP/3 stream 0 reset by server (error 0x102 INTERNAL_ERROR)` with `up=3014656`.
  - Through Caddy to go-httpbin `/anything` with 900 KB: the port printed `[0 400 up=900000 …]`; httpbin logged a 400 because the body never fully arrived, yet the port reported the full upload.
  - The aioquic sink logged datagrams from the port of 11,262, 19,746, 37,146, 57,539 and 60,896 bytes. The port's packet size is 1200 bytes and the servers' `max_udp_payload_size` is 1452.
  - Uploads of 10–300 KB and all downloads work.
- **Likely location:** `Wire/Quic/Curl.Quic.UnitLibrary/QuicPacketNumberSpace.cs`. `RequeueLost` puts every lost non-CRYPTO frame (STREAM included) into `pendingFrames`, and `TakeFrames` does `frames.AddRange(pendingFrames); pendingFrames.Clear();` without checking `payloadRoom`; only lost CRYPTO ranges are split (`TakeLostCrypto`). After a burst of loss every lost STREAM frame goes into one packet, which the peer drops, so it is lost again and the next resend is larger. Past 65,507 bytes `SendToAsync` fails with WSAEMSGSIZE and `QuicConnection.RunAsync` turns that into exit 56. It shows on Windows because loopback UDP loss happens there under upload bursts; Linux should hit the same path under packet loss (not tested).
- **Acceptance check:** on Windows, 10/10 runs of the Caddy and Traefik commands print `[0 200 up=5000000 dl=500xxxx]`; the aioquic sink prints `len=5000000 sha256=<sha256 of up5m.bin>` every time and never logs a datagram larger than 1452 bytes; a unit test that loses 50 packets of STREAM data shows every resent packet within 1200 bytes.

### STD-302: after a cross-host redirect, `--proxy-header` `Authorization` and `Cookie` are still sent in the new CONNECT (with `-p`, or on a redirect to https)

- **Severity:** Medium · **Confidence:** Confirmed (Windows 4 runs, Linux 3 runs, checked against curl 8.23.0 in byo-curl) · **Area:** HTTP proxy CONNECT after redirects, both builds · **Flag:** credential handling. This is the part of STD-247 (report 2026-12-02) that is still open: the forwarded-request case is fixed. The headers go only to the proxy the user named, not to the redirect target, but curl deliberately withholds them after a cross-host redirect.
- **Mock (Python):** a proxy on `127.0.0.1:P1` logs every request head, answers CONNECT with `HTTP/1.1 200 Connection established` and pipes bytes to the target. An origin on `127.0.0.1:P2` answers `/r?to=<url>` with `302` and `Location: <url>`, and any other path with 200 and the request head as the body.
- **Repro:**
  - `curl-port -s -o /dev/null -p -L -x http://127.0.0.1:P1 --proxy-header "Authorization: Bearer SECRET" --proxy-header "Cookie: c=1" "http://127.0.0.1:P2/r?to=http%3A%2F%2Flocalhost%3AP2%2Fx"`, then read the proxy log.
  - Without `-p`: `curl-port -s -o /dev/null -k -L -x http://127.0.0.1:P1 --proxy-header "Authorization: Bearer SECRET" "http://127.0.0.1:P2/r?to=https%3A%2F%2Flocalhost%3AP3%2Fx"` (P3 any TLS port).
- **Expected (System32 curl 8.23.0, WSL curl 8.18, byo-curl 8.23.0):** the first `CONNECT 127.0.0.1:P2` carries `Authorization: Bearer SECRET` and `Cookie: c=1`; the second `CONNECT localhost:P2` (or `localhost:P3`) carries neither.
- **Actual (Windows and Linux):** the second CONNECT also carries `Authorization: Bearer SECRET` (and `Cookie: c=1`). Exit codes match.
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/RedirectFollower.cs`, `WithoutCredentials`, filters `ProxyHeaders` only for forwarded requests. The tunnel headers come from `ConnectHeadersOf` in `Transfer/Engine/Curl.Engine.UnitLibrary/EngineComposition.Proxy.cs` and `HttpProxyTunnel.ProxyHeadersOf` in `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnel.cs`, which use the unfiltered list.
- **Acceptance check:** on both builds, the proxy log for both repros shows the second CONNECT with no `Authorization` and no `Cookie`; with `--location-trusted` both headers are still sent.

### STD-303: Windows, intermediate anchor: a good stapled OCSP answer is ignored, so a valid server is refused with "revocation status is unknown"

- **Severity:** Medium · **Confidence:** Confirmed (2 runs direct, 2 through a proxy) · **Area:** HTTPS and HTTPS-proxy revocation, Windows build
- **PKI:** `root.pem` issues `intOC3`, which issues the leaf `o_nothing` (SAN `localhost`, no CDP, no AIA). `st_good.der` is a "good" OCSP response for `o_nothing` signed by `intOC3`. `st_deleg.der` is the same answer signed by a delegated responder `r_nocheck` (issued by `intOC3`, EKU OCSPSigning, `id-pkix-ocsp-nocheck`, certificate included in the response).
- **Servers:** `openssl s_server -quiet -accept 127.0.0.1:20300 -cert o_nothing.pem -key o_nothing.key -cert_chain intOC3.pem -status_file st_good.der -www`; the same on 20305 with `-status_file st_deleg.der`.
- **Repro:**
  - `curl-port -sS -o NUL --cacert intOC3.pem https://localhost:20300/` (also 20305, and also with `--cert-status`)
  - `curl-port -sS -o NUL -x https://localhost:20300 --proxy-cacert intOC3.pem http://target.invalid/`
- **Expected (System32 curl 8.23.0):** exit 0. A revoked staple gives exit 60 "…has been revoked" and no staple gives exit 60 "the revocation status is unknown"; the port already matches those two.
- **Actual:** `curl: (60) schannel: the revocation status is unknown`, exit 60, direct and through the proxy.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs`, `WorkOutBelowAnchorRevocation` / `RevocationOf`, which fetch only AIA OCSP and CRLs and never consult the status `StapledRevocationStatus` computed. A Good staple should count as `BelowAnchorRevocation.Clean` for the leaf element.
- **Acceptance check:** both repro commands exit 0; a server stapling a revoked answer for the same leaf still exits 60 with "…has been revoked".

### STD-304: `--connect-to` with a Unicode (IDN) host name never matches, so the transfer goes to the real host

- **Severity:** Medium · **Confidence:** Confirmed (2 runs, from PowerShell and Git Bash) · **Area:** `--connect-to`, Windows build (Linux not tested) · **Flag:** silent wrong operation (the override is ignored; with a real DNS name the transfer silently reaches the real host)
- **Setup:** a leaf with SAN `xn--bcher-kva.example` under `root.pem`, served by `openssl s_server -www` on `127.0.0.1:20014`.
- **Repro (PowerShell):** `curl-port -sS --ssl-no-revoke --cacert root.pem --connect-to "bücher.example:443:localhost:20014" "https://bücher.example/"`
- **Expected (System32 curl 8.23.0):** the page from the server, exit 0. A punycode entry (`xn--bcher-kva.example:443:localhost:20014`) works in both.
- **Actual:** `curl: (6) Could not resolve host: xn--bcher-kva.example`, exit 6.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ConnectToMappings.cs`, `Map(host, port)` (about line 125), compares the entry's raw host with the IDN-encoded request host. Encode the entry host the same way.
- **Acceptance check:** the repro prints the server's page and exits 0.

### STD-305: Windows LDAP: non-ASCII text in the URL (base DN, filter) is sent double-encoded, so the search finds nothing and exits 0

- **Severity:** Medium · **Confidence:** Confirmed (2 runs, real server and mock) · **Area:** ldap, Windows build (the Linux build is correct) · **Flag:** silent wrong operation
- **Server:** `docker run -d --name ldap -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=adminpw -p 127.0.0.1:21390:389 osixia/openldap:1.5.0`, then add `dn: cn=café,ou=people,dc=example,dc=org` (objectClass inetOrgPerson, `sn: utf8dn`) under `ou=people`.
- **Repro:**
  - `curl-port -sS -u cn=admin,dc=example,dc=org:adminpw "ldap://127.0.0.1:21390/ou=people,dc=example,dc=org?sn?one?(cn=caf%C3%A9)"`
  - `curl-port -sS -u cn=admin,dc=example,dc=org:adminpw "ldap://127.0.0.1:21390/cn=caf%C3%A9,ou=people,dc=example,dc=org?sn?base"`
- **Expected (System32 curl 8.23.0, a Unicode build):** both return the entry, exit 0. On the wire the base DN is `636e3d636166c3a9…` and the filter value `c3a9`.
- **Actual:** the filter search prints nothing, exit 0; the base search fails with `curl: (39) LDAP remote: No Such Object`. An LDAP mock that logs raw bytes shows the base DN `636e3d636166c383c2a9…` and filter value `c383c2a9`: the UTF-8 bytes were read as Windows-1252 and encoded to UTF-8 again ("cafÃ©"). Git for Windows curl 8.22 (an ANSI build) does the same, so the port follows the old 8.22 reference, not the 8.23.0 target.
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/LdapWireText.cs`, `Encode()`: the WinLDAP branch (`FromWindows1252`, ADR-0166, BL-587) models curl 8.22's ANSI build; 8.23.0 sends the URL's bytes as they are.
- **Acceptance check:** the first repro prints `DN:: Y249Y2Fmw6ksb3U9cGVvcGxlLGRjPWV4YW1wbGUsZGM9b3Jn` and a tab-indented `sn: utf8dn`, exit 0; the second also returns the entry.

### STD-306: LDAP: a DN that is not plain printable ASCII is written raw (on Windows as Windows-1252 bytes); curl 8.23.0 writes `DN:: <base64>`

- **Severity:** Medium on Windows (the output bytes are corrupted), Low on Linux · **Confidence:** Confirmed (2 runs per platform) · **Area:** LDAP output, both builds
- **Server:** the OpenLDAP server and `cn=café` entry from STD-305 (`osixia/openldap:1.5.0` on `127.0.0.1:21390`, entry `cn=café,ou=people,dc=example,dc=org` with `sn: utf8dn`). A DN holding the byte 0x02 behaves the same way.
- **Repro:** `curl-port -sS -u cn=admin,dc=example,dc=org:adminpw "ldap://127.0.0.1:21390/ou=people,dc=example,dc=org?cn?one?(sn=utf8dn)" | od -c`
- **Expected:** System32 curl 8.23.0 and curl 8.23.0 with OpenLDAP (byo-curl container) both print `DN:: Y249Y2Fmw6ksb3U9cGVvcGxlLGRjPWV4YW1wbGUsZGM9b3Jn` (WSL curl 8.18 printed the raw DN; this changed in 8.23).
- **Actual:** Linux prints `DN: cn=café,ou=people,dc=example,dc=org` (raw UTF-8). Windows prints `DN: cn=caf\351,ou=…`: byte 0xE9, Windows-1252, not valid UTF-8. Attribute values are already right (`cn:: Y2Fmw6k=`).
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/LdapEntryFormatter.cs`, the DN line (`LdapWireText.ToWindowsAnsi(dn)`) and the OpenLDAP dialect's `DN:` line. Apply the base64 rule already used for values (`ldap_value_needs_base64`) to the DN.
- **Acceptance check:** on both builds the first line of the repro's output is `DN:: Y249Y2Fmw6ksb3U9cGVvcGxlLGRjPWV4YW1wbGUsZGM9b3Jn`.

### STD-307: `-O -J` without `-L` ignores the `Location` header when naming the file; curl 8.23.0 names the file after the Location

- **Severity:** Medium · **Confidence:** Confirmed (Windows 3 runs, Linux 2 runs, byo-curl 8.23.0) · **Area:** `-O -J` with a 3xx that is not followed, both builds · **Flag:** silent wrong operation (a different file is written, and where curl fails with exit 23 the port writes a file and exits 0)
- **Servers:** a mock that answers any request with the raw reply `HTTP/1.1 302 F\r\nLocation: /x/loc.txt\r\nContent-Length: 2\r\n\r\nhi`; and `mccutchen/go-httpbin:2.26.0` with `/redirect-to?url=…`.
- **Repro:**
  - `curl-port -s -O -J -w "%{filename_effective}\n" "http://127.0.0.1:P/raw/q.bin"` (mock)
  - `curl-port -s -O -J -w "%{filename_effective}\n" "http://127.0.0.1:P/redirect-to?url=/get/foo.txt"` (go-httpbin)
  - `curl-port -sS -O -J -w "%{filename_effective} %{exitcode}\n" "http://127.0.0.1:P/redirect-to?url=/"` (go-httpbin)
- **Expected (System32 curl 8.23.0, Git curl 8.22, byo-curl 8.23.0):** prints `loc.txt` and writes `hi` to `loc.txt`; prints `foo.txt`; for the bare `/`, prints an empty name and exits 23 with no file written. (WSL curl 8.18 still behaves like the port; this is newer curl behaviour.) A `Content-Disposition` name still wins over Location, and there the port already matches.
- **Actual (Windows and Linux):** writes `q.bin`; prints `redirect-to`; for the bare `/` prints `redirect-to 0`, writes the file and exits 0.
- **Likely location:** `Hosts/Curl/Curl.Console/RemoteHeaderNameStream.cs`, `RenamesAfterLocation`, which requires `followsRedirects` (`-L`); its comment cites curl 8.21.0 tests 1642 and 1643. curl 8.23.0 also renames from a 3xx Location without `-L`.
- **Acceptance check:** the mock repro prints `loc.txt` and creates `loc.txt` containing `hi`; the bare `/` repro exits 23 and writes no file.

### STD-253 (PARTLY FIXED): Windows TLS 1.3 server that refuses the client certificate: the exit-56 text differs from curl

- **Severity:** Low · **Confidence:** Confirmed (3 runs each, two reviewers) · **Area:** HTTPS client-certificate refusal text, Windows build
- **Status:** the ghostunnel (Go TLS 1.3) cases of report 2026-12-04 now match curl 8.23.0 (a refusal with `--cacert`, and one through an HTTPS proxy with `--proxy-ssl-auto-client-cert`), and `--cacert` with no client certificate now prints `Recv failure: Connection was aborted` like curl. Two cases on an OpenSSL TLS 1.3 server still differ.
- **Server:** a Python `ssl` server on `127.0.0.1:P`:
  ```python
  import ssl, socket, threading
  ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
  ctx.minimum_version = ssl.TLSVersion.TLSv1_3
  ctx.verify_mode = ssl.CERT_REQUIRED
  ctx.load_verify_locations('root.pem')
  ctx.load_cert_chain('leaf.pem', 'leaf.key')
  s = socket.socket(); s.bind(('127.0.0.1', P)); s.listen(20)
  def h(c):
      try:
          t = ctx.wrap_socket(c, server_side=True); t.recv(1000)
          t.sendall(b'HTTP/1.1 200 OK\r\nContent-Length: 2\r\n\r\nok')
      except Exception:
          pass
      c.close()
  while True:
      c, _ = s.accept(); threading.Thread(target=h, args=(c,), daemon=True).start()
  ```
  `leaf.pem` is issued by a self-signed `root.pem`, SAN `localhost, 127.0.0.1, ::1`, no CDP, no AIA. No certificate in the Windows user store is issued by `root.pem`.
- **Repro:**
  1. `curl-port -sS --ssl-no-revoke --cacert root.pem --ssl-auto-client-cert https://localhost:P/` (both curls send a certificate from the Windows store; the server rejects it with an `unknown_ca` alert after the handshake)
  2. `curl-port -sS --ssl-no-revoke -k https://localhost:P/`
- **Expected (`C:\Windows\System32\curl.exe` 8.23.0), both exit 56:**
  1. `curl: (56) Recv failure: Connection was aborted`
  2. `curl: (56) schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received (e.g. handshake failed). More detail may be available in the Windows System event log.`
- **Actual, both exit 56:**
  1. `curl: (56) schannel: failed to read data from server: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.`
  2. `curl: (56) schannel: failed to read data from server: SEC_E_CERT_UNKNOWN (0x80090327) - An unknown error occurred while processing the certificate.`
- **Cause:** curl's text follows what the socket actually delivered (a decrypted alert, or WSAECONNABORTED). The port picks a fixed text from whether the peer was verified and whether a client certificate was presented (`SchannelRefusedCertificateReadFailure` / `SchannelNoCertificateReadFailure`, BL-6422).
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, the branch ending `presentedClientCertificate ? SchannelRefusedCertificateReadFailure : SchannelNoCertificateReadFailure` (around lines 172–184), and `SchannelHandBuiltAlertReadFailure`. Derive the text from the real read outcome.
- **Acceptance check:** repro 1 prints `curl: (56) Recv failure: Connection was aborted`; repro 2 prints the SEC_E_ILLEGAL_MESSAGE text above; both exit 56; the ghostunnel cases of report 2026-12-04 still print the SEC_E_ILLEGAL_MESSAGE text.

### STD-284 (PARTLY FIXED): `-v` with the default revocation check omits "added N certificate(s) from CA file" when the revocation check fails

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `-v` TLS diagnostics, Windows build
- **Status:** successful handshakes with revocation checking on now print the same lines as curl 8.23.0, including `added 1 certificate(s) from CA file` and `reusing certificate store from cache`. When the revocation check fails, the `added` line is still missing.
- **Server:** step-ca plus ghostunnel from the review workspace's `docker/step-ca` (`sh docker/step-ca/setup.sh <id>-stepca <P> <dir>/ca`). Run `ghostunnel/ghostunnel:v1.11.5-alpine server --cert /certs/revoked-full.crt --key /certs/revoked.key --disable-authentication` on `127.0.0.1:R`, and the same with `good-full.crt`/`good.key` on `127.0.0.1:G`. The good certificate's intermediate has no CDP, so Schannel reports "the revocation status is unknown".
- **Repro:** `curl-port -sv --cacert ca/root_ca.crt https://localhost:R/x -o NUL 2>&1 | findstr schannel`, and the same for `https://localhost:G/x`.
- **Expected (`C:\Windows\System32\curl.exe` 8.23.0):**
  ```
  * schannel: disabled automatic use of client certificate
  * schannel: added 1 certificate(s) from CA file 'ca/root_ca.crt'
  * schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked
  ```
  For G, the last line is `* schannel: the revocation status is unknown`.
- **Actual:** the same lines without `* schannel: added 1 certificate(s) from CA file 'ca/root_ca.crt'`. The exit code and the failure echo match.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/SchannelVerificationText.cs` prints the line from the handshake event's `CaCertificateCount` (set in `Transfer/Networking/Curl.Networking.UnitLibrary/SslStreamTlsProvider.cs` around line 570), and that event is not reported when `ServerCertificateVerification` rejects the chain for revocation. Emit the line when the CA file is loaded, before the verdict, as curl does.
- **Acceptance check:** both repros show `* schannel: added 1 certificate(s) from CA file 'ca/root_ca.crt'` between `disabled automatic use of client certificate` and the failure text.

### STD-308: Windows, intermediate anchor: an OCSP response whose thisUpdate is in the future is refused; CryptoAPI accepts it

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** HTTPS AIA OCSP, Windows build
- **Setup:** a leaf `x_futureresp` under `intOC3` (which is under `root.pem`), with AIA OCSP `http://127.0.0.1:20997/static/x_futureresp`; a static HTTP server returns, for that path, a "good" OCSP response signed by `intOC3` with thisUpdate = now + 10 hours and nextUpdate = now + 1 day. The leaf is served by `openssl s_server -www` on 20411 with `-cert_chain intOC3.pem`.
- **Repro:** `certutil -urlcache http://127.0.0.1:20997/static/x_futureresp delete`, then `curl-port -sS --cacert intOC3.pem https://localhost:20411/`
- **Expected (System32 curl 8.23.0):** the page, exit 0.
- **Actual:** `curl: (60) schannel: the revocation status is unknown`, exit 60.
- **Likely location:** `Security/Tls/Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, about line 224 (`response.ThisUpdate <= now + Leeway`). On the Schannel revocation path (`VerifyForSchannelRevocationCheck`), do not reject a future thisUpdate.
- **Acceptance check:** the repro exits 0; a response whose nextUpdate is in the past still exits 60 "the revocation status is unknown".

### STD-309: Windows, intermediate anchor: an OCSP response signed with md5WithRSAEncryption is treated as unknown; CryptoAPI accepts it

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** HTTPS AIA OCSP, Windows build. The port is the stricter one here; this is reported for parity, and keeping the refusal is acceptable if it is recorded.
- **Setup:** a leaf `ps_md5` under `intOC3`, AIA OCSP pointing at a static responder that serves a "good" response built with `openssl ocsp -index idx.txt -CA intOC3.pem -rsigner intOC3.pem -rkey intOC3.key -issuer intOC3.pem -cert ps_md5.pem -respout ps_md5 -ndays 1 -resp_no_certs -rmd md5`. The leaf is served on 20407 with `-cert_chain intOC3.pem`.
- **Repro:** `curl-port -sS --cacert intOC3.pem https://localhost:20407/`
- **Expected (System32 curl 8.23.0):** the page, exit 0.
- **Actual:** `curl: (60) schannel: the revocation status is unknown`, exit 60.
- **Likely location:** `Security/Tls/Curl.Tls.UnitLibrary/OcspSignatureAlgorithm.cs` has no MD5 rule.
- **Acceptance check:** the repro exits 0, or an ADR records the decision to keep refusing MD5-signed OCSP responses.

### STD-310: Linux: an HTTPS proxy (TLS 1.3) that requires a client certificate, when none is sent: the CONNECT path exits 2

- **Severity:** Low · **Confidence:** Confirmed (5 runs each) · **Area:** HTTPS proxy and TLS client certificates, Linux build
- **Server:** a Python `ssl` proxy (about 50 lines) on `localhost:21101`: TLS 1.3, `verify_mode=CERT_REQUIRED`; it reads the request head and on CONNECT opens the upstream and pipes both ways. A TLS origin on `localhost:21001` under the same `root.pem`.
- **Repro (WSL):** `curl-port -sS -o /dev/null --proxy-cacert root.pem --cacert root.pem -x https://localhost:21101 https://localhost:21001/`
- **Expected (WSL curl 8.18):** usually `curl: (56) OpenSSL SSL_read: OpenSSL/3.5.5: error:0A00045C:SSL routines::tlsv13 alert certificate required, errno 0`, exit 56 (sometimes 55 because of a race, never 2).
- **Actual:** `curl: (2) Unable to write data to the transport connection: Connection reset by peer.`, exit 2, on every run. Forwarded (`http://h/` through the proxy) or direct, the port gives `curl: (55) Send failure: Connection reset by peer`. Against `openssl s_server -Verify 1` the port matches curl (56).
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/DeferredConnectSocketStream.cs`, `WriteAsync`, throws an `IOException` that the proxy-tunnel request path maps to exit 2. Read any pending TLS alert before reporting a send failure.
- **Acceptance check:** the repro exits 56 (55 at worst), never 2, and stderr names the `certificate required` alert.

### STD-311: Windows `--cacert`: when the chain is both untrusted and expired, the port names the time error; curl names the trust error

- **Severity:** Low · **Confidence:** Confirmed (2 runs, https and ldaps) · **Area:** Schannel `--cacert` chain errors, Windows build
- **Servers (`openssl s_server -www`):** 21018 serves an expired leaf + int1 + root; 21011 serves an expired leaf + int1 only. `other-root.pem` is an unrelated self-signed root.
- **Repro:** `curl-port -sS -o NUL --cacert other-root.pem https://localhost:21018/` and the same for `https://localhost:21011/`
- **Expected (System32 curl 8.23.0):** 21018: `curl: (60) schannel: the certificate or certificate chain is based on an untrusted root`; 21011: `curl: (60) schannel: the certificate chain is incomplete`. "…is not time valid" appears only when the anchor is trusted.
- **Actual:** both give `curl: (60) schannel: this certificate or one of the certificates in the certificate chain is not time valid`. Also seen with `ldaps://` against a server whose chain carries an expired CA.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, `SchannelCaCertificateFileChainError(X509ChainStatusFlags)`, which checks `NotTimeValid` first. curl's order is revoked, partial chain, untrusted root, then not time valid.
- **Acceptance check:** the two repros print the "untrusted root" and "incomplete" texts.

### STD-312: Linux `--crlfile`: different error text for a lone delta CRL and for a CRL whose authority key ID does not match its issuer

- **Severity:** Low · **Confidence:** Confirmed (2 runs, plus curl 8.23.0 in the byo-curl container) · **Area:** `--crlfile`, Linux build
- **PKI and server:** root → int1 → leaf1; `openssl s_server -www` on 21001 sends leaf1 + int1.
- **Repro:**
  - Case 1: `cat root.crl.pem i_delta_empty.crl.pem > y.pem` (an int1 CRL with a critical DeltaCRLIndicator), then `curl-port -sS -o /dev/null --cacert root.pem --crlfile y.pem https://localhost:21001/`
  - Case 2: the same with `i_badsig_empty.crl.pem`, a CRL naming int1 as issuer but signed by another key, with that key's AKI.
- **Expected (curl 8.23.0 with OpenSSL, byo-curl container):** both `curl: (60) SSL certificate OpenSSL verify result: unable to get certificate CRL (3)`.
- **Actual:** case 1 prints `different CRL scope (44)`; case 2 prints `CRL signature failure (8)`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/CertificateRevocationListFile.cs` (CRL selection): a delta CRL, or a CRL whose AKI does not match the issuer, should count as "no CRL found" (3).
- **Acceptance check:** both cases print `unable to get certificate CRL (3)` and exit 60.

### STD-313: Windows LDAP `--digest -u` against a non-AD server: different bind sequence and error text

- **Severity:** Low · **Confidence:** Confirmed (2 runs, mock and OpenDJ) · **Area:** LDAP bind, Windows build
- **Servers:** a Python LDAP mock on `127.0.0.1:21200` that answers a DIGEST-MD5 SASL bind with saslBindInProgress (14) and the challenge `realm="mock",nonce="OA6MG9tEQGm2hh",qop="auth",charset=utf-8,algorithm=md5-sess`, and logs every request; OpenDJ 5.2.0 on `127.0.0.1:21389` with a user `alice` / `alicepw`.
- **Repro:** `curl-port -sS --digest -u bob:secret "ldap://127.0.0.1:21200/dc=mock??base"` and `curl-port -sS --digest -u alice:alicepw "ldap://127.0.0.1:21389/dc=example,dc=com?ou?one"`
- **Expected (System32 curl 8.23.0):** against the mock, rootDSE reads (`supportedCapabilities`, `supportedSASLMechanisms`) then a DIGEST-MD5 bind, twice, and `curl: (38) LDAP local: bind via ldap_win_bind Local Error`; against OpenDJ, `curl: (38) LDAP local: bind via ldap_win_bind Server Down`.
- **Actual:** one DIGEST-MD5 bind, no rootDSE reads, no second attempt, then `curl: (38) LDAP local: bind via ldap_win_bind Operations Error` on both. Samba AD matches curl.
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/LdapAuthenticatedBind.cs` (digest path) and `LdapDigestMd5Bind.cs`.
- **Acceptance check:** the mock repro prints `bind via ldap_win_bind Local Error` and the mock log shows the rootDSE reads before each of the two binds; the OpenDJ repro prints `Server Down`.

### STD-314: HTTP/1.1 write-out values differ for chunked trailers and for two malformed status responses

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs each, Linux 1, byo-curl 8.23.0) · **Area:** `-w`, HTTP/1.1, both builds
- **Mocks (each answers any request with the raw bytes):**
  - (a) `HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\n\r\n4;ext=1\r\nbody\r\n0;x\r\nTrail: y\r\n\r\n`
  - (b) `HTTP/1.1 200 OK\rContent-Length: 4\r\r\nbody` (bare CR in the head)
  - (c) `\r\n\r\nHTTP/1.1 200 OK\r\nContent-Length: 4\r\n\r\nbody` (leading empty lines)
- **Repro:** `curl-port -sS -o out -w "[%{http_code} %{exitcode} %{size_download} %{size_header} %{num_headers}]\n" http://127.0.0.1:P/` against each mock.
- **Expected (System32 curl 8.23.0, byo-curl 8.23.0):** (a) `[200 0 4 57 1]` (the 10-byte trailer counts in `size_header`); (b) `[200 8 0 0 0]` with `curl: (8)`; (c) `[000 1 0 2 0]`.
- **Actual:** (a) `[200 0 4 47 1]`; (b) `[000 8 0 0 0]`; (c) `[000 1 0 0 0]`. Exit codes and stderr match.
- **Likely location:** the HTTP/1.1 response reader in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/`: trailer bytes are not added to the header-size counter; the status code is not recorded before the bare-CR error; skipped leading CRLFs are not counted.
- **Acceptance check:** the three repros print `[200 0 4 57 1]`, `[200 8 0 0 0]` and `[000 1 0 2 0]`.

### STD-315: HTTP/2 GOAWAY with an error code in the middle of a response: exit 56 "Connection reset by peer" where curl exits 18

- **Severity:** Low · **Confidence:** Confirmed (Windows 4/4, Linux 3/3) · **Area:** HTTP/2, both builds
- **Server:** an h2c prior-knowledge mock with hyper-h2 4.3.0 (`python:3.12.16-slim`, `pip install h2==4.3.0`) on `127.0.0.1:23181`. For `/goaway-err` it does:
  ```python
  conn.send_headers(sid, [(":status","200"),("content-length","100")])
  conn.send_data(sid, b"12345")
  conn.close_connection(error_code=h2.errors.ErrorCodes.PROTOCOL_ERROR, last_stream_id=sid)
  sock.sendall(conn.data_to_send())
  # then keeps reading; the next client frame raises in h2 and the server closes the socket (RST)
  ```
- **Repro:** `curl-port -sS -v --http2-prior-knowledge -o /dev/null -w "[%{http_code} %{size_download}] rc=%{exitcode}\n" http://127.0.0.1:23181/goaway-err`
- **Expected (curl 8.23.0 in byo-curl, WSL curl 8.18):** `* received GOAWAY, error=1, last_stream=1`, `* closing connection #0`, `curl: (18) Transferred a partial file`, `[200 5] rc=18`.
- **Actual:** `* received GOAWAY, error=1, last_stream=1`, `* Recv failure: Connection reset by peer`, `curl: (56) Recv failure: Connection reset by peer`, `[200 5] rc=56`. The port keeps reading after a GOAWAY that carries an error and reports the server's later reset.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http2Session.cs`, GOAWAY handling: on a non-zero error code, close the connection and fail the open streams as partial (18).
- **Acceptance check:** the repro prints `curl: (18) Transferred a partial file` and `[200 5] rc=18` on both builds.

### STD-316: `--ftp-ssl-control --ssl` warns that `--ssl` overrides `--ftp-ssl-control`, then still requires TLS and fails with exit 64

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** FTP command-line TLS level, both builds. The port is stricter than curl here (no credential or security weakening), but a script that works with curl fails.
- **Mock (`127.0.0.1:24031`, plain FTP that refuses TLS):**
  ```python
  import socket
  s=socket.socket(); s.bind(('127.0.0.1',24031)); s.listen(5)
  while True:
      c,_=s.accept(); f=c.makefile('rb'); w=lambda x:c.sendall((x+'\r\n').encode()); w('220 mock'); p=None
      for l in f:
          cmd=l.decode().split()[0].upper()
          if cmd=='AUTH': w('530 no tls')
          elif cmd=='USER': w('331 pw')
          elif cmd=='PASS': w('230 ok')
          elif cmd=='PWD': w('257 "/"')
          elif cmd=='TYPE': w('200 ok')
          elif cmd=='SIZE': w('213 16')
          elif cmd=='EPSV': p=socket.socket(); p.bind(('127.0.0.1',0)); p.listen(1); w('229 (|||%d|)'%p.getsockname()[1])
          elif cmd=='RETR': w('150 ok'); d,_=p.accept(); d.sendall(b'hello from mock\n'); d.close(); w('226 done')
          elif cmd=='QUIT': w('221 bye'); break
          else: w('500 ?')
      c.close()
  ```
- **Repro:** `curl-port -u a:b -m 10 --ftp-ssl-control --ssl ftp://127.0.0.1:24031/hello.txt -o out.txt; echo rc=$?`
- **Expected (System32 curl 8.23.0; WSL curl 8.18 the same):** the warnings `Warning: --ssl is an insecure option, consider --ssl-reqd instead` and `Warning: --ssl overrides --ftp-ssl-control`; `AUTH SSL` and `AUTH TLS` are refused and the login continues in plain text; `out.txt` holds `hello from mock`, rc=0. The last option wins: `--ssl --ftp-ssl-control` fails with `(64) Requested SSL level failed`.
- **Actual (Windows and Linux):** the same two warnings, then `curl: (64) Requested SSL level failed`, rc=64; the server sees only `AUTH SSL` and `AUTH TLS`.
- **Likely location:** `CommandLine/Cli/Curl.Cli.UnitLibrary/CommandLineOptions.cs`: the `--ssl` setter (about line 2170) warns but does not clear `FtpSslControlOnly`; `SetFtpSslControl` (about line 2188) clears neither; the effective level (about line 1139, `SslRequired || FtpSslControlOnly ? Required`) and `LibcurlSourceCode.ProtocolOptions.cs` (about line 114) rank control above try. `--ssl`/`--ftp-ssl` should clear `FtpSslControlOnly` and `--ftp-ssl-control` should clear `SslTry`; `--ssl-reqd` stays sticky.
- **Acceptance check:** the repro gives rc=0 and `out.txt` = `hello from mock`; `--ssl --ftp-ssl-control`, `--ssl-reqd --ssl` and `--ssl --ssl-reqd` against the same mock each still give `curl: (64) Requested SSL level failed` and send no `PASS`.

### STD-317: MQTT topic with a control byte: exit 3 matches, but the text is "URL rejected: Malformed input to a URL function"

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** MQTT URL errors, both builds
- **Server:** any MQTT broker on `127.0.0.1:24883` (e.g. `eclipse-mosquitto:2.1.2-alpine` with `listener 1883` and `allow_anonymous true`); the error comes before any request.
- **Repro:** `curl-port -sS -m 3 "mqtt://127.0.0.1:24883/a%00b"; echo rc=$?` and `curl-port -sS -m 3 -d x "mqtt://127.0.0.1:24883/a%0Ab"; echo rc=$?`
- **Expected (System32 curl 8.23.0, byo-curl 8.23.0):** `curl: (3) URL using bad/illegal format or missing URL`, rc=3.
- **Actual:** `curl: (3) URL rejected: Malformed input to a URL function`, rc=3. The port's DICT, GOPHER and TFTP already give curl's text for the same input.
- **Likely location:** `Original/Protocols/Mqtt/Curl.Original.Protocol.Mqtt.UnitLibrary/MqttTransferMessages.cs` line 35 (`ControlByteInTopic`), used by `MqttTopic.cs:55`. Its comment names `curl_easy_strerror(CURLE_URL_MALFORMAT)`, but the text used is the URL API's `CURLUE_MALFORMED_INPUT` message.
- **Acceptance check:** both repros print exactly `curl: (3) URL using bad/illegal format or missing URL` and exit 3 on both builds.

### STD-318: SMTP `%{response_code}` is 000 when STARTTLS is refused or followed by injected data; curl keeps 454 and 220

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 runs, Linux 1; byo-curl 8.23.0 agrees with System32) · **Area:** SMTP write-out, both builds. (Next to STD-297 of report 2026-12-04, which covers the AUTH-refusal and missing-STARTTLS cases.)
- **Mock:** greets `220 mock`; answers EHLO with `250-mock`, `250-STARTTLS`, `250 AUTH PLAIN LOGIN`; answers STARTTLS with `454 TLS not available` (refuse mode) or with `220 go ahead\r\n250-injected\r\n250 AUTH PLAIN\r\n` in one write (inject mode); answers everything else with `250 ok`.
- **Repro:** `curl-port -sS -k --ssl-reqd -u user:SECRET --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<refuse-port>/h -w "[%{response_code} %{exitcode}]"`, and the same against the inject-mode port.
- **Expected (curl 8.23.0 on Windows and Linux):** refuse: `curl: (64) STARTTLS denied, code 454` and `[454 64]`; inject: `curl: (8) Weird server reply` and `[220 8]`.
- **Actual:** `[000 64]` and `[000 8]`. Stderr and exit codes match; no credentials are sent in clear.
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSession.cs`, the STARTTLS-denied and weird-reply paths, which return a failure without `Report = new TransferReport { ResponseCode = code }` (the EHLO failure path around lines 252/267 sets it).
- **Acceptance check:** the two repros print `[454 64]` and `[220 8]` on both builds.

### STD-319: mail write-out: `%{method}` is GET for SMTP/IMAP uploads and forms, and `%{size_request}` is 0 for an IMAP APPEND

- **Severity:** Low · **Confidence:** Confirmed (2 runs; System32 8.23.0, Git 8.22 and WSL 8.18 agree) · **Area:** SMTP and IMAP write-out, both builds
- **Servers:** Exim `curlreview/exim:1` (user `test`/`test`); Dovecot `dovecot/dovecot:2.4.5` with `USER_PASSWORD=pass` (user `alice`). `mail.txt` is 73 bytes.
- **Repro:**
  - `curl-port -s -o NUL -u test:test --mail-from sender@test.local --mail-rcpt test@test.local -T mail.txt smtp://127.0.0.1:<smtp>/c -w "meth=%{method} sr=%{size_request}\n"`
  - `curl-port -s -o NUL -u alice:pass -T mail.txt imap://127.0.0.1:<imap>/INBOX -w "meth=%{method} sr=%{size_request}\n"`
  - `curl-port -s -u alice:pass imap://127.0.0.1:<imap>/INBOX -F "=hi" -w "meth=%{method} sr=%{size_request}\n"`
  - `curl-port -s --mail-from a@b --mail-rcpt c@d smtp://127.0.0.1:<smtp>/h -F "=hi" -w "meth=%{method}\n"`
- **Expected:** `meth=PUT sr=76`; `meth=PUT sr=73`; `meth=POST sr=217`; `meth=POST`.
- **Actual:** `meth=GET sr=76`; `meth=GET sr=0`; `meth=GET sr=0`; `meth=GET`. `-X` methods (`UIDL`, `NOOP`, `HELP`) already match.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTransferInfo.cs:45` (`EffectiveMethod = report.Method ?? "GET"`); the mail handlers never set `Method` (the libcurl path's `ManagedEasyTransfer.EffectiveMethodOf` already returns PUT for an upload and POST for a form). `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapAppend.cs:83` builds its `TransferReport` without `RequestSize`.
- **Acceptance check:** the four repros print `meth=PUT sr=76`, `meth=PUT sr=73`, `meth=POST sr=217` and `meth=POST`.

### STD-320: `%{num_certs}` is 0 for imaps, pop3s, smtps and mail STARTTLS

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1; Git 8.22 and WSL 8.18 agree) · **Area:** mail TLS write-out, both builds
- **Servers:** Cyrus `curlreview/cyrus:1` (imap 143, imaps 993, pop3s 995; user `test`/`test`); Exim `curlreview/exim:1` (smtps 465, submission 587).
- **Repro:**
  - `curl-port -s -o NUL -k -u test:test "imaps://127.0.0.1:<imaps>/INBOX/;UID=1" -w "%{num_certs}\n"`
  - `curl-port -s -o NUL -k -u test:test "pop3s://127.0.0.1:<pop3s>/1" -w "%{num_certs}\n"`
  - `curl-port -s -o NUL -k --ssl-reqd -u test:test "imap://127.0.0.1:<imap>/INBOX/;UID=1" -w "%{num_certs}\n"`
  - `curl-port -s -o NUL -k -u test:test --mail-from sender@test.local --mail-rcpt test@test.local -T mail.txt smtps://127.0.0.1:<smtps>/c -w "%{num_certs}\n"`, and the same with `--ssl-reqd smtp://127.0.0.1:<submission>/c`
- **Expected:** `1` in every case (the self-signed chain).
- **Actual:** `0` in every case; HTTPS in the same build reports the right count.
- **Likely location:** the mail handlers build their `TransferReport` without `ConnectResult.PeerCertificates`: `ImapProtocolHandler.cs` (about line 355), `Pop3ProtocolHandler.cs` (about line 236), `SmtpMailTransaction.cs` / `SmtpCommandTransfer.cs`; the STARTTLS upgrade's certificates are needed too.
- **Acceptance check:** every repro prints `1`, and `%{certs}` is not empty.

### STD-321: a custom IMAP `FETCH` over a sequence range prints the FETCH lines; curl 8.23.0 prints nothing

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1; System32 8.23.0, byo-curl 8.23.0 and Git 8.22 agree; WSL curl 8.18 prints the lines) · **Area:** IMAP `-X`, both builds. This looks like an upstream curl regression in 8.22; matching 8.23.0 or recording a deliberate deviation are both acceptable fixes.
- **Server:** Dovecot 2.4.5 (`dovecot/dovecot:2.4.5`, `USER_PASSWORD=pass`) with at least 2 messages in INBOX.
- **Repro:** `curl-port -sS -u alice:pass imap://127.0.0.1:<imap>/INBOX -X "FETCH 1:2 FLAGS"` (also `"FETCH 1,2 FLAGS"`, `"FETCH 1:1 FLAGS"`, `"UID FETCH 1:* FLAGS"`)
- **Expected (curl 8.23.0):** empty stdout, exit 0, for every sequence set containing `:` or `,`. A single number (`FETCH 1 FLAGS`) or `FETCH *` prints the line.
- **Actual:** prints `* 1 FETCH (FLAGS (\Seen))` and `* 2 FETCH (FLAGS (\Seen))`, exit 0.
- **Likely location:** `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapListedResponses.cs` (`CustomWanted`) and `ImapSession.SendCustomCommandAsync`.
- **Acceptance check:** the repro prints nothing and exits 0 while `-X "FETCH 1 FLAGS"` still prints `* 1 FETCH (FLAGS (\Seen))`; or a documented deviation entry exists.

### STD-322: Linux: an SMTP reply cut off after the end-of-data mark says `(errno: 0)` where curl says `(errno: 115)`

- **Severity:** Low · **Confidence:** Confirmed (2 runs; byo-curl 8.23.0 and WSL 8.18 agree) · **Area:** SMTP error text, Linux build only (Windows matches with `errno: 0`)
- **Mock:** greets `220 mock ready`; answers EHLO with `250-mock` / `250 8BITMIME`; answers DATA with `354 go`, reads lines up to `.`, then closes without replying; every other command gets `250 ok`.
- **Repro (Linux):** `curl-port -sS --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<port>/c -w "[%{response_code} %{exitcode}]"`
- **Expected:** `curl: (56) response reading failed (errno: 115)` and `[354 56]`.
- **Actual:** `curl: (56) response reading failed (errno: 0)` and `[354 56]`.
- **Likely location:** the end-of-data reply read in `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpMailTransaction.cs`, which formats the errno. curl reports the socket's last errno (EINPROGRESS, left from the non-blocking connect).
- **Acceptance check:** the Linux repro prints `(errno: 115)`; Windows still prints `(errno: 0)`.

### STD-323: Windows SASL NTLM handshake-failure line shows `Status=0x80090305` where curl shows `0x80090302`

- **Severity:** Low · **Confidence:** Confirmed (IMAP and SMTP, 2 runs each) · **Area:** mail SASL NTLM, Windows build
- **Servers:** Cyrus `curlreview/cyrus:1` (imap 143) and Exim `curlreview/exim:1` (smtp 25), user `test`/`test`. Their NTLM type-2 messages have no target info, which Windows SSPI cannot answer.
- **Repro:** `curl-port -v -s -u test:test --login-options AUTH=NTLM "imap://127.0.0.1:<imap>/INBOX/;UID=1" 2>&1 | grep handshake`, and for SMTP `curl-port -v -s -u test:test --login-options AUTH=NTLM --mail-from sender@test.local --mail-rcpt test@test.local -T mail.txt smtp://127.0.0.1:<smtp>/c 2>&1 | grep handshake`
- **Expected (Git for Windows curl 8.22, the NTLM reference):** `* NTLM handshake failure (type-3 message): Status=0x80090302`
- **Actual:** `* NTLM handshake failure (type-3 message): Status=0x80090305`. Exit 94 matches.
- **Likely location:** `Security/Authentication/Curl.Authentication.UnitLibrary/NtlmHandshakeLines.cs`, `SspiCodeOf`, maps `SecurityContextStatus.NoMechanism` to 0x80090305 (SEC_E_SECPKG_NOT_FOUND); pass through the status SSPI actually returned (SEC_E_UNSUPPORTED_FUNCTION).
- **Acceptance check:** both repros print `Status=0x80090302`.

### STD-324: `%{num_headers}` is always 0 for POP3 and SMTP

- **Severity:** Low · **Confidence:** Probable (2 runs; curl's counting rule is inferred, not confirmed) · **Area:** POP3 and SMTP write-out
- **Observation:** System32 curl 8.23.0 prints `1` for a Dovecot `pop3://…/` LIST and for an Exim SMTP send, and `0` for Cyrus POP3 and a mock SMTP server. The port always prints 0. curl appears to count one server reply line containing a colon (Dovecot's `+OK 4 messages:`, Exim's greeting with a timestamp).
- **Repro:** `curl-port -s -o NUL -u alice:pass pop3://127.0.0.1:<dovecot-pop3>/ -w "%{num_headers}\n"` (`dovecot/dovecot:2.4.5`, `USER_PASSWORD=pass`)
- **Expected (System32 curl 8.23.0):** `1`
- **Actual:** `0`
- **Likely location:** the POP3 and SMTP handlers never feed reply lines to the header counter used by `%{num_headers}`. Confirm the rule against curl's `Curl_headers_push` before fixing.
- **Acceptance check:** the repro prints `1`, and a Cyrus POP3 LIST still prints `0`.

## Part B — .NET extended protocols and extension options

Judged against the port's own documentation (`Documentation/`, ADRs, `Documentation/Conformance/Extended/*.md`), its help text, and consistency with how the port treats original protocols. Never compared with C curl.

### EXT-147 (PARTLY FIXED): `--cache-dir` serves a response fetched with `--user-from-keychain` or an OAuth2 flow token to later requests with no credentials or other credentials, without contacting the server

- **Severity:** Medium · **Confidence:** Confirmed (reviewer: Windows 2 runs, Linux 1 run for the OAuth2 case; orchestrator re-ran it on Windows) · **Area:** extension option `--cache-dir` with `--user-from-keychain` and with the OAuth2 flows (`--oauth2-client-credentials`, `--oauth2-pkce`, `--oauth2-device`) · **Flag:** weakens security (the server's credential check is bypassed)
- **Status:** the `-u` case of report 2026-12-04 is fixed: `-u alice:pa`, then a request with no credentials or `-u bob:wrong`, now reaches the server. Credentials that a hook adds (keychain, OAuth2 flow) are still not part of the cache key.
- **Mock (Python, `127.0.0.1:26001`):** every GET answers 200 with the headers named in `hdr=` query items and the body `auth=<Authorization header or "none">`; `POST /token` answers `{"access_token":"ACCESSTOK-<n>","token_type":"Bearer","expires_in":3600}` with n counting up.
- **Repro (Windows):**
  1. `cmdkey /generic:ck-alice /user:alice /pass:alice` and `cmdkey /generic:ck-kuser /user:kuser /pass:KCPW9`
  2. `U="http://127.0.0.1:26001/s1?hdr=Cache-Control:max-age=600"`
  3. `curl-port -sS --cache-dir cdk --user-from-keychain ck-alice "$U"` → `auth=Basic YWxpY2U6YWxpY2U=`
  4. `curl-port -sS --cache-dir cdk "$U"` (no credentials)
  5. `curl-port -sS --cache-dir cdk --user-from-keychain ck-kuser "$U"` (another identity)
  6. `U2="http://127.0.0.1:26001/o1?hdr=Cache-Control:max-age=600"`; `curl-port -sS --cache-dir cdk --oauth2-token-cache "" --oauth2-client-credentials http://127.0.0.1:26001/token --oauth2-client-id cid --oauth2-client-secret S "$U2"`, then `curl-port -sS --cache-dir cdk "$U2"`
- **Expected (ADR-1541):** "A response is reused only for a request with the same credentials. A wrong password, another user or no credentials misses, reaches the origin…". Step 4 prints `auth=none`, step 5 `auth=Basic a3VzZXI6S0NQVzk=`, the second request of step 6 `auth=none`, each after a request reaches the server.
- **Actual:** steps 4 and 5 print `auth=Basic YWxpY2U6YWxpY2U=` (alice's response) and step 6's second request prints `auth=Bearer ACCESSTOK-1`, all exit 0, and the server logs no request for any of them. Linux gives the same for the OAuth2 case.
- **Likely location:** `Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/CacheableRequest.cs`, `CredentialMaterialOf`, reads only `context.Credentials`, URL user information, a `-H Authorization`, `--oauth2-bearer` and `--aws-sigv4`. The OS credential store and OAuth2 hooks add their credentials after the cache hook builds its key. Run the cache lookup after the credential hooks, or add the keychain entry name and the OAuth2 flow (token endpoint, client id, scope) to the key material.
- **Acceptance check:** in steps 4, 5 and 6 the server logs a request each time and the output is `auth=none`, `auth=Basic a3VzZXI6S0NQVzk=` and `auth=none`; repeating step 3 still hits the cache.

### EXT-153: `-x` / `ALL_PROXY` are silently ignored for coap/coaps, dns (UDP and `--dns-transport tcp`) and webtransport; traffic goes straight to the target

- **Severity:** Medium · **Confidence:** Confirmed (2 runs each, Windows) · **Area:** extended protocols coap, coaps, dns, webtransport · **Flag:** weakens security (the proxy the user asked for is bypassed without notice)
- **Setup:** a TCP listener on `127.0.0.1:27605` that prints every byte it receives, used as the "proxy". Targets: `curlreview/coap:1` on 27683/udp, a Python UDP DNS server on 27553, `martenseemann/webtransport-go-interop:v0.14.0` on 27443/udp.
- **Repro:**
  - `curl-port -s -m 4 -x http://127.0.0.1:27605 coap://127.0.0.1:27683/ -o NUL -w "%{exitcode}"` → `0`; the proxy sees nothing (same with `-x socks5://127.0.0.1:27605`)
  - `ALL_PROXY=http://127.0.0.1:27605 curl-port -s dns://127.0.0.1:27553/ok.example` → exit 0; the proxy sees nothing
  - `curl-port -v -x http://127.0.0.1:27605 --dns-transport tcp dns://127.0.0.1:27553/ok.example` → `curl: (7) Failed to connect to 127.0.0.1:27553` (a direct TCP connect)
  - `curl-port -x http://127.0.0.1:27605 --cacert cert.pem -d "GET hello.txt" webtransport://127.0.0.1:27443/ep1` → the file's content, exit 0 (a direct QUIC connection)
- **Expected:** every TCP extended protocol tried (redis, nats, amqp, amqp1, mqtt5, mqtt5+ws, stomp, xmpp, kafka, grpc, mcp, signalr, socketio) sends `CONNECT host:port` to the proxy, and the port's `tftp://` uses CONNECT-UDP through an HTTP proxy (`GET http://proxy/.well-known/masque/udp/<host>/<port>/` with `Upgrade: connect-udp`). The coap, dns and webtransport help and docs say nothing about proxies being ignored. These schemes should go through the proxy (CONNECT for DNS over TCP, CONNECT-UDP for CoAP, UDP DNS and WebTransport) or refuse with a non-zero exit and a message.
- **Actual:** a direct connection, exit 0, no warning.
- **Likely location:** `Extended/Protocols/Coap/` (`CoapProtocolHandler.cs`, the UDP/DTLS dial); `Extended/Protocols/DnsQuery/` (UDP and TCP dial; `DnsQueryContext.Proxy` is passed in but never used); `Extended/Protocols/WebTransport/` (`WebTransportQuicDialer.cs`).
- **Acceptance check:** with the capture listener as `-x` (and as `ALL_PROXY`), each repro either logs a `CONNECT` or a `GET …/.well-known/masque/udp/…` request at the listener, or fails with a non-zero exit and a message that the proxy is not supported for the scheme. None connects directly.

### EXT-154: Windows `--ws-repl` decodes piped standard input in the console code page, so UTF-8 lines are sent as mojibake

- **Severity:** Medium · **Confidence:** Confirmed (3 runs) · **Area:** extension option `--ws-repl`, Windows build (Linux is correct) · **Flag:** silent wrong operation
- **Setup:** `utf8nl.txt` holds the bytes `68 c3 a9 6c 6c 6f 20 e2 82 ac 20 f0 9f 98 80 0a` ("héllo € 😀" and a newline). A WebSocket mock on `127.0.0.1:27024`, path `/nl`, completes the RFC 6455 handshake, sends one text frame, then logs each client frame's opcode and payload.
- **Repro:** `cmd /c "chcp 437 >nul & curl-port -sS -m 6 --ws-repl ws://127.0.0.1:27024/nl -o NUL < utf8nl.txt"`
- **Expected:** ADR-1037: "Each line is sent as one masked text frame". A text frame carries UTF-8 (RFC 6455 §5.6), so the payload is the line's bytes `68 c3 a9 … f0 9f 98 80`. The port treats `-d @file` and `-T -` input as bytes everywhere else.
- **Actual:** the payload is `h\xe2\x94\x9c\xe2\x8c\x90llo \xce\x93\xc3\xa9\xc2\xbc \xe2\x89\xa1\xc6\x92\xc3\xbf\xc3\x87`: each UTF-8 byte was read as a CP437 character and encoded again. Exit 0. With `chcp 65001` the frame is right.
- **Likely location:** `Extended/Features/WebSocketRepl/Curl.Extension.WebSocketRepl.UnitLibrary/WebSocketReplExtension.cs` line 19, `new(Console.In)`, which uses `Console.InputEncoding` (the OEM code page) when input is redirected. Read standard input as UTF-8 bytes.
- **Acceptance check:** under `chcp 437` the mock logs the payload `b'h\xc3\xa9llo \xe2\x82\xac \xf0\x9f\x98\x80'`.

### EXT-155: OAuth2 flow options fetch a token, but gs, az, abfs/abfss send the request without it (and s3/oci silently discard it), exit 0

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs for az, gs, abfss; Linux 1 run for az) · **Area:** extension option `oauth2` (`--oauth2-client-credentials`, `--oauth2-device`, `--oauth2-pkce`) with extended protocols gs, az, abfs/abfss, s3, oci
- **Mocks:** the token endpoint from EXT-147 on `127.0.0.1:26001`; an HTTPS request logger on `127.0.0.1:26011` (self-signed certificate; any path answers 200 `ok` and the request headers are logged).
- **Repro:**
  - `curl-port -sSk --oauth2-token-cache "" --oauth2-client-credentials http://127.0.0.1:26001/token --oauth2-client-id cid --oauth2-client-secret CS az://127.0.0.1:26011/acct/ctr/oa -o /dev/null -w "%{exitcode}\n"`
  - the same with `--connect-to storage.googleapis.com:443:127.0.0.1:26011 gs://bkt/oa`
  - the same with `--connect-to acct.dfs.core.windows.net:443:127.0.0.1:26011 abfss://fs@acct/oa`
  - control: the same flow with `https://127.0.0.1:26011/plainhttps`
- **Expected:** the oauth2 help says the options get OAuth 2.0 tokens "and sends them as Bearer tokens"; the az help says `--oauth2-bearer` "sends an Entra ID token" and the gs help says `--oauth2-bearer TOKEN sends an OAuth access token`. The flow's token should go out as `Authorization: Bearer ACCESSTOK-n` on gs, az, abfs and abfss, as it does for https. On s3 and oci, which do not use bearer tokens, the flow should be refused (exit 2 or 4 naming the option) instead of fetching a token and throwing it away, as these schemes already refuse `-d`/`-F`/`--json`.
- **Actual:** each run POSTs the client secret to `/token`, then the storage request arrives with no `Authorization` (az sends only `x-ms-version`/`x-ms-date`, gs only `host`), exit 0 against the logger; a real service would answer 401/403. The https control carries `Authorization: Bearer ACCESSTOK-n`. Related: `--dpop key.pem --oauth2-bearer DT` on az sends `Authorization: Bearer DT` with no DPoP proof.
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2TransferHook.cs`, `AuthorizeAsync`, adds the token as a request header (`context.WithRequestHeaders`); `AzureStorageProtocolHandler`/`AzureStorageRequestAuthorizer` and `GcsProtocolHandler` read only `context.Http.BearerToken`. Set the bearer token on the context for these schemes, or refuse the flow where it cannot be carried.
- **Acceptance check:** the az, gs and abfss repros log `Authorization: Bearer ACCESSTOK-n` at the logger; `--oauth2-client-credentials … s3://bkt/o` and `… oci://…` exit 2 or 4 with a message naming `--oauth2-client-credentials` and make no token request (or the docs say the flow is ignored there).

### EXT-156: `-H` headers are silently dropped on s3, gs, az, abfs/abfss and oci

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs) · **Area:** extended protocols s3, gs, az, abfs/abfss, oci
- **Mock:** the HTTPS request logger on `127.0.0.1:26011` from EXT-155.
- **Repro:**
  - `curl-port -sSk -H "X-Custom: 1" -H "x-ms-meta-k: v" az://127.0.0.1:26011/acct/ctr/h -o /dev/null -w "%{exitcode}\n"`
  - `curl-port -sSk -H "X-Custom: 1" --connect-to storage.googleapis.com:443:127.0.0.1:26011 gs://bkt/h -o /dev/null`
  - `AWS_ENDPOINT_URL=https://127.0.0.1:26011 curl-port -sSk -H "X-Custom: 1" s3://bkt/h -o /dev/null`
- **Expected:** consistent with how these schemes treat other options they cannot honour (`-X POST`, `-I`, `-d`, `-F`, `--json` exit 4 with a message): send the `-H` headers (as https does, and as `x-ms-meta-*` / `x-amz-*` users expect) or refuse `-H` with exit 4 naming it. The s3, gs, az and oci help texts say nothing either way.
- **Actual:** exit 0; the logged headers are only `Host`, `x-ms-version`, `x-ms-date` (az) or `host` (gs, s3); no `-H` value arrives.
- **Likely location:** the request builders in `Curl.Extended.Protocol.AzureStorage`, `.GoogleCloudStorage`, `.S3` and `.OciRegistry` never read `context.Http.Headers`; the refusal checks (`GcsRequestMethod.RefusalOf` and equivalents) do not cover `-H`.
- **Acceptance check:** for each scheme, `-H "X-Custom: 1"` either appears at the logger or the command exits 4 with a message naming `-H`.

### EXT-157: mcp `tools/list` loops forever when the server repeats the same `nextCursor`; with `-m`, the byte count says 0 after thousands of lines were written

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** extended protocol mcp
- **Mock (HTTP, `127.0.0.1:27330`, path `/cursorloop`):** `initialize` returns a valid result with `protocolVersion` `2025-06-18`; every `tools/list` returns `{"jsonrpc":"2.0","id":<id>,"result":{"tools":[{"name":"t","description":"d","inputSchema":{}}],"nextCursor":"same"}}`.
- **Repro:**
  - `curl-port -sS mcp://127.0.0.1:27330/cursorloop -o out.txt` — still running after 40 s with 52,502 lines `t<TAB>d` written; it never ends.
  - `curl-port -sS -m 5 mcp://127.0.0.1:27330/cursorloop -o out.txt -w "[%{exitcode}] dl=%{size_download}\n"` — prints `curl: (28) Operation timed out after 5003 milliseconds with 0 bytes received` and `[28] dl=0` while `out.txt` holds 7,812 lines.
- **Expected:** `Documentation/Conformance/Extended/McpClient.md` (Pagination-1, Tools-1) requires following the cursor; a cursor already used means the listing cannot end, so stop with exit 8, as the port already does for a reply with the wrong id (`curl: (8) The reply ended without the response to the request.`). `%{size_download}` and the timeout message should count the bytes written.
- **Actual:** as in Repro.
- **Likely location:** `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Client/McpClientFlow.cs`, lines 56–73 (`do … while (cursor is not null)`), keeps no record of cursors seen; the timeout path does not report the byte count.
- **Acceptance check:** the first repro ends within 1 s with exit 8 and an error naming the repeated cursor; the `-m 5` variant prints a `%{size_download}` equal to the bytes written.

### EXT-158: grpc: when `-m` expires, the exit code is 22 "grpc-status 1 (CANCELLED)" or 28 at random

- **Severity:** Low · **Confidence:** Confirmed (8 runs: 22 five times, 28 three times) · **Area:** extended protocol grpc
- **Server:** `ghcr.io/stefanprodan/podinfo:6.17.0` run as `./podinfo --grpc-port=9999`, published on `127.0.0.1:27900`.
- **Repro:** `for i in 1 2 3 4 5 6; do curl-port -s -m 1 -d '{"seconds":"3"}' grpc://127.0.0.1:27900/delay.DelayService/Delay -w "%{exitcode} "; done` → `22 22 28 28 22 22`. On 22, stderr is `curl: (22) grpc-status 1 (CANCELLED): HTTP/2 stream 3 was reset by the peer: Cancel.`
- **Cause:** the port sends `grpc-timeout` equal to `-m` (Grpc.md, Http2-Timeout-1), so the server cancels the stream at the same moment the local timer fires, and whichever arrives first sets the exit code.
- **Expected:** the user's own `-m` deadline always gives exit 28 "Operation timed out", as on every other scheme; an RST_STREAM CANCEL at or after the deadline the client sent maps to DEADLINE_EXCEEDED (grpcurl reports `Code: DeadlineExceeded`).
- **Actual:** as in Repro.
- **Likely location:** `Extended/Protocols/Grpc/Curl.Extended.Protocol.Grpc.UnitLibrary/Client/GrpcProtocolHandler.cs`, the RST_STREAM-to-status mapping (Grpc-Transport.md, Http2-Errors-1), when the client's own deadline has passed.
- **Acceptance check:** the loop prints `28 28 28 28 28 28`.

### EXT-159: `--ws-repl` accepts a text message that is not valid UTF-8, shows it, and closes with 1000

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** extension option `--ws-repl`
- **Mock:** a WebSocket server on `127.0.0.1:27024`, path `/badutf`; after the handshake it sends the frame `81 03 61 ff fe` (FIN, text, payload `a\xff\xfe`), then logs the client's frames.
- **Repro:** `(sleep 2) | curl-port -sS -m 6 --ws-repl ws://127.0.0.1:27024/badutf -o out.bin -w "[%{exitcode}]\n"`
- **Expected:** RFC 6455 §8.1: the endpoint MUST fail the connection when a text message is not valid UTF-8, with close code 1007. ADR-1037 makes RFC 6455 the rule for wire behaviour, and the session already sends 1007 for a close reason that is not UTF-8. So: a close frame with payload `\x03\xef`, exit 56 and a `[WS]` message.
- **Actual:** `out.bin` holds `61 ff fe 0a`, the client's close payload is `\x03\xe8` (1000), exit 0.
- **Likely location:** `Extended/Features/WebSocketRepl/Curl.Extension.WebSocketRepl.UnitLibrary/Session/WebSocketReplSession.cs`: only close reasons are checked with `Utf8.IsValid`. Check each complete text message, across fragments.
- **Acceptance check:** the mock logs a client close frame with payload `b'\x03\xef'`, and the command exits 56.

### EXT-160: `--ws-repl` TLS failures add "Could not connect to <host>: " to the message plain `wss://` gives

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** extension option `--ws-repl`
- **Server:** a Python TLS listener on `127.0.0.1:27445` with a self-signed certificate.
- **Repro:** `(sleep 1) | curl-port -s -m 5 --ws-repl wss://127.0.0.1:27445/ -w "%{exitcode} %{errormsg}\n"` and `curl-port -s -m 5 wss://127.0.0.1:27445/ -w "%{exitcode} %{errormsg}\n"`
- **Expected (the port's own `wss://` without the REPL):** `60 schannel: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.`
- **Actual (with `--ws-repl`):** `60 Could not connect to 127.0.0.1: schannel: SEC_E_UNTRUSTED_ROOT …`; with a wrong-host certificate, `60 Could not connect to 127.0.0.1: SSL peer certificate or SSH remote key was not OK`.
- **Likely location:** `Extended/Features/WebSocketRepl/Curl.Extension.WebSocketRepl.UnitLibrary/Transfer/WebSocketReplTransferHook.cs` line 50 (`$"Could not connect to {url.Host}: {connect.ErrorMessage}"`).
- **Acceptance check:** both repro lines print the same `%{errormsg}`.
