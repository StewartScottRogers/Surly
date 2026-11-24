# Curl Fitness Review — 2026-11-24T1358

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

**This is a deeper second pass of the same commit** reviewed in `Curl-Fitness-Review-2026-11-24T0708.md`. The .NET repo had no new commits since that run, so this pass did not retest that report's findings. Instead it covered the areas that report listed as untested: OCSP and unusual CRLs on Windows, the Linux build's SFTP/SCP/HTTP/cookies/proxies, real Digest/NTLM servers and proxies, real mail servers (Dovecot, GreenMail), real Samba, FTP through proxies and over IPv6, and Part B against real Kafka, Prosody, RabbitMQ, SeaweedFS, Azurite and grpcio. **Every finding in the 07:08 report is still open** (same binary) and should be worked from that report; this report holds only new findings.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-24 13:58 (local; testing ran 12:10–13:55) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `1e5d59104fcb7089af39602e7f3c69e27375e042` ("Merge pull request #430 from StewartScottRogers/factory/merge-20261122-230604"), the same commit as the 07:08 review; no commits since |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `1e5d591`). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2, SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2, brotli, zstd, libpsl). Used for the Linux build and SMB. Where 8.18 and 8.22 differ, cases were re-run through 8.22 and the port judged against 8.22. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: SFTP/SCP, HTTP/1.1, cookies, compression, netrc, config files, SOCKS and HTTP proxies, unix sockets, file modes, CA-bundle formats, NTLM, IMAP/POP3 DIGEST-MD5, SMB. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts (new findings in this pass only)

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 2 | 5 | 12 | 19 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 0 | 4 | 3 | 7 |

About 2,600 differential and spec cases were run by 8 parallel reviewers. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced both High findings (STD-196, STD-197), direct and through an HTTPS proxy.

Numbering continues from the 07:08 report (STD-196 onward, EXT-121 onward), so no ID is reused.

### Release readiness verdict

**Not ready for a public release yet.** The deeper pass found two more Windows revocation Highs on the same hand-built intermediate-anchor path as the open STD-159/STD-161/STD-181: OCSP is never consulted there (STD-196), and RSA-PSS or nextUpdate-less CRLs become "unknown", which `--ssl-revoke-best-effort` then accepts even when they list the certificate (STD-197). Outside that path the port held up well under much deeper testing: no credential leaks in ~510 HTTP-auth/proxy cases, no unsafe file writes in ~600 output-naming cases, and real-server interop for SMB, SFTP, mail, Kafka, XMPP, gRPC, S3 and Azure.
After the blockers below and those of the 07:08 report are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security). New in this pass:**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-196 | High | Windows, intermediate `--cacert`/`--proxy-cacert` anchor: OCSP is never consulted, so an OCSP-revoked certificate is accepted |
| STD-197 | High | Windows, intermediate anchor + `--ssl-revoke-best-effort`: a certificate revoked by an RSA-PSS-signed CRL or a CRL without nextUpdate is accepted |
| STD-198 | Medium | Linux `--cacert`: an OpenSSL `TRUSTED CERTIFICATE` block with reject (distrust) settings is ignored, so a distrusted root is trusted |
| STD-199 | Medium | IMAP/POP3 with `--oauth2-bearer` fall back to a cleartext `LOGIN` / `APOP` password login when the server offers no OAuth mechanism; curl refuses |
| EXT-121 | Medium | `--zsync` writes a file whose SHA-1 differs from the control file and exits 0 |
| EXT-123 | Medium | `--dpop` with an `--oauth2-*` flow sends the token as `Bearer` with a proof that has no `ath`, so the token is never key-bound |

**Blockers still open from the 07:08 report (same commit, not retested):** STD-181, STD-159, STD-161, EXT-115 (High); STD-184, EXT-116, EXT-117 (Medium).

**Before claiming drop-in — data loss or silent wrong operation. New in this pass:**

| ID | Problem |
| --- | --- |
| STD-201 | TELNET: a server close or reset during option negotiation drops already-received data, exit 0 |
| STD-202 | `-U` / `--proxy-user` is not percent-decoded, so the wrong proxy credential is sent |
| STD-200 | IMAP/POP3 DIGEST-MD5 fails against Dovecot (quoted `algorithm=`), so default login fails whenever the server offers DIGEST-MD5 |
| EXT-122 | s3:// and az:// silently ignore `-r` and `-C`; `-C -` appends the whole object to the partial file, exit 0 |
| EXT-124 | xmpp/xmpps silently replace invalid UTF-8 in the message body with U+FFFD, exit 0 |

Still open from the 07:08 report: STD-183, STD-182, EXT-118, EXT-120.

**Previous blockers (report 2026-11-24T0708), status now:** none fixed — the .NET repo has no commits since that review, so the same binary was tested.

**Strengths:**
- Windows TLS (~420 cases): every case that goes through the Windows chain engine (`--cacert root.pem`) matched REF: 28 path-validation cases (pathLen, CA:FALSE, keyCertSign, EKU, validity, policy constraints, AIA chasing, cross-signing, SHA-1, RSA-1024), ~70 name cases (wildcards, IDN, IP SANs, short IPv4 forms), 38 CRL/OCSP cases, 19 pin forms, TLS versions, 59 `--ciphers` forms, 30 proxy equivalents, 39 `--doh-url` cases.
- HTTP auth and proxies (~510 cases, Windows and Linux): Digest (all six algorithms, qop variants, stale, userhash) verified against the password; NTLMv2 Type 3 verified with a reference implementation; credentials never reached a party that REF withheld them from; `--aws-sigv4` signatures byte-identical to REF in ~34 variants; ~20 `--noproxy` edge cases, haproxy protocol, preproxy and HTTPS-proxy option independence all match.
- Output files (~600 cases on Windows and Linux): `-J` with traversal, drive, UNC, ADS and reserved names, `-O` with encoded paths, `--output-dir`, `--no-clobber`, `--remove-on-error`: nothing was written outside the working directory. Globbing, `--variable`, `-F`, `-K`, `-w` and retry matched REF.
- Real servers: Samba 4.12 with NTLM password checking (Windows and Linux builds, byte-identical transfers), OpenSSH and asyncssh (SFTP/SCP ~175 cases), FTPS data-channel session reuse, TFTP block-number wrap, Dovecot and GreenMail (IMAP/POP3/SMTP, MIME delivery verified), Mosquitto.
- Part B: TLS verification, `-k` and `--cacert` correct on 12 TLS schemes; no credentials before TLS; Kafka (SASL PLAIN/SCRAM, binary payloads), XMPP, gRPC (grpcio), DNS spoof rejection, STOMP/AMQP 1.0 on RabbitMQ, S3 multipart on SeaweedFS and Azure block lists on Azurite byte-identical; OAuth2 device and PKCE flows; 12 malicious sigstore bundles refused.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for the areas in the run header. macOS and arm64 were not tested.
- Mostly local mocks plus the real servers named above. Not tested: Kerberos/Active Directory, SOCKS5 user/password and GSSAPI, HTTPS proxies needing Digest/NTLM, HTTP/2 through proxies, private roots in the Windows system store, `ldap://` CDPs against a live server, stapled OCSP on Windows, RTSP PLAY/RECEIVE sessions, SCRAM success, MQTTS, gs:// uploads, oci push with token auth, webtransport against a real HTTP/3 server, the Linux build for Part B.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

## Part A — Original C curl protocols

### Shared test PKI for the Windows revocation findings (STD-196, STD-197, STD-203, STD-204, STD-205, STD-206)

These findings share one harness, kept in the reviewer's scratchpad as `work/d1/` (`gen.py`, `gen2.py`, `mkcrl.py`, `build.sh`, `servers.py`, `cmp.sh`). A self-signed `root.pem` signs intermediates `intA.pem`, `intCRL.pem` and `intOCSP.pem` (each with a CDP to a clean root CRL). An HTTP server on `127.0.0.1:31080` serves CRLs and answers OCSP requests; every leaf has SAN `DNS:localhost, IP:127.0.0.1, IP:::1` and is served by its own TLS server answering `hello <leaf>`. **Windows caches fetched CRL/OCSP responses per URL for all processes**, so clear the cache before each run (`certutil -urlcache <url> delete` for every `127.0.0.1:31080` entry), or REF's cached answers leak into the port's run.

### STD-196: Windows: with an intermediate `--cacert` / `--proxy-cacert` anchor, OCSP is never consulted, so an OCSP-revoked certificate is accepted

- **Severity:** High · **Confidence:** Confirmed (2 runs each, direct and proxy; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy revocation, Windows build, non-self-signed anchor.
- **Certificates:** `intOCSP.pem` is an intermediate under `root.pem`. Leaf `oc_crlclean_ocsprev`: CDP `http://127.0.0.1:31080/c/oc.crl` serving a valid, current CRL from intOCSP that does **not** list it; AIA OCSP `http://127.0.0.1:31080/ocsp/oc_crlclean_ocsprev`, whose responder answers "revoked, keyCompromise", signed by intOCSP. Leaf `o_revoked`: no CDP, AIA OCSP answers "revoked". Leaf `o_good`: no CDP, AIA OCSP answers "good".
- **Repro** (URL cache cleared first):
  - `curl -sS https://localhost:<port of oc_crlclean_ocsprev>/ --cacert intOCSP.pem`
  - `curl -sS -x https://localhost:<port of oc_crlclean_ocsprev> --proxy-cacert intOCSP.pem http://target.invalid/`
  - `curl -sS https://localhost:<port of o_revoked>/ --cacert intOCSP.pem --ssl-revoke-best-effort`
- **Expected (REF 8.22.0 Schannel):** all three exit 60 with `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (.NET):** all three exit 0 and print `hello oc_crlclean_ocsprev` / `hello o_revoked`.
- **Same root cause, valid certificates refused:** `o_good`, a Must-Staple OCSP-only good leaf, and a leaf whose CRL URL returns 404 but whose OCSP says good: REF exits 0, the port exits 60 `schannel: the revocation status is unknown`. A leaf listed on its CRL but "good" by OCSP: REF exits 0 (Windows prefers OCSP), the port exits 60 "has been revoked".
- **With `--cacert root.pem`** (self-signed anchor, Windows chain engine) the port matches REF in every one of these cases.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs`: `RevocationOf` and `WorkOutBelowAnchorRevocation` read only CRL distribution points and never the AIA OCSP responder (`id-ad-ocsp`). Add an OCSP check (response signed by the issuer or a delegated responder with `id-kp-OCSPSigning`, `thisUpdate`/`nextUpdate` current), with OCSP preferred over CRL as Windows does.
- **Acceptance check:** `curl -sS https://localhost:<port of oc_crlclean_ocsprev>/ --cacert intOCSP.pem` exits 60 with "…has been revoked" (also via `--proxy-cacert`); `curl -sS https://localhost:<port of o_good>/ --cacert intOCSP.pem` exits 0.

### STD-197: Windows: with an intermediate anchor and `--ssl-revoke-best-effort`, a certificate revoked by an RSA-PSS-signed CRL, or by a CRL with no nextUpdate, is accepted

- **Severity:** High · **Confidence:** Confirmed (2 runs; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy CRL revocation, Windows build, non-self-signed anchor.
- **Certificates:** `intCRL.pem` is an intermediate under `root.pem`.
  - `c_pss_rev` and `c_pss_good`: CDP `http://127.0.0.1:31080/c/pss.crl`. That CRL is issued by intCRL, signed **RSASSA-PSS** (SHA-256, MGF1-SHA256, salt 32), current, and lists `c_pss_rev`.
  - `c_nonext_rev` and `c_nonext_good`: CDP `http://127.0.0.1:31080/c/nonext.crl`. That CRL is issued by intCRL, SHA-256 RSA PKCS#1, has **no nextUpdate field** (optional in RFC 5280), and lists `c_nonext_rev`.
- **Repro** (URL cache cleared first):
  - `curl -sS https://localhost:<port of c_pss_rev>/ --cacert intCRL.pem --ssl-revoke-best-effort`
  - `curl -sS https://localhost:<port of c_nonext_rev>/ --cacert intCRL.pem --ssl-revoke-best-effort`
- **Expected (REF):** exit 60, `schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (.NET):** exit 0, `hello c_pss_rev` / `hello c_nonext_rev`.
- **Without `--ssl-revoke-best-effort`:** the revoked leaves exit 60 with "the revocation status is unknown" (REF: "…has been revoked"), and the good leaves `c_pss_good` / `c_nonext_good` exit 60 "the revocation status is unknown" where REF exits 0. Through `--proxy-cacert` the port also says "unknown" where REF says "revoked".
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateRevocationList.cs`: `IsSignedBy` uses only `RSASignaturePadding.Pkcs1` and its signature-algorithm OID map lacks `1.2.840.113549.1.1.10` (RSASSA-PSS, with parameters). `ServerCertificateVerification.AnchorRevocation.cs` `IsCurrentListOf` requires `NextUpdate >= now`, so a CRL without nextUpdate is never current. Both make the list "Unresolved", which best-effort then tolerates. Verify PSS signatures (parse the PSS parameters) and treat an absent nextUpdate as current, as Windows does.
- **Acceptance check:** both repro commands exit 60 with "…has been revoked"; `curl -sS https://localhost:<port of c_pss_good>/ --cacert intCRL.pem` and the same for `c_nonext_good` exit 0.

### STD-198: Linux `--cacert`: OpenSSL `TRUSTED CERTIFICATE` blocks are ignored, including their reject (distrust) settings

- **Severity:** Medium · **Confidence:** Confirmed (2 runs) · **Area:** HTTPS CA bundle parsing, Linux build.
- **Files** (from a self-signed `root.pem` that signs the server's leaf `p_good`):
  - `roottrustout.pem`: `openssl x509 -in root.pem -trustout -addtrust serverAuth`
  - `rootreject.pem`: `openssl x509 -in root.pem -trustout -addreject serverAuth`
  - `rejectplusroot.pem`: `rootreject.pem` followed by plain `root.pem`
- **Repro (in WSL):** start a TLS server for `p_good` on `localhost:31950`, then `curl -sS --cacert <file> https://localhost:31950/` for each file.
- **Expected (REF2, curl 8.18 OpenSSL):** `roottrustout.pem` exit 0; `rejectplusroot.pem` exit 60 `certificate rejected (28)`; `rootreject.pem` exit 60 `certificate rejected (28)`.
- **Actual (.NET Linux):** `roottrustout.pem` exit 77 `error adding trust anchors from file`; `rejectplusroot.pem` **exit 0** (the explicitly distrusted root is trusted); `rootreject.pem` exit 77.
- **Real-world impact:** Fedora/RHEL ship `/etc/pki/tls/certs/ca-bundle.trust.crt` in this format, with distrust entries.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.CaCertificates.cs`, `ReadCaCertificates` (non-Schannel branch): `ImportFromPem` and the `PemCertificateBegin` count only recognise `-----BEGIN CERTIFICATE-----`. Parse `-----BEGIN TRUSTED CERTIFICATE-----` (certificate followed by the `X509_CERT_AUX` trust/reject OID sequences) and drop or distrust a certificate that rejects `serverAuth` (1.3.6.1.5.5.7.3.1).
- **Acceptance check:** `curl -sS --cacert rejectplusroot.pem https://localhost:31950/` exits 60 with `certificate rejected`; `curl -sS --cacert roottrustout.pem https://localhost:31950/` exits 0.

### STD-199: IMAP and POP3 with `--oauth2-bearer` fall back to a cleartext password LOGIN or APOP when the server offers no OAuth mechanism, and refuse an explicit `AUTH=PLAIN`

- **Severity:** Medium (security weakening: the password is sent in cleartext where curl sends nothing) · **Confidence:** Confirmed (2 runs each, GreenMail and Dovecot) · **Area:** IMAP / POP3 SASL mechanism choice, Windows build. SMTP matches REF.
- **Server:** Dovecot 2.3.21: `docker run -d --name dovecot -v <dir>:/etc/dovecot/conf.d:ro -p 36243:143 -p 36211:110 dovecot/dovecot:2.3.21`, where `<dir>/99.conf` holds `auth_mechanisms = plain login cram-md5 digest-md5 scram-sha-1 scram-sha-256 apop` and `disable_plaintext_auth = no` (the image's static passdb accepts any user with password `pass`). GreenMail 2.1.2 (`greenmail/standalone:2.1.2`, users `alice:secret`) gives the same results. Neither offers XOAUTH2 or OAUTHBEARER.
- **Repro:**
  1. `curl -v -u alice:pass --oauth2-bearer tok imap://127.0.0.1:36243/`
  2. `curl -v -u alice:pass --oauth2-bearer tok pop3://127.0.0.1:36211/`
  3. `curl -v -u alice:pass --oauth2-bearer tok --login-options AUTH=PLAIN imap://127.0.0.1:36243/`
  4. `curl -v -u alice:pass --oauth2-bearer tok --login-options "AUTH=*" imap://127.0.0.1:36243/`
- **Expected (REF 8.22.0):** 1 and 2: `curl: (67) Login denied`, and no credential is sent after `CAPABILITY` / `CAPA`. 3: `A002 AUTHENTICATE PLAIN …`, exit 0. 4: `AUTHENTICATE DIGEST-MD5`, exit 0.
- **Actual (.NET):** 1: sends `A002 LOGIN alice pass` in cleartext, exit 0. 2: sends `APOP alice <digest>` then `LIST`, exit 0. 3: `curl: (67) Login denied`. 4: sends `LOGIN alice pass`.
- **Likely location:** `Curl.Original.Protocol.Imap.UnitLibrary/ImapAuthentication.cs` (`IsPreferred`, `MayLogIn`: the LOGIN fallback is allowed whenever a bearer token is set) and `Curl.Original.Protocol.Pop3.UnitLibrary/Pop3Login.cs` (`BearerMechanisms` handling). With a bearer token and no explicit `AUTH=`, only XOAUTH2/OAUTHBEARER may be used; an explicit `AUTH=` choice must be honoured.
- **Acceptance check:** repro 1 exits 67 `Login denied` and the `-v` output has no `LOGIN` line; repro 2 exits 67 with no `APOP` or `USER` line; repro 3 sends `AUTHENTICATE PLAIN` and exits 0.

### STD-200: IMAP and POP3 SASL DIGEST-MD5 fails against Dovecot because the quoted `algorithm="md5-sess"` is not recognised, so default login fails whenever DIGEST-MD5 is offered

- **Severity:** Medium (important feature broken) · **Confidence:** Confirmed (more than 4 runs on Windows, 2 on Linux) · **Area:** IMAP / POP3 SASL DIGEST-MD5 (SMTP shares the code; not tested against a real SMTP server). Both platforms.
- **Server:** the Dovecot container from STD-199 (`auth_mechanisms` includes `digest-md5`). Dovecot's challenge is `realm="",nonce="…",qop="auth",charset="utf-8",algorithm="md5-sess"` — `algorithm` and `charset` are quoted, which RFC 2831 permits.
- **Repro:**
  1. `curl -sS -u alice:pass imap://127.0.0.1:36243/` (no login options; DIGEST-MD5 is curl's preferred mechanism here)
  2. `curl -sS -u alice:pass --login-options AUTH=DIGEST-MD5 imap://127.0.0.1:36243/`
  3. `curl -sS -u alice:pass pop3://127.0.0.1:36211/`
- **Expected (REF 8.22.0 Windows, and REF2 8.18 Linux):** `* LIST (\HasNoChildren) "/" INBOX` (IMAP) or the message list (POP3), exit 0. With a wrong password, exit 67 `Login denied`.
- **Actual (.NET):** Windows: `curl: (94) An authentication function returned an error`, exit 94 — it sends `AUTHENTICATE DIGEST-MD5`, receives the challenge, and drops the connection without answering (Dovecot logs "client didn't finish SASL auth"). Linux: `curl: (67) Login denied`. A wrong password also gives 94 on Windows.
- **Likely location:** `Curl.Authentication.UnitLibrary/SaslDigestMd5.cs`: `NonceSspiAccepts` and `AnswerAsCurl` read the algorithm with `ValueAfter(text, "algorithm=", ',')`, which returns `"md5-sess"` including the quotes, so it never equals `md5-sess`; the `charset=utf-8` check misses the quoted form the same way. Strip surrounding quotes from directive values.
- **Acceptance check:** against the Dovecot container, `curl -sS -u alice:pass imap://127.0.0.1:36243/` prints `* LIST (\HasNoChildren) "/" INBOX` and exits 0 on Windows and Linux; the same for `pop3://127.0.0.1:36211/` and `--login-options AUTH=DIGEST-MD5`; `-u alice:wrong` exits 67.

### STD-201: TELNET: when the server closes or resets during option negotiation, the port drops the data it already received and exits 0

- **Severity:** Medium (data loss with a success exit code) · **Confidence:** Confirmed (port lost output in 7 of 8 runs, repeated in separate runs) · **Area:** TELNET, Windows build.
- **Mock server:** a TELNET server on 127.0.0.1:36120 that sends `IAC DO TTYPE`, `IAC DO NEW-ENVIRON`, `IAC DO NAWS`, `IAC DO XDISPLOC`, waits 0.3 s, sends the matching `IAC SB … SEND` requests plus `login: `, then reads the client's data; when it sees `quit` it sends `\r\nbye N\r\n\xff\xffff\r\n` and closes the socket (reviewer script `work/d6/misc.py telnet 36120`).
- **Repro** (`tq.txt` contains `hello quit`):
  `for i in 1 2 3 4 5 6 7 8; do curl -s -m 6 -t TTYPE=vt100 -t XDISPLOC=host:0 -t NEW_ENV=USER,bob -T tq.txt telnet://127.0.0.1:36120 -o out.bin -w '%{exitcode}/%{size_download} '; done`
- **Expected (REF 8.22.0):** `0/22 56/7 56/7 0/22 55/0 56/7 56/7 55/0` (timing-dependent): every run either writes the received bytes (`login: `, plus `bye…` when exit is 0) or exits non-zero (55 or 56).
- **Actual (.NET):** `0/0 0/22 0/0 0/0 0/0 0/0 0/0 0/0` — exit 0 with nothing written. With `-v` it prints `* Sending data failed (10053)` and still exits 0 with no output, although `login: ` had arrived before the failed send.
- **Likely location:** `Curl.Original.Protocol.Telnet.UnitLibrary/TelnetProtocolHandler.cs` and `TelnetOutbox.cs`. The doc comment says a failed read "ends the session like a close, with exit 0"; data queued by `ReportDataReceived` before the failing send or read is not flushed to the output, and a send failure is swallowed. Flush received data before ending, and return 55 (send failed) / 56 (recv failed) as curl does.
- **Acceptance check:** the 8-run loop never prints `0/0`; every run shows `size_download` ≥ 7 or a non-zero exit code.

### STD-202: `-U` / `--proxy-user` credentials are not percent-decoded, so the wrong proxy credential is sent

- **Severity:** Medium (silent wrong operation: authentication to the proxy fails or uses the wrong identity) · **Confidence:** Confirmed (2 runs Linux, 1 run Windows) · **Area:** HTTP proxy authentication. Both platforms.
- **Mock:** an HTTP proxy on 127.0.0.1:32090 that echoes the request it received (any echoing proxy works).
- **Repro:**
  - `curl -sS -x http://127.0.0.1:32090 -U "u%3Ax:p%40ss" http://127.0.0.1:32080/plain/a`
  - `curl -sS -x http://127.0.0.1:32090 -U "us%20er:p%40ss" http://127.0.0.1:32080/plain/a`
- **Expected (REF 8.22 Windows and REF2 8.18):** `Proxy-Authorization: Basic dTp4OnBAc3M=` (decodes to `u:x:p@ss`), and for the second form `Basic dXMgZXI6cEBzcw==` (`us er:p@ss`). libcurl URL-decodes the proxy user name and password given with `-U`; this is the only way to put `:` in a proxy user name.
- **Actual (.NET):** `Proxy-Authorization: Basic dSUzQXg6cCU0MHNz`, the literal `u%3Ax:p%40ss`, exit 0.
- **Scope:** `-u` (server credentials) is not decoded by curl either, and the port matches. Credentials inside the `-x` URL are decoded correctly by the port.
- **Likely location:** `Curl.Engine.UnitLibrary/TransferProxySelection.cs`, `WithProxyUser(...)` applies the `-U` `NetworkCredential` verbatim. Percent-decode user and password first, as for proxy-URL userinfo; the same applies to SOCKS5 user/password from `-U`.
- **Acceptance check:** `curl -sS -x http://127.0.0.1:32090 -U "u%3Ax:p%40ss" http://127.0.0.1:32080/plain/a` sends `Proxy-Authorization: Basic dTp4OnBAc3M=`.

### STD-203: Windows `--cacert` / `--proxy-cacert` file with a malformed CERTIFICATE block: the port trusts the parsable rest, or silently drops the whole file; curl refuses with exit 77

- **Severity:** Low · **Confidence:** Confirmed (2 runs, direct and proxy) · **Area:** HTTPS CA file parsing, Windows build.
- **Files** (from the shared PKI's `root.pem`, which signs the server's leaf):
  - `rootbad64.pem`: `root.pem` followed by a `-----BEGIN CERTIFICATE-----` block whose body is `!!!!notbase64!!!!`
  - `roottrunc.pem`: `root.pem` followed by a lone `-----BEGIN CERTIFICATE-----` line
  - `rootgarb.pem`: `root.pem` followed by a CERTIFICATE block whose base64 body is `AAAA`
- **Repro:** `curl -sS --ssl-no-revoke --cacert <file> https://localhost:<port>/` (and the `-x https://… --proxy-cacert <file>` form).
- **Expected (REF):** `rootbad64`: `curl: (77) schannel: failed to extract certificate from CA file 'rootbad64.pem': Cannot find the requested object.`; `roottrunc`: `curl: (77) schannel: CA file 'roottrunc.pem' is not correctly formatted`; `rootgarb`: exit 77 with the same text as `rootbad64`.
- **Actual (.NET):** `rootbad64` and `roottrunc`: exit 0, the root is trusted. `rootgarb` (and the same block placed before the root): exit 60 `the certificate chain is incomplete` — the root before the bad block is discarded, despite the code comment "what was imported before it is kept".
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.CaCertificates.cs`, `ReadCaCertificates` (Schannel branch) and `ImportParsableCertificates`.
- **Acceptance check:** all three files give exit 77 with REF's message text.

### STD-204: Windows, non-self-signed `--cacert` anchor: chain errors are reported as "the certificate chain is incomplete", and two valid chains are refused

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTPS path validation messages, Windows build.
- **Certificates:** intermediates under `root.pem`, each used as the only `--cacert` anchor: `noCertSign.pem` (keyUsage without keyCertSign), `caFalse.pem` (basicConstraints CA:FALSE), `pl0.pem` (pathLen 0 with a sub-CA below it), `noBC.pem` (no basicConstraints at all; valid for REF), `pl0sub.pem` (a sub-CA whose own parent has pathLen 0 — the violation is above the anchor). Leaves `p_eku_client` (EKU clientAuth only) and `p_unkcrit` (unknown critical extension) under `intA.pem`; anchors `intReqPol.pem` (requireExplicitPolicy) and `intInhAny.pem` (inhibitAnyPolicy).
- **Repro and expected (REF) vs actual (.NET):**

  | Command | REF | .NET |
  |---|---|---|
  | `curl -sS --ssl-no-revoke --cacert noCertSign.pem https://localhost:<p>/` | 60 `schannel: error 0x00000010` | 60 `the certificate chain is incomplete` |
  | `--cacert caFalse.pem` | 60 `error 0x00000400` | 60 incomplete |
  | `--cacert pl0.pem` | 60 `error 0x00000400` | 60 incomplete |
  | `p_eku_client` with `--cacert intA.pem` | 60 `error 0x00000010` | 60 incomplete |
  | `p_unkcrit` with `--cacert intA.pem` | 60 `error 0x08000100` | 60 incomplete |
  | `--cacert intReqPol.pem` / `intInhAny.pem` | 60 `error 0x02000000` | 60 incomplete |
  | `--cacert noBC.pem` | **0** | 60 incomplete |
  | `--cacert pl0sub.pem` | **0** | 60 incomplete |

- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.ChainErrors.cs`, `CaCertificateFileAnchorsChain`: it requires every status other than "missing root" to be absent across the whole chain, including elements above the anchor, and maps every failure to "incomplete".
- **Acceptance check:** the `noBC` and `pl0sub` commands exit 0, and the `noCertSign` command prints `schannel: error 0x00000010`.

### STD-205: Windows, intermediate anchor: a CRL distribution point that redirects to `file://` aborts the handshake with exit 35

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** HTTPS CRL fetching, Windows build.
- **Setup:** leaf `c_redirhttps_rev` under `intCRL.pem`, CDP `http://127.0.0.1:31080/rh/a.crl`, which answers `302 Location: file:///<dir>/c/rc.crl`.
- **Repro:** `curl -sS https://localhost:<port>/ --cacert intCRL.pem`, and the same with `--ssl-revoke-best-effort`.
- **Expected (REF):** exit 60 `schannel: the revocation status is unknown`; with `--ssl-revoke-best-effort`, exit 0.
- **Actual (.NET):** exit 35 `schannel: failed to receive handshake, SSL/TLS connection failed` in both cases. `--log-level warning` logs no "CRL … could not be fetched" line, so the exception escapes the fetch's catch. With `--cacert root.pem` the port matches REF.
- **Likely location:** `RevocationListDownload.Fetch` / `ServerCertificateVerification.AnchorRevocation.cs` `TryFetchRevocationList`: the catch filter misses the exception thrown for a redirect to a non-HTTP scheme.
- **Acceptance check:** the repro exits 60 "the revocation status is unknown", and exits 0 with `--ssl-revoke-best-effort`.

### STD-206: Windows, intermediate anchor: one distribution point with two URIs, the first a clean CRL and the second a revoking one, is refused as revoked

- **Severity:** Low · **Confidence:** Probable (1 run plus code reading) · **Area:** HTTPS CRL revocation, Windows build.
- **Setup:** leaf `ia_cleanfirst_rev` under `intCRL.pem` with one DistributionPoint whose fullName lists `http://127.0.0.1:31080/c/clean_ia.crl` (valid, does not list the leaf) then `http://127.0.0.1:31080/c/two.crl` (lists the leaf).
- **Repro:** `curl -sS https://localhost:<port>/ --cacert intCRL.pem`
- **Expected (REF):** exit 0 — Windows uses the first URI that yields a valid CRL; with `--cacert root.pem` the port also exits 0.
- **Actual (.NET):** exit 60 `…has been revoked`.
- **Likely location:** `ServerCertificateVerification.AnchorRevocation.cs` `RevocationOf`: it fetches every URI of a point and ORs the results; the URIs of one point are alternatives for the same CRL.
- **Acceptance check:** the repro exits 0.

### STD-207: Linux: the cookie jar (`-c`), `--hsts` and `--alt-svc` files are rewritten in place, keeping a world-writable mode and writing through a symlink

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** state-file writing, Linux build.
- **Mocks:** HTTP on 127.0.0.1:32080 with `/cookie?s=<Set-Cookie value>`; HTTPS on localhost:32443 (self-signed `cert.pem`) whose `/hsts` sends `Strict-Transport-Security`, `Alt-Svc` and the given cookie.
- **Repro** (umask 022):
  - `for f in jar hsts alt; do : > $f.txt; chmod 666 $f.txt; done; curl -s --cacert cert.pem -o /dev/null -c jar.txt --hsts hsts.txt --alt-svc alt.txt "https://localhost:32443/hsts?s=a%3D1"; stat -c '%n %a %i' *.txt`
  - `rm jar.txt; mkdir -p other; ln -s other/victim.txt jar.txt; curl -s -c jar.txt -o /dev/null "http://127.0.0.1:32080/cookie?s=b%3D1"; stat -c %F jar.txt; cat other/victim.txt`
- **Expected (REF2):** all three files get a new inode and mode 0644 (written to a temp file and renamed, with the umask applied). The symlinked `jar.txt` is replaced by a regular file; the link target receives no cookies.
- **Actual (.NET Linux):** same inode, mode stays 0666. The symlink is kept and the full cookie jar (or HSTS cache) is written through it into `other/victim.txt`. `--etag-save` and `-o` behave the same in both clients (written in place).
- **Likely location:** the save paths of the cookie jar (`Curl.Cookies.UnitLibrary`), HSTS and alt-svc stores. Write to a temp file in the same directory and `rename()` it over the target, as libcurl's `Curl_fopen` does.
- **Acceptance check:** after the first command, `stat -c %a jar.txt hsts.txt alt.txt` prints `644` three times with new inodes; after the second, `stat -c %F jar.txt` prints `regular file` and `other/victim.txt` holds no cookie.

### STD-208: corrupt zlib-wrapped `deflate` gives a generic message and leaves partly decoded bytes in the `-o` file

- **Severity:** Low · **Confidence:** Confirmed (Linux 2 runs, Windows 1) · **Area:** HTTP `--compressed`. Both platforms.
- **Mock:** `/enc?t=deflate&garbage=1` answers `Content-Encoding: deflate` with `zlib.compress(b"The quick brown fox…")` where garbage bytes are inserted after byte 10.
- **Repro:** `curl -sS --compressed -o o.txt "http://127.0.0.1:32080/enc?t=deflate&garbage=1"; echo $?; cat o.txt`
- **Expected (REF 8.22 and REF2):** `curl: (61) Error while processing content unencoding: invalid stored block lengths`, exit 61, and no `o.txt` is created.
- **Actual (.NET):** `curl: (61) Unrecognized or bad HTTP Content or Transfer-Encoding`, exit 61, and `o.txt` exists holding `The q` (the bytes decoded before the error). The gzip form of the same corruption already matches REF.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpContentDecoder.cs` / `HttpContentCodingDecoder.cs`: the zlib-wrapper deflate path falls back to the generic bad-encoding error and writes output before the error is detected.
- **Acceptance check:** the repro prints REF's message, exits 61, and `o.txt` does not exist.

### STD-209: `-J` with a Content-Disposition filename of `conin$` exits 2 with ".NET" text "Cannot access a closed file."; curl exits 23

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** HTTP `-O -J` output file handling, Windows build.
- **Mock:** an HTTP server whose `/cd/<urlsafe-base64>` answers 200 with `Content-Disposition: <decoded value>` and body `DATA\n`.
- **Repro** (in an empty directory): `curl -sS -OJ http://127.0.0.1:34000/cd/YXR0YWNobWVudDsgZmlsZW5hbWU9ImNvbmluJCI -w "[%{filename_effective} %{exitcode}]\n" < NUL` (the path encodes `attachment; filename="conin$"`).
- **Expected (REF 8.22.0):** stderr `curl: (23) Failed writing body`, stdout `[conin$ 23]`, exit 23.
- **Actual (.NET):** stderr `curl: (2) Cannot access a closed file.` (an ObjectDisposedException message), no `-w` output, exit 2. Plain `-o conin$` correctly exits 23.
- **Likely location:** the `-J` path in `Curl.Engine.UnitLibrary/EngineToolTransferOutputs.cs` (the remote-header-name stream wrapping): the stream is disposed after the open or write fails and is then used again.
- **Acceptance check:** the repro exits 23, prints `[conin$ 23]` on stdout, and stderr contains no .NET exception text.

### STD-210: after a `--fail-with-body` HTTP error, `--retry` opens a new connection where curl reuses the kept-alive one (`%{num_connects}` 1 vs 0)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP retry, connection reuse, write-out. Windows build.
- **Mock:** `/flaky/<key>/<n>/<code>` answers `<code>` with a body (keep-alive, Content-Length) for the first n hits, then 200; `/reset/<key>` clears the counter.
- **Repro:** `curl -s http://127.0.0.1:34000/reset/x`, then `curl -sv --retry 2 --retry-delay 1 --retry-all-errors --fail-with-body http://127.0.0.1:34000/flaky/x/1/500 -w "%{num_connects} %{num_retries}\n"`
- **Expected (REF):** `* Connection #0 … left intact`, then `* Reusing existing http: connection`, last line `0 1`.
- **Actual (.NET):** `* closing connection #0`, then a new connection (`Connection #1`), last line `1 1`. Data and exit code match. With plain `-f` both close the connection, as expected.
- **Likely location:** the HTTP fail/retry handling in the engine: the `--fail-with-body` path closes the connection although it has read the whole body.
- **Acceptance check:** the repro prints `Reusing existing http: connection` and ends with `0 1`.

### STD-211: NTLM through an NTLM proxy: when the origin handshake cannot complete, the port returns the 401 body with exit 0; curl keeps negotiating and fails with exit 47

- **Severity:** Low · **Confidence:** Probable (2 runs Windows, 1 run Linux; the trigger is a proxy that opens a new upstream connection for every request) · **Area:** HTTP NTLM through an NTLM proxy. Both platforms.
- **Mock:** an NTLM proxy on 127.0.0.1:33013 that verifies NTLMv2 and forwards each request on a new upstream connection; an NTLM origin on 127.0.0.1:33000 `/ntlm` that keeps handshake state per connection (so the Type 3 never matches a Type 2 on the same connection).
- **Repro:** `curl -sS -w "%{http_code}\n" -x http://127.0.0.1:33013 -U user:pass --proxy-ntlm -u user:pass --ntlm http://127.0.0.1:33000/ntlm; echo $?`
- **Expected (REF 8.22.0 and REF2 8.18.0):** about 50 authentication rounds, then `curl: (47) Maximum (50) redirects followed`, `%{http_code}` 407, exit 47.
- **Actual (.NET, Windows and Linux):** after one failed Type 3 it prints the origin's 401 body (`type3 without type2 on this conn`), `%{http_code}` 401, exit 0.
- **Likely location:** the auth retry loop (`Curl.Authentication.UnitLibrary/RankedHttpAuthenticator.cs`) and the HTTP transfer logic that counts auth rounds against `--max-redirs`.
- **Acceptance check:** the repro exits 47 with `Maximum (50) redirects followed`.

### STD-212: `%{http_connect}` is 000 for FTP, FTPS, SFTP, SCP, DICT, TELNET and GOPHER through `--proxytunnel`; for DICT, TELNET and GOPHER the CONNECT status lands in `%{response_code}`

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out over an HTTP CONNECT tunnel, non-HTTP protocols. Windows build.
- **Mocks:** an HTTP proxy on 127.0.0.1:35080 that tunnels CONNECT (and answers other methods with 200); an FTP server on 127.0.0.1:35021 (user `x`, password `p`, file `ten.txt`); optionally an SFTP server on 127.0.0.1:35122 (user `pw`, password `secret`).
- **Repro:**
  - `curl -sS -x http://127.0.0.1:35080 --proxytunnel -o NUL -w "%{http_connect}|%{response_code}|%{num_connects}\n" ftp://x:p@127.0.0.1:35021/ten.txt`
  - `curl -sS -x http://127.0.0.1:35080 --proxytunnel -o NUL -w "%{http_connect}|%{response_code}\n" -u pw:secret --hostpubsha256 <fp> sftp://127.0.0.1:35122/ten.txt`
  - `curl -sS -m 5 -x http://127.0.0.1:35080 -p -o NUL -w "%{http_connect}|%{response_code}|%{http_code}\n" dict://127.0.0.1:35080/x`
- **Expected (REF 8.22.0):** FTP `200|226|2`; FTP with `-P -` `200|226|1`; FTPS (`--ssl-reqd`) `200|226|2`; SFTP and SCP `200|000|1`; DICT, TELNET, GOPHER (time out, exit 28 in both) `200|000|000`.
- **Actual (.NET):** FTP `000|226|2`; FTP `-P -` `000|226|1`; FTPS `000|226|2`; SFTP/SCP `000|000|1`; DICT/TELNET/GOPHER `000|200|200`. Exit codes, stdout and tunnel traffic match. HTTP targets are correct (`200|200`).
- **Likely location:** only `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs` copies `ConnectResult.ProxyConnectResponseCode` into `TransferReport.ProxyConnectResponseCode` (mapped to `%{http_connect}` in `Curl.Output.UnitLibrary/WriteOutTransferInfo.cs`); the FTP, SSH, DICT, TELNET and GOPHER handlers never set it. The DICT/TELNET/GOPHER `response_code=200` likely comes from the CONNECT status line being recorded as a response header (`Curl.Engine.UnitLibrary/TransferHeaderStore.cs`, `ManagedEasyTransfer.Finish.cs` `ResponseCodeOf`). Carry the connect code through a shared path for every protocol.
- **Acceptance check:** the FTP repro prints `200|226|2`; the DICT repro prints `200|000|000`.

### STD-213: WebSocket: on a protocol error (exit 56), `%{size_download}` counts the rejected frame's bytes; curl reports 0

- **Severity:** Low · **Confidence:** Confirmed (2 runs, 9 error kinds) · **Area:** ws / wss, Windows build.
- **Mock:** a WebSocket server on 127.0.0.1:36140 whose path picks the bad frame: `/masked` (a masked server frame), `/rsv` (RSV1 set), `/badop` (opcode 3), `/huge` (2^63 length), `/ctrlfrag` (non-FIN ping), `/ctrlbig` (200-byte ping), `/cont` (orphan continuation), `/interleave` (interrupted fragmented message).
- **Repro:** `curl -sS -w '[%{exitcode} %{size_download}]' ws://127.0.0.1:36140/masked`, and the same for the other paths.
- **Expected (REF):** `[56 0]` with `curl: (56) [WS] masked input frame` (or the matching message) for every path.
- **Actual (.NET):** the same message and exit 56, but `size_download` is 18, 10, 7, 14, 14, 8, 209, 10 and 13 for `/masked`, `/rsv`, `/badop`, `/huge`, a second huge-length variant, `/ctrlfrag`, `/ctrlbig`, `/cont` and `/interleave` — the bytes of the rejected frame. Error text, stdout and the `-o` file match.
- **Likely location:** `Curl.WebSocket.UnitLibrary/WsFrameDecoder.cs` / `WsDecodedFrames.cs`: bytes are added to the download size before the frame is validated.
- **Acceptance check:** `curl -sS -w '[%{exitcode} %{size_download}]' ws://127.0.0.1:36140/masked` prints `[56 0]`.

### STD-214: MQTT subscribe timeout message shows the wrong "out of" total

- **Severity:** Low · **Confidence:** Probable · **Area:** MQTT, Windows build.
- **Setup:** Mosquitto 2 with retained messages of 19, 20, 313 and 70007 bytes under topics `r/…`.
- **Repro:** `curl -sS -m 3 'mqtt://127.0.0.1:36884/r/%23'`
- **Expected (REF):** `curl: (28) Operation timed out after … with 70007 out of 70007 bytes received`.
- **Actual (.NET):** `… with 70359 out of 70007 bytes received`; with more retained messages it printed `70385 out of 13`. Stdout, the `-o` file and `%{size_download}` are identical to REF.
- **Likely location:** the MQTT handler's progress/expected-size reporting (the "out of" value is taken from one message's remaining length while the received count spans all messages, including MQTT framing).
- **Acceptance check:** the repro's timeout message shows the same two numbers as REF.

---

## Part B — .NET extension protocols and options

Judged against the port's own documentation (`curl --extended-help`, `Documentation/`, ADRs) and its handling of original protocols; never against C curl.

### EXT-121: `--zsync` writes a file whose SHA-1 differs from the control file and exits 0

- **Severity:** Medium (the documented integrity guarantee is bypassed) · **Confidence:** Confirmed (3 runs) · **Area:** zsync (`Curl.Extension.DeltaDownload`), Windows build.
- **Setup:** an HTTP server on 127.0.0.1:37200 that serves `f.bin` (10000 random bytes) with Range support; under `/tamper/f.bin` it flips byte 100 in every response, ranged or not. `f.zsync` has headers `zsync: 0.6.2`, `Filename: f.bin`, `Blocksize: 2048`, `Length: 10000`, `Hash-Lengths: 1,4,16`, `SHA-1: <SHA-1 of the real f.bin>`, followed by block checksums. `empty.seed` is an empty file.
- **Repro:** `curl -sS --zsync f.zsync --zsync-seed empty.seed http://127.0.0.1:37200/tamper/f.bin -o z2.bin -w "%{http_code}\n"; echo $?; sha1sum z2.bin`
- **Expected (ADR-1092):** on a SHA-1 mismatch the transfer runs again "so the output is never a wrong file"; the result must match the control file's SHA-1, and if it still does not, the transfer fails (for example exit 61, as `--checksum` does) without leaving a wrong file.
- **Actual (.NET):** prints `200`, exit 0; `z2.bin`'s SHA-1 (`88364691…`) differs from the control file's (`df606a73…`). The server log shows `Range: bytes=0-9999`, then a plain GET whose result is written without being checked.
- **Likely location:** `Curl.Extension.DeltaDownload.UnitLibrary/DeltaDownloadTransferHook.cs`, the fallback path that "runs the transfer again as curl runs it" (near the `SHA1.HashData` comparison).
- **Acceptance check:** the repro exits non-zero with a SHA-1 mismatch message and does not leave a wrong `z2.bin`; the untampered URL `http://127.0.0.1:37200/f.bin` still exits 0 with a byte-identical file.

### EXT-122: s3:// and az:// silently ignore `-r` and `-C`; `-C -` appends the whole object to the partial file

- **Severity:** Medium (data corruption with exit 0) · **Confidence:** Confirmed (s3 2 runs, az 2 runs) · **Area:** s3, az storage schemes. Windows build.
- **Setup:**
  - SeaweedFS: `docker run -d --name sw -p 37000:8333 -v <dir>:/cfg chrislusf/seaweedfs server -s3 -s3.config=/cfg/s3.json` with an identity `AKADMIN` / `SECRETadmin123` (Admin). Create the bucket: `curl -X PUT --aws-sigv4 aws:amz:us-east-1:s3 -u AKADMIN:SECRETadmin123 http://127.0.0.1:37000/bkt`.
  - Azurite: `docker run -d --name azurite -p 37010:10000 -v <dir>/pki:/pki mcr.microsoft.com/azure-storage/azurite azurite-blob --blobHost 0.0.0.0 --loose --cert /pki/srv.pem --key /pki/srv.key`, with container `ctr`.
  - `small.bin` is 1000 bytes (byte i = (i*7+3) % 256), uploaded to both with `-T`.
- **Repro (s3):** with `AWS_ENDPOINT_URL=http://127.0.0.1:37000`, `AWS_ACCESS_KEY_ID=AKADMIN`, `AWS_SECRET_ACCESS_KEY=SECRETadmin123`:
  - `curl -sS -r 10-19 s3://bkt/small.bin -o r.bin` → `r.bin` is 1000 bytes, exit 0.
  - `head -c 300 small.bin > part.bin && curl -sS -C - s3://bkt/small.bin -o part.bin` → `part.bin` is 1300 bytes (the 300-byte prefix plus the whole object), exit 0. `-C 300` does the same.
- **Repro (az):** `curl -sS --cacert pki/ca.pem --ssl-no-revoke -u "devstoreaccount1:Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==" -C - az://127.0.0.1:37010/devstoreaccount1/ctr/small.bin -o part.bin` → 1300 bytes, exit 0. With `-r 10-19` it writes 1000 bytes.
- **Expected:** ADR-1249 says a storage scheme must not send a request other than the one it reports; ADR-1105 lists ranges as not implemented. So `-r` / `-C` must either be honoured (a `Range` header on GetObject / Get Blob) or refused with exit 4 before any request, as `-I` and `-X` already are for these schemes.
- **Actual (.NET):** both options are silently ignored; with `-C` the output file is corrupted and the exit code is 0.
- **Likely location:** `Curl.Extended.Protocol.S3.UnitLibrary/Client/S3RequestMethod.cs` and `Curl.Extended.Protocol.AzureStorage.UnitLibrary/Client/AzureStorageRequestMethod.cs` (`RefusalOf`). gs:// and oci:// probably share the gap (not tested).
- **Acceptance check:** after the `head -c 300` setup, `curl -sS -C - s3://bkt/small.bin -o part.bin` either leaves `part.bin` byte-identical to `small.bin` (1000 bytes) or exits 4 naming the unsupported option; `curl -sS -r 10-19 s3://bkt/small.bin` writes exactly 10 bytes or exits 4. The same for az.

### EXT-123: `--dpop` with an `--oauth2-*` flow sends the flow's token as `Authorization: Bearer`, with a DPoP proof that has no `ath`

- **Severity:** Medium (the token is never key-bound, defeating the option's purpose) · **Confidence:** Confirmed (2 runs) · **Area:** `--dpop` + OAuth2 flows. Windows build.
- **Setup:** a mock OAuth2 server on 127.0.0.1:37100 with a device-authorization endpoint `/device`, a token endpoint `/token` (issues `access_token=ACC-DEVICE`, `token_type=Bearer`) and resources `/res*` that log the `Authorization` and `DPoP` headers; `openssl ecparam -name prime256v1 -genkey -noout -out dpop.pem`.
- **Repro:** `curl -sS --dpop dpop.pem --oauth2-device http://127.0.0.1:37100/token --oauth2-device-url http://127.0.0.1:37100/device --oauth2-client-id cid --oauth2-client-secret csec --oauth2-token-cache tc http://127.0.0.1:37100/res6`
- **Expected:** `--extended-help` says `--dpop` "binds OAuth 2.0 access tokens to a key … sends --oauth2-bearer as Authorization: DPoP"; ADR-1145 says the proof carries `ath` "when an access token is sent"; RFC 9449 §4.2 makes `ath` mandatory when a token is presented. So the request should carry `Authorization: DPoP ACC-DEVICE` and a proof with `ath` (and, per RFC 9449 §5, the token request itself should carry a proof), or the combination should be refused with a clear error.
- **Actual (.NET):** the resource sees `Authorization: Bearer ACC-DEVICE` and a `DPoP` proof whose payload is `{"jti":…,"htm":"GET","htu":"http://127.0.0.1:37100/res6","iat":…}` with no `ath`; the token request carries no proof. Exit 0. Control: `--dpop dpop.pem --oauth2-bearer XTOK` correctly sends `Authorization: DPoP XTOK` with `ath`. A server that issues `token_type: DPoP` is refused with exit 8.
- **Likely location:** `Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2TransferHook.cs` (hard-coded `Authorization: Bearer`; `token_type` must be `Bearer`) and `Curl.Extension.Dpop.UnitLibrary/DpopProof.cs` (computes `ath` only for `--oauth2-bearer` or a `-H Authorization: DPoP` header).
- **Acceptance check:** the repro logs `Authorization: DPoP ACC-DEVICE` and a DPoP payload containing `"ath":"<base64url SHA-256 of ACC-DEVICE>"`; or the command fails with a message naming the unsupported combination.

### EXT-124: xmpp / xmpps silently replace invalid UTF-8 in the `-T` / `--data-binary` message body with U+FFFD and exit 0

- **Severity:** Medium (silent data change) · **Confidence:** Confirmed (3 runs) · **Area:** xmpp, xmpps. Windows build.
- **Setup:** Prosody (`prosody/prosody`, domain `localhost`, STARTTLS with a test CA), users `bob` / `bobpw` and `carol` / `carolpw` (`prosodyctl register`), client port mapped to 38222.
- **Repro:**
  - `printf 'caf\xe9 latin1' > l1.bin`
  - `curl -sS --ssl-no-revoke --cacert ca.pem -u bob:bobpw -T l1.bin xmpp://localhost:38222/carol@localhost -w "[%{exitcode}]\n"`
  - `docker exec <prosody> cat /var/lib/prosody/localhost/offline/carol.list`
- **Expected:** `Documentation/Conformance/Extended/Xmpp.md`: "`-T file` publishes like `-d`: the file's bytes become the message `<body/>`". The port already refuses a body it cannot carry exactly (a control character gives `curl: (43) XMPP stanza holds a character XML 1.0 forbids`). Bytes that are not valid UTF-8 cannot be carried unchanged either, so they should be refused the same way (exit 43).
- **Actual (.NET):** `[0]`; the stored body is `caf\239\191\189 latin1` — `\xe9` became U+FFFD. `\xff\xfe` became two U+FFFD. No warning.
- **Likely location:** `Curl.Extended.Protocol.Xmpp.UnitLibrary/Client/XmppRequests.cs` (~line 49): `Encoding.UTF8.GetString(data.Span)` replaces invalid bytes. Use `new UTF8Encoding(false, throwOnInvalidBytes: true)` and map the exception to exit 43.
- **Acceptance check:** the repro exits 43 with a message naming invalid UTF-8 and nothing is stored for carol; `-d 'café'` (valid UTF-8) still delivers `café`.

### EXT-125: a sigstore certificate whose OIDC-issuer extension (1.3.6.1.4.1.57264.1.8) is not DER exits 2 with a raw .NET ASN.1 exception

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** `--sigstore-*`, Windows build.
- **Setup:** a sigstore bundle `b_good.json` for `small.bin` whose signing certificate carries extension 1.3.6.1.4.1.57264.1.8 as the raw bytes `https://issuer.example` instead of a DER UTF8String; its root is `root.pem`. Serve `small.bin` on `http://127.0.0.1:37200/small.bin`.
- **Repro:** `curl -sS --sigstore-bundle b_good.json --sigstore-identity signer@example.com --sigstore-issuer https://issuer.example --sigstore-root root.pem http://127.0.0.1:37200/small.bin -o s.out`
- **Expected (ADR-1101):** a failed check exits 60 with a `--sigstore-bundle:` message; an unreadable bundle exits 26.
- **Actual (.NET):** `curl: (2) The provided data is tagged with 'Application' class value '8', but it should have been 'Universal' class value '12'.`, exit 2. Nothing is written (safe). The same value DER-encoded verifies; the deprecated raw-string 1.1 OID verifies.
- **Likely location:** `Curl.Extension.Sigstore.UnitLibrary/SigningCertificateIdentity.cs`: the `AsnReader` exception is not caught.
- **Acceptance check:** the repro exits 60 with a `--sigstore-bundle:` message about the issuer (or 26 naming the bundle) and no .NET exception text.

### EXT-126: the conformance docs say "`-d` wins when both are given" with `-T`, but the CLI refuses `-d` with `-T` (exit 2) for grpc and kafka

- **Severity:** Low (docs do not match behavior) · **Confidence:** Confirmed (2 runs each) · **Area:** grpc, kafka (the same sentence is in the stomp, signalr and webtransport docs). Windows build.
- **Repro:**
  - `curl -S -d dwins -T somefile kafka://localhost:38092/dw/0 -w "[%{exitcode}]\n"` (any Kafka broker)
  - `curl -S --grpc-proto demo.proto -d '{"name":"x"}' -T req.json grpc://127.0.0.1:38302/demo.Greeter/Echo` (any gRPC server implementing that method)
- **Expected:** `Documentation/Conformance/Extended/Kafka.md` ("Upload with -T"), `Grpc.md` row Grpc:Http2-Request-16 ("-d wins when both are given (BL-5018)"), `Stomp.md` Send-3, `SignalR.md` and `WebTransport.md` all say the `-d` data is sent; exit 0.
- **Actual (.NET):** `Warning: You can only select one HTTP request method! You asked for both PUT (-T, --upload-file) and POST (-d, --data).`, exit 2, nothing sent. Under `-s` it exits 2 with no message.
- **Likely location:** the command-line request-method conflict check, which applies the HTTP rule to every scheme.
- **Acceptance check:** `curl -sS -d dwins -T somefile kafka://localhost:38092/dw/0` exits 0 and consuming `kafka://localhost:38092/dw/0` prints `dwins`; or the five docs no longer claim `-d` wins.

### EXT-127: Kafka produce to a topic auto-created just after broker start fails with `NOT_LEADER_OR_FOLLOWER` (exit 8); the retriable error is not retried

- **Severity:** Low · **Confidence:** Probable (timing-dependent: 3 of 3 for the first topics created within ~20 s of a fresh broker start, on 2 starts; 0 of 9 once settled) · **Area:** kafka, Windows build.
- **Repro:** start `apache/kafka:3.9.0` (KRaft single node, topic auto-create on, advertised `PLAINTEXT://localhost:38092`); within about 20 s of "Kafka Server started", run `curl -sS -d hello1 kafka://localhost:38092/t1/0 -w "[%{exitcode}]\n"`.
- **Expected:** the `--extended-help` / Kafka docs say an auto-created topic whose leader is not ready is asked about again (up to 10 times, 250 ms apart) and the record is produced, exit 0.
- **Actual (.NET):** `curl: (8) Kafka broker answered error 6 (NOT_LEADER_OR_FOLLOWER) for topic t1 partition 0`, exit 8; the record is not stored. Running the command again succeeds.
- **Likely location:** `Curl.Extended.Protocol.Kafka.UnitLibrary/Client/KafkaClientFlow.cs`: `IsLeaderPending` covers only Metadata errors 3 and 5; `ProduceAsync` turns a Produce-level error 6 (or 5) straight into exit 8. Refresh metadata and retry the produce for these retriable codes within the same attempt budget.
- **Acceptance check:** five runs of `curl -sS -d x kafka://localhost:38092/fresh$i/0` against a freshly started broker all exit 0, and consuming each topic prints `x`.
