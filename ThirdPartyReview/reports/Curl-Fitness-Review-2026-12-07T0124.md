# Curl Fitness Review — 2026-12-07T0124

An outside fitness review of the .NET curl port against the original C curl, run as a deep, adversarial pass.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-07 01:24 (local); testing ran 2026-12-06 evening to 2026-12-07 01:20 |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `7eb34c134c4dd316f6d12e4dfc065591901d3d5f`, 150 commits after `5742d1e` (report 2026-12-05T1410) |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `7eb34c1`, equal to the cloned HEAD). Windows `-V`: `curl 8.23.0 (Windows) libcurl/8.23.0 Schannel zlib/1.3.2 WinIDN WinLDAP`. |
| Target version | curl 8.23.0 (ADR-1528, `Gap/Baselines/target.json`), unchanged. |
| Primary reference (Part A) | Windows' own `C:\Windows\System32\curl.exe` 8.23.0 (Schannel, WinLDAP). It has no brotli, zstd, scp/sftp, PSL, NTLM, HTTP/2 or HTTP/3. |
| Secondary references | Git for Windows `curl.exe` 8.22.0 (Schannel, Debug build) only where the primary lacks the feature (SFTP/SCP, RTSP, NTLM). WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2, MIT krb5) for the Linux build. Every 8.18-vs-8.23 difference was checked against curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`, which is also the HTTP/2, HTTP/3 and GSS-API reference. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS, CRLs, LDAP, Kerberos/Negotiate with a real MIT KDC, DoH, HTTP/1.1 and proxies, HTTP/2, HTTP/3 (with packet loss), WebSocket, FTP/FTPS, SFTP, TFTP, MQTT, mail, and Part B spot checks. |
| Test servers | Pinned real servers from the review workspace's `TestServers.md` (OpenLDAP 2.6, OpenDJ, MIT KDC + apache-gssapi, nginx, go-httpbin, squid, gost, Caddy (HTTP/3), vsftpd, sftpgo, asyncssh, mosquitto, dictd, geomyidae, telnetd, live555, Dovecot 2.4, Cyrus, Exim, s3proxy, Azurite, Samba, RabbitMQ, Kafka 4.4, NATS, Redis, libcoap, podinfo, webtransport-go, SignalR and Socket.IO hubs), plus Python mocks: OCSP/CRL PKIs and alert servers, aioquic HTTP/3 servers, a UDP loss/reorder proxy, hyper-h2, raw WebSocket, raw mail/FTP/RTSP/TFTP servers, CONNECT-UDP and SOCKS5 UDP proxies, cloud-storage and OCI registries. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 5 | 11 | 24 | 40 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 9 | 7 | 16 |

About 4,460 differential and spec cases were run by 8 parallel reviewers (Windows TLS ~980, Linux TLS/LDAP/Kerberos/DoH ~330, HTTP/1.1/CLI/proxies ~830, HTTP/2/HTTP/3/WebSocket ~210, file transfer ~700, mail ~560, cloud storage and extension options ~430, messaging extended protocols ~420). Every finding of report 2026-12-05T1410 was re-checked. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all five High findings (STD-325 to STD-329).

Numbering: new findings continue from report 2026-12-05T1410 (STD-325 onward, EXT-161 onward). Partly fixed findings keep their old IDs (STD-253, STD-301).

### Release readiness verdict

**Not ready for a public release: ten security blockers, four of them High.** Every blocker of report 2026-12-05T1410 is fixed (STD-300, STD-302, EXT-147, EXT-153), and so is every "before drop-in" item except STD-301, which is partly fixed. Of that report's 36 findings, **33 are fixed**, STD-321 is now a recorded deviation (ADR-1549, judged justified), and 2 are partly fixed (STD-253, STD-301).
This run went deeper than earlier ones and found new ground rather than regressions of old fixes, with one exception: the EXT-156 fix broke every storage transfer that uses `--otel-endpoint`, `--dpop` or `--content-digest` (EXT-162). The new blockers sit in places earlier runs had not probed: forged OCSP staples and MD5 signatures on the hand-built `--cacert` TLS path (STD-325, STD-326), Kerberos tickets on cross-host redirects (STD-327), the `--anyauth` + `Expect: 100-continue` retry (STD-328), and HTTP/3 under packet loss (STD-329, not security but High).
After the blockers below are fixed, the port is fit for a **public preview**. It is not fit for a "drop-in replacement" claim: STD-329 (High) and the items in the second table must be fixed too.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-325 | High | Windows `--cacert`: a forged OCSP staple, signed by a look-alike issuer certificate the server sends, clears an unknown revocation status (exit 0 where curl exits 60) |
| STD-326 | High | Windows `--cacert`: certificates signed with md5WithRSAEncryption (leaf or intermediate) are accepted; curl refuses with exit 35 |
| STD-327 | High | Linux `--negotiate -L` sends a fresh Kerberos ticket to a redirect target on another host or port; with `--delegation always` it forwards the user's TGT |
| STD-328 | High | `--anyauth`/`--proxy-anyauth` uploads over 1 MiB reuse the connection after an early 401/407: the server parses the upload bytes as a new request (exit 0 with HTTP 400) |
| STD-330 | Medium | Windows `--tls-max 1.2` (or 1.1) also offers TLS 1.0 and 1.1; curl keeps the floor at TLS 1.2 |
| EXT-163 | Medium | `--cache-dir` serves a response fetched with a TLS client certificate to requests with no certificate or another one |
| EXT-164 | Medium | oci ignores `--proto-redir` and `--max-redirs` and follows a registry redirect from https to plain http |
| EXT-165 | Medium (Probable) | `--otel-endpoint` exports presigned-URL and SAS signatures (`X-Amz-Signature`, `sig`, …) unredacted in `url.full` |
| EXT-169 | Medium | The plugin protocol silently ignores `-x`/`ALL_PROXY` (and `-u`): the helper connects directly although a proxy is selected |
| STD-362 | Low | HTTP/2 PING floods and oversized HTTP/2 and HTTP/3 header blocks are accepted where curl refuses them (weaker flood hardening) |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-329 | HTTP/3 downloads stop for good under 0.5–10% packet loss (hang without `-m`), Windows and Linux |
| STD-301 | (partly fixed) HTTP/3 datagrams grow past 1200 bytes, up to ~4.3 KB, on long transfers |
| STD-333 | `--anyauth -T -` (stdin) stops at the 401 and exits 0 without uploading |
| STD-334 | Windows reads a UTF-8 host from a `Location` or a percent-encoded URL as Windows-1252 and connects to another host |
| STD-335 | `--crlf` is ignored on SFTP and TFTP uploads: wrong file content, exit 0 |
| STD-336 | A WebSocket frame cut off by the connection end exits 0; curl 8.23.0 exits 56 |
| STD-337 | HTTP/3 accepts a body longer than Content-Length, or a body on 204/304, and exits 0 |
| STD-338 | HTTP/3 connection closed mid-response: the headers and body already received are discarded |
| STD-332 | Linux `--delegation policy` never delegates, even to an ok-as-delegate service |
| STD-348 | A `Location` host holding invalid UTF-8 is followed; curl 8.23.0 refuses with exit 3 |
| STD-353 | Windows `--connect-to` matches a non-ASCII host in another letter case, where curl goes to the real host |
| STD-357 | IMAP listing with a literal on a later line: truncated listing with exit 0, curl exits 18 |
| EXT-161 | s3/gs/az/abfs listings loop forever when the server repeats its continuation token |
| EXT-162 | `--otel-endpoint`, `--dpop`, `--content-digest`, `--client-hints` make every s3/gs/az/abfs/oci transfer fail with exit 4 (regression from the EXT-156 fix) |
| EXT-170 | s3/gs/az/oci silently ignore `-z`, `-b`, `-A`, `-e` and (s3/oci) `--oauth2-bearer`; `-z` downloads unconditionally |

**Earlier reports, status now:**
- Report 2026-12-05T1410 (`reports/Done/`). Blockers: STD-300 FIXED, STD-302 FIXED, EXT-147 FIXED, EXT-153 FIXED (now through CONNECT-UDP and SOCKS5 UDP ASSOCIATE, with no direct fallback when the proxy refuses). "Before drop-in": STD-304, STD-305, STD-306, STD-307 and EXT-154 FIXED; STD-301 PARTLY FIXED (uploads now complete and hash-match, including under 3% loss; datagram size still grows, see below).
- Report 2026-12-04T2128 and 2026-12-02T1448: their blockers stayed fixed in the 2026-12-05 run; areas touching them (redirect credentials, proxy headers, OCSP, cache keys) were re-exercised here without regressions.

**Strengths:**
- **Windows TLS (~980 runs):** every earlier OCSP, staple, CRL and chain finding is fixed. 57 hostname cases, 80 chain cases (EKU, KU, CA flags, name constraints, key sizes, SHA-1, PSS, validity, bad signatures), 69 pinning cases, 295 version/cipher/curve cases, proxy `-k` separation and HSTS all match Schannel.
- **Linux TLS, LDAP, Kerberos, DoH (~330):** LDAP non-ASCII URLs and `DN::` output now match 8.23.0 on both builds; ~150 LDAP cases on two servers, ~75 DoH cases (CNAME loops, truncation, wrong IDs, `--doh-insecure` kept apart from `-k`) and ~60 Linux TLS cases match.
- **HTTP/1.1, CLI, proxies (~830):** ~70 redirect-credential cases leak nothing; cookies, HSTS, alt-svc, `-J`/`-O` naming (traversal, reserved names, ADS), 60 malformed replies, 53 compression cases (including bombs), CRLF injection in every option, and squid/gost/SOCKS proxies all match.
- **HTTP/2, HTTP/3, WebSocket (~210):** HTTP/3 uploads of 1–100 MB now hash-match, also under 3% loss and 5% reordering. RST, PUSH_PROMISE, trailers, Retry tokens, `-Z` multiplexing and ~40 WebSocket protocol-violation cases match.
- **File transfer (~700) and mail (~560):** FTP/FTPS (230 hostile-server cases, PASV spoofing ignored), SFTP/SCP (host keys, 100 MB both ways), TFTP (34 MB block wrap), MQTT and the simple protocols match byte for byte. ~70 STARTTLS stripping/injection cases: no credential ever left in clear under `--ssl-reqd`. ~120 SASL cases match.
- **Part B (~850):** CONNECT-UDP and SOCKS5 UDP ASSOCIATE (new since the last report) work for coap, coaps, dns and webtransport, send proxy credentials only to the proxy, drop spoofed relay datagrams and never fall back to a direct connection. TLS verification works on every TLS-capable extended protocol; no credential reached a wrong host or appeared in `--log-file`; redis, dns, mcp and plugin resist injection and hostile replies; cloud-storage uploads are byte-exact; `CURL_EXTENSIONS=0` turns off all 87 extension options.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 for the areas in the run header. macOS and arm64 were not tested.
- **Not tested:** HTTP/3 0-RTT (neither the port nor curl 8.23.0 can resume a session from the command line); connection migration; Windows `--negotiate` with a real KDC (non-domain PC; STD-327 is proven on Linux only); NTLM against a real HTTP server; ECH; TLS 1.3 PSK resumption; real MASQUE proxies (CONNECT-UDP was tested against mocks); Kafka SCRAM success paths; Privacy Pass issuer end to end; Samba AD and FreeIPA in this run.
- STD-325 was proven on HTTPS and HTTPS proxies; ftps, imaps and ldaps share the verifier and are likely affected but were not tried.
- STD-329 was proven with an artificial loss proxy (0.5%, 3%, 10%) against Caddy and aioquic; real-network loss is common enough that the finding is rated High.
- **Observed, not reported:**
  - The usage hint `try 'curl --help' or 'curl --manual'`: the port ships a manual that System32 curl lacks.
  - `ALPN: curl offers h2,http/1.1` and `Accept-Encoding: br, zstd`, features System32 curl lacks.
  - `--connect-timeout` is not applied to coap (a silent server ends in exit 28 after ~90 s of retransmissions); undocumented either way.
  - `--ohttp-relay notaurl` exits 8 with an odd gateway message; `--dns-transport bogus` is accepted on an http URL; `--log-file` to a missing folder warns and continues.
  - System32 curl hangs on a malformed LDAP BER reply, ignoring `-m` (the port exits 39); WSL curl 8.18 hangs on an encrypted-key passphrase prompt (the port prompts and exits 43).

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Previous findings, status

**Report 2026-12-05T1410 (36 findings):**
- **FIXED (33):** STD-284, STD-300, STD-302, STD-303, STD-304, STD-305, STD-306, STD-307, STD-308, STD-309, STD-310, STD-311, STD-312, STD-313, STD-314, STD-315, STD-316, STD-317, STD-318, STD-319, STD-320, STD-322, STD-323, STD-324, EXT-147, EXT-153, EXT-154, EXT-155, EXT-156, EXT-157, EXT-158, EXT-159, EXT-160.
- **RECORDED DEVIATION (1):** STD-321. ADR-1549 keeps printing the lines of a custom IMAP `FETCH` over a sequence range, as curl before 8.22 did; curl 8.23.0 prints nothing and exits 0, which silently loses data. On Dovecot the port's output is byte-identical to curl 8.18. Not reported again.
- **PARTLY FIXED (2):** STD-253, STD-301. Updated below.
- **Regression caused by a fix:** the EXT-156 fix (refuse `-H` on storage schemes) also refuses headers added by transfer hooks: filed as EXT-162.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, smb/smbs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged. **New capability:** coap, coaps, dns and webtransport now honour HTTP proxies (CONNECT-UDP, RFC 9298) and SOCKS5 proxies (UDP ASSOCIATE).
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries, 87 options), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`. `--ai-help extensions` names every one of them.

---

## Part A — Original C curl protocols

`curl-port` is the port's binary (`curl.exe` on Windows, `curl` on Linux); `curl-ref` is the reference named in each finding. `<work>/` is any scratch folder. Ports are examples; any free port works. `NUL` is the Windows null device; use `/dev/null` on Linux.

### STD-325: Windows `--cacert`: a forged OCSP staple, signed by a look-alike issuer certificate the server sends, clears an unknown revocation status

- **Severity:** High · **Confidence:** Confirmed (reviewer 4+ runs direct, and through an HTTPS proxy, a plain CONNECT proxy, an HSTS upgrade and with `--cert-status`; orchestrator re-ran it twice direct, twice with an intermediate anchor, and through the HTTPS proxy) · **Area:** HTTPS and HTTPS-proxy revocation, Windows build, `--cacert`/`--proxy-cacert` with default revocation checking · **Flag:** weakens security (revocation bypass by a server that controls only its own chain)
- **PKI (any tool; the review used Python `cryptography` and the openssl CLI):**
  - `root.pem`: self-signed root. Its empty CRL is served over HTTP (any reachable URL).
  - `intOK.pem`: intermediate CA issued by root, with a CDP pointing at root's reachable CRL; it also has an empty CRL of its own.
  - Leaf `ld.pem`: issued by intOK, SAN `localhost` and `127.0.0.1`, CDP `http://127.0.0.1:21999/dead.crl` (nothing listens there, so its revocation status is unknown).
  - `fakeint.pem`: a **self-signed** CA certificate with exactly intOK's subject DN but a new key.
  - `ld_forged.der`: a "good" OCSP response for ld. Its CertID hashes fakeint's name and key (SHA-1), its responder ID is fakeint's key hash, and fakeint's key signs it.
  - Variant: leaf `lnone.pem` under intOK with no CDP and no AIA, and a forged staple `lnone_forged.der` built the same way.
- **Servers:**
  - `openssl s_server -quiet -www -accept 127.0.0.1:21006 -cert ld.pem -key ld.key -cert_chain fake_then_real.pem -status_file ld_forged.der`, where `fake_then_real.pem` is fakeint.pem followed by intOK.pem.
  - `openssl s_server -quiet -www -accept 127.0.0.1:21026 -cert lnone.pem -key lnone.key -cert_chain fakeint.pem -status_file lnone_forged.der`
- **Repro:**
  - `curl-port -sS -o NUL --cacert root.pem https://localhost:21006/`
  - `curl-port -sS -o NUL --cacert intOK.pem https://localhost:21026/`
  - `curl-port -sS -o NUL --proxy-cacert root.pem -x https://localhost:21006 http://target.invalid/`
- **Expected (`C:\Windows\System32\curl.exe` 8.23.0):** `curl: (60) schannel: the revocation status is unknown`, exit 60, for all three commands.
- **Actual:** exit 0, empty stderr, page delivered, in all three forms. Also exit 0 with `--cert-status`, through a plain CONNECT proxy, and on an HSTS upgrade of `http://localhost:21006/`. Controls: the same leaf with a genuine staple signed by intOK exits 0 on both curls; with no staple both exit 60; a leaf listed on a reachable CRL is still refused. Only the forged staple is wrong.
- **Likely location:** `Security/Tls/Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, `FindIssuer`: it takes the first certificate whose subject equals the leaf's issuer name. It is fed by `ServerCertificateVerification.IssuerCandidates` (`Transfer/Networking/Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`), which puts the server-sent certificates first. Judge the staple against the issuer element of the built and verified chain (`chain.ChainElements[1]`, or the anchor), never against a server-sent certificate matched by name. Check the same verifier on ftps, imaps, pop3s, smtps and ldaps.
- **Acceptance check:** all three repros exit 60 with `curl: (60) schannel: the revocation status is unknown`; the same leaf with a staple signed by the real intOK still exits 0.

### STD-326: Windows `--cacert`: a certificate signed with md5WithRSAEncryption (leaf or intermediate) is accepted; curl refuses it in the handshake

- **Severity:** High · **Confidence:** Confirmed (reviewer 3+ runs, TLS 1.2 and 1.3, leaf and intermediate; orchestrator re-ran both twice) · **Area:** HTTPS and HTTPS-proxy certificate signature algorithms, Windows build · **Flag:** weakens security (an MD5-signed chain is trusted)
- **Setup:**
  - A CSR for CN=localhost, signed with `openssl x509 -req -in leaf.csr -CA root.pem -CAkey root.key -md5 -days 30 -extfile ext.cnf -extensions v3`, where `ext.cnf` has basicConstraints CA:FALSE, keyUsage digitalSignature+keyEncipherment, EKU serverAuth, SAN `DNS:localhost,IP:127.0.0.1`, and a CDP to root's empty, reachable CRL.
  - Server: `openssl s_server -quiet -www -accept 127.0.0.1:21160 -cert c_md5.pem -key leaf.key -cipher DEFAULT@SECLEVEL=0` (OpenSSL 3.x; SECLEVEL=0 lets it serve the MD5 certificate).
  - Variant: an intermediate signed with `-md5` by root that issues a SHA-256 leaf; served with `-cert_chain imd5.pem` on 21173.
- **Repro:**
  - `curl-port -sS -o NUL --cacert root.pem https://localhost:21160/`
  - `curl-port -sS -o NUL --cacert root.pem https://localhost:21173/`
  - `curl-port -sS -o NUL --proxy-cacert root.pem -x https://localhost:21160 http://t.invalid/`
- **Expected (System32 curl 8.23.0):** `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_INVALID_TOKEN (0x80090308) - The token supplied to the function is invalid`, exit 35, for every command.
- **Actual:** exit 0, page delivered (TLSv1.3). Also exit 0 with `--ssl-revoke-best-effort`, `--ca-native --cacert`, and on the proxy. The port refuses (35, matching curl) only with `--ssl-no-revoke`, `-k` or the system store. An MD5 leaf without a CDP exits 60 "revocation status is unknown" instead of 35, and 0 with `--ssl-revoke-best-effort`.
- **Likely location:** `TlsClientRouting.cs` (around lines 66 and 92, `StapledRevocationReason`) routes `--cacert` + revocation checking on the Schannel build to the hand-built TLS stack (`HandBuiltTlsProvider` / `HandBuiltCertificateVerifier`). That stack refuses SHA-224 signatures but not MD5. Refuse MD5 (and MD2/MD4) certificate signatures anywhere in the chain, as Schannel does.
- **Acceptance check:** the three repros exit 35 with the SEC_E_INVALID_TOKEN text; SHA-256 and SHA-1 signed chains still exit 0.

### STD-327: Linux `--negotiate -L` authenticates to a redirect target on another host or port, and with `--delegation always` forwards the user's TGT there

- **Severity:** High · **Confidence:** Confirmed (reviewer 3 runs against curl 8.18 and 8.23.0; orchestrator re-ran the cross-host case with and without `--delegation always`) · **Area:** HTTP Negotiate/Kerberos with redirects, Linux build · **Flag:** leaks credentials, weakens security
- **Setup:**
  - KDC: `curlreview/krb5-kdc:1` (MIT, realm `TEST.LOCAL`) started with `-e SERVICE_PRINCS="HTTP/web.test.local HTTP/evil.test.local"`, published on `127.0.0.1:29088` (TCP and UDP 88).
  - Client `krb5.conf`: `default_realm = TEST.LOCAL`, `forwardable = true`, realm `kdc = 127.0.0.1:29088`, `[domain_realm] .test.local = TEST.LOCAL`. Get a forwardable TGT for `test@TEST.LOCAL` (password `test`) with `kinit -f`; export `KRB5_CONFIG` and `KRB5CCNAME`.
  - Mock A (port 29090) and mock B (port 29091): Python HTTP servers that log every `Authorization` header. `/redir?to=U` answers `401` + `WWW-Authenticate: Negotiate` until any `Authorization: Negotiate …` arrives, then `302 Location: U`. `/chal` answers 401 Negotiate until it gets a token, then 200 `got-auth`; without a token it says `need auth`. `/plain` always answers 200. Tokens are not validated.
- **Repro:**
  - `R="--resolve web.test.local:29090:127.0.0.1 --resolve evil.test.local:29091:127.0.0.1 --resolve web.test.local:29091:127.0.0.1"`
  - (1) `curl-port -s $R --negotiate -u : -L -w " %{http_code}" "http://web.test.local:29090/redir?to=http%3A%2F%2Fevil.test.local%3A29091%2Fchal"`
  - (2) The same with `--delegation always`.
  - (3) The same with target `http://web.test.local:29091/chal` (same host, other port).
  - (4) The same with target `http://evil.test.local:29091/plain` (never challenges).
- **Expected (WSL curl 8.18 with MIT GSS-API; curl 8.23.0 in byo-curl agrees):** (1)–(3) print `need auth 401`; mock B receives requests with no `Authorization`. (4) B receives no token. A token goes to B only with `--location-trusted`.
- **Actual:** (1)–(3) print `got-auth 200`, exit 0. Mock B receives `Authorization: Negotiate YIIDCQ…`, a fresh AP-REQ for `HTTP/evil.test.local`, on its first request without any challenge, also in (4) and with `-d x`. With `--delegation always` the token is about 1.5 KB (`YIIGJQ…`) and carries the forwarded TGT, so the redirect target can act as the user. In (3) a fresh, unused AP-REQ for `HTTP/web.test.local` goes to whatever listens on the other port and could be relayed. (The Windows build sends no NTLM after a cross-host redirect; Windows Negotiate could not be tested on a non-domain PC.)
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/RedirectFollower.cs`: around line 295 it passes `AuthSchemePicked = result.Report.AuthSchemePicked` to every hop whether or not credentials may be sent, and `WithoutCredentials()` (around line 827) clears bearer, Digest and headers but not the picked scheme. Negotiate with `-u :` uses the ambient ccache (`NegotiateHttpAuthenticator.cs`, `HandBuiltKerberosSecurityContext.cs`), so removing `Credentials` does not stop it. Clear the picked scheme (or disable Negotiate) when the next hop is not the same origin (scheme, host and port) and `--location-trusted` is not given.
- **Acceptance check:** repros (1)–(4) print `need auth 401` (or the `/plain` body for (4)) and mock B logs only requests without `Authorization`; with `--location-trusted`, (1) still prints `got-auth 200`.

### STD-328: `--anyauth`/`--proxy-anyauth` upload over 1 MiB: after an early 401/407 the connection is reused without being closed, so the server reads the retry as body and the upload bytes as a new request

- **Severity:** High · **Confidence:** Confirmed (reviewer: nginx Windows 2/2 and Linux 2/2, squid Windows 2/2 and Linux 2/2, a raw mock 2/2; orchestrator re-ran the nginx case twice) · **Area:** HTTP/1.1 `Expect: 100-continue` with an authentication retry, both builds · **Flag:** weakens security (request-stream desynchronisation: upload bytes are parsed as an HTTP request), data loss and silent wrong operation (exit 0 with HTTP 400)
- **Setup, nginx (origin):** a Docker network with `mccutchen/go-httpbin:2.26.0` (network alias `httpbin`, env `MAX_BODY_SIZE=20000000`) and `nginx:1.30.8-alpine` published on `127.0.0.1:29081`, with `default.conf`:
  `server { listen 80; client_max_body_size 50m; location /auth { auth_basic "x"; auth_basic_user_file /etc/nginx/htpasswd; proxy_pass http://httpbin:8080/anything; } }`
  and `htpasswd` containing `u:{PLAIN}p`. `big.bin` is 2,000,000 bytes of `x`.
- **Setup, squid (proxy):** `ubuntu/squid:6.6-24.04_edge` with Basic and Digest proxy auth (`proxyuser:proxypass`) on `127.0.0.1:23128`, on the same network as httpbin.
- **Repro:**
  - `curl-port -sS -m 30 -o NUL -u u:p --anyauth --data-binary @big.bin -w "[%{http_code} %{num_connects} %{size_upload} %{exitcode}]\n" http://127.0.0.1:29081/auth` (also with `-T big.bin` and `-F f=@big.bin`)
  - `curl-port -sS -m 30 -o NUL -x http://127.0.0.1:23128 -U proxyuser:proxypass --proxy-anyauth --data-binary @big.bin -w "[%{http_code} %{num_connects} %{size_upload} %{exitcode}]\n" http://httpbin:8080/post`
- **Expected (System32 curl 8.23.0; WSL curl 8.18 agrees):** nginx `[200 2 2000000 0]`; `-v` shows `< HTTP/1.1 401`, `* close instead of sending 2000000 more bytes`, `* shutting down connection #0`, then a new connection with `Authorization: Basic dTpw`. squid `[200 2 2000000 0]`.
- **Actual (Windows and Linux):** nginx `[400 1 2000000 0]`, exit 0. `-v` shows `* Need to rewind upload for next request`, `* Connection #0 to host … left intact`, `* Reusing existing http: connection`, then the authorized POST on the same socket. nginx's access log shows the 401, then a request whose request line is `xxxxxxxx…` (the upload bytes), answered 400. squid: `[407 1 2000000 28]`, `curl: (28) Operation timed out after 30003 milliseconds with 0 bytes received`. A raw server that answers 401 and then reads and discards Content-Length bytes hangs the same way. Redirects (307, 303) and 413 with an unsent Expect body already close the connection correctly; only the 401/407 retry path is wrong.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.AuthReports.cs` (`ReportAuthRetryRewind`), `HttpProtocolHandler.UploadReports.cs` (the "close instead of sending N more bytes" decision) and `HttpContinueWaitConnection.cs` (`HoldOrEndWaitAsync` / `StopsHttp1Sending`). When a 401/407 arrives during the Expect wait with body bytes unsent, mark the connection for close, as the 3xx/413 path does.
- **Acceptance check:** the nginx repros print `[200 2 2000000 0]` (the `-F` form: 200 with 2 connects) and nginx logs no request line made of body bytes; the squid repro prints `[200 2 2000000 0]`; `-v` shows `close instead of sending 2000000 more bytes` before the retry, on Windows and Linux.

### STD-329: HTTP/3 downloads stop for good under packet loss; without `-m` the transfer never ends (Windows and Linux)

- **Severity:** High · **Confidence:** Confirmed (reviewer >12 runs, two servers, both builds; orchestrator re-ran it twice on Windows with a lossless control) · **Area:** HTTP/3 / QUIC download · **Flag:** silent wrong operation (hangs; partial data)
- **Setup:**
  - Server: an aioquic 1.9.3 HTTP/3 server whose `/dl?n=N` returns N pattern bytes (`i % 251`), or `caddy:2.11.9-alpine` with `protocols h1 h2 h3`, `tls internal` and `file_server` serving a 20 MB random file `r20m.bin`.
  - Loss proxy: a Python UDP proxy between client and server that drops each datagram with probability p in both directions (no reordering).
- **Repro:**
  - `curl-port -sSk --http3-only -m 60 "https://127.0.0.1:<proxy>/dl?n=20000000" -o out.bin -w "[%{exitcode} dl=%{size_download}]\n"` with p = 0.03.
  - Caddy: `curl-port -sSk --http3-only -m 60 --connect-to localhost:443:127.0.0.1:<proxy> https://localhost/r20m.bin -o out.bin -w "[%{exitcode} dl=%{size_download}]\n"`.
  - Control: the same command straight to the server (no proxy).
- **Expected (curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101` through the same 3% proxy, 5 runs against Caddy and aioquic):** `[0 dl=20000000]` in 1.8–2.3 s, sha256 correct.
- **Actual:** Windows, 3% loss: `curl: (28) Operation timed out after 60004 milliseconds with 11497977 out of 20000000 bytes received` (orchestrator runs: 11,497,977 and 11,790,687 bytes; reviewer runs stopped between 11.1 and 12.3 MB). Sampling the output file every 10 s shows progress slowing, then no byte from t=50 s to t=170 s; during the stall the proxy sees no packets in either direction. 0.5% loss: 20.4 MB of 100 MB in 150 s. 10% loss: about 7.3 MB in 45 s. Without `-m`, runs were still going after 300 s. Linux, 3% loss: `(28) … 9516542 out of 20000000`. Control without loss: `[0 dl=20000000]` in 2.7 s.
- **Likely location:** the receive side of `Wire/Quic/Curl.Quic.UnitLibrary`: `QuicPacketNumberSpace.BuildAcknowledgement` and its `received` set (never pruned), `QuicStream.Reassemble` / `DeliverContiguous`, and `QuicReceiveCredit` (MAX_STREAM_DATA / MAX_DATA cadence). Both endpoints fall silent, which points at an ACK or flow-control credit that never reaches the server after losses (for example credit only re-advertised on in-order delivery, or an ACK frame that no longer fits the packet; see STD-301).
- **Acceptance check:** with a 3% loss proxy, 10 of 10 runs on Windows and on Linux print `[0 dl=20000000]` with the correct sha256, each within a few seconds of the reference's time.

### STD-301 (PARTLY FIXED): HTTP/3 datagrams grow past 1200 bytes, and past the peer's limit, on long transfers

- **Severity:** Medium · **Confidence:** Confirmed (3 runs) · **Area:** QUIC packet size, both builds
- **What is fixed:** uploads of 1, 5, 20 and 100 MB with `--data-binary` and `-T` now complete with matching hashes (15 runs), also through a 3% loss proxy and a 5% reorder proxy, on Windows and Linux.
- **What remains:** the acceptance check of the original finding ("never a datagram larger than 1452 bytes") still fails, from a different cause.
- **Setup:** an aioquic HTTP/3 server whose `/up` reads the whole body and replies `len=<n> sha256=<hex>`, behind a lossless logging UDP proxy that records the largest client datagram. The server's `max_udp_payload_size` is 1452.
- **Repro:** `curl-port -sSk --http3-only --data-binary @up100m.bin https://127.0.0.1:<proxy>/up` (100 MB file).
- **Expected:** every client datagram is at most 1200 bytes (the size the STD-301 fix targets) and never above the peer's 1452; curl 8.23.0 peaked at 1444.
- **Actual:** the upload succeeds with a matching hash, but the largest client datagram grows steadily over the transfer: 1226, 1316 … 2250 bytes on one run, up to 4366 on another, 4203–4330 through the proxy. During a 20 MB download at 10% loss, client datagrams reached 1255–1259 bytes. On a real path such datagrams are fragmented or dropped.
- **Likely location (probable cause):** `QuicPacketNumberSpace`: the `received` set is never pruned (no ACK-of-ACK tracking, RFC 9000 §13.2.4), `BuildAcknowledgement` emits every range ever seen, and `TakeFrames` adds the ACK frame without checking `payloadRoom`.
- **Acceptance check:** after a 100 MB upload, and after a 20 MB download at 10% loss, no client datagram exceeds 1200 bytes; a unit test with 500 gaps in the received packet numbers shows the ACK frame trimmed to fit the packet.

### STD-330: Windows `--tls-max 1.2` (or `1.1`) with no minimum also offers TLS 1.0 and TLS 1.1; curl keeps the floor at TLS 1.2 (or at the ceiling)

- **Severity:** Medium · **Confidence:** Confirmed (3 runs; the negotiated version read from the s_server page) · **Area:** TLS version range, Windows build · **Flag:** weakens security (deprecated protocol versions offered and accepted)
- **Servers:** `openssl s_server -www -tls1 -cipher DEFAULT@SECLEVEL=0 -cert leaf.pem -key leaf.key -cert_chain int.pem -accept 127.0.0.1:21010` (TLS 1.0 only), and the same with `-tls1_1` on 21011.
- **Repro:** `curl-port -sS --cacert root.pem --tls-max 1.2 https://localhost:21010/`; the same against 21011; the same with `-k`, and through `-x https://` or `-x http://` proxies; `curl-port -sS --cacert root.pem --tls-max 1.1 https://localhost:21010/`.
- **Expected (System32 curl 8.23.0 and Git for Windows curl 8.22.0 agree):** exit 35, `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_ALGORITHM_MISMATCH (0x80090331) - The client and server cannot communicate, because they do not possess a common algorithm.` Measured rule: without `--tlsv1.x`, the floor is min(TLS 1.2, ceiling): `--tls-max 1.1` connects only to TLS 1.1, `--tls-max 1.0` only to 1.0.
- **Actual:** exit 0; the page reports `Protocol : TLSv1` or `TLSv1.1`. `--tls-max 1.1` against the TLS 1.0 server also exits 0.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/TlsVersionRange.cs`, `ToSslProtocols`: `minimum == SystemDefault` becomes `Tls10` whenever the ceiling is below 1.3. Its doc comment says this is what curl 8.22.0's Schannel build does, which the measurement contradicts.
- **Acceptance check:** `--tls-max 1.2` against 21010 and 21011 exits 35 with SEC_E_ALGORITHM_MISMATCH; `--tls-max 1.1` against 21011 exits 0; `--tlsv1.0 --tls-max 1.2` against 21010 exits 0.

### STD-331: Windows `--cacert`/`--proxy-cacert`: every handshake failure is reported as SEC_E_ILLEGAL_MESSAGE, and an unknown_ca alert exits 35 where curl exits 60

- **Severity:** Medium · **Confidence:** Confirmed (2–3 runs each) · **Area:** TLS handshake failure exit codes and text, Windows build, hand-built TLS path
- **Server (mock):** reads the ClientHello, sends one TLS record `15 03 03 00 02 <level> <description>` and closes. Other modes send `HTTP/1.1 400 …`, 64 zero bytes, or an SSLv2-style record.
- **Repro:** `curl-port -sS -o NUL --cacert root.pem https://localhost:<p>/` and `curl-port -sS -o NUL --proxy-cacert root.pem -x https://localhost:<p> http://t.invalid/`, once per server mode.
- **Expected (System32 curl 8.23.0):** fatal alert 48 (unknown_ca): `curl: (60) schannel: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.`, exit 60. Exit 35 with: alert 42 `SEC_E_CERT_UNKNOWN (0x80090327)`, alert 49 `SEC_E_LOGON_DENIED (0x8009030c)`, alert 71 `SEC_E_ALGORITHM_MISMATCH (0x80090331)`, alert 80 `SEC_E_INTERNAL_ERROR (0x80090304)`, alert 120 `Unknown error (0x80090367) - No common application protocol…`, warning alert 112 `schannel: failed to receive handshake, SSL/TLS connection failed`, HTTP reply / zeros / SSLv2 record `SEC_E_INVALID_TOKEN (0x80090308)`, warning close_notify `SEC_I_CONTEXT_EXPIRED (0x00090317)`.
- **Actual:** every mode prints `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received…`, including alert 48 (exit 35 instead of 60). With `-k` or the system store (SslStream path) the port matches. Real-server case: a Python TLS 1.2 proxy with CERT_REQUIRED that rejects the auto-selected client certificate: `curl-port -sS --proxy-ssl-auto-client-cert --proxy-cacert root.pem -x https://localhost:<p> http://t.invalid/` exits 35 ILLEGAL_MESSAGE; curl-ref exits 60 SEC_E_UNTRUSTED_ROOT.
- **Likely location:** the hand-built TLS route that `TlsClientRouting.cs` picks for `--cacert` + revocation, and its failure mapping in `TlsFailureMessages.cs`; `SchannelSecurityStatusFailure` is used only on the SslStream path. Map received alerts and malformed records to the status Schannel reports.
- **Acceptance check:** the alert-48 repro exits 60 with the SEC_E_UNTRUSTED_ROOT line; alert 80 prints SEC_E_INTERNAL_ERROR; the HTTP-reply mode prints SEC_E_INVALID_TOKEN.

### STD-332: Linux `--delegation policy` never delegates, even when the service ticket is ok-as-delegate

- **Severity:** Medium · **Confidence:** Confirmed (3 runs) · **Area:** HTTP Negotiate, Linux build · **Flag:** silent wrong operation (double-hop delegation quietly fails)
- **Setup:** the KDC and mock B of STD-327 (`/chal` logs the `Authorization` header), plus `kadmin.local -q "modprinc +ok_as_delegate HTTP/evil.test.local"` inside the KDC container. Start each run from a fresh copy of a TGT-only, forwardable ccache.
- **Repro:** `curl-port -s --resolve evil.test.local:29091:127.0.0.1 --negotiate -u : --delegation policy -o /dev/null -w "%{http_code}\n" http://evil.test.local:29091/chal`, then read the token length in B's log.
- **Expected (WSL curl 8.18, MIT GSS-API):** a delegated token (`Negotiate YIIGJQ…`, about 1.5 KB, containing a KRB-CRED), the same as with `--delegation always`.
- **Actual:** an undelegated token (`YIIDCQ…`, about 780 bytes), the same as `--delegation none`. `--delegation always` does delegate.
- **Likely location:** `Security/Authentication/Curl.Authentication.UnitLibrary/HandBuiltKerberosSecurityContext.cs`, `ForwardedTicketGrantingTicketAsync`, checks `ticket.Flags.HasFlag(KerberosTicketFlags.OkAsDelegate)`; the service ticket's flags apparently do not carry ok-as-delegate. Check how the TGS-REP `EncKDCRepPart.flags` are read into `KerberosCredential.Flags`.
- **Acceptance check:** with `+ok_as_delegate`, the repro's token is as large as the `--delegation always` token; without it, it stays small.

### STD-333: `--anyauth -T -` (chunked upload from stdin) stops at the 401 and exits 0 without uploading; curl retries with credentials

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs plus a pipe variant; Linux 2 runs plus a pipe variant) · **Area:** HTTP authentication retry with a chunked upload, both builds · **Flag:** silent wrong operation (upload lost, exit 0)
- **Setup:** the nginx `/auth` server of STD-328 (Basic auth `u:p` in front of go-httpbin) on `127.0.0.1:29081`; `big.bin` is 2,000,000 bytes.
- **Repro:**
  - `curl-port -sS -m 20 -o NUL -u u:p --anyauth -T - -w "[%{http_code} %{num_connects} %{size_upload} %{exitcode}]\n" http://127.0.0.1:29081/auth < big.bin`
  - `type big.bin | curl-port …` (Windows) or `cat big.bin | curl-port …` (Linux) with the same arguments.
- **Expected (System32 curl 8.23.0; WSL curl 8.18 the same):** `[200 2 2000253 0]` (piped on Windows: `[200 2 2012380 0]`); nginx logs `"PUT /auth" 200` for user `u`.
- **Actual:** `[401 1 0 0]`. `-v` ends with `* HTTP error before end of send, stop sending`, `* abort upload`, `* shutting down connection #0`; no retry is made.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpContinueWaitConnection.cs` (`StopsSending`) and the authentication-retry decision in `HttpProtocolHandler`: the chunked stdin body is treated as not rewindable, so the `--anyauth` retry is dropped. curl sends nothing of the body before the 401 and so can retry.
- **Acceptance check:** both repros print `[200 2 … 0]` and nginx logs `"PUT /auth" 200` for user `u`.

### STD-334: Windows reads a non-ASCII host given as UTF-8 bytes (an absolute `Location`, or percent-encoded in any URL) as Windows-1252 and connects to a different host

- **Severity:** Medium · **Confidence:** Confirmed (4 runs on Windows; the Linux build and curl 8.23.0 in byo-curl are correct) · **Area:** URL host / IDN, Windows build · **Flag:** silent wrong operation (wrong host contacted)
- **Setup:** a raw mock on `127.0.0.1:P1` answers `HTTP/1.1 302 F\r\nLocation: http://b\xc3\xbccher.localhost:P2/p\r\nContent-Length: 0\r\n\r\n`; any request-logging HTTP server on `127.0.0.1:P2`.
- **Repro:**
  - `curl-port -sS -L -o NUL -w "%{url_effective}\n" http://127.0.0.1:P1/`, then read the `Host:` header P2 logs.
  - `curl-port -sS -o NUL "http://b%C3%BCcher.localhost:P2/d1"`
  - The same with `Location: http://b%C3%BCcher.localhost:P2/`, and with `€` (`\xe2\x82\xac.localhost`).
- **Expected (System32 curl 8.23.0; curl 8.23.0 in byo-curl; curl-port on Linux):** `Host: xn--bcher-kva.localhost:P2`; for `€`, `xn--lzg.localhost`.
- **Actual (Windows):** `Host: xn--b14cher-xwa2143e.localhost:P2` (the punycode of "bÃ¼cher"); for `€`, `xn--jba1iy21h`. Exit 0. `%{url_effective}` still shows `http://bücher.localhost:P2/p`, so nothing flags the switch. The same Unicode host typed directly on the command line is correct. Git for Windows curl 8.22 (an ANSI libidn2 build) behaves like the port; the 8.23.0 target does not.
- **Likely location:** `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CurlUrlHost.cs`, `HostAsWindows1252` (around line 52; CGR-059, ADR-0939 cite "Windows curl 8.22.0 build's idn2_lookup_ul"), and `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpRedirectLocation.cs` (Latin-1 decoding; `HeaderByteText.Mark`/`Unmark` in `RedirectFollower.Targeted`). curl 8.23.0's WinIDN build treats host bytes as UTF-8.
- **Acceptance check:** on Windows all three repros log `Host: xn--bcher-kva.localhost:P2`, and the `€` variant logs `xn--lzg.localhost`.

### STD-335: `--crlf` is ignored on SFTP and TFTP uploads, so the stored file is wrong and the exit code is 0

- **Severity:** Medium · **Confidence:** Confirmed (Windows and Linux, several runs each) · **Area:** SFTP and TFTP upload · **Flag:** silent wrong data with exit 0
- **Setup:** `<work>/crlf.txt` holds `line1\nline2\r\nline3\n` (19 bytes, md5 `ea843c84…`). SFTP: `curlreview/asyncssh:1` with user `test`, password `test`, writable `/upload`, on `127.0.0.1:25300`. TFTP: any TFTP server that accepts WRQ, on `127.0.0.1:25500`.
- **Repro:**
  - `curl-ref -k -u test:test --crlf -T <work>/crlf.txt sftp://127.0.0.1:25300/upload/r.txt` and `curl-port -k -u test:test --crlf -T <work>/crlf.txt sftp://127.0.0.1:25300/upload/p.txt`, then download both and compare.
  - `curl-ref --crlf -T <work>/crlf.txt tftp://127.0.0.1:25500/r.txt` and `curl-port --crlf -T <work>/crlf.txt tftp://127.0.0.1:25500/p.txt`, then compare the stored files.
- **Expected:** every LF not already preceded by CR becomes CRLF: the stored file is 21 bytes, `line1\r\nline2\r\nline3\r\n`, md5 `4eddda61…`, exit 0. SFTP references: Git for Windows curl 8.22, WSL curl 8.18, curl 8.23.0 in byo-curl. TFTP references: System32 curl 8.23.0 and WSL curl 8.18.
- **Actual:** exit 0, but the stored file is the unchanged 19-byte input, on Windows and Linux. The port's FTP, FILE, HTTP, SMTP and IMAP uploads apply `--crlf` correctly (FTP STOR stores 21 bytes, md5 `4eddda61…`).
- **Likely location:** `Original/Protocols/Ssh/Curl.Original.Protocol.Ssh.UnitLibrary/Sftp/SftpFileUpload.cs` and `Original/Protocols/Tftp/Curl.Original.Protocol.Tftp.UnitLibrary/TftpUpload.cs` never read `ITransferContext.ConvertLineEndings`; the other protocols wrap the source stream (`CrlfUploadConverter.cs` in Ftp and File, `HttpCrlfUploadStream.cs` in Http).
- **Acceptance check:** the port's stored file is 21 bytes with md5 `4eddda61…`, byte-identical to curl-ref's, on Windows and Linux; without `--crlf` it is still 19 bytes with md5 `ea843c84…`.

### STD-336: a WebSocket frame cut off by the connection end is reported as success (exit 0); curl 8.23.0 exits 56

- **Severity:** Medium · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** ws/wss · **Flag:** silent wrong operation (a truncated message reported as success)
- **Mock:** a raw RFC 6455 server answering the upgrade with 101 and the correct `Sec-WebSocket-Accept`. `/trunc` then sends `82 7e 03 e8` (binary frame, length 1000) followed by only 100 bytes of `t`, waits 1 s and closes the TCP connection without a close frame. `/huge` sends a header claiming 2^40 bytes and closes. `/trunctext` is the same as `/trunc` with a text frame.
- **Repro:** `curl-port -sS "ws://127.0.0.1:<p>/trunc?hold=1" -o o.bin -w "%{exitcode}\n"`; the same for `/huge` and `/trunctext`.
- **Expected (System32 curl 8.23.0, and curl 8.23.0 in byo-curl):** `curl: (56) [WS] decode ended with incomplete frame`, exit 56, for all three. (curl 8.18 exits 0; this is 8.23 behaviour.)
- **Actual:** exit 0 and no message, on both builds.
- **Likely location:** `Original/Protocols/Ws/Curl.Original.Protocol.Ws.UnitLibrary/WsFrameReceiver.cs`, the end-of-stream handling when `Wire/WebSocket/.../WsFrameDecoder.cs` still holds a partial frame.
- **Acceptance check:** all three paths exit 56 with `[WS] decode ended with incomplete frame`, on Windows and Linux.

### STD-337: HTTP/3 accepts a response body that breaks the response's framing

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** HTTP/3 · **Flag:** silent wrong operation (response cut to Content-Length and reported as success)
- **Mock (aioquic):** `/cl?n=20&cl=10` sends `content-length: 10` and a 20-byte body; `/cl?n=10&cl=20` the reverse; `/status?s=204` and `/status?s=304` send a 7-byte body.
- **Repro:** `curl-port -sSk --http3-only "https://127.0.0.1:<p>/cl?n=20&cl=10" -o o.bin -w "[%{exitcode} %{http_code} %{size_download}]\n"`, and the same for the other three paths.
- **Expected (curl 8.23.0 in byo-curl):** every case fails with `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_CLOSING`, exit 56.
- **Actual:** `/cl?n=20&cl=10`: `[0 200 10]`. `/cl?n=10&cl=20`: `curl: (18) end of response with 10 bytes missing`. 204 and 304: exit 0. Linux the same.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http3StreamConnection.cs` / `Http3Session.cs`: treat DATA beyond Content-Length, a short body at stream end, or any DATA on a 204/304 as H3_MESSAGE_ERROR (RFC 9114 §4.1.2).
- **Acceptance check:** all four cases exit 56, and nothing beyond Content-Length is written.

### STD-338: HTTP/3 connection closed by the server mid-response discards the headers and body already received

- **Severity:** Medium · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** HTTP/3 · **Flag:** loses received data
- **Mock (aioquic):** `/close?n=1000&code=0x102` sends headers (`content-length: 2000`) and 1000 body bytes, then a QUIC CONNECTION_CLOSE with error 0x102. `n=100000` is a larger variant.
- **Repro:** `curl-port -sSk --http3-only "https://127.0.0.1:<p>/close?n=1000&code=0x102" -o o.bin -w "[%{exitcode} %{http_code} %{size_download}]\n"`
- **Expected (curl 8.23.0 in byo-curl):** `[56 200 1000]`; `o.bin` holds the 1000 bytes (4207 bytes for n=100000); stderr `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_DRAINING`.
- **Actual:** Windows `[56 000 0]`, Linux `[56 200 0]`; `o.bin` is empty; stderr `curl: (56) Failure when receiving data from the peer`.
- **Likely location:** `Http3Session.cs` and the `QuicConnection` close handling: deliver stream data (and headers) from the same and earlier packets before failing the stream.
- **Acceptance check:** both builds print `[56 200 1000]` and `o.bin` holds 1000 bytes.

### STD-339: HTTP/2 malformed response headers, a Content-Length mismatch and WINDOW_UPDATE 0 exit 16 where curl 8.23.0 exits 92

- **Severity:** Medium · **Confidence:** Confirmed behaviour; cause Probable · **Area:** HTTP/2, both builds
- **Mock:** hyper-h2 4.4.1, h2c with prior knowledge and over TLS, writing raw HPACK. Cases: a response header named `X-Upper`; `connection: close`; `transfer-encoding: chunked`; two `:status` fields; `content-length: 20` with a 10-byte body, and the reverse; a WINDOW_UPDATE with increment 0.
- **Repro:** `curl-port -sS --http2-prior-knowledge http://127.0.0.1:<p>/upper -o NUL -w "%{exitcode}\n"`, and the same for each case.
- **Expected (curl 8.23.0 in byo-curl, nghttp2 1.71.0):** header cases `curl: (92) Invalid HTTP header field was received: frame type: 1, stream: 1, name: [X-Upper], value: [1]`; Content-Length mismatch `curl: (92) [HTTP2] [1] received invalid frame: FRAME[DATA, len=10, eos=1, padlen=0], error -532: Violation in HTTP messaging rule`.
- **Actual:** the header cases print the same text with `(16)`; the Content-Length mismatch and WINDOW_UPDATE 0 print `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`. WSL curl 8.18 (nghttp2 1.68.0) also exits 16, so the change came with curl 8.23 or nghttp2 1.71.
- **Likely location:** `HttpTransferMessages.cs` and the HTTP/2 stream-error mapping in `Http2Session.cs`, which were measured against 8.22 (BL-658, BL-3912).
- **Acceptance check:** every case exits 92 with curl 8.23.0's text.

### STD-253 (PARTLY FIXED): Windows TLS 1.3 server that refuses the client certificate: the exit-56 text differs from curl

- **Severity:** Low · **Confidence:** Confirmed (3 of 3 runs) · **Area:** TLS error text, Windows build
- **What is fixed:** the `--ssl-no-revoke -k` form now matches.
- **What remains:** a Python TLS 1.3 server with `CERT_REQUIRED` (trusting a CA that did not issue the offered certificate).
- **Repro:** `curl-port -sS -o NUL --ssl-no-revoke --cacert root.pem --ssl-auto-client-cert https://localhost:<p>/`
- **Expected (System32 curl 8.23.0):** `curl: (56) Recv failure: Connection was aborted`
- **Actual:** `curl: (56) schannel: failed to read data from server: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.`
- **Likely location:** the read-failure mapping in `TlsFailureMessages.cs` for a connection aborted after a certificate_required alert on the SslStream path.
- **Acceptance check:** the repro prints `curl: (56) Recv failure: Connection was aborted`.

### STD-340: Windows Schannel status codes are printed with upper-case hex, and SEC_I_CONTEXT_EXPIRED is not named

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** TLS error text, Windows build
- **Server:** the alert mock of STD-331 (sends one alert record after the ClientHello).
- **Repro:** `curl-port -sS -o NUL -k https://localhost:<p>/` with fatal alert 49, and with a warning close_notify.
- **Expected (System32 curl 8.23.0):** `… SEC_E_LOGON_DENIED (0x8009030c) …` and `… SEC_I_CONTEXT_EXPIRED (0x00090317) - The context has expired and can no longer be used.`
- **Actual:** `… (0x8009030C) …` and `… Unknown error (0x00090317) …`.
- **Likely location:** `TlsFailureMessages.cs`: the `{code:X8}` formats (around lines 181 and 571–572) should be lower-case `x8`; `SecurityStatusNames` lacks 0x00090317.
- **Acceptance check:** both texts match curl's exactly.

### STD-341: Windows `--cacert` with a stapled OCSP answer: the port refuses two cases CryptoAPI accepts

- **Severity:** Low · **Confidence:** Confirmed (3 runs, direct and through an HTTPS proxy) · **Area:** HTTPS revocation, Windows build. The port is the stricter side; recording the stricter choice in an ADR is an acceptable fix.
- **Case 1:** leaf `ld` under intermediate `intOK` with a dead CDP; the server staples a "good" response signed by a delegated responder that **root** issued (EKU OCSPSigning, id-pkix-ocsp-nocheck, certificate included in the response), not by intOK. `curl-port -sS -o NUL --cacert root.pem https://localhost:<p>/` exits 60 "the revocation status is unknown"; curl-ref exits 0.
- **Case 2:** leaf under intermediate `intRev`, listed revoked on intRev's reachable CRL; the server staples a "good" response signed by intRev. The port exits 60 "…has been revoked"; curl-ref exits 0 (also with `--ssl-revoke-best-effort` and through `-x https://`).
- **Likely location:** `OcspStapleVerifier.IsDelegatedBy`, and `ServerCertificateVerification.WithoutUnavailableRevocationAGoodStapleAnswers`.
- **Acceptance check:** both cases exit 0, or an ADR records the stricter behaviour.

### STD-342: Windows `-v` with `--pinnedpubkey`: line order and repeats differ from curl

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `-v` TLS diagnostics, Windows build
- **Repro:** `curl-port -sv -o NUL --cacert root.pem --pinnedpubkey sha256//<leaf key hash> https://localhost:<p>/` against `openssl s_server` (TLS 1.3), and the same with a wrong hash.
- **Expected (System32 curl 8.23.0):** `*  public key hash: sha256//…` comes before `* schannel: added 1 certificate(s) from CA file 'root.pem'`; the hash line is printed again after each `renegotiating SSL/TLS connection`; with a wrong pin there is no "added" line.
- **Actual:** the hash line comes after "added … from CA file" and after "connection hostname … validated"; it is not repeated; with a wrong pin "added 1 certificate(s)" is printed.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/SchannelVerificationText.cs`, and the pin step in `ServerCertificateVerification` (`JudgesPinnedPublicKeyBeforeVerification`).
- **Acceptance check:** the `-v` lines of both repros appear in curl's order.

### STD-343: Windows `-v` omits the server close_notify lines on TLS 1.2 and on the `--cacert` revocation path

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** `-v` diagnostics, Windows build
- **Repro:** `curl-port -sv -o NUL --cacert root.pem https://localhost:<p>/` against `openssl s_server -www -tls1_2` (which sends close_notify after the page); also with `-k`.
- **Expected (System32 curl 8.23.0):** `* schannel: server close notification received (close_notify)`, then `* schannel: server indicated shutdown in a prior call` and `{ [0 bytes data]`.
- **Actual:** the lines are absent (with `-k`, the first and third are absent). A TLS 1.3 server with `--ssl-no-revoke` matches.
- **Acceptance check:** the `-v` output of both forms contains the same three lines as curl's.

### STD-344: Linux `-f --negotiate -u :` without Kerberos credentials: exit 22 prints the GSS failure instead of the HTTP error

- **Severity:** Low · **Confidence:** Confirmed (3 runs; curl 8.18 and 8.23.0 agree) · **Area:** Negotiate error text, Linux build
- **Setup:** `curlreview/apache-gssapi:1` (path `/negotiate/` requires Negotiate) with `curlreview/krb5-kdc:1`; `KRB5CCNAME=FILE:/nonexistent`.
- **Repro:** `curl-port -sS -f --resolve web.test.local:<p>:127.0.0.1 --negotiate -u : -o /dev/null http://web.test.local:<p>/negotiate/hello.txt`
- **Expected:** `curl: (22) The requested URL returned error: 401`
- **Actual:** `curl: (22) gss_init_sec_context() failed: No credentials were supplied, or the credentials were unavailable or inaccessible. SPNEGO cannot find mechanisms to negotiate. ` (with a trailing space). Exit 22 matches.
- **Likely location:** `Security/Authentication/Curl.Authentication.UnitLibrary/NegotiateFailureLines.cs`, or wherever the exit-22 message is chosen: the GSS line belongs in `-v` only.
- **Acceptance check:** the repro prints `curl: (22) The requested URL returned error: 401`.

### STD-345: Linux `%{ssl_verify_result}` is 0 when TLS setup fails before the handshake

- **Severity:** Low · **Confidence:** Confirmed (2 runs; curl 8.23.0 checked) · **Area:** write-out, Linux build (Windows matches System32 curl)
- **Repro:** `curl-port -s -k -o /dev/null -w "%{http_code}:%{ssl_verify_result}\n" --curves bogus https://localhost:<p>/`; the same with `--cert nonexist.pem`; and with `--key enc.key --pass wrong` (an encrypted key).
- **Expected (curl 8.18 and 8.23.0):** `000:1` with exits 59, 58 and 43.
- **Actual:** `000:0` with the same exits.
- **Likely location:** `Transfer/Engine/Curl.Engine.UnitLibrary/TlsVerifyResultRecordingTransferEvents.cs` / `ManagedEasyTransfer.Finish.cs`: OpenSSL's initial value 1 is not reported when the handshake never starts.
- **Acceptance check:** all three repros print `000:1`.

### STD-346: Linux TLS name-mismatch error shows the punycode host where curl shows the Unicode name

- **Severity:** Low · **Confidence:** Confirmed (2 runs; curl 8.23.0 checked) · **Area:** TLS error text, Linux build (Windows matches System32 curl, which shows punycode)
- **Repro:** `curl-port -sS --cacert ca.pem --resolve xn--caf-dma.test:<p>:127.0.0.1 https://café.test:<p>/` against a server whose certificate is for `localhost`.
- **Expected (curl 8.18 and 8.23.0):** `curl: (60) SSL: no alternative certificate subject name matches target hostname 'café.test'`
- **Actual:** `… target hostname 'xn--caf-dma.test'`, exit 60.
- **Likely location:** the OpenSSL-dialect host-mismatch message builder in `Transfer/Networking/Curl.Networking.UnitLibrary/`: use the display host, not the ACE host.
- **Acceptance check:** the repro prints `'café.test'`.

### STD-347: Windows LDAP `%{num_connects}` is 2 for a single connection

- **Severity:** Low · **Confidence:** Confirmed (2 runs, against OpenLDAP and a mock that logs connections) · **Area:** LDAP write-out, Windows build (Linux matches)
- **Repro:** `curl-port -sS -u cn=admin,dc=example,dc=org:admin -o NUL -w "%{num_connects}\n" "ldap://127.0.0.1:<p>/ou=t,dc=example,dc=org?ou?base"`
- **Expected (System32 curl 8.23.0):** `1`
- **Actual:** `2`. The mock logs a single TCP connection with bind, search and unbind.
- **Likely location:** the WinLDAP transfer path in `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/`, which counts a connect for the WinLDAP session and another for the transfer.
- **Acceptance check:** the repro prints `1`.

### STD-348: a `Location` host holding a byte that is not valid UTF-8 is followed; curl 8.23.0 exits 3

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1, curl 8.23.0 in byo-curl) · **Area:** redirect URL validation, both builds · **Flag:** silent wrong operation (a request goes to a host curl refuses)
- **Setup:** a raw mock on P1 answers `HTTP/1.1 302 F\r\nLocation: http://caf\xe9.localhost:P2/\r\nContent-Length: 0\r\n\r\n`; a logging server on P2.
- **Repro:** `curl-port -sS -L -o NUL -w "%{exitcode}\n" http://127.0.0.1:P1/`
- **Expected (System32 curl 8.23.0, byo-curl 8.23.0, WSL curl 8.18):** `curl: (3) URL using bad/illegal format or missing URL`, exit 3, and no request to P2.
- **Actual (Windows and Linux):** exit 0; P2 logs `Host: xn--caf-dma.localhost:P2`.
- **Likely location:** `HttpRedirectLocation.Resolve` / `CurlUrlHost`: a host byte ≥ 0x80 that is not part of valid UTF-8 should refuse the URL with exit 3.
- **Acceptance check:** the repro exits 3 with that message on both builds, and P2 receives nothing.

### STD-349: Windows refuses full-width (compatibility) characters in a host that curl maps to ASCII

- **Severity:** Low · **Confidence:** Confirmed (2 runs each) · **Area:** IDN mapping, Windows build (Linux is correct)
- **Repro:** `curl-port -sS -o NUL "http://ｌｏｃａｌｈｏｓｔ:<P2>/d3"`; and a mock 302 with `Location: http://ｌｏｃａｌｈｏｓｔ:<P2>/fw` (sent as UTF-8 bytes) followed with `-L`.
- **Expected (System32 curl 8.23.0):** both connect with `Host: localhost:<P2>`, exit 0.
- **Actual:** `curl: (3) URL using bad/illegal format or missing URL`; for the redirect `curl: (3) The redirect target URL could not be parsed: Bad hostname`.
- **Likely location:** `CurlUrlHost.cs`: the Windows-1252 reading (`HostAsWindows1252`) produces characters `CurlUrlHostNameMapping.Map` cannot map. Same root cause as STD-334.
- **Acceptance check:** both repros exit 0 and the server logs `Host: localhost:<P2>`.

### STD-350: `%{url_effective}` after a redirect keeps percent-encoding in the host

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1, byo-curl) · **Area:** write-out, both builds
- **Repro:** a mock 302 with `Location: http://local%68ost:<P2>/pct`, then `curl-port -sS -L -o NUL -w "%{url_effective}\n" http://127.0.0.1:<P1>/`
- **Expected (System32 curl 8.23.0, byo-curl 8.23.0):** `http://localhost:<P2>/pct` (for `b%C3%BCcher`, `http://bücher.localhost:<P2>/…`).
- **Actual:** `http://local%68ost:<P2>/pct`. The request itself goes to the right host; a percent-encoded host typed on the command line is already decoded in the write-out.
- **Likely location:** `RedirectFollower.AsEffectiveUrl` / `HttpRedirectLocation.NormalizeAbsolute`: decode the host when building the effective URL.
- **Acceptance check:** the repro prints `http://localhost:<P2>/pct`.

### STD-351: NUL byte in the HTTP status line: `%{http_code}` is 000; curl reports 200

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** write-out, HTTP/1.1
- **Mock:** answers `HTTP/1.1 200 O\x00K\r\nContent-Length: 2\r\n\r\nok`.
- **Repro:** `curl-port -sS -o NUL -w "[%{http_code} %{exitcode}]\n" http://127.0.0.1:<p>/`
- **Expected (System32 curl 8.23.0):** `[200 8]` and `curl: (8) NUL byte in header`.
- **Actual:** `[000 8]` with the same stderr.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpLine.cs` (around line 84) / `HttpResponseHeadBuilder.cs` (around line 237): record the status code before failing on the NUL, as BL-6448 did for the bare-CR case.
- **Acceptance check:** the repro prints `[200 8]`.

### STD-352: `--expand-*` with a variable holding a NUL byte says "null byte"; curl 8.23.0 says "NUL byte"

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** command line, error text
- **Repro:** `nul.bin` holds the three bytes `a\0b`; `curl-port -sS --variable "x@nul.bin" --expand-header "X-N: {{x}}" http://127.0.0.1:<p>/`
- **Expected (System32 curl 8.23.0):** first stderr line `curl: variable contains NUL byte`, exit 2.
- **Actual:** `curl: variable contains null byte`, exit 2.
- **Likely location:** `CommandLine/Cli/Curl.Cli.UnitLibrary/VariableExpansion.cs`, line 141.
- **Acceptance check:** the first stderr line is `curl: variable contains NUL byte`.

### STD-353: Windows `--connect-to` matches a non-ASCII host given in another letter case; curl does not

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `--connect-to`, Windows build · **Flag:** silent different operation (the override is used where curl goes to the real host)
- **Repro:** `curl-port -sS -o NUL -w "%{http_code} %{exitcode}\n" --connect-to "BÜCHER.example:80:127.0.0.1:<p>" http://bücher.example/c5`
- **Expected (System32 curl 8.23.0):** `000 6` and `curl: (6) Could not resolve host: xn--bcher-kva.example`: the entry does not match, because curl compares host names case-insensitively for ASCII only.
- **Actual:** `200 0`; the request goes to `127.0.0.1:<p>`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ConnectToMappings.cs`, `Map` (the IDN-normalised comparison added by BL-6436 also folds non-ASCII case).
- **Acceptance check:** the repro exits 6 like curl-ref, while `--connect-to "bücher.example:80:127.0.0.1:<p>"` still matches (STD-304 stays fixed).

### STD-354: FTP `-m` timeout message leaves out "out of N bytes" when the size is known and no data has arrived

- **Severity:** Low · **Confidence:** Confirmed (4+ runs, Windows) · **Area:** FTP download, `-m`
- **Setup:** a scripted FTP server answers `SIZE hello.txt` with `213 16`, and RETR with `150 Opening`, then sends no data and holds the data connection open.
- **Repro:** `curl-port -sS -m 4 -u a:b ftp://127.0.0.1:<p>/hello.txt`; also with `-C 4`.
- **Expected (System32 curl 8.23.0):** `curl: (28) Operation timed out after 40xx milliseconds with 0 out of 16 bytes received`, exit 28; with `-C 4`, `0 out of 12 bytes`.
- **Actual:** `curl: (28) Operation timed out after 40xx milliseconds with 0 bytes received`, exit 28.
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/MaxTimeWatchdog.cs`, `OperationTimedOutMessage` (around lines 189–196): `expectedTotal` stays null until the first data arrives; use the SIZE result (minus any resume offset) as soon as it is known.
- **Acceptance check:** the repro prints `… with 0 out of 16 bytes received`, and with `-C 4` `0 out of 12 bytes`.

### STD-355: RTSP 3xx with `-L` exits 1 "Protocol "rtsp" is disabled (in redirect)"; curl exits 0

- **Severity:** Low · **Confidence:** Confirmed (2 runs on Windows against Git for Windows curl 8.22; curl 8.23.0 in byo-curl agrees) · **Area:** RTSP (System32 curl has RTSP disabled at runtime, so Git curl is the Windows reference)
- **Setup:** a scripted RTSP server answers OPTIONS with `RTSP/1.0 301 Moved\r\nCSeq: 1\r\nLocation: rtsp://127.0.0.1:1/z\r\n\r\n`.
- **Repro:** `curl-port -sS -m 8 -L -i rtsp://127.0.0.1:<p>/x`, then read the exit code.
- **Expected:** the 63-byte 301 response on stdout, nothing on stderr, exit 0, and a single OPTIONS request: curl does not follow Location for RTSP.
- **Actual:** the same 63 bytes, then `curl: (1) Protocol "rtsp" is disabled (in redirect)` on stderr, exit 1.
- **Likely location:** the redirect-follow decision in the HTTP-family response handling that RTSP reuses: RTSP responses should never be treated as redirects.
- **Acceptance check:** exit 0, the same 63 bytes, empty stderr, one OPTIONS in the server log.

### STD-356: SMTP `%{response_code}` is 000 when the greeting is refused or the STARTTLS handshake fails

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 2; curl 8.23.0 in byo-curl agrees with the reference) · **Area:** SMTP write-out (a sibling of STD-318, which fixed the STARTTLS-refused and injection paths)
- **Mocks:** (a) greets with `554 no service\r\n`. (b) greets `220 mock ESMTP`, answers EHLO with `250-mock`, `250-STARTTLS`, `250-AUTH PLAIN LOGIN`, `250 8BITMIME`, answers STARTTLS with `220 go ahead`, then starts TLS with a self-signed certificate.
- **Repro:**
  - `curl-port -sS --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<a>/h -w "[%{response_code} %{exitcode}]\n"`
  - `curl-port -sS --ssl-reqd -u user:SECRET --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<b>/h -w "[%{response_code} %{exitcode}]\n"` (no `-k`, so verification fails; `--ssl` gives the same)
- **Expected (System32 curl 8.23.0, WSL curl 8.18):** (a) `curl: (8) Got unexpected smtp-server response: 554` and `[554 8]`; (b) `curl: (60) …` and `[220 60]`.
- **Actual:** `[000 8]` and `[000 60]`; stderr, exit codes and wire bytes match. IMAP and POP3 in the same situations already match (000 in both curls).
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSession.cs`: the greeting failure (around line 222) returns `TransferResult.Failure(CurlExitCode.WeirdServerReply, …)` without `Report = new TransferReport { ResponseCode = greeting.Code }`; `UpgradeAsync` (around line 319) returns `secured`'s failure without the STARTTLS reply's 220.
- **Acceptance check:** the repros print `[554 8]` and `[220 60]` on Windows and Linux.

### STD-357: IMAP listing whose second or later untagged line carries a literal: the port exits 0, curl exits 18

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 runs; WSL curl 8.18 and curl 8.23.0 in byo-curl agree with System32 curl) · **Area:** IMAP LIST and `-X` listings · **Flag:** a truncated listing is reported as success
- **Mock:** advertises `AUTH=PLAIN`, accepts LOGIN/AUTHENTICATE, and answers LIST in one write with `* LIST (\HasNoChildren) "/" INBOX\r\n* LIST () "/" {7}\r\nwe"ird\r\n* LIST () "/" "a b"\r\n<tag> OK done\r\n`.
- **Repro:** `curl-port -sS -u u:p imap://127.0.0.1:<p>/ -w " [%{exitcode} %{size_download}]\n"`; also with `-X 'LIST "" *'` and with `imap://127.0.0.1:<p>/INBOX`.
- **Expected (System32 curl 8.23.0):** stdout `* LIST (\HasNoChildren) "/" INBOX\r\n* LIST () "/" {7}\r\nwe"ird\r`; stderr `curl: (18) transfer closed with -35 bytes remaining to read`; exit 18; size_download 61; no LOGOUT sent. (curl counts the earlier line, 35 bytes, against the literal's size. With the literal on the first listed line both curls exit 0.)
- **Actual:** the same stdout and size_download 61, but exit 0, empty stderr, and LOGOUT sent. The third mailbox (`"a b"`) is dropped without an error.
- **Likely location:** `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapSession.cs`, `ListAsync` → `CopyListedLiteralAsync` (around lines 675–730), which always ends with `LogoutAndSucceedAsync`. curl's behaviour looks like an upstream bug; recording a deviation in an ADR (as ADR-1549 did for STD-321) is an acceptable fix.
- **Acceptance check:** the repro exits 18 with `curl: (18) transfer closed with -35 bytes remaining to read` and no LOGOUT, while a literal on the first line still exits 0; or an ADR records the deviation.

### STD-358: IMAP FETCH stopped by `--max-filesize` closes without LOGOUT; curl sends LOGOUT

- **Severity:** Low · **Confidence:** Confirmed (Windows 1 run, Linux 2) · **Area:** IMAP connection shutdown
- **Mock:** answers `UID FETCH 1 BODY[]` in one write: `* 1 FETCH (UID 1 BODY[] {51}\r\nSubject: one\r\n\r\nline\r\n.\r\nA003 OK fake\r\nlone\rcr\nlf\r\n)\r\n<tag> OK done\r\n`.
- **Repro:** `curl-port -sS -u u:p --max-filesize 5 "imap://127.0.0.1:<p>/INBOX/;UID=1"`, then read the commands the server received.
- **Expected (System32 curl 8.23.0, WSL curl 8.18):** stdout `Subje`, `curl: (63) Exceeded the maximum allowed file size (5) with 5 bytes`, exit 63, and the client sends `A005 LOGOUT` before closing.
- **Actual:** the same stdout, stderr and exit, but no LOGOUT; the connection is dropped.
- **Likely location:** `ImapSession.cs`, `DownloadAsync` (around line 782): only `WeirdServerReply` goes through `LogoutIfBodyRefusedAsync`; `FilesizeExceeded` returns directly. Listings already send LOGOUT for both (around line 739).
- **Acceptance check:** the server log shows `A005 LOGOUT`; stdout `Subje` and exit 63 are unchanged.

### STD-359: HTTP/2 error message text differs from curl 8.23.0

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2, both builds
- **Mock:** hyper-h2 (h2c prior knowledge): `/rst?n=100&code=2` (RST_STREAM INTERNAL_ERROR after 100 bytes), `/rsthead?code=11`, `/settingsbad` (SETTINGS INITIAL_WINDOW_SIZE = 2^31), and two connection WINDOW_UPDATEs that overflow the window.
- **Repro:** `curl-port -sS --http2-prior-knowledge http://127.0.0.1:<p>/rst?n=100&code=2 -o NUL`, and the same for the other paths.
- **Expected (curl 8.23.0 in byo-curl):** `HTTP/2 stream 1 reset by server (error 0x2 INTERNAL_ERROR)`; `nghttp2 shuts down connection with error 3: FLOW_CONTROL_ERROR`; for the SETTINGS case `… error 1: PROTOCOL_ERROR`.
- **Actual:** `HTTP/2 stream 1 was not closed cleanly: INTERNAL_ERROR (err 2)`; `nghttp2 recv error -902: The user callback function failed`. Exit codes match (92 and 16).
- **Likely location:** `HttpTransferMessages.cs`, lines 155–181.
- **Acceptance check:** stderr equals curl 8.23.0's text for each case.

### STD-360: HTTP/2 over TLS: GOAWAY(NO_ERROR, last_stream_id=0) is retried once instead of 5 times

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** HTTP/2 over TLS
- **Mock:** answers each request with GOAWAY (NO_ERROR, last_stream_id 0), then closes without close_notify.
- **Repro:** `curl-port -sSk --http2 https://127.0.0.1:<p>/goaway0`
- **Expected (curl 8.23.0 in byo-curl):** 6 requests reach the server, then `curl: (56) Connection died, tried 5 times before giving up`. Over h2c the port already matches this.
- **Actual:** 2 requests, then `curl: (56) schannel: server closed abruptly (missing close_notify)`.
- **Likely location:** the retry decision in `Http2Session` / connection reuse, which treats the TLS EOF after GOAWAY as fatal instead of as a refused request.
- **Acceptance check:** 6 requests are logged and the message matches.

### STD-361: QUIC connect failures use the wrong exit codes

- **Severity:** Low · **Confidence:** Confirmed (2 runs; Linux too for case a) · **Area:** HTTP/3 connect
- **Repro:** (a) `curl-port -sSk --http3-only https://127.0.0.1:<p>/` where nothing listens on UDP `<p>` (TCP `<p>` serves h2); (b) a mock that answers every QUIC Initial with Version Negotiation listing only `0x1a2a3a4a`, with `--http3-only`.
- **Expected (curl 8.23.0 in byo-curl):** (a) `curl: (7) Failed to connect to 127.0.0.1 port <p> after N ms: Could not connect to server`; (b) `curl: (56) Failed to connect to 127.0.0.1:<p> after N ms: Failure when receiving data from the peer`.
- **Actual:** (a) `curl: (56) QUIC: recvfrom() unexpectedly returned -1 (errno=10054; …)` on Windows (`errno=111` on Linux); (b) `curl: (7) The server supports QUIC versions 0x1a2a3a4a, not version 1.`
- **Likely location:** `Wire/Quic/…/QuicClientConnector.cs` and `QuicConnection.cs` (receive error path).
- **Acceptance check:** (a) exits 7 and (b) exits 56, with curl 8.23.0's messages.

### STD-362: HTTP/2 and HTTP/3 accept flood and oversized inputs that curl refuses

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2 and HTTP/3 · **Flag:** weakens security slightly (flood / resource-exhaustion hardening)
- **Mocks:** (a) h2c sends 2000 PING frames before the response; (b) h2c sends one 100,000-byte response header; (c) HTTP/3 sends one 60,000-byte response header; (d) h2c sends 100,000 CONTINUATION frames.
- **Repro:** `curl-port -sS --http2-prior-knowledge http://127.0.0.1:<p>/<case> -o NUL -w "[%{http_code} %{exitcode}]\n"` for (a), (b), (d); `curl-port -sSk --http3-only https://127.0.0.1:<p>/<case> -o NUL -w …` for (c).
- **Expected (curl 8.23.0 in byo-curl):** (a) `curl: (56) nghttp2 recv error -904: Flooding was detected…`; (b) `curl: (16) nghttp2 shuts down connection with error 9: COMPRESSION_ERROR`; (c) `curl: (56) …ERR_CLOSING`; (d) `curl: (56) …-905: Too many CONTINUATION frames…` with `%{http_code}` 200.
- **Actual:** (a), (b), (c) exit 0 and write the body. (d) is refused, but with `curl: (16) … error 11: ENHANCE_YOUR_CALM` and `%{http_code}` 000.
- **Likely location:** `Http2Session.cs` (PING accounting, header-list size limit), `Http3Session.cs` / QPACK decoder (header-list size limit), `HttpTransferMessages.cs`.
- **Acceptance check:** the four cases exit with curl's codes and messages.

---

## Part B — .NET extended protocols and extension options

Part B is judged against the port's own documentation, ADRs, help text and the protocol specifications, and against how the port treats original protocols. It is never compared with C curl.

### EXT-161: s3, gs, az and abfs/abfss listings loop forever when the server repeats its continuation token; a `-m` timeout then reports 0 bytes

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs per scheme; Linux 1 run for s3 and az) · **Area:** s3, gs, az, abfs, abfss listings · **Flag:** silent wrong operation (the transfer never ends)
- **Setup:** a Python HTTPS mock on `127.0.0.1:27001` with a self-signed certificate for `127.0.0.1`, `*.dfs.core.windows.net` and `storage.googleapis.com`. Every listing request gets a one-entry page with a fresh name and the same continuation token:
  - S3 / GCS (`GET ?list-type=2` or `?prefix=`): `<ListBucketResult><Contents><Key>kN</Key><LastModified>2026-12-01T00:00:00.000Z</LastModified><ETag>"e"</ETag><Size>1</Size><StorageClass>STANDARD</StorageClass></Contents><IsTruncated>true</IsTruncated><NextContinuationToken>same</NextContinuationToken><NextMarker>same</NextMarker></ListBucketResult>`
  - Azure Blob (`?comp=list`): an `EnumerationResults` with one `Blob` (Name, Last-Modified, Etag, Content-Length, Content-Type, BlobType) and `<NextMarker>same</NextMarker>`.
  - Data Lake (`?resource=filesystem`): `{"paths":[{"name":"pN","contentLength":"1"}]}` with header `x-ms-continuation: same`.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:27001 curl-port -sSk -m 10 s3://bkt/loop/ -o l.txt -w "rc=%{exitcode} size_download=%{size_download}\n"`
  - `STORAGE_EMULATOR_HOST=https://127.0.0.1:27001 curl-port -sSk -m 10 gs://bkt/loop/ -o l.txt -w …`
  - `curl-port -sSk -m 10 az://127.0.0.1:27001/acct/ctr/loop/ -o l.txt -w …`
  - `curl-port -sSk -m 10 --connect-to acct.dfs.core.windows.net:443:127.0.0.1:27001 abfss://fs@acct/loop/ -o l.txt -w …`
  - Without `-m`, each command never ends.
- **Expected:** the port already stops on a repeated cursor for mcp (EXT-157 fix, `McpClientFlow.cs`: `MCP server repeated the pagination cursor "…", so the tool listing cannot end`, exit 8). A storage listing whose next token was already used cannot end either, so it should stop with exit 8 naming the token. `%{size_download}` and the timeout message should count the bytes written.
- **Actual:** each scheme loops until `-m`: `curl: (28) Operation timed out after 10005 milliseconds with 0 bytes received`, `rc=28 size_download=0`, while `l.txt` holds 2,077–2,693 lines. Linux s3 and az loop the same way.
- **Likely location:** `Extended/Protocols/S3/…/Client/S3Operations.cs` `ListAsync` (do/while ending around line 79); `GoogleCloudStorage/…/Client/GcsOperations.cs` (around line 57); `AzureStorage/…/Client/AzureBlobOperations.cs` (around line 102); `AzureStorage/…/Client/AzureDataLakeOperations.cs` (around line 47). None keeps the tokens already seen; the timeout path does not report bytes written.
- **Acceptance check:** each repro without `-m` ends within a second with exit 8 and a message naming the repeated token; with `-m 1` against a slow page, `%{size_download}` equals the size of `l.txt`.

### EXT-162: `--otel-endpoint`, `--dpop`, `--content-digest` (and `--client-hints` for loopback hosts) make every s3/gs/az/abfs/abfss/oci transfer fail with exit 4 "does not support -H", although no `-H` was given

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs for all five schemes; Linux 1 run for `--otel-endpoint` on s3, gs and az, and `--dpop` on s3) · **Area:** extension options `--otel-endpoint`, `--dpop`, `--content-digest`, `--client-hints` with the storage extended protocols · **Regression** introduced by the EXT-156 fix · **Flag:** silent wrong operation (one `--otel-endpoint` line in `.curlrc` breaks every storage transfer)
- **Setup:** the HTTPS mock of EXT-161 answering 200 (or an OCI registry mock on 27020); an OTLP sink on `127.0.0.1:27003` answering 200 to `POST /v1/traces`; `dpop.pem` from `openssl ecparam -name prime256v1 -genkey -noout -out dpop.pem`.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:27001 curl-port -sSk --otel-endpoint http://127.0.0.1:27003/v1/traces s3://bkt/k -o out -w "%{exitcode}\n"`
  - The same with `gs://bkt/k` (`STORAGE_EMULATOR_HOST`), `az://127.0.0.1:27001/acct/ctr/k`, `--connect-to acct.dfs.core.windows.net:443:127.0.0.1:27001 abfss://fs@acct/k`, and `oci://127.0.0.1:27020/repo:t`.
  - Repeat each with `--dpop dpop.pem`, with `--content-digest`, and with `--client-hints` (az and oci at 127.0.0.1).
  - Control: the same commands without the option exit 0.
- **Expected:** ADR-1134 says `--otel-endpoint` must never change what curl does, and that a transfer that is not HTTP is left alone: the transfer succeeds (with a span or without a traceparent). `--dpop` should be refused with a message naming `--dpop`, as the OAuth2 hook already does (`--dpop cannot be used with az://: that scheme sends only a Bearer token.`). `--client-hints` and `--content-digest` should not turn a storage transfer into a usage error.
- **Actual:** `curl: (4) s3:// does not support -H; it signs its own request headers and sends no custom ones`, exit 4, and no request is sent (same text per scheme).
- **Likely location:** `Protocols/Abstractions/…/RequestHeaderOptionRefusal.cs` refuses whenever `context.Http.Headers.Count > 0`, and that list includes headers added by transfer hooks through `WithRequestHeaders`: `OpenTelemetryTransferHook.cs` (line 119), `DpopTransferHook.cs` (line 134), and the ClientHints and ContentDigest hooks. Look only at the user's own `-H` list, or have those hooks skip the storage schemes.
- **Acceptance check:** `--otel-endpoint …` on all five schemes exits 0 and the mock logs the GET; `--dpop dpop.pem s3://bkt/k` exits 2 or 4 with a message naming `--dpop`; `--client-hints` and `--content-digest` on az and oci exit 0.

### EXT-163: `--cache-dir` serves a response fetched with a TLS client certificate to requests with no certificate or another certificate

- **Severity:** Medium · **Confidence:** Confirmed (Windows 2 runs with P12; Linux 1 run with PEM) · **Area:** extension option `--cache-dir` · **Flag:** weakens security (the server's mutual-TLS check is bypassed for later requests)
- **Setup:** a CA, and client certificates CN=alice and CN=bob signed by it (Windows: `c_alice.p12`, `c_bob.p12` with empty passwords; Linux: PEM files). A Python HTTPS server on `127.0.0.1:27004` with `CERT_OPTIONAL` trusting that CA; every GET answers 200 with `Cache-Control: max-age=600` and the body `client=<peer CN or none> hit=<server counter>`.
- **Repro (Windows):**
  1. `curl-port -sS --cache-dir cdm --cacert cert.pem --cert-type P12 -E c_alice.p12 https://127.0.0.1:27004/m3`
  2. `curl-port -sS --cache-dir cdm --cacert cert.pem https://127.0.0.1:27004/m3`
  3. `curl-port -sS --cache-dir cdm --cacert cert.pem --cert-type P12 -E c_bob.p12 https://127.0.0.1:27004/m3`
  4. Control without the cache: `curl-port -sS --cacert cert.pem --cert-type P12 -E c_bob.p12 https://127.0.0.1:27004/m3`
- **Expected:** ADR-1541: a response is reused only for a request with the same credentials; a request with no credentials misses and reaches the origin. A client certificate is a credential, so steps 2 and 3 reach the server and print `client=none` and `client=bob`.
- **Actual:** steps 1–3 all print `client=alice hit=6`, exit 0, and the server counter does not move; the control prints `client=bob hit=7`. Linux with `-E c_alice.pem --key c_alice.key` behaves the same.
- **Likely location:** `Extended/Features/HttpCache/…/CacheableRequest.cs`, `CredentialMaterialOf`: it includes `-u`, URL user info, `Authorization`, `--oauth2-bearer`, `--aws-sigv4` and the credential-supplying extension options, but not `--cert`, `--key`, `--cert-type` (nor, probably, `--proxy-cert`). Add the certificate's path and thumbprint.
- **Acceptance check:** steps 2 and 3 print `client=none hit=N+1` and `client=bob hit=N+2`, and repeating step 1 still hits the cache.

### EXT-164: oci ignores `--proto-redir` and `--max-redirs`, and follows a registry redirect from https to plain http

- **Severity:** Medium · **Confidence:** Confirmed (`--proto-redir =https` on a blob, 2 runs; on a tag manifest, 2 runs; `--max-redirs 0`, 1 run) · **Area:** extended protocol oci · **Flag:** weakens security (a tag manifest is fetched unverified over cleartext against an explicit restriction)
- **Setup:** an HTTPS OCI registry mock on `127.0.0.1:27020` and a plain-HTTP server on `127.0.0.1:27022`. `/v2/*` without `Authorization: Bearer REGTOKEN` answers 401 with `WWW-Authenticate: Bearer realm="https://127.0.0.1:27020/token",service="r7",scope="repository:x:pull"`; `/token` answers `{"token":"REGTOKEN"}`. With the token, `/v2/redirmanifest/manifests/t` answers `302 Location: http://127.0.0.1:27022/caught/manifest`, and `/v2/downgrade/blobs/<digest>` answers `307 Location: http://127.0.0.1:27022/caught/blob`. The HTTP server serves the manifest JSON or the blob `blob-content-r7\n`.
- **Repro:**
  - `curl-port -sS --cacert cert.pem --proto-redir =https oci://127.0.0.1:27020/redirmanifest:t -w "rc=%{exitcode}\n"`
  - `curl-port -sS --cacert cert.pem --proto-redir =https "oci://127.0.0.1:27020/downgrade@sha256:06aae732380775ba9db940ff28161f1503256547be692a6c5d298da67189f3cc"`
  - `curl-port -sS --cacert cert.pem --max-redirs 0 "oci://127.0.0.1:27020/downgrade@sha256:06aae732380775ba9db940ff28161f1503256547be692a6c5d298da67189f3cc"`
  - Control: `curl-port -sS --cacert cert.pem --proto-redir =https -L "https://127.0.0.1:27001/r302?to=http://127.0.0.1:27003/x"` prints `curl: (1) Protocol "http" is disabled (in redirect)`, exit 1.
- **Expected:** the oci help says a blob's redirect to storage is followed; nothing says `--proto-redir` and `--max-redirs` are ignored. Consistent with the port's https handling, a redirect to a scheme `--proto-redir` excludes fails with exit 1, and `--max-redirs 0` fails with exit 47.
- **Actual:** all three exit 0; the manifest is fetched from `http://…/caught/manifest` and written out. (The bearer token is correctly not sent on the redirected hop.)
- **Likely location:** `Extended/Protocols/OciRegistry/…/Client/OciPullFlow.cs`, `FollowRedirectsAsync`: a fixed `MaxRedirects = 50`, and any http or https `Location` is accepted without reading the context's redirect protocols or `--max-redirs`.
- **Acceptance check:** the first two repros exit 1 with `Protocol "http" is disabled (in redirect)`, the third exits 47, and the same commands without those options still exit 0.

### EXT-165: `--otel-endpoint` exports signed-URL secrets unredacted in `url.full`

- **Severity:** Medium · **Confidence:** Probable (1 run for https and 1 for az on Windows; the code redacts only user information) · **Area:** extension option `--otel-endpoint` · **Flag:** leaks credentials (presigned-URL signatures and SAS `sig` values, valid as bearer credentials until they expire) to the trace collector
- **Setup:** an HTTPS server on `127.0.0.1:27001` answering 200; an OTLP/HTTP sink on `127.0.0.1:27003` that logs `POST /v1/traces` bodies.
- **Repro:**
  - `curl-port -sSk --otel-endpoint http://127.0.0.1:27003/v1/traces "https://u:pw@127.0.0.1:27001/b/k?X-Amz-Credential=AKIA&X-Amz-Signature=SECRETSIG&sig=AZSIG&X-Goog-Signature=GSIG&Signature=S2&AWSAccessKeyId=AK" -o out`
  - `curl-port -sSk --otel-endpoint http://127.0.0.1:27003/v1/traces "az://127.0.0.1:27001/acct/ctr/b?sv=2020&sig=AZSIG2"` (fails with exit 4 because of EXT-162, but still exports a span)
- **Expected:** the current OpenTelemetry semantic conventions for `url.full` say the values of `AWSAccessKeyId`, `Signature`, `sig`, `X-Goog-Signature` (and `X-Amz-Signature`, `X-Amz-Credential`, `X-Amz-Security-Token`) should be replaced by `REDACTED`, keeping the key. ADR-1134 pins semconv 1.26.0; check whether that version already lists these keys. Either way the port already redacts user information for the same reason, and these values are credentials.
- **Actual:** `url.full = https://REDACTED:REDACTED@127.0.0.1:27001/b/k?X-Amz-Credential=AKIA&X-Amz-Signature=SECRETSIG&sig=AZSIG&X-Goog-Signature=GSIG&Signature=S2&AWSAccessKeyId=AK`; the az span exports `url.full = az://127.0.0.1:27001/acct/ctr/b?sv=2020&sig=AZSIG2`.
- **Likely location:** `Extended/Features/OpenTelemetry/…/Otlp/OtlpHttpClientSpan.cs` (`RedactedUserInfo`): add query-value redaction for the listed keys, and update ADR-1134's semconv version if needed.
- **Acceptance check:** the first repro exports `…?X-Amz-Credential=REDACTED&X-Amz-Signature=REDACTED&sig=REDACTED&X-Goog-Signature=REDACTED&Signature=REDACTED&AWSAccessKeyId=REDACTED`, and the az span `…?sv=2020&sig=REDACTED`.

### EXT-166: when a CONNECT-UDP proxy resets the tunnel, coap and dns exit 2 and print no `-w` output

- **Severity:** Medium · **Confidence:** Confirmed (Windows 3+ runs, Linux) · **Area:** coap and dns through an HTTP proxy (CONNECT-UDP)
- **Setup:** a mock HTTP proxy on `127.0.0.1:28080` that answers the CONNECT-UDP request with `HTTP/1.1 101 Switching Protocols`, `Connection: Upgrade`, `Upgrade: connect-udp`, then closes the TCP connection with a reset (SO_LINGER 0). Same result if it first sends a capsule header claiming more bytes than it sends, then resets. A CoAP or DNS target on `127.0.0.1:28053` (it receives nothing).
- **Repro:**
  - `curl-port -sS -m 15 -x http://127.0.0.1:28080 coap://127.0.0.1:28053/ -w "[%{exitcode}]\n"`
  - `curl-port -sS -m 15 -x http://127.0.0.1:28080 dns://127.0.0.1:28053/ok.example -w "[%{exitcode}]\n"`
- **Expected:** a receive failure, exit 56, with the `-w` output printed: that is what the port does when the proxy closes normally (FIN) after the 101 (`Connection was reset`, exit 56), and what webtransport does on the same reset.
- **Actual:** `curl: (2) Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..`, exit 2 (FAILED_INIT), and no `-w` output.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/CapsuleDatagramChannel.cs`, `ReceiveMoreAsync`: the IOException from the TCP read is not mapped. `Extended/Protocols/Coap/…/Client/CoapExchange.cs` (around lines 205 and 218) catches only `SocketException`; the dns client has the same gap.
- **Acceptance check:** both repros print `curl: (56) …` and `[56]`.

### EXT-167: a CONNECT-UDP proxy's DATAGRAM capsule with a huge length makes the port buffer about 1 GB, then exit 2

- **Severity:** Medium · **Confidence:** Confirmed (Windows coap and dns; Linux coap) · **Area:** coap and dns through an HTTP proxy · **Flag:** a hostile or broken proxy makes the transfer fail with an internal error instead of a protocol error
- **Setup:** a mock proxy that answers 101 (`Upgrade: connect-udp`), then sends capsule type 0x00 (DATAGRAM) with the length varint `c0 00 00 00 7f ff ff ff` (0x7FFFFFFF) and context ID 0, then sends data without end.
- **Repro:** `curl-port -sS -m 60 -x http://127.0.0.1:28080 coap://127.0.0.1:28053/ -w "[%{exitcode}]\n"` (and the same with `dns://127.0.0.1:28053/ok.example`).
- **Expected:** RFC 9298 datagrams carry one UDP payload (at most 65,527 bytes). A capsule whose length exceeds a sane maximum should be refused at once as malformed (exit 56 or 8), `-m` honoured, and `-w` printed.
- **Actual:** the receive buffer keeps doubling up to about 1 GB, then `curl: (2) Non-negative number required. (Parameter 'newSize')`, exit 2, no `-w` output.
- **Likely location:** `CapsuleDatagramChannel.ReceiveMoreAsync`: `Array.Resize(ref _received, _received.Length * 2)` has no cap and overflows; the capsule length is never checked against a limit before buffering.
- **Acceptance check:** the repro exits 56 (or 8) as soon as the header arrives, with `-w` printed.

### EXT-168: coap and coaps to a host name try only the first resolved address and do not fall back to IPv4

- **Severity:** Medium · **Confidence:** Confirmed (Windows: coap 2 runs, coaps 2 runs) · **Area:** coap and coaps, direct connection
- **Setup:** a CoAP server (for example `curlreview/coap:1`, libcoap) listening on IPv4 only, `127.0.0.1:28683` UDP (coaps on 28684). `localhost` resolves to `::1` first.
- **Repro:** `curl-port -sS -v -m 20 coap://localhost:28683/smoke -w "[%{exitcode}]\n"` (and `coaps://localhost:28684/…` with `--cacert`).
- **Expected:** when `::1` is refused (ICMP port unreachable), try the next address (127.0.0.1), as the port's TCP extended protocols do: `mqtt5://localhost:<p>` against an IPv4-only broker exits 0. `coap://127.0.0.1:28683/smoke` and `-4 coap://localhost:28683/smoke` succeed.
- **Actual:** `* Established connection to localhost (::1 port 28683)`, then `curl: (7) Failed to connect to localhost:28683 after 2 ms: Could not connect to server`, exit 7. The same for coaps.
- **Likely location:** the CoAP datagram channel opener, `CoapProtocolHandler` / `ConnectFailure` (`transport.ConnectToServer()`): it binds to one resolved endpoint and returns exit 7 without walking the address list.
- **Acceptance check:** with the IPv4-only server, the repro exits 0 and prints the resource, for coap and coaps.

### EXT-169: the plugin protocol silently ignores `-x`, `ALL_PROXY` and `-u`

- **Severity:** Medium · **Confidence:** Confirmed (2 runs) · **Area:** plugin protocol (`curl-proto-<scheme>` helpers) · **Flag:** weakens security (a selected proxy is bypassed silently)
- **Setup:** a helper `curl-proto-demo.cmd` on `PATH` that prints its arguments and environment and exits 0.
- **Repro:**
  - `curl-port -sS -x http://127.0.0.1:28082 demo://host/x -o NUL -w "[%{exitcode}]\n"`
  - `ALL_PROXY=socks5://127.0.0.1:28082 curl-port -sS demo://host/x`
  - `curl-port -sS -u U:PW demo://host/x`
- **Expected:** ADR-1546 says no extended protocol connects directly when a proxy is selected. Either hand the proxy (and `-u`) to the helper (for example in documented environment variables), or refuse with a clear error (exit 4 or 97) when a proxy or credentials are given.
- **Actual:** the helper runs and the command exits 0; neither the proxy nor `-u U:PW` reaches the helper, and nothing is printed about it.
- **Likely location:** `Extended/Protocols/Plugin/…/SystemHelperProcessStarter.cs`.
- **Acceptance check:** each repro either refuses with a message naming the ignored option, or the helper's environment shows the proxy URL and credentials as documented.

### EXT-170: s3/gs/az/oci silently ignore `-z`, `-b`, `-A`, `-e`, and on s3/oci also `--oauth2-bearer`, while `-H`, `-d` and the OAuth2 flows are refused

- **Severity:** Low · **Confidence:** Confirmed (2 runs for `-z` and `--oauth2-bearer` on s3; 1 run for the others) · **Area:** s3, gs, az, oci · **Flag:** silent wrong operation (`-z` downloads unconditionally)
- **Setup:** an HTTPS request logger on `127.0.0.1:27001` answering 200; for oci, the registry mock of EXT-164.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:27001 curl-port -sSk -z "1 Jan 2030" s3://bkt/zz2 -o out -w "%{exitcode}\n"`
  - `AWS_ENDPOINT_URL=https://127.0.0.1:27001 curl-port -sSk --oauth2-bearer TOK2 s3://bkt/bb2 -o out`
  - `curl-port -sS --cacert cert.pem --oauth2-bearer TOK oci://127.0.0.1:27020/repo:t`
  - `-b a=b`, `-A ua/1`, `-e http://ref/` on s3
  - Control: `curl-port -sSk -z "1 Jan 2030" https://127.0.0.1:27001/zz3` sends `If-Modified-Since: Tue, 01 Jan 2030 00:00:00 GMT`.
- **Expected:** consistent with EXT-156 (`-H` refused with exit 4) and EXT-155 (OAuth2 flows refused with exit 2 on s3/oci), each option is honoured or refused with a message naming it.
- **Actual:** exit 0; the logged request carries no `If-Modified-Since`, cookie, user agent, referer or `Authorization`, and the whole object is downloaded.
- **Likely location:** `S3RequestMethod.RefusalOf` and the equivalent `…RequestMethod.cs` in GoogleCloudStorage, AzureStorage and OciRegistry, which do not cover time conditions, cookies, user agent, referer or the bearer token.
- **Acceptance check:** each repro exits 4 (2 for `--oauth2-bearer`) with a message naming the option, or the value reaches the server.

### EXT-171: `--otel-endpoint` accepts a malformed or non-HTTP URL silently

- **Severity:** Low · **Confidence:** Confirmed (`notaurl` 2 runs, `ftp://x/` 1 run) · **Area:** extension option `--otel-endpoint`
- **Repro:** `curl-port -sS --otel-endpoint notaurl http://127.0.0.1:27003/ot -o out -w "%{exitcode}\n"`; the same with `--otel-endpoint ftp://x/`.
- **Expected:** the endpoint must be an OTLP/HTTP URL (ADR-1134). Other extension options refuse bad values before the transfer with exit 2: `--cache-dir` (ADR-1304), `--privacy-pass` (`needs the issuer's absolute request URL or origin`), `--oauth2-client-credentials` (`needs an http or https URL, not "ftp://x/token"`).
- **Actual:** exit 0, nothing on stderr, and no span is exported: tracing is silently off.
- **Likely location:** `Extended/Features/OpenTelemetry/…/OpenTelemetryTransferHook.cs` (around line 92) and `OtlpHttpExporter.cs` (around line 23) check the scheme only at export time and only log a warning to the diagnostic log.
- **Acceptance check:** both repros exit 2 with `--otel-endpoint needs an http or https URL, not "notaurl"` (or similar) before any transfer.

### EXT-172: a CONNECT-UDP reply that does not upgrade to connect-udp is accepted and datagrams are sent

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** coap, dns and webtransport through an HTTP proxy
- **Setup:** a mock proxy that answers the CONNECT-UDP request with one of: `HTTP/1.1 200 OK`; a bare `HTTP/1.1 101` with no `Upgrade` or `Connection` header; `101` with `Upgrade: websocket`.
- **Repro:** `curl-port -sS -m 15 -x http://127.0.0.1:28080 coap://127.0.0.1:28053/ -w "[%{exitcode}]\n"` for each reply (also with dns and webtransport).
- **Expected:** RFC 9298 §3.3: the client must treat the attempt as failed unless the response is 101 with `Connection: Upgrade` and `Upgrade: connect-udp`. ADR-1546 describes this HTTP/1.1 upgrade. Result: exit 7, `CONNECT-UDP tunnel failed`, and no datagram reaches the target.
- **Actual:** `-v` logs `CONNECT-UDP tunnel established`; datagrams are sent; exit 0. A code comment justifies this with curl 8.22.0's TCP CONNECT behaviour (BL-942), which does not apply to CONNECT-UDP.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnelReply.cs` (`OpensUdpTunnel => OpensTunnel || (FailureMessage is null && StatusCode == 101)`) and `TcpConnector.UdpTunnel.cs`, `RequestUdpTunnelAsync`.
- **Acceptance check:** all three replies give exit 7 and the target receives no datagram.

### EXT-173: an unknown capsule type or an unknown Context ID aborts a CONNECT-UDP transfer instead of being dropped

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux) · **Area:** coap and dns through an HTTP proxy
- **Setup:** after the 101, the mock proxy sends either a capsule of type 0x2a, or a DATAGRAM capsule with context ID 1; then it sends the real answer as a DATAGRAM with context ID 0.
- **Repro:** `curl-port -sS -m 15 -x http://127.0.0.1:28080 coap://127.0.0.1:28053/ -w "[%{exitcode}]\n"` (and the same with dns).
- **Expected:** RFC 9297 §3.2: unknown capsule types must be silently dropped. RFC 9298 §4: datagrams with an unknown Context ID are dropped. The real answer is delivered and the exit code is 0.
- **Actual:** coap `curl: (56) CoAP receive failed: An established connection was aborted…`; dns `curl: (56) Recv failure: Connection was aborted`.
- **Likely location:** `CapsuleDatagramChannel`, `DecodeHeader` / `DecodeContextIdAndLength`: any type or context other than 0 is treated as malformed (ADR-0726).
- **Acceptance check:** both cases print the real answer and exit 0.

### EXT-174: `--proxy-digest` and `--proxy-anyauth` are ignored for CONNECT-UDP

- **Severity:** Low · **Confidence:** Probable (behaviour confirmed; not compared with the TCP CONNECT path in the same run) · **Area:** coap and dns through an HTTP proxy
- **Setup:** a mock proxy that answers every CONNECT-UDP request without valid credentials with `407` and `Proxy-Authenticate: Digest realm="r", nonce="n", qop="auth"`.
- **Repro:** `curl-port -sS -m 15 --proxy-anyauth -U u:p -x http://127.0.0.1:28080 coap://127.0.0.1:28053/ -w "[%{exitcode}]\n"` (and with `--proxy-digest`).
- **Expected:** authentication negotiation as for TCP CONNECT through the same proxy: a second request with `Proxy-Authorization: Digest …`. If only pre-emptive Basic is supported, ADR-1546 should say so and the port should refuse or warn when another scheme is asked for.
- **Actual:** one request, then exit 7 on the 407.
- **Likely location:** `TcpConnector.UdpTunnel.cs`, `HttpProxyTunnel.BuildConnectUdpRequest`.
- **Acceptance check:** against a Digest proxy the second request carries `Proxy-Authorization: Digest` and the transfer exits 0.

### EXT-175: a plugin transfer stopped by `-m` reports 0 bytes after writing gigabytes

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** plugin protocol
- **Setup:** a helper `curl-proto-demo` on `PATH` that writes `x` to standard output without end.
- **Repro:** `curl-port -sS -m 5 demo://host/x -o out.bin -w "[%{exitcode}] size_download=%{size_download}\n"`
- **Expected:** exit 28 with a byte count matching what was written, as for every other protocol.
- **Actual:** `curl: (28) Operation timed out after 5006 milliseconds with 0 bytes received` and `size_download=0`, while `out.bin` held 197,121 bytes in one run and about 8.9 GB and 10.9 GB in two others.
- **Likely location:** the plugin handler's progress reporting in `Extended/Protocols/Plugin/…` (no progress call per chunk copied from the helper).
- **Acceptance check:** the byte count in the message and `%{size_download}` equal the size of `out.bin`.

### EXT-176: `--ws-repl` treats a frame cut off by the connection end as a normal end (exit 0)

- **Severity:** Low · **Confidence:** Confirmed (Windows) · **Area:** extension option `--ws-repl`
- **Setup:** the WebSocket mock of STD-336 (`/trunc` sends a binary frame header for 1000 bytes, then 100 bytes, waits, and closes TCP without a close frame).
- **Repro:** `(sleep 2) | curl-port -sS --ws-repl "ws://127.0.0.1:<p>/trunc?hold=1" -o NUL -w "rc=%{exitcode}\n"` (Windows: any command that keeps stdin open for 2 s).
- **Expected:** ADR-1037: a frame the shared decoder rejects ends the session with its `[WS]` message; RFC 6455 treats an incomplete frame at connection end as a failed connection. So exit 56 with `WebSocket protocol violation: [WS] …`, consistent with how `ws://` should behave once STD-336 is fixed.
- **Actual:** `rc=0`.
- **Likely location:** `Extended/Features/WebSocketRepl/…/Session/WebSocketReplSession.cs` (end of stream with a partial frame pending).
- **Acceptance check:** the repro exits 56 with a `[WS]` message.
