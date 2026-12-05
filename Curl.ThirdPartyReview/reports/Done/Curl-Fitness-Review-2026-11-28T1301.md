# Curl Fitness Review — 2026-11-28T1301

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-28 13:01 (local; testing ran 08:55–12:55) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `e3ec942795032f2aa6bf4e361791921e0cc769e4` ("Merge pull request #447 from StewartScottRogers/factory/merge-20261127-214850"), 405 commits after the previous review's `23b62c2` (86 fix/feat commits) |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `e3ec942`). |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2, no Digest SHA-256 (SSPI), SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL, nghttp2, OpenLDAP, libssh2, GSSAPI). Used for the Linux build, HTTP/2, SMB, Digest SHA-256 and Kerberos. Where 8.18 and 8.22 differ, the port was judged against 8.22. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS trust and CRLs, DoH, LDAP, HTTP/1.1 and state files, HTTP auth and proxies, FTP/FTPS, SFTP/SCP, SMB, TFTP, mail, and Part B reruns. |
| Test servers | Pinned, smoke-tested real servers from the review workspace's `TestServers.md` (Dovecot 2.3/2.4 + Keycloak, Samba 4.23, vsftpd, SFTPGo, squid, gost, HAProxy, go-httpbin, Toxiproxy, apache-gssapi + MIT KDC, Unbound, dnsdist, dnsproxy, Kafka, Redpanda, ejabberd, EMQX, podinfo, Envoy, Hasura, Prism, OTel collector, Autobahn, tusd, SeaweedFS, Keycloak, and others) alongside Python mocks. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 4 | 3 | 7 | 14 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 3 | 1 | 4 |

About 4,000 differential and spec cases were run by 8 parallel reviewers on a heavily loaded host. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all four High findings (STD-232, STD-233, STD-234, STD-235).

Numbering: new findings continue from the previous report (STD-232 onward, EXT-130 onward). Still-open and partly fixed findings keep their old IDs.

### Release readiness verdict

**Not ready for a public release yet — but every previous blocker is fixed.** Of the 29 findings in the previous report, **27 are fully fixed**, 1 is partly fixed (EXT-097, whose remainder is the port's own Backlog task BL-6094) and 1 is still open (STD-201). All six previous blockers are fixed, as are two of the three previous "before drop-in" items.
The new Highs sit, as in every earlier round, right next to the last fixes: two in the Linux CRL code next to the STD-219 fix (`--crlfile` not applied to an HTTPS proxy; CRLs in a hashed `--capath` ignored), and two in the Windows intermediate-anchor code next to the STD-215/STD-218 fixes (a delegated OCSP responder without `id-pkix-ocsp-nocheck`; registeredID name constraints). With `--cacert` naming a self-signed root on Windows, or with `--cacert`/`--proxy-crlfile` given explicitly on Linux, the port already matches curl.
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-232 | High | Linux: `--crlfile` is not applied to an HTTPS proxy when `--proxy-crlfile` is absent, so a revoked proxy certificate is accepted |
| STD-233 | High | Linux: CRLs in a hashed `--capath` / `SSL_CERT_DIR` directory are ignored when `--crlfile` turns CRL checking on, so a revoked intermediate CA is accepted |
| STD-234 | High | Windows, intermediate anchor: a delegated OCSP responder without `id-pkix-ocsp-nocheck` is trusted without any revocation check of the responder |
| STD-235 | High | Windows, intermediate anchor: registeredID name constraints are ignored |
| EXT-130 | Medium | az/abfs/abfss uploads rewrite an all-digit account name to a dotted quad and send the bearer token to that host |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-201 | Windows TELNET: a reset after server data was written still ends with exit 0 and loses the server's last line (still open) |
| STD-236 | A transfer that fails at setup (`-F`/`-T` missing file) rewrites the `-c` cookie jar and wipes the cookies already in it |
| EXT-131 | `--resumable-upload -L` does not follow a 307: nothing is uploaded and the exit code is 0 |

**Previous blockers (report 2026-11-26T0704), status now:** all FIXED — STD-161, STD-215, STD-216, STD-217, STD-218, EXT-116.
**Previous "before drop-in" items:** STD-220 FIXED, EXT-128 FIXED, STD-201 still open.

**Strengths:**
- Windows TLS (~440 cases): every previous finding fixed with its proxy and best-effort variants; 22 otherName constraint cases (SRV-ID, SmtpUTF8Mailbox, UPN), 16 two-intermediate constraint chains and ~40 OCSP neighbour cases match Schannel.
- Linux TLS, DoH and LDAP (~400): the 97-case trust regression and the OpenSSL `TRUSTED CERTIFICATE` handling are identical to OpenSSL curl; DoH now works against HTTP/2-only servers and inherits `--crlfile`/`--capath` exactly as curl does; 118 LDAP cases send no password on the wire.
- HTTP auth and proxies (~330): no credential leaks across 19 redirect-and-proxy combinations on both platforms; Digest, NTLM, Kerberos and every proxy type match curl.
- HTTP/CLI (~1,480): every regression sweep matches (549 + 551 + 78 cases, 64/64 against real servers), and ~25 corrupted content-coding variants match.
- File transfer (~230): Linux FTPS against vsftpd's session-reuse default now works; SMB1, SFTP/SCP (including two-round keyboard-interactive) and TFTP match.
- Mail (~260): DIGEST-MD5 against Dovecot fixed with 14 challenge variants; OAuth against Dovecot 2.4 + Keycloak matches curl.
- Part B (~260): DPoP proofs are per request; resumable uploads byte-exact against real tusd (tus and IETF draft, including resume); new coverage of GraphQL (Hasura, incl. `graphql-transport-ws`), OpenAPI (Prism), OpenTelemetry, MCP, SignalR, CoAP, Connect-RPC and Redpanda all behaves as documented.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for the areas in the run header. macOS and arm64 were not tested.
- Windows revocation cases where OCSP and a CRL disagree are not compared (Schannel's revocation cache is not cleared by `certutil -urlcache delete`).
- Not tested: Stalwart mail (never became healthy), smbs, DNS over QUIC, HTTP/3, Windows `--negotiate` with Kerberos (non-domain PC), WebTransport interop (the test server speaks an older draft), coaps PSK/DTLS, and the EXT-122 range matrix rerun.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Previous findings, status (report 2026-11-26T0704)

- **FIXED (27):** STD-111, STD-161, STD-183, STD-200, STD-208, STD-215, STD-216, STD-217, STD-218, STD-219, STD-220, STD-221, STD-222, STD-223, STD-224, STD-225, STD-226, STD-227, STD-228, STD-229, STD-230, STD-231, EXT-111, EXT-116, EXT-120, EXT-128, EXT-129.
- **PARTLY FIXED:** EXT-097 (TLS-timeout part fixed; the receive-timing part is the port's Backlog task BL-6094).
- **STILL OPEN:** STD-201.
- Earlier fixes rechecked as still fixed: STD-168, STD-173, STD-179, STD-180, STD-182, STD-184, STD-185, STD-187, STD-191, STD-199, STD-202, STD-211, EXT-108, EXT-109, EXT-114, EXT-115, EXT-117 (GET path), EXT-118, EXT-119, EXT-121, EXT-123, EXT-124, EXT-125, EXT-126, EXT-127.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

## Part A — Original C curl protocols

### Shared test PKI for the Linux CRL findings (STD-232, STD-233)

A self-signed `root.pem` signs `int1.pem`, which signs `leaf1` (SAN `localhost`, `127.0.0.1`). TLS servers in WSL send leaf1 + int1 and answer `hello`: port 22101 as an origin and 22121 used as an HTTPS proxy. CRL files: `allcrl.pem` (an int1 CRL revoking leaf1 plus an empty root CRL), `allcrl_empty.pem` (empty root and int1 CRLs), `int1_empty.crl`, `root.crl.pem`, and `rootrevint.crl.pem` (a root CRL revoking int1). The reviewer's scripts are `start.sh`, `lib.sh`, `r6.sh`, `r7.sh` and `n6/gen.sh`. All commands run in WSL with the Linux build; the reference is REF2 (OpenSSL curl 8.18).

### STD-232: Linux: `--crlfile` is not applied to an HTTPS proxy when `--proxy-crlfile` is absent, so a revoked proxy certificate is accepted

- **Severity:** High (revocation bypass on the proxy connection) · **Confidence:** Confirmed (2 runs, 4 forms; re-verified by the orchestrator) · **Area:** HTTPS-proxy TLS, CRL, Linux build. Next to the STD-219 fix.
- **Repro (WSL):**
  - `curl -sS --proxy-cacert root.pem --crlfile allcrl.pem -x https://localhost:22121 http://example.invalid/`
  - the same with `--proxy-capath <directory holding the hashed root.pem>` instead of `--proxy-cacert`
  - `curl -sS --proxy-cacert root.pem --crlfile int1_empty.crl -x https://localhost:22121 http://example.invalid/`
- **Expected (REF2 8.18):** `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)`, exit 60; with `int1_empty.crl`, `unable to get certificate CRL (3)`, exit 60. The curl tool sets `CURLOPT_PROXY_CRLFILE` from `--crlfile` when `--proxy-crlfile` is not given.
- **Actual (.NET Linux):** `hello`, exit 0, empty stderr. With `--proxy-crlfile` given explicitly the port matches REF2. (On Windows, Schannel REF reports "revocation status is unknown" for these cases and the Windows port matches.)
- **Likely location:** `Curl.Console/EasyOptionsFromCommandLine.cs`, `ProxyTlsOf`: `RevocationListFile = options.ProxyCertificateRevocationListFile` needs `?? options.CertificateRevocationListFile`, as `CertificateAuthorityPath` already falls back. The `--libcurl` output may need the same change.
- **Acceptance check:** the first repro prints `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)` and exits 60.

### STD-233: Linux: CRLs in a hashed `--capath` / `SSL_CERT_DIR` directory are ignored when `--crlfile` turns CRL checking on, so a revoked intermediate CA is accepted

- **Severity:** High (a revoked intermediate CA is accepted) · **Confidence:** Confirmed (2 runs; `--capath`, `SSL_CERT_DIR`, `--cacert`+`--capath`, `--proxy-capath`; re-verified by the orchestrator) · **Area:** HTTPS CRL checks, Linux build. Next to the STD-219 fix.
- **Setup (WSL):** `mkdir /tmp/cpx && cp root.pem rootrevint.crl.pem /tmp/cpx/ && openssl rehash /tmp/cpx` (gives `<hash>.0` and `<hash>.r0`).
- **Repro (WSL):**
  - `curl -sS -w '%{ssl_verify_result}\n' --capath /tmp/cpx --crlfile allcrl_empty.pem https://localhost:22101/`
  - `curl -sS -w '%{ssl_verify_result}\n' --capath /tmp/cpx --crlfile int1_empty.crl https://localhost:22101/`
  - `SSL_CERT_DIR=/tmp/cpx curl -sS -w '%{ssl_verify_result}\n' --crlfile int1_empty.crl https://localhost:22101/`
  - Leaf case: a capath holding only the hashed `int1.crl.pem` (which revokes leaf1): `curl -sS --cacert root.pem --capath <dir> --crlfile root.crl.pem https://localhost:22101/`
- **Expected (REF2 8.18):** every case `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)`, verify result 23, exit 60 — OpenSSL's hash-directory lookup supplies the capath CRLs once CRL checking is on.
- **Actual (.NET Linux):** the first repro prints `hello`, verify result 0, exit 0 (also with `--cacert int1.pem --capath`, and through `--proxy-capath … --proxy-crlfile allcrl_empty.pem`); the others exit 60 with `unable to get certificate CRL (3)` — refused, but for the wrong reason.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` (around line 231) loads only `CertificateRevocationListFile.Load(options.CertificateRevocationListFile)` and passes that to `RevocationListVerdict` / `FirstRefusal`. Also load the `<hash>.rN` files of the `--capath` / `SSL_CERT_DIR` directories, as OpenSSL's `X509_LOOKUP_hash_dir` does.
- **Acceptance check:** the first repro prints `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)` and exits 60.

### Shared test PKI for the Windows TLS findings (STD-234, STD-235, STD-244)

A self-signed `root.pem` signs every intermediate: `intOC3.pem` (OCSP tests) and name-constraint CAs `ncExclRid.pem` (critical nameConstraints, excluded registeredID `1.2.3.4`) and `ncPermRid.pem` (permitted registeredID `1.2.3.4`). An HTTP server on `127.0.0.1:21383` serves CRLs and answers OCSP; each leaf has SAN `DNS:localhost, IP:127.0.0.1, IP:::1` unless stated and is served by its own TLS server answering `hello <leaf>`. **With `--cacert root.pem` (the Windows chain engine) the port matches curl in every case.** Before each run, delete every cached `127.0.0.1:2138x` URL (`certutil -urlcache <url> delete`): Windows shares fetched CRL and OCSP responses across processes. The reviewer's generator is `gen6.py`, the server `servers3.py` (`PREFIX=z_ HTTPPORT=21383`) and the comparison script `cmp.sh`.

### STD-234: Windows: a delegated OCSP responder without `id-pkix-ocsp-nocheck` is trusted without any revocation check of the responder

- **Severity:** High · **Confidence:** Confirmed (direct 2 runs and the proxy form; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy OCSP, Windows build, intermediate anchor. Next to the STD-215 fix.
- **Certificates:** delegated responders issued by `intOC3`, EKU `id-kp-OCSPSigning`, **no OCSPNoCheck**: `r6_rev_check` (CDP `http://127.0.0.1:21383/z/oc3resp.crl`, an intOC3 CRL that lists it), `r6_clean_check` (same CDP, not listed), `r6_nocdp_check` (no CDP). Leaves `z_rrevchk_good` and `z_rcleanchk_good`: no CDP; AIA OCSP `http://127.0.0.1:21383/ocsp/<leaf>`, answering "good", signed by `r6_rev_check` / `r6_clean_check` (responder certificate included). Controls: `z_rrevnc_good` (responder has OCSPNoCheck), `z_rnocdpchk_good`.
- **Repro:**
  - `curl -sS --cacert intOC3.pem https://localhost:<port of z_rrevchk_good>/`
  - `curl -sS --cacert intOC3.pem https://localhost:<port of z_rcleanchk_good>/`
  - `curl -sS -x https://localhost:<port of z_rrevchk_good> --proxy-cacert intOC3.pem http://target.invalid/`
- **Expected (REF 8.22.0 Schannel):** exit 60, `curl: (60) schannel: the revocation status is unknown`, for all three. The controls exit 0. With `--ssl-revoke-best-effort`, the "revoked" twins of these leaves exit 0.
- **Actual (.NET):** `hello z_rrevchk_good` / `hello z_rcleanchk_good`, exit 0, also through the proxy — an answer signed by a responder that its own CA has revoked is accepted. The "revoked" twins exit 60 "revoked" even with best-effort, where REF exits 0.
- **Likely location:** `Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, `IsAuthorised` / `IsDelegatedBy` (~lines 178–189): they check EKU, issuer, signature and validity, but not OCSPNoCheck (`1.3.6.1.5.5.7.48.1.5`) or the responder's own revocation status. Without OCSPNoCheck, check the responder certificate (or treat its answers as unverifiable, as Schannel does).
- **Acceptance check:** the `z_rrevchk_good` command exits 60 "the revocation status is unknown" (or "revoked"); `z_rrevnc_good` and `z_rnocdpchk_good` still exit 0.

### STD-235: Windows: registeredID name constraints are ignored below an intermediate anchor

- **Severity:** High · **Confidence:** Confirmed (2 runs each, plus the root-anchor control; re-verified by the orchestrator) · **Area:** HTTPS name constraints, Windows build, intermediate anchor. Next to the STD-218 fix.
- **Certificates:** leaves with SAN `DNS:localhost, IP:127.0.0.1, IP:::1` plus one registeredID: under `ncExclRid.pem` — `z_rid_bad` (RID `1.2.3.4`), `z_rid_ok` (`1.2.3.5`), `z_rid_child` (`1.2.3.4.1`); under `ncPermRid.pem` — `z_ridp_bad` (`1.2.3.5`), `z_ridp_ok` (`1.2.3.4`), `z_ridp_none` (no RID).
- **Repro:**
  - `curl -sS --cacert ncExclRid.pem --ssl-no-revoke https://localhost:<port of z_rid_bad>/`
  - `curl -sS --cacert ncPermRid.pem --ssl-no-revoke https://localhost:<port of z_ridp_bad>/`
- **Expected (REF):** exit 60 `curl: (60) schannel: error 0x00001000` (CERT_TRUST_HAS_NOT_SUPPORTED_NAME_CONSTRAINT) for every RID-bearing leaf; `z_ridp_none` exits 0.
- **Actual (.NET):** `hello z_rid_bad` / `hello z_ridp_bad`, exit 0 (and the same for `z_rid_ok`, `z_rid_child`, `z_ridp_ok`). A leaf carrying an excluded registeredID is accepted.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`: `ConstrainedNameTags` / `SchannelAlternativeNameTags` (~lines 56–76) have no registeredID `[8]` tag, so both the subtree and the SAN entry are skipped. Return `UnsupportedNameSyntax` (0x1000) as CryptoAPI does.
- **Acceptance check:** both repro commands exit 60 with `schannel: error 0x00001000`; `z_ridp_none` exits 0.

### STD-201: Windows TELNET: a reset after server data was written still ends with exit 0 and loses the server's last line (STILL OPEN)

- **Severity:** Medium (silent truncation with a success exit code) · **Confidence:** Confirmed (port `0/7` in 7 of 40 runs this round; REF never, in 40) · **Area:** TELNET, Windows build.
- **What changed:** the last fix (commit `0bb630ea9`, BL-6012) covers only an upload that has had no answer yet.
- **Mock server:** on `127.0.0.1:26120`: sends `IAC DO TTYPE`, `DO NEW-ENVIRON`, `DO NAWS`, `DO XDISPLOC`, waits 0.3 s, sends the `SB … SEND` requests and `login: `, then reads; on `quit` it sends `\r\nbye N\r\n\xff\xffff\r\n` and closes while client data is still unread, so the close becomes a reset. `tq.txt` contains `hello quit`.
- **Repro:** `for i in $(seq 1 20); do curl -s -m 6 -t TTYPE=vt100 -t XDISPLOC=host:0 -t NEW_ENV=USER,bob -T tq.txt telnet://127.0.0.1:26120 -o t.bin -w '%{exitcode}/%{size_download} '; done`
- **Expected (REF 8.22.0):** only `0/22`, `56/7` or `55/0`; when the reset destroys the `bye` line after `login: ` was written, curl exits 56.
- **Actual (.NET):** `0/22`, `56/0` and also `0/7` — exit 0 with only `login: ` written; the `bye …` line is missing.
- **Likely location:** `Curl.Original.Protocol.Telnet.UnitLibrary/TelnetOutbox.cs`, `FailedReadIsReceiveError` (`!runsOnWindows || writeFailed || (writeTried && bytesWritten == 0) || (uploadSent && sentSinceDataWritten)`): `NoteDataWritten` clears `sentSinceDataWritten` once `login: ` is written after the upload was sent, so a later Windows reset becomes success through `TelnetProtocolHandler.FailedReadResult`. curl 8.22 returns 56 for a reset while the session is active.
- **Acceptance check:** the 20-run loop never prints `0/7`; every run is `0/22` or exits non-zero.

### STD-236: a transfer that fails at setup (`-F`/`-T` missing file) rewrites the `-c` cookie jar and wipes the cookies already in it

- **Severity:** Medium (data loss) · **Confidence:** Confirmed (Windows `-F`, `-T`, `-Z`; Linux `-F`) · **Area:** HTTP cookies / command line, both platforms.
- **Mock server:** any HTTP server, e.g. `127.0.0.1:24000` with `/hello`.
- **Repro** (in an empty directory):
  - `printf '# Netscape HTTP Cookie File\n\n127.0.0.1\tFALSE\t/\tFALSE\t0\tkeep\tme\n' > jar.txt`
  - `curl -sS -c jar.txt -F f=@nofile.txt http://127.0.0.1:24000/hello; cat jar.txt` (also with `-T nofile.txt`, and with `-Z`)
- **Expected (REF 8.22 and REF2 8.18):** `curl: (26) Failed to open/read local data from file/application`, exit 26; `jar.txt` is unchanged and still holds the `keep me` cookie. With no existing jar, no file is created.
- **Actual (.NET):** the same stderr and exit 26, but `jar.txt` is rewritten to only the three header lines — the `keep` cookie is gone. With no jar, a 135-byte `jar.txt` is created. The same cause makes `--hsts hs.txt` and `--alt-svc as.txt` appear (113 and 119 bytes) where curl creates neither.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, `ReportAsync`, calls `transferPerformer.WriteCookieJarAltSvcAndHstsFilesAsync` (~line 2924) even when the transfer failed before its setup finished; curl never set `CURLOPT_COOKIEJAR`, HSTS or alt-svc in that case.
- **Acceptance check:** after the repro, `grep -c keep jar.txt` prints `1`; in an empty directory, `curl -sS -c j2.txt -F f=@nofile.txt http://127.0.0.1:24000/hello; ls j2.txt` reports "No such file".

### STD-237: an FTPS ranged download (`-r`) from vsftpd hangs until timeout, exit 28 instead of 0

- **Severity:** Medium (an important feature does not finish) · **Confidence:** Confirmed (Windows 2 runs, Linux 2; TLS 1.3 and `--tls-max 1.2`) · **Area:** explicit FTPS, both platforms.
- **Server:** `docker run -d --name vsftpds -p 127.0.0.1:25221:21 -p 127.0.0.1:25230-25239:25230-25239 -e PASV_MIN=25230 -e PASV_MAX=25239 -e FTPS=required curlreview/vsftpd:1` (the review workspace's vsftpd build; user `test`/`test`, file `hello.txt`).
- **Repro:** `curl -sS -m 20 -k --ssl-reqd -u test:test -r 0-4 -w "[%{response_code}|%{size_download}]\n" ftp://127.0.0.1:25221/hello.txt` (Linux: the same with `-r 2-5 --tls-max 1.2`).
- **Expected (REF 8.22 and REF2 8.18):** `hello[226|5]`, exit 0. curl closes the TLS data connection when it sends ABOR, and vsftpd replies `226 Transfer complete.`
- **Actual (.NET):** `hello`, then `curl: (28) Operation timed out after 20009 milliseconds with 5 out of 5 bytes received`, `[150|5]`, exit 28. `-v` shows `> ABOR` sent while the TLS data connection stays open; vsftpd logs the 226 only after curl gives up, then `225 No transfer to ABOR`. Plain FTP `-r` on the same server, SFTPGo FTPS `-r`, and FTPS `--max-filesize` all work.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `AbortRangeAsync` (~line 2906): it sends ABOR without first closing the TLS data stream.
- **Acceptance check:** the Windows repro prints `hello[226|5]` and exits 0 in under 2 seconds; the Linux variant prints `curl[226|4]` and exits 0.

### STD-238: a TLS handshake that times out or fails inside an HTTP-proxy CONNECT tunnel misreports `%{http_code}`, `%{http_connect}` and `%{num_connects}`

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs for https/wss, 1 for the others; Linux 1) · **Area:** write-out over a CONNECT tunnel, https, wss, imaps, ftps, pop3s, smtps, ldaps, mqtts. Both platforms. Next to the STD-231 fix.
- **Mock servers:** a no-auth HTTP proxy on `127.0.0.1:23010` that forwards CONNECT; a listener on `127.0.0.1:23990` that accepts TCP and never answers; a listener on `127.0.0.1:23992` that reads 10 bytes, sends garbage and closes.
- **Repro:**
  - `curl -s -m 2 -o /dev/null -w "[%{exitcode} hc=%{http_code} cn=%{http_connect} nc=%{num_connects}]\n" -x http://127.0.0.1:23010 https://127.0.0.1:23990/`
  - the same with `-p` and `imaps://127.0.0.1:23990/` (also `wss`, `ftps`, `pop3s`, `smtps`, `ldaps`, `mqtts`)
  - TLS failure: `-m 3 … -x http://127.0.0.1:23010 https://127.0.0.1:23992/`
- **Expected (REF 8.22 and REF2 8.18):** timeouts `[28 hc=000 cn=200 nc=1]` for every protocol; TLS failures `[35 hc=000 cn=200 nc=1]`.
- **Actual (.NET):** `-m` timeout https `[28 hc=200 cn=000 nc=1]`; other protocols `[28 hc=200 cn=000 nc=0]`; TLS failure https `[35 hc=000 cn=000 nc=1]`, imaps `[35 hc=000 cn=000 nc=0]`; `--connect-timeout` https `[28 hc=000 cn=000 nc=1]`. Exit codes and stderr match.
- **Likely location:** the CONNECT status is lost or misfiled when the TLS step after the tunnel fails: `Curl.Networking.UnitLibrary/TcpConnector.HttpProxyTunnel.cs` (~line 221), `TcpConnector.ProxyConnect.cs:33`, `Curl.Engine.UnitLibrary/ConnectionEndPointRecorder.ProxyConnect.cs`; for https `HttpProtocolHandler.Connecting.cs` `FailedConnectReport`; the IMAP/FTP/WS/LDAP/MQTT/POP3/SMTP handlers read `ProxyConnectResponseCode` themselves and do not count the connection.
- **Acceptance check:** `curl -s -m 2 -o /dev/null -w "[%{exitcode} hc=%{http_code} cn=%{http_connect} nc=%{num_connects}]\n" -p -x http://127.0.0.1:23010 imaps://127.0.0.1:23990/` prints `[28 hc=000 cn=200 nc=1]`, and the TLS-failure https command prints `[35 hc=000 cn=200 nc=1]`, on Windows and Linux.

### STD-239: SFTP `%{ftp_entry_path}` is empty after an upload or a failed download; curl reports the home directory

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux; atmoz/sftp and SFTPGo) · **Area:** SFTP write-out, both platforms.
- **Server:** `atmoz/sftp:alpine@sha256:c5fb9e4b…` with user `test:test` on `127.0.0.1:25622` (OpenSSH; Git for Windows curl needs the review workspace's `10-wincng-kex.sh` init script).
- **Repro:**
  - `curl -sS -k -u test:test -T loc.txt -w "[%{ftp_entry_path}]\n" sftp://127.0.0.1:25622/upload/ep.txt`
  - `curl -sS -k -u test:test -o /dev/null -w "[%{ftp_entry_path}]\n" sftp://127.0.0.1:25622/upload/nope`
- **Expected (REF and REF2):** `[/]` for both (the second exits 78 with "Could not open remote file for reading: No such file or directory").
- **Actual (.NET):** `[]` for both, with the same exit codes and stderr. A successful download or listing prints `[/]`. The same gap shows with `-a -T`, `--ftp-create-dirs -T` and `-Q bogus` (exit 21).
- **Likely location:** `Curl.Original.Protocol.Ssh.UnitLibrary/Sftp/SftpFileUpload.cs` never calls `SftpFileDownload.ReportingEntryPath`; in `SftpFileDownload.cs` the error paths after `HomeDirectoryAsync` skip it.
- **Acceptance check:** both repros print `[/]`.

### STD-240: FTP `%{ftp_entry_path}` is `/` for the second URL on a reused connection; curl reports empty

- **Severity:** Low · **Confidence:** Confirmed (Windows vs REF; Windows and Linux vs REF2) · **Area:** FTP write-out, both platforms.
- **Server:** `docker run -d --name vsftpd -p 127.0.0.1:25222:21 -p 127.0.0.1:25240-25249:25240-25249 -e PASV_MIN=25240 -e PASV_MAX=25249 -e FTPS=off curlreview/vsftpd:1` (user `test`/`test`).
- **Repro:** `curl -sS -u test:test -o /dev/null -o /dev/null -w "[%{ftp_entry_path}|%{num_connects}]" ftp://127.0.0.1:25222/hello.txt ftp://127.0.0.1:25222/hello.txt`
- **Expected (REF and REF2):** `[/|2][|1]`, exit 0.
- **Actual (.NET):** `[/|2][/|1]`, exit 0.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` (~line 380, `FtpEntryPath = entryPath`) sets it for reused connections; curl sets it only on the transfer that sent PWD.
- **Acceptance check:** the repro prints `[/|2][|1]`.

### STD-241: a corrupt or trailing-junk zstd body in a chunked response gives the generic error text

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 2 variants) · **Area:** HTTP `--compressed` (zstd), both platforms.
- **Mock server:** `/enc?t=zstd&garbage=1&chunked=1` sends a zstd body with garbage after byte 10 using chunked transfer encoding; `trail=1` appends junk after the frame instead.
- **Repro:** `curl -sS --compressed -o o.txt "http://127.0.0.1:24785/enc?t=zstd&garbage=1&chunked=1"` (and `…t=zstd&trail=1&chunked=1`).
- **Expected (REF 8.22 and REF2):** `curl: (61) Failed reading the chunked-encoded stream`, exit 61; the first leaves no `o.txt`, the second 900 bytes.
- **Actual (.NET):** `curl: (61) Unrecognized or bad HTTP Content or Transfer-Encoding`; exit code and files match. Non-chunked zstd matches.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpResponseBodyReader.cs`, `WriteChunkDataAsync`, remaps only `ReceivedDataWriteFailed`; curl uses the chunked message for any decoder error that set no message of its own (zstd), while zlib keeps its own message.
- **Acceptance check:** the first repro prints `curl: (61) Failed reading the chunked-encoded stream`.

### STD-242: `--http1.1` or `--http1.0` in a later `--next` group stops the port reusing the kept-alive connection

- **Severity:** Low (an extra connection; `%{num_connects}` / `%{local_port}` differ) · **Confidence:** Confirmed (mock and go-httpbin) · **Area:** connection reuse / `--next`, Windows build.
- **Server:** `docker run -d --name httpbin -p 127.0.0.1:24280:8080 mccutchen/go-httpbin:2.26.0`
- **Repro:** `curl -sS -o /dev/null -w "[%{num_connects} %{local_port}]" http://127.0.0.1:24280/get --next --http1.1 -o /dev/null -w "[%{num_connects} %{local_port}]\n" http://127.0.0.1:24280/get`
- **Expected (REF 8.22):** `[1 P][0 P]` — the second transfer reuses the connection on the same local port.
- **Actual (.NET):** `[1 P][1 Q]` — a new connection. About 20 other per-group options (`--no-keepalive`, `--connect-to`, `--interface`, `--cacert`, `--ciphers`, `-4`/`-6`, …) match curl.
- **Likely location:** `Curl.Networking.UnitLibrary/ConnectionPoolKey.cs`: the per-group configuration equality includes the HTTP-version choice, which curl does not compare for HTTP/1.x reuse.
- **Acceptance check:** the repro prints `[1 P][0 P]` with the same port twice.

### STD-243: `--libcurl` output after a setup failure is a full program; curl writes it truncated at the failing option

- **Severity:** Low · **Confidence:** Confirmed (`-F` and `-T`) · **Area:** `--libcurl`, Windows build.
- **Repro:** `curl -sS --libcurl lc.c -F f=@nofile.txt http://127.0.0.1:24000/hello` (also with `-T nofile.txt`).
- **Expected (REF):** exit 26 and a 729-byte `lc.c` cut off before the mime calls, with no `curl_easy_perform` (959 bytes for `-T`).
- **Actual (.NET):** exit 26 and a 2015-byte `lc.c` (1757 for `-T`) with `curl_mime_*`, `MAXREDIRS`, `SSLVERSION`, `TCP_KEEPALIVE`, the comment block and `curl_easy_perform`. (With `--resolve bad` both are 1908 bytes and identical.)
- **Acceptance check:** the repro's `lc.c` is byte-identical to curl's.

### STD-244: Windows: an RSA-PSS-signed OCSP answer whose MGF1 hash differs from the signature hash is used, where Windows reports the status unknown

- **Severity:** Low (the answer is validly signed; a divergence, not a forgery) · **Confidence:** Confirmed (2 runs and the proxy form) · **Area:** HTTPS OCSP, Windows build, intermediate anchor.
- **Certificates:** leaves under `intOC3.pem`, OCSP only; answers re-signed by intOC3 with RSASSA-PSS: `z_p384m256_good` (SHA-384, MGF1-SHA256, salt 48), `z_p256m512_good` (SHA-256, MGF1-SHA512), `z_p256m1_good` (SHA-256, explicit MGF1-SHA1), and "revoked" twins of each. Controls with matching MGF1 hash: `z_p384`, `z_p512`.
- **Repro:** `curl -sS --cacert intOC3.pem https://localhost:<port of z_p384m256_good>/`
- **Expected (REF):** exit 60 `curl: (60) schannel: the revocation status is unknown`; the "revoked" twins exit 0 with `--ssl-revoke-best-effort`; the matched-MGF controls exit 0. The CRL-side equivalent already matches curl.
- **Actual (.NET):** `hello z_p384m256_good`, exit 0 (also through `--proxy-cacert`); the "revoked" twins exit 60 "revoked" even with best-effort.
- **Likely location:** `Curl.Tls.UnitLibrary/OcspSignatureAlgorithm.cs`, `FindPssEncoding` / `FindMgf1Hash`, accepts any MGF1 hash. Treat a mask hash that differs from the signature hash as unverifiable, as CryptoAPI does.
- **Acceptance check:** the repro exits 60 "the revocation status is unknown"; `z_p384` still exits 0.

---

## Part B — .NET extended protocols and extension options

Judged against the port's own documentation (`curl --extended-help`, `Documentation/`, ADRs) and its handling of original protocols; never against C curl.

### EXT-130: az/abfs/abfss uploads (`-T`) rewrite an all-digit or hex account name into a dotted quad, so the upload and the bearer token go to the wrong host, or fail

- **Severity:** Medium (security-relevant: the token is sent to the wrong host) · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** Azure Storage upload URL, both platforms. Next to the EXT-120 fix (which covered s3 and gs only); brings back EXT-117 on the upload path.
- **Mock server:** an HTTPS server on `127.0.0.1:27010` that logs request heads (any host name is routed to it with `--connect-to "::127.0.0.1:27010"`). `up.txt` is a 3-byte file.
- **Repro:**
  1. `curl -sS -k --oauth2-bearer TOKSECRET --connect-to "::127.0.0.1:27010" -T up.txt "abfss://fs@12345678/x" -o /dev/null`
  2. `curl -sS -k --oauth2-bearer TOKSECRET --connect-to "::127.0.0.1:27010" -T up.txt "az://12345678/ctr/b" -o /dev/null`
  3. Control: the same URLs without `-T`.
- **Expected:** the same account mapping as the GET path, by the port's own rule (`AzureStorageUrlMapping.IsNumericIpv4Spelling`: a spelling whose first octet is 0, such as `12345678`, is an account name): `Host: 12345678.dfs.core.windows.net`, and for az `PUT /ctr/b` with `Host: 12345678.blob.core.windows.net`.
- **Actual (.NET):** step 1 exits 0 and logs `PUT /fs/x?resource=file`, `PATCH …append`, `PATCH …flush`, all with `Host: 0.188.97.78` and `Authorization: Bearer TOKSECRET` (without `--connect-to` the port would connect to 0.188.97.78); `abfs://fs@0x10/x` logs `Host: 0.0.0.16`. Step 2 fails with `curl: (3) An Azure Storage upload needs a blob name in the URL` (the URL is re-read in emulator layout). The GET controls log the account hosts.
- **Likely location:** `Curl.Cli.UnitLibrary/UploadTransferUrl.cs` (`Format` / `AppendHost` / `HostToWrite`): only `s3` and `gs` keep the host as typed (`url.Scheme is not ("s3" or "gs")`, ~line 144); add `az`, `abfs` and `abfss`.
- **Acceptance check:** step 1 logs `Host: 12345678.dfs.core.windows.net` for all three requests; step 2 logs `PUT /ctr/b` with `Host: 12345678.blob.core.windows.net` and exits 0; `abfss://fs@0x7f000001/x -T` still goes to the emulator host 127.0.0.1.

### EXT-131: `--resumable-upload -L` does not follow a 307 on OPTIONS or on the creation request, so nothing is uploaded and the exit code is 0

- **Severity:** Medium (silent non-upload) · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** `--resumable-upload` with redirects, both platforms.
- **Mock server:** HTTP on `127.0.0.1:27020`: `/r307?to=URL` answers `307` to URL; `/tus` is a tus 1.0 endpoint offering `creation`; every request head is logged.
- **Repro:** `curl -sS -L --resumable-upload -T up.txt -o /dev/null -w "%{http_code} %{num_redirects}\n" "http://127.0.0.1:27020/r307?to=http%3A%2F%2F127.0.0.1%3A27020%2Ftus"`, then read the server log.
- **Expected:** ADR-1379 says resumable requests go through curl's transfer "exactly as for any other request", and the same command without `--resumable-upload` follows the 307 (`PUT /r307…`, then `PUT /tus`). So the 307 should be followed to `/tus` and the OPTIONS, POST and PATCH sent there — or, if redirects stay unsupported, the command should fail with a non-zero exit and a message.
- **Actual (.NET):** prints `307 0` and exits 0. The log shows only `OPTIONS /r307?…` and `PUT /r307?…`: the 307 on OPTIONS is taken as "no tus", the port falls back to the IETF draft, and that PUT (`Upload-Draft-Interop-Version: 6`, `Upload-Complete: ?0`, `Content-Length: 0`) also gets 307. No bytes are uploaded.
- **Likely location:** `Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadTransferHook.cs`, `UploadAsync` (`OffersTus(options)` returns false on a 3xx and the hook picks `IetfUploadProtocol`); `Transfer/ResumableUploadFlow.cs`, `UploadAsync` (a non-2xx creation response is returned as the final result).
- **Acceptance check:** the repro logs OPTIONS and POST on `/tus` and PATCH on the upload resource, prints a 2xx with `1` redirect, and exits 0 — or exits non-zero with a message saying the upload was redirected.

### EXT-132: `--ws-repl` never answers pings, never shows server messages and never answers the server's close while standard input stays open; the session ends with exit 2

- **Severity:** Medium (an important feature is broken: keepalive and interactive use) · **Confidence:** Confirmed (Windows: mock 2 runs, Autobahn 3 runs; Linux: Autobahn 1 run) · **Area:** `--ws-repl`, both platforms.
- **Mock server:** a one-shot WebSocket server on `127.0.0.1:28063` that sends the text `hi` and a ping `p1`, logs every client frame with its time, sends close 1000 after 3 s, then logs for 3 s more.
- **Repro:** `(python -I -c "import time;time.sleep(9)") | curl -sS -m 12 --ws-repl ws://127.0.0.1:28063/ -o rp4.out -w "[%{exitcode} t=%{time_total}]\n"`
  - Autobahn: `crossbario/autobahn-testsuite:25.10.1` fuzzing server on `127.0.0.1:28040`; `(sleep 6) | curl -sS -m 10 --ws-repl "ws://127.0.0.1:28040/runCase?case=3&agent=x"` (case 2.2, ping with payload), then fetch `ws://127.0.0.1:28040/updateReports?agent=x`.
- **Expected:** `--extended-help`: `--ws-repl` "shows each reply, and answers pings and closes". The plain `ws://` transfer against the same mock pongs at 0.00 s and shows `hi`, and Autobahn rates case 2.2 OK for it.
- **Actual (.NET):** the server logs no client frame — no pong, no close reply after its close at 3.07 s; `rp4.out` is never created; curl ends with `curl: (2) Unable to read data from the transport connection: An established connection was aborted by the software in your host machine..`, exit 2. Autobahn rates cases 2.1, 2.2, 2.6 and 2.10 FAILED (no pong within 1 s); Linux 2.2 is FAILED/UNCLEAN. With stdin at EOF (`< /dev/null`) the session works, but the client sends its close before the queued pong, and Autobahn 7.5.1 (a close with an invalid-UTF-8 reason) gets close code 1000 back instead of 1002/1007.
- **Likely location:** `Curl.Extension.WebSocketRepl.UnitLibrary/Session/WebSocketReplSession.cs`, `RunAsync`: it runs `SendLinesAsync(input, …)` before `ReceiveAsync` starts; `Console.In.ReadLineAsync` appears to block synchronously, so the receive loop does not run until stdin ends. Run the send and receive loops as separate tasks. The close-before-pong order and the 7.5.1 close code are in `AnswerPingAndViolationAsync` / `AnswerCloseAsync`.
- **Acceptance check:** with the repro, the server log shows a client pong (`opcode 10`, payload `p1`) at ~0.0 s and a client close right after the server's close at ~3.0 s; `rp4.out` contains `hi`; exit 0. Autobahn case 2.2 with stdin held open reports OK.

### EXT-097: when `-m` ends a receive, `%{time_pretransfer}` and `%{time_starttransfer}` are stamped at the end time (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (NATS, MQTT 5 and STOMP on Windows; NATS on Linux) · **Area:** `-w` timing for nats, mqtt5, stomp receives, both platforms. The port's Backlog task BL-6094 covers this remainder.
- **What is fixed:** TLS extended protocols (amqps, rediss, stomps, mqtt5s, kafkas, amqp1s, xmpps, grpcs, mcps, socketios, natss, signalrs) now report the elapsed time, the server address and `nc=1` when `-m` ends the TLS handshake.
- **Server:** `docker run -d --name nats -p 127.0.0.1:28422:4222 nats:2.15.3-alpine --auth s3cret`
- **Repro:** `(sleep 2.5; curl -sS -u s3cret: -d hello nats://127.0.0.1:28422/wo9) & curl -sS -m 5 -u s3cret: -o o1.txt -w "[%{exitcode} pt=%{time_pretransfer} st=%{time_starttransfer} t=%{time_total}]\n" nats://127.0.0.1:28422/wo9`
- **Expected:** consistent with how the port times other transfers: `pt` under 1 s (subscription set up) and `st` about 2.5 s (first byte).
- **Actual (.NET):** `[28 pt=5.012886 st=5.012886 t=5.012886]` (the payload `hello` is received). MQTT 5 and STOMP behave the same.
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` (`StampTimingsAndUploadSize`, `TransferTimings`).
- **Acceptance check:** the repro prints `pt` below 1 and `st` between 2 and 4 seconds, below `t`.
