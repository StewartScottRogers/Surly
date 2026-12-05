# Curl Fitness Review — 2026-11-26T0704

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-26 07:04 (local; testing ran 05:50–07:00) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `23b62c244d3b30a08e64202107287450e6e77d57` ("Merge pull request #437 from StewartScottRogers/factory/merge-20261125-151637"), 618 commits after the previous reviews' `1e5d591` (155 fix/feat commits) |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `23b62c2`). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2, no Digest SHA-256 (SSPI), SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL, nghttp2, OpenLDAP, libssh2, GSSAPI). Used for the Linux build, HTTP/2, SMB, Digest SHA-256 and Kerberos. Where 8.18 and 8.22 differ, the port was judged against 8.22. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS trust (`--capath`, `--crlfile`, OpenSSL trust blocks), LDAP, HTTP/1.1 and state files, HTTP auth and proxies, FTP/FTPS, SMB, TFTP, mail, and Part B reruns. |
| Test servers | First review using the pinned, smoke-tested real servers in `TestServers.md` (Dovecot 2.3/2.4 with Keycloak OAuth, Samba 4.23, vsftpd, SFTPGo, squid, gost, HAProxy, go-httpbin, Toxiproxy, apache-gssapi + MIT KDC, FreeIPA, Kafka 4.4, ejabberd, dnsdist, dnsproxy, podinfo, Envoy, tusd, SeaweedFS, Azurite, floci-gcp, Keycloak, mock-oauth2-server, and others) alongside the Python mocks. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 5 | 5 | 13 | 23 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 2 | 4 | 6 |

About 3,600 differential and spec cases were run by 8 parallel reviewers, plus orchestrator checks. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all five High findings (STD-161, STD-215, STD-216, STD-217, STD-218) and verified STD-221 and STD-231 directly.

Numbering: new findings continue from the previous reports (STD-215 onward, EXT-128 onward). Still-open and partly fixed findings keep their old IDs.

### Release readiness verdict

**Not ready for a public release yet — but the large majority of earlier work is now fixed.** Of the 66 findings in the two previous reports, **56 are fully fixed**, 9 partly fixed and 1 (STD-200) still open. **11 of the 13 previous blockers are fixed**, including every previous blocker outside Windows revocation.
The remaining Highs are all in one place: the hand-built Windows verification used when `--cacert`/`--proxy-cacert` names a **non-self-signed (intermediate) anchor**. Last round's fixes there (OCSP support, PSS CRLs, missing nextUpdate) opened neighbouring gaps: expired OCSP responders, expired CRLs under `--ssl-revoke-best-effort`, PSS OCSP answers with other salt lengths, and otherName/UPN name constraints, plus the multi-valued-RDN remainder of STD-161. With `--cacert` naming a self-signed root (the Windows chain engine), every one of these cases already matches curl.
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-161 | High | Windows, intermediate anchor: an emailAddress inside a multi-valued subject RDN is not checked against rfc822Name name constraints (partly fixed) |
| STD-215 | High | Windows, intermediate anchor: an OCSP answer signed by an **expired** delegated responder is trusted, even over a CRL that revokes the certificate |
| STD-216 | High | Windows, intermediate anchor + `--ssl-revoke-best-effort`: a certificate listed on an **expired** CRL is accepted |
| STD-217 | High | Windows, intermediate anchor + `--ssl-revoke-best-effort`: an RSA-PSS-signed OCSP "revoked" answer with a salt other than 32 is ignored |
| STD-218 | High | Windows, intermediate anchor: otherName (UPN) name constraints are ignored |
| EXT-116 | Medium | `--dpop` with `--resumable-upload` sends the same DPoP proof (made for `PUT`) on every request (partly fixed) |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-201 | Windows TELNET: a reset after data was written still sometimes ends with exit 0 and loses the server's last line (partly fixed) |
| STD-220 | Linux FTPS fails against vsftpd's default `require_ssl_reuse=YES`; uploads leave a 0-byte file on the server |
| EXT-128 | Percent-escapes that are not valid UTF-8 in extended-protocol URLs are sent literally (`%E9`), so a different Redis key, MQTT topic, NATS subject or queue is used, exit 0 |

**Previous blockers (reports 2026-11-24T0708 and 2026-11-24T1358), status now:**
- FIXED: STD-181, STD-159, STD-184, STD-196, STD-197, STD-198, STD-199, EXT-115, EXT-117, EXT-121, EXT-123.
- PARTLY FIXED: STD-161 (single-valued RDN fixed; multi-valued remains), EXT-116 (now sends `Authorization: DPoP` and a proof, but the proof is reused).
- Previous "before drop-in" items: FIXED — STD-182, STD-202, EXT-118, EXT-122, EXT-124 (`-T` body). PARTLY FIXED — STD-183 (crash gone), STD-201, EXT-120 (fixed for gs and s3 GET/list/DELETE; s3 upload remains). STILL OPEN — STD-200 (the port's task board marks it Blocked).
- All other previous findings: see "Previous findings, status" at the end of the header.

**Strengths:**
- Windows TLS (~340 cases): every previous revocation and name-constraint High except STD-161's remainder is fixed; ~190 below-anchor revocation cases (OCSP delegated responders, nonces, certificateHold, PSS and ECDSA P-384 CRLs, deltas) and ~45 name-constraint cases (URI, IPv4/IPv6 prefixes, directoryName encodings) match Schannel exactly.
- Linux TLS and LDAP (~230): OpenSSL `TRUSTED CERTIFICATE` trust/reject handling identical to OpenSSL curl in ~50 cases; LDAP SASL mechanism choice and bytes on the wire identical to REF2 for 10 mechanisms; no cleartext password for any malformed `--login-options`.
- HTTP auth and proxies (~230, Windows and Linux): no credential leaked across 19 redirect-and-proxy combinations including HTTPS and SOCKS5 proxies; real squid, gost, HAProxy, go-httpbin Digest and apache-gssapi NTLM/Kerberos all match curl.
- HTTP/CLI (~1,800): the 549-case and 551-case regression sweeps from earlier runs match; ~90 `-J` names; ~120 retry/resume/fail cases; Toxiproxy truncation and reset exit codes and partial files match.
- File transfer (~190): SMB1 against real Samba 4.23 byte-identical on both builds; SFTP/SCP against three SSH servers including SFTPGo's two-round keyboard-interactive; TFTP against tftp-hpa.
- Mail (~160): OAuth (OAUTHBEARER, XOAUTH2) end to end against Dovecot 2.4 with real Keycloak tokens; every `--oauth2-bearer` neighbour of STD-199 matches curl.
- Part B (~300): resumable upload resumes byte-exact after a cut against real tusd; real Keycloak issued and validated a DPoP-bound token; s3/gs ranges byte-exact; gRPC against podinfo (reflection v1); binary payloads byte-exact over Redis, MQTT 5, NATS and STOMP.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for the areas in the run header. macOS and arm64 were not tested.
- Windows revocation cases where OCSP and a CRL disagree, or two CRLs disagree, could not be compared reliably: Schannel answers from a revocation cache that `certutil -urlcache … delete` does not clear. None were reported.
- Not tested: Kerberos/Negotiate from Windows (SSPI refuses on a non-domain PC), DNS over QUIC (the port uses only the system store; no publicly trusted DoQ test server), Stalwart mail (never became healthy), HTTP/3 (no reference client), Part B on Linux beyond the reruns noted, IIS.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Previous findings, status (reports 2026-11-24T0708 and 2026-11-24T1358)

- **FIXED (Part A, 42):** STD-123, STD-124, STD-159, STD-162, STD-163 (see note), STD-168, STD-169, STD-173, STD-176, STD-177, STD-179, STD-180, STD-181, STD-182, STD-184, STD-185, STD-186, STD-187, STD-188, STD-189, STD-190, STD-191, STD-192, STD-193, STD-194, STD-195, STD-196, STD-197, STD-198, STD-199, STD-202, STD-203, STD-204, STD-205, STD-206, STD-207, STD-209, STD-210, STD-211, STD-212, STD-213, STD-214.
  - Note on STD-163: the port now exits 0 (the acceptance check), but Schannel itself was non-deterministic on this shape (revocation cache), so it is treated as fixed without a stronger claim.
- **PARTLY FIXED (Part A):** STD-111, STD-161, STD-183, STD-201, STD-208 — each has its own block below.
- **STILL OPEN (Part A):** STD-200.
- **FIXED (Part B, 14):** EXT-108, EXT-109, EXT-114, EXT-115, EXT-117, EXT-118, EXT-119, EXT-121, EXT-122, EXT-123, EXT-124 (`-T`/`--data-binary` body), EXT-125, EXT-126 (docs now match, ADR-1369), EXT-127.
- **PARTLY FIXED (Part B):** EXT-097, EXT-111, EXT-116, EXT-120 — each has its own block below.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged (only an internal type was renamed to `ExtendedProtocolHandlers`).
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

## Part A — Original C curl protocols

### Shared test PKI for the Windows TLS findings (STD-161, STD-215, STD-216, STD-217, STD-218, STD-229, STD-230)

These findings share one harness. A self-signed `root.pem` signs every intermediate: `intOC3.pem` (OCSP tests), `intCR3.pem` (CRL tests), and name-constraint CAs `ncExclEmail5.pem` (critical, excluded rfc822Name `other.org`), `ncExclEmail.pem`, `ncPermEmail.pem` (permitted rfc822Name `example.com`), `ncExclUpn.pem` (excluded otherName UPN `evil.test`) and `ncPermUpn.pem` (permitted UPN `evil.test`). Plain HTTP servers on `127.0.0.1:21380`–`21382` serve CRLs and answer OCSP; each leaf has SAN `DNS:localhost, IP:127.0.0.1, IP:::1` unless stated and is served by its own TLS server answering `hello <leaf>`. Every leaf is in the Windows test only under the intermediate anchor named; **with `--cacert root.pem` (the Windows chain engine) the port matches curl in every case**.
**Windows caches fetched CRL and OCSP responses for all processes**: before each run, delete every cached `127.0.0.1:213xx` URL (`certutil -urlcache <url> delete`), or REF's cached answers leak into the port's run. The reviewer's generators are `gen3.py`/`gen4.py`/`gen5.py` and the comparison script `cmp.sh`.

### STD-161: Windows: an emailAddress inside a multi-valued subject RDN is not checked against rfc822Name name constraints (PARTLY FIXED)

- **Severity:** High · **Confidence:** Confirmed (4 leaves, direct and proxy; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy name constraints, Windows build, intermediate anchor.
- **What is fixed:** an emailAddress in a single-valued RDN is now checked (old leaves `em_subj`, `xem_subj`, `xem_case`, `xemd_sub`, `pxem_subj` match curl).
- **Certificates:** CA `ncExclEmail5.pem` (critical nameConstraints, excluded rfc822Name `other.org`). Leaf `m_mvrdn`: subject `emailAddress=evil@other.org+CN=localhost` (one multi-valued RDN). Leaf `m_mvrdn_o`: subject `O=x+emailAddress=evil@other.org, CN=localhost`. Both have a CDP to a clean CRL. Control `m_ok`: multi-valued RDN with `good@example.com`.
- **Repro:**
  - `curl -sS --cacert ncExclEmail5.pem https://localhost:<port of m_mvrdn>/`
  - `curl -sS -x https://localhost:<port of m_mvrdn> --proxy-cacert ncExclEmail5.pem http://target.invalid/`
- **Expected (REF 8.22.0 Schannel):** `curl: (60) schannel: error 0x00008000`, exit 60.
- **Actual (.NET):** `hello m_mvrdn`, exit 0 (same for `m_mvrdn_o`, direct and proxy). The control `m_ok` exits 0 in both.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`. A comment (~line 72) says "emailAddresses in a multi-valued relative name are read in the OpenSSL build only", and the Schannel path calls `ListSingleValuedAttributes(leaf, EmailAddressOid)`. CryptoAPI does read multi-valued RDNs; read them on the Windows path too.
- **Acceptance check:** `curl -sS --cacert ncExclEmail5.pem https://localhost:<port of m_mvrdn>/` exits 60 with `schannel: error 0x00008000` (also via `--proxy-cacert`); `m_ok` still exits 0.

### STD-215: Windows: an OCSP answer signed by an expired delegated responder is trusted below an intermediate anchor

- **Severity:** High · **Confidence:** Confirmed (2 leaves, direct and proxy; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy OCSP, Windows build, intermediate anchor. Next to last round's STD-196 fix (OCSP support).
- **Certificates:** `intOC3.pem` under `root.pem`. Delegated responder `r3_expired`: issued by intOC3, EKU `id-kp-OCSPSigning`, OCSPNoCheck, notBefore now−30 days, **notAfter now−2 days**. Leaf `w_respexp_good`: no CDP; AIA OCSP `http://127.0.0.1:21381/ocsp/w_respexp_good`, answering "good", signed by `r3_expired` (included in the response). Leaf `q_respexp_good_crlrev`: the same "good" answer, plus a CDP whose current CRL from intOC3 **lists the leaf as revoked**.
- **Repro:**
  - `curl -sS --cacert intOC3.pem https://localhost:<port of w_respexp_good>/`
  - `curl -sS -x https://localhost:<port of w_respexp_good> --proxy-cacert intOC3.pem http://target.invalid/`
  - `curl -sS --cacert intOC3.pem https://localhost:<port of q_respexp_good_crlrev>/`
- **Expected (REF):** `w_respexp_good`: `curl: (60) schannel: the revocation status is unknown`. `q_respexp_good_crlrev`: `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (.NET):** `hello w_respexp_good` and `hello q_respexp_good_crlrev`, exit 0, direct and proxy — a certificate the CA's own CRL revokes is accepted on the word of an expired responder. (A not-yet-valid responder is accepted by REF too, so that case is not a finding.)
- **Likely location:** `Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, `IsAuthorised`: it checks the responder's EKU, issuer and signature but never its notBefore/notAfter (`OcspCertificateFields` does not carry them). Used by `ServerCertificateVerification.AnchorOcsp.cs` `OcspAnswerOf`. Refuse a delegated responder that is not valid at the check time; the status then falls back to the CRL.
- **Acceptance check:** the `q_respexp_good_crlrev` command exits 60 "…has been revoked"; the `w_respexp_good` command exits 60 "the revocation status is unknown"; a leaf answered by a valid delegated responder still exits 0.

### STD-216: Windows: with `--ssl-revoke-best-effort`, a certificate listed on an expired CRL is accepted below an intermediate anchor

- **Severity:** High · **Confidence:** Confirmed (3 runs; re-verified by the orchestrator) · **Area:** HTTPS CRL revocation, Windows build, intermediate anchor. Next to last round's STD-189 and STD-197 fixes.
- **Certificates:** `intCR3.pem` under `root.pem`. Leaves `k_expired_rev` and `k_expired_good`: CDP `http://127.0.0.1:21380/n/expired.crl`, a CRL from intCR3 with thisUpdate now−10 days and **nextUpdate now−3 days**, which lists `k_expired_rev`.
- **Repro:** `curl -sS --cacert intCR3.pem --ssl-revoke-best-effort https://localhost:<port of k_expired_rev>/`
- **Expected (REF):** `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`, exit 60.
- **Actual (.NET):** `hello k_expired_rev`, exit 0. Without `--ssl-revoke-best-effort`, and in the `--proxy-cacert` form, REF says "has been revoked" and the port "the revocation status is unknown" (both exit 60). Control `k_expired_good`: 60 "unknown" without best-effort and 0 with it, in both.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs`: `IsCurrentListOf` requires `IsUnexpiredAt`, so the expired list becomes Unresolved, which best-effort tolerates. Commit `7d8ac1946` already applies "an expired list that lists the leaf still revokes" to delta CRLs (STD-189), but not to base CRLs.
- **Acceptance check:** the repro exits 60 "…has been revoked"; `k_expired_good` with `--ssl-revoke-best-effort` still exits 0.

### STD-217: Windows: with `--ssl-revoke-best-effort`, an RSA-PSS-signed OCSP "revoked" answer whose salt is not 32 is ignored

- **Severity:** High · **Confidence:** Confirmed (2 runs; re-verified by the orchestrator) · **Area:** HTTPS OCSP, Windows build, intermediate anchor. Next to last round's STD-197 fix (PSS CRLs).
- **Certificates:** leaves under `intOC3.pem`, no CDP, AIA OCSP on `127.0.0.1:21381`. The OCSP responses are signed by intOC3 with RSASSA-PSS (SHA-256, MGF1-SHA256): `w_pss64_rev` — salt 64, "revoked"; `w_pss64_good` — salt 64, "good"; `w_pss0_good` — salt 0, "good".
- **Repro:** `curl -sS --cacert intOC3.pem --ssl-revoke-best-effort https://localhost:<port of w_pss64_rev>/`
- **Expected (REF):** exit 60, "…has been revoked".
- **Actual (.NET):** `hello w_pss64_rev`, exit 0. Without best-effort: `w_pss64_rev` REF "revoked", port "unknown"; `w_pss64_good` and `w_pss0_good` REF exit 0, port exit 60 "the revocation status is unknown". Salt 32 matches REF. The CRL side (commit `8ecf242f5`) already handles any salt.
- **Likely location:** `Curl.Tls.UnitLibrary/OcspSignatureAlgorithm.cs`, `FindRsaPssRule`, reads only the hash, so verification assumes salt = hash length. Verify with the stated salt and MGF hash (the CRL path's `RsaPssSignatureParameters` / `RsaPssVerification`).
- **Acceptance check:** the repro exits 60 "…has been revoked"; `curl -sS --cacert intOC3.pem https://localhost:<port of w_pss64_good>/` exits 0.

### STD-218: Windows: otherName (UPN) name constraints are ignored below an intermediate anchor

- **Severity:** High · **Confidence:** Confirmed (2 runs each; re-verified by the orchestrator) · **Area:** HTTPS name constraints, Windows build, intermediate anchor.
- **Certificates:** `ncExclUpn.pem` (critical nameConstraints, excluded `otherName:UPN:evil.test`) issues leaf `o_x_upn` with SAN `DNS:localhost, IP:127.0.0.1, otherName:UPN:user@evil.test`. `ncPermUpn.pem` (permitted `UPN:evil.test`) issues leaf `o_p_bad` with UPN `user@good.test`. Controls `o_x_ok` / `o_p_ok` carry compliant UPNs.
- **Repro:**
  - `curl -sS --cacert ncExclUpn.pem --ssl-no-revoke https://localhost:<port of o_x_upn>/`
  - `curl -sS --cacert ncPermUpn.pem --ssl-no-revoke https://localhost:<port of o_p_bad>/`
- **Expected (REF):** exit 60 with `schannel: error 0x00008000` (excluded) and `schannel: error 0x00004000` (not permitted).
- **Actual (.NET):** `hello o_x_upn` / `hello o_p_bad`, exit 0. The controls exit 0 in both.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`: `SchannelOtherNameTags = [DirectoryNameTag, EmailTag, UriTag]` has no otherName `[0]`. Match UPN (`1.3.6.1.4.1.311.20.2.3`) as CryptoAPI does, or refuse a chain carrying a constraint type the port does not evaluate.
- **Acceptance check:** both repro commands exit 60 with the codes above; `o_x_ok` exits 0.

### STD-200: IMAP/POP3 SASL DIGEST-MD5 fails against Dovecot because the quoted `algorithm="md5-sess"` is not recognised (STILL OPEN)

- **Severity:** Medium · **Confidence:** Confirmed (more than 6 runs on Windows, 2 on Linux) · **Area:** IMAP / POP3 SASL, both platforms. The port's task board lists this task as Blocked.
- **Server:** `dovecot/dovecot:2.3.21` with a `conf.d` file holding `auth_mechanisms = plain login cram-md5 digest-md5 scram-sha-1 scram-sha-256 apop` and `disable_plaintext_auth = no`: `docker run -d --name dovecot -v <dir>:/etc/dovecot/conf.d:ro -p 127.0.0.1:26143:143 -p 127.0.0.1:26110:110 dovecot/dovecot:2.3.21` (any user, password `pass`). Its challenge is `realm="",nonce="…",qop="auth",charset="utf-8",algorithm="md5-sess"`.
- **Repro:**
  1. `curl -sS -u alice:pass imap://127.0.0.1:26143/`
  2. `curl -sS -u alice:pass pop3://127.0.0.1:26110/`
  3. `curl -sS -u alice:wrong imap://127.0.0.1:26143/`
  4. `curl -sS -u alice:pass --login-options AUTH=DIGEST-MD5 pop3://127.0.0.1:26110/`
- **Expected (REF 8.22.0 Windows and REF2 8.18 Linux):** 1: `* LIST (\HasNoChildren) "/" INBOX`, exit 0. 2 and 4: exit 0. 3: `curl: (67) Login denied`.
- **Actual (.NET):** Windows: every command `curl: (94) An authentication function returned an error` (including the wrong password); it sends `AUTHENTICATE DIGEST-MD5`, receives the challenge and never answers. Linux: 1 and 2 give `curl: (67) Login denied`.
- **Likely location:** `Curl.Authentication.UnitLibrary/SaslDigestMd5.cs`: `NonceSspiAccepts` and `AnswerAsCurl` read directives with `ValueAfter(text, "algorithm=", ',')`, which keeps the quotes around `md5-sess`; the `charset` check misses the quoted form the same way. Strip surrounding quotes from directive values.
- **Acceptance check:** command 1 prints `* LIST (\HasNoChildren) "/" INBOX` and exits 0 on Windows and Linux; command 2 and 4 exit 0; command 3 exits 67.

### STD-201: Windows TELNET: a reset after data was written still sometimes ends with exit 0 and loses the server's last line (PARTLY FIXED)

- **Severity:** Medium (silent truncation with a success exit code) · **Confidence:** Confirmed (port gave `0/7` in 5 of about 40 runs; REF never, in about 32) · **Area:** TELNET, Windows build.
- **What is fixed:** the old acceptance check passes (no run writes nothing with exit 0).
- **Mock server:** on `127.0.0.1:26120`: sends `IAC DO TTYPE`, `DO NEW-ENVIRON`, `DO NAWS`, `DO XDISPLOC`, waits 0.3 s, sends the `SB … SEND` requests and `login: `, then reads; on `quit` it sends `\r\nbye N\r\n\xff\xffff\r\n` and closes while client data is still unread, so the close becomes a reset (reviewer script `misc_d6.py telnet 26120`). `tq.txt` contains `hello quit`.
- **Repro:** `for i in $(seq 1 20); do curl -s -m 6 -t TTYPE=vt100 -t XDISPLOC=host:0 -t NEW_ENV=USER,bob -T tq.txt telnet://127.0.0.1:26120 -o t.bin -w '%{exitcode}/%{size_download} '; done`
- **Expected (REF 8.22.0):** only `0/22`, `56/7` or `55/0` — when the reset destroys the `bye` data after `login: ` was written, curl exits 56.
- **Actual (.NET):** `0/22`, `56/0` and also `0/7`: exit 0 with only `login: ` written; the `bye …` line is missing. The trace shows `<= Recv data, 7 bytes`, then `* shutting down connection #0`.
- **Likely location:** `Curl.Original.Protocol.Telnet.UnitLibrary/TelnetOutbox.cs`, `FailedReadIsReceiveError` (`!runsOnWindows || writeFailed || (writeTried && bytesWritten == 0)`), with `TelnetProtocolHandler.FailedReadResult`: on Windows a reset after any byte was written becomes success. ADR-1352 calls this deliberate ("curl on Windows sees a reset of an idle session as the socket's close event"), but curl 8.22 returns 56 when the reset arrives while the session is active.
- **Acceptance check:** the 20-run loop never prints `0/7`; every run is `0/22` or exits non-zero.

### STD-219: Linux: `--capath` together with `--crlfile` always fails with "unable to get issuer certificate (2)", even when the `--capath` directory holds the self-signed root

- **Severity:** Medium (a valid server is refused; a revoked one gets the wrong reason) · **Confidence:** Confirmed (2 runs, 3 directories × 4 CRL files) · **Area:** HTTPS CRL checks, Linux build. Next to last round's STD-180 fix.
- **Certificates:** self-signed `root.pem` signs `int1.pem`, which signs `leaf1` (SAN `localhost`, `127.0.0.1`); the server sends leaf1 + int1 on port 22101 and answers `hello`. CRL files: `allcrl_empty.pem` (empty root CRL + empty int1 CRL), `allcrl.pem` (int1 CRL revokes leaf1), `int1.crl.pem` (revokes leaf1), `int1_empty.crl`.
- **Repro (WSL, Linux build):**
  - `mkdir /tmp/cpr && cp root.pem /tmp/cpr/ && openssl rehash /tmp/cpr`
  - `curl -sS -w '%{ssl_verify_result}\n' --capath /tmp/cpr --crlfile allcrl_empty.pem https://localhost:22101/`
  - the same with `--crlfile allcrl.pem`, `int1.crl.pem` and `int1_empty.crl`
- **Expected (REF2 8.18 OpenSSL):** `allcrl_empty.pem`: `hello`, `0`, exit 0. `allcrl.pem` and `int1.crl.pem`: `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)`. `int1_empty.crl`: `unable to get certificate CRL (3)`.
- **Actual (.NET Linux):** all four print `curl: (60) SSL certificate OpenSSL verify result: unable to get issuer certificate (2)`, verify result 2, exit 60. The same CRL files with `--cacert root.pem`, `SSL_CERT_DIR=/tmp/cpr`, or `--proxy-capath … --proxy-crlfile` match REF2.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `RevocationListVerdict`, passes the system-store chain to `CertificateRevocationListFile.FirstRefusal`; with `--capath` that chain ends at int1, not the `--capath` root, so the anchor looks non-self-signed and yields `UnableToGetIssuerCertificate`. Use the chain rebuilt against the `--capath` anchors (`RebuildAgainstAnchors`).
- **Acceptance check:** the `allcrl_empty.pem` command prints `hello` and exits 0; the `allcrl.pem` command prints `certificate revoked (23)` and exits 60.

### STD-220: Linux: FTPS fails against vsftpd's default `require_ssl_reuse=YES`; every data transfer exits 18 and uploads leave a 0-byte file

- **Severity:** Medium (an important feature is broken against vsftpd's default; uploads leave an empty file) · **Confidence:** Confirmed (5 runs; TLS 1.3 and `--tls-max 1.2`; download, upload, listing) · **Area:** explicit FTPS, Linux build only (the Windows build works).
- **Server:** `docker run -d --name vsftpds -p 127.0.0.1:25221:21 -p 127.0.0.1:25230-25239:25230-25239 -e PASV_MIN=25230 -e PASV_MAX=25239 -e FTPS=required curlreview/vsftpd:1` (the review workspace's vsftpd build with `require_ssl_reuse=YES`; user `test`/`test`, file `hello.txt`).
- **Repro (WSL, Linux build):** `curl -sS --ssl-reqd -k -u test:test ftp://127.0.0.1:25221/hello.txt`; also with `--tls-max 1.2`, with `-T loc.txt ftp://127.0.0.1:25221/up2.txt`, and `ftp://127.0.0.1:25221/`.
- **Expected (REF2 8.18; the Windows port and REF behave the same):** `hello from vsftpd`, exit 0; the upload stores 17 bytes; the listing works.
- **Actual (.NET Linux):** download: empty stdout, `curl: (18) transfer closed with 18 bytes remaining to read`, exit 18. Upload: exit 18, "server did not report OK, got 522", and a 0-byte `up2.txt` is left on the server. The vsftpd log shows `No SSL session reuse on data channel.` then `522 SSL connection failed: session reuse required`; `-v` shows a full new handshake on the data connection although the control connection received session tickets. SFTPGo implicit FTPS (no reuse required) works.
- **Likely location:** the data-connection TLS setup in `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` (`SecureDataConnectionAsync`) and `FtpSessionConnections` does not offer the control connection's session on Linux; the Linux TLS provider is `Curl.Networking.UnitLibrary/HandBuiltTlsProvider.cs` (ADR-0319: its TLS 1.2 half resumes nothing).
- **Acceptance check:** in WSL, the Linux build's `curl -sS --ssl-reqd -k -u test:test ftp://127.0.0.1:25221/hello.txt` prints `hello from vsftpd` and exits 0, and the vsftpd log has no "No SSL session reuse" line.

### STD-221: `--doh-url` cannot use a DoH server that only speaks HTTP/2; curl resolves through it

- **Severity:** Medium (DoH is broken against HTTP/2-only servers such as Unbound and dnsdist) · **Confidence:** Confirmed (2 runs by the orchestrator against Unbound; also seen against dnsdist on Windows and Linux) · **Area:** DNS over HTTPS, Linux build (the Windows build fails the same way; Windows REF has no HTTP/2, so only Linux is compared).
- **Server:** Unbound with DoH on port 443 and `local-data: "www.test.local. 3600 IN A 192.0.2.20"`, self-signed certificate: `docker run -d --name unbound -p 127.0.0.1:29953:443/tcp -v <unbound.conf>:/etc/unbound/unbound.conf:ro -v <certs>:/certs:ro klutchell/unbound:1.26.2`. Its DoH answers HTTP/2 only (an `--http1.1` POST gets no response).
- **Repro (WSL):** `curl -sv -m 5 -o /dev/null --doh-url https://127.0.0.1:29953/dns-query --doh-insecure http://www.test.local:1/`
- **Expected (REF2 8.18):** `Host www.test.local:1 was resolved.`, `IPv4: 192.0.2.20`, then `Trying 192.0.2.20:1...` (exit 28 from the unreachable target).
- **Actual (.NET Linux):** `* Could not resolve host: www.test.local`, exit 6. The Windows build also exits 6. Against a DoH server that also speaks HTTP/1.1 (adguard dnsproxy), the port resolves.
- **Likely location:** the DoH resolver's HTTP client in the encrypted-DNS / DoH path (`Curl.Extension.EncryptedDns` or the `--doh-url` resolver) sends HTTP/1.1 only and never negotiates `h2` by ALPN.
- **Acceptance check:** the WSL repro with the Linux build prints `Trying 192.0.2.20:1` (exit 28, not 6).

### STD-111: FTP data-connection timeout reports `%{num_headers}` 0 and `%{response_code}` 000 (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** FTP write-out, Windows build.
- **What is fixed:** uploads, 426/short-transfer and CWD-denied paths now match REF.
- **Mock server:** an FTP server on `127.0.0.1:25030` whose every reply contains a colon; user `badip` gets a PASV reply pointing at `10.255.255.1` (unreachable) and EPSV is refused.
- **Repro:**
  - `curl -sS -m 8 --no-ftp-skip-pasv-ip -w "[%{num_headers}]\n" ftp://badip:p@127.0.0.1:25030/f.txt`
  - `curl -sS -m 8 --connect-timeout 3 --no-ftp-skip-pasv-ip -w "[%{num_headers}|%{response_code}]\n" ftp://badip:p@127.0.0.1:25030/f.txt`
- **Expected (REF):** `[4]` and `[4|227]`, both exit 28.
- **Actual (.NET):** `[0]` and `[0|000]`, both exit 28; stderr matches.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`: the data-dial timeout result does not go through `PseudoHeadersOf`, and the last reply code is not kept.
- **Acceptance check:** the commands print `[4]` and `[4|227]`.

### STD-183: under `-Z`, a TELNET `-t TTYPE=<32+ chars>` or `-t NEW_ENV=<no comma>` fails at setup and aborts the other transfers (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (4 variants, 2 mocks) · **Area:** TELNET / `-Z`, Windows build.
- **What is fixed:** the "Index was out of range" crash is gone.
- **Mock servers:** a TELNET server on `127.0.0.1:24121` that sends `IAC DO NEW-ENVIRON` and `IAC DO TTYPE` but never sends a sub-negotiation; an HTTP server on `127.0.0.1:24000` with `/hello` returning `hello`.
- **Repro:** `curl -sS -m 5 -Z -w "[%{exitcode}]\n" telnet://127.0.0.1:24121 -t TTYPE=0123456789012345678901234567890123456789 --next -w "[%{exitcode}]\n" http://127.0.0.1:24000/hello < /dev/null` (also with `-t NEW_ENV=nocomma`, and with `--parallel-max 1`).
- **Expected (REF):** `[0]`, `hello`, `[0]`, exit 0. (curl fails NEW_ENV-without-comma only when the server sends `SB NEW-ENVIRON SEND`; it never rejects a long TTYPE.)
- **Actual (.NET):** `curl: (43) A libcurl function was given a bad argument`, `[43]`, then `curl: (42) Transfer aborted due to critical error in another transfer`, `[42]`; exit 43. With `--parallel-max 1`: `[43]` `[43]`. Without `-Z` the port matches REF.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, `UnknownTelnetOptionFailure` / `BadTelnetOptionValueFailure` (~lines 2301–2336), applied by the `-Z` first-batch setup but not by the serial path.
- **Acceptance check:** the repro prints `[0]`, `hello`, `[0]` and exits 0.

### STD-208: corrupt raw or chunked `deflate` gives the generic message and leaves different partial output (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** HTTP `--compressed`, both platforms.
- **What is fixed:** corrupt zlib-wrapped deflate (not chunked) now matches curl.
- **Mock server:** `/enc?t=rawdeflate&as=deflate&garbage=1` sends a raw-deflate body labelled `Content-Encoding: deflate` with garbage inserted after byte 10; `/enc?t=deflate&garbage=1&chunked=1` sends a corrupt zlib-wrapped body with chunked transfer encoding. The plain text is `The quick brown fox…`.
- **Repro:**
  - `curl -sS --compressed -o o.txt "http://127.0.0.1:24785/enc?t=rawdeflate&as=deflate&garbage=1"`
  - `curl -sS --compressed -o o.txt "http://127.0.0.1:24785/enc?t=deflate&garbage=1&chunked=1"`
- **Expected (REF 8.22 and REF2):** both `curl: (61) Error while processing content unencoding: invalid distance too far back`, exit 61; the first creates no `o.txt`; the second leaves `The ` (4 bytes).
- **Actual (.NET):** both `curl: (61) Unrecognized or bad HTTP Content or Transfer-Encoding`, exit 61; the first creates a 7-byte `o.txt`; the second leaves 8 bytes whose last byte is not in the source text.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpContentDecoder.cs` / `HttpContentCodingDecoder.cs`, the raw-deflate fallback and chunked paths.
- **Acceptance check:** the first repro prints `invalid distance too far back`, exits 61, and creates no `o.txt`.

### STD-222: the CONNECT tunnel reply is missing from `%{size_header}` and `%{num_headers}` for FTP, FTPS, SFTP, SCP and DICT

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux; HTTP and HTTPS proxies) · **Area:** write-out over `--proxytunnel`, non-HTTP protocols. Next to last round's STD-212 fix.
- **Servers:** `gogost/gost:3.3.3` as HTTP proxy (`-L "http://:8080"`, published on `127.0.0.1:25481`) and HTTPS proxy (`-L "http+tls://:8443"`, on `25443`); its CONNECT reply carries one header line. Targets on the same Docker network: vsftpd (`curlreview/vsftpd:1`, user `test`/`test`), pure-ftpd (`stilliard/pure-ftpd:bookworm-1.0.50`, `bob`/`bobpw`), `atmoz/sftp` (`test`/`test`).
- **Repro** (`W="%{http_connect}|%{response_code}|%{num_connects}|%{size_header}|%{num_headers}\n"`):
  - `curl -sS -x http://127.0.0.1:25481 -p -u test:test -o /dev/null -w "$W" ftp://<vsftpd>/hello.txt`
  - `curl -sS -x http://127.0.0.1:25481 -p -k -u test:test -o /dev/null -w "$W" sftp://<atmoz>/upload/`
  - `curl -sS -m 5 -x http://127.0.0.1:25481 -p -o /dev/null -w "$W" dict://<vsftpd>:21/x`
- **Expected (REF 8.22.0 and REF2):** vsftpd FTP `200|226|2|124|1`; pure-ftpd `200|226|2|124|2`; SFTP `200|000|1|62|1`; DICT `200|000|1|62|1`. The CONNECT reply's bytes are added to `size_header` and its header lines to `num_headers`; the same through the HTTPS proxy.
- **Actual (.NET, both platforms):** vsftpd `200|226|2|0|1`; pure-ftpd `200|226|2|0|1`; SFTP `200|000|1|0|0`; DICT `200|000|1|0|0`. TELNET and GOPHER timeouts get the right `size_header` but `num_headers` 0 (REF 1). HTTP targets through the same tunnel match.
- **Likely location:** the STD-212 fix carries only the status code (`Curl.Engine.UnitLibrary/ConnectionEndPointRecorder.ProxyConnect.cs`, `RecordProxyConnect(connect.ProxyConnectResponseCode)`); `ConnectResult.ProxyConnectHeaderBytes` and `ConnectReplyHeadersStored` (`Curl.Networking.UnitLibrary/TcpConnector.cs`) are not carried into the transfer report for non-HTTP handlers.
- **Acceptance check:** the SFTP repro prints `200|000|1|62|1`; the vsftpd FTP repro prints `200|226|2|124|1`.

### STD-223: FTP `%{num_headers}` is 1 when no server reply contains a colon; curl reports 0

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux builds against REF and REF2) · **Area:** FTP/FTPS write-out (regression from the BL-5403 fallback).
- **Server:** `docker run -d --name vsftpd -p 127.0.0.1:25222:21 -p 127.0.0.1:25240-25249:25240-25249 -e PASV_MIN=25240 -e PASV_MAX=25249 -e FTPS=off curlreview/vsftpd:1` (user `test`/`test`; vsftpd 3.0.3's replies contain no colon).
- **Repro:** `curl -sS -u test:test -o /dev/null -w "%{num_headers}\n" ftp://127.0.0.1:25222/hello.txt` (also with `-T loc.txt ftp://127.0.0.1:25222/up1.txt`, and `ftp://127.0.0.1:25222/`).
- **Expected (REF 8.22.0 and REF2 8.18):** `0` for all three (curl counts only reply lines containing a colon: pure-ftpd's "Local time is now 13:07." gives 1; vsftpd gives 0).
- **Actual (.NET, both platforms):** `1` for all three, exit 0.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `PseudoHeadersOf`: the branch `counted.Length > 0 ? counted : … : [FtpHeadHeaderLines.TransferComplete]` invents one line when no reply has a colon.
- **Acceptance check:** the repro prints `0` against vsftpd, and a server whose replies contain a colon (pure-ftpd, pyftpdlib) still prints its count.

### STD-224: `--raw` with a chunked response that has trailers makes `%{num_headers}` 1

- **Severity:** Low · **Confidence:** Confirmed (Windows against go-httpbin and a mock; Linux against go-httpbin) · **Area:** HTTP write-out, both platforms.
- **Server:** `docker run -d --name httpbin -p 127.0.0.1:24280:8080 mccutchen/go-httpbin:2.26.0` (`/trailers?X-T=1` sends a chunked body with a trailer).
- **Repro:** `curl -sS --raw -o /dev/null "http://127.0.0.1:24280/trailers?X-T=1" -w "%{num_headers}\n"`
- **Expected (REF 8.22 and REF2):** `6`.
- **Actual (.NET):** `1`. Without `--raw` both print 1; `size_header` matches.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.ResponseBody.cs` / `HttpResponseBodyReader.cs`: the header count is reset for the trailer block even when `--raw` leaves trailers unparsed.
- **Acceptance check:** the repro prints `6`.

### STD-225: a malformed `--resolve` in a later `--next` group is ignored when that group reuses a kept-alive connection

- **Severity:** Low · **Confidence:** Confirmed (serial and `-Z`, 3 variants) · **Area:** `--resolve` / `--next`, Windows build.
- **Mock server:** HTTP on `127.0.0.1:24000` with `/hello` → `hello` and `/json` → `{"a":1}`, keep-alive.
- **Repro:** `curl -sS http://127.0.0.1:24000/hello --next --resolve bad http://127.0.0.1:24000/json -w "[%{exitcode}]\n"`
- **Expected (REF):** `hello`, then stderr `curl: (49) Could not parse CURLOPT_RESOLVE entry 'bad'`, stdout `[49]`, exit 49.
- **Actual (.NET):** `hello{"a":1}[0]`, exit 0. With a different host:port in the second group, or a single group, the port correctly exits 49.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, `MalformedResolveFailure` (~line 3780), skipped on the connection-reuse path.
- **Acceptance check:** the repro prints `[49]` with REF's stderr line and exits 49.

### STD-226: `--trace` / `--trace-ascii` creates an empty trace file when the transfer fails at setup

- **Severity:** Low · **Confidence:** Confirmed (`-F` and `-T`) · **Area:** trace output, Windows build.
- **Repro** (any HTTP URL, e.g. a local server on `127.0.0.1:24000`, run in an empty directory): `curl -sS --trace tr.txt -F f=@nofile.txt http://127.0.0.1:24000/echo/; ls tr.txt` (also with `-T nofile.txt`).
- **Expected (REF):** exit 26 and no `tr.txt`.
- **Actual (.NET):** exit 26, and a 0-byte `tr.txt` is left.
- **Acceptance check:** after the repro, `ls tr.txt` reports "No such file".

### STD-227: `-f` with a proxy CONNECT 407 prints a different error text

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP proxy / `-f`, Windows build.
- **Mock servers:** an HTTP proxy on `127.0.0.1:24051` that answers every CONNECT with 407; any HTTPS target (e.g. `127.0.0.1:24443`).
- **Repro:** `curl -sSk -f --proxy-user a:b -x http://127.0.0.1:24051 https://127.0.0.1:24443/hello -w "[%{exitcode}]\n"`
- **Expected (REF):** `curl: (22) HTTP response code said error`, `[22]`.
- **Actual (.NET):** `curl: (22) The requested URL returned error: 407`, `[22]`.
- **Acceptance check:** stderr equals REF's line.

### STD-228: `-Z` with a missing `-F` file in a later `--next` group reports the failure once; curl reports it for every transfer in the batch

- **Severity:** Low · **Confidence:** Confirmed (2 runs, 3 variants) · **Area:** `-Z` / `-F`, Windows build (next to STD-123's fix).
- **Mock server:** HTTP on `127.0.0.1:24000` with `/hello` and `/echo/`.
- **Repro:** `curl -sS -Z -w "[%{urlnum} %{url} %{exitcode}]\n" http://127.0.0.1:24000/hello --next -w "[%{urlnum} %{url} %{exitcode}]\n" -F f=@nofile.txt http://127.0.0.1:24000/echo/`
- **Expected (REF):** two `curl: (26) Failed to open/read local data from file/application` lines; stdout `[0 http://127.0.0.1:24000/hello 26]` and `[1 http://127.0.0.1:24000/echo/ 26]`; exit 26.
- **Actual (.NET):** one `(26)` line and only `[0 http://127.0.0.1:24000/hello 26]`; exit 26.
- **Likely location:** `Curl.Console/ParallelRun.cs`, `AbandonFirstBatchAsync`.
- **Acceptance check:** the repro's stdout and stderr equal REF's.

### STD-229: Windows: a subject with several emailAddress attributes is refused where Schannel accepts it

- **Severity:** Low (fails closed) · **Confidence:** Confirmed (1 batch run plus a matching earlier-run pattern) · **Area:** HTTPS name constraints, Windows build, intermediate anchor.
- **Certificates:** leaf `xem_multi` (subject emails `good@example.com`, then `evil@other.org`) under `ncExclEmail.pem` (excluded `other.org`); leaf `em_multi` (`a@example.com`, then `evil@other.org`) under `ncPermEmail.pem` (permitted `example.com`).
- **Repro:** `curl -sS --cacert ncExclEmail.pem --ssl-no-revoke https://localhost:<port of xem_multi>/` (and `ncPermEmail.pem` with `em_multi`).
- **Expected (REF):** `hello …`, exit 0 (CryptoAPI appears to check only the first emailAddress).
- **Actual (.NET):** exit 60 `schannel: error 0x00008000` / `0x00004000`.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`, `ListSubjectNames`.
- **Acceptance check:** both exit 0, while a leaf with a single `evil@other.org` still exits 60.

### STD-230: Windows: OCSP answers that identify the certificate with a SHA-256 CertID are used, where Windows reports the status unknown

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** HTTPS OCSP, Windows build, intermediate anchor.
- **Certificates:** `w_sha256id_good` and `w_sha256id_rev` under `intOC3.pem`, no CDP; the OCSP responder answers with a CertID hashed with SHA-256 although the request used SHA-1.
- **Repro:** `curl -sS --cacert intOC3.pem https://localhost:<port of w_sha256id_good>/`
- **Expected (REF):** both leaves `curl: (60) schannel: the revocation status is unknown`; `w_sha256id_rev` with `--ssl-revoke-best-effort` exits 0.
- **Actual (.NET):** `w_sha256id_good`: `hello`, exit 0. `w_sha256id_rev`: 60 "…has been revoked", including with best-effort.
- **Likely location:** `Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, `NamesCertificate`, accepts any CertID hash.
- **Acceptance check:** the repro exits 60 "the revocation status is unknown".

### STD-231: https and wss: a TLS handshake ended by `-m` reports `%{num_connects}` 0 (and wss `%{time_total}` 0); curl reports 1 and the elapsed time

- **Severity:** Low · **Confidence:** Confirmed (2 runs each, by the orchestrator) · **Area:** HTTPS/WSS write-out, Windows build.
- **Server:** a TCP listener on `127.0.0.1:29990` that accepts and never answers (a few lines of Python: `socket.bind/listen`, then `accept()` in a loop without reading or writing).
- **Repro:**
  - `curl -s -m 2 -o /dev/null -w "[%{exitcode} t=%{time_total} nc=%{num_connects}]\n" https://127.0.0.1:29990/`
  - the same with `wss://127.0.0.1:29990/`
- **Expected (REF 8.22.0):** `[28 t=2.0x nc=1]` for both.
- **Actual (.NET):** https `[28 t=2.01 nc=0]`; wss `[28 t=0.000000 nc=0]`.
- **Likely location:** the connect/TLS timeout path does not record the established TCP connection (and, for wss, the timings) before reporting; compare `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` (`StampTimingsAndUploadSize`).
- **Acceptance check:** both commands print `nc=1` and `t` of at least 2.

---

## Part B — .NET extended protocols and extension options

Judged against the port's own documentation (`curl --extended-help`, `Documentation/`, ADRs) and its handling of original protocols; never against C curl.

### EXT-116: `--dpop` with `--resumable-upload` sends the same DPoP proof, made for `PUT` to the original URL, on every request (PARTLY FIXED)

- **Severity:** Medium (the upload's requests carry invalid, replayed proofs; a server that checks DPoP rejects the upload; it weakens a security option) · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** `--dpop` with `--resumable-upload`, both platforms.
- **What is fixed:** each request now carries `Authorization: DPoP` and a `DPoP` header (previously plain `Bearer` with no proof).
- **Mock server:** a tus server on `127.0.0.1:27020` that logs every request head (`OPTIONS /tus`, `POST /tus` → `Location: /files/1`, `PATCH /files/1`); a decoder prints each logged DPoP JWT payload. `dpop.pem` is an EC P-256 key (`openssl ecparam -name prime256v1 -genkey -noout -out dpop.pem`).
- **Repro:** `curl -sS --dpop dpop.pem --oauth2-bearer DTOK --resumable-upload -T up.txt -o /dev/null http://127.0.0.1:27020/tus`, then decode the three logged `DPoP` headers. The same happens with a flow token (`--oauth2-client-credentials … --dpop dpop.pem`).
- **Expected:** `--extended-help` (dpop): "signs a DPoP proof JWT for every HTTP request"; RFC 9449 §4.2: `htm` and `htu` match each request and `jti` is unique. So OPTIONS, POST and PATCH each get their own proof: `htm` OPTIONS / POST / PATCH, `htu` `…/tus` / `…/tus` / `…/files/1`, three different `jti`.
- **Actual (.NET):** exit 0; all three requests carry the same proof `{"jti":"xltv4jBMnRItnQlbKkZj7g","htm":"PUT","htu":"http://127.0.0.1:27020/tus","iat":…,"ath":"…"}` — wrong method on all three, wrong URL for PATCH, one `jti` replayed. `--segments 3` and `-L` redirects each get correct per-request proofs.
- **Likely location:** `Curl.Extension.Dpop.UnitLibrary/DpopTransferHook.cs`, `AttemptAsync()`: it builds one proof from `MethodOf(context)` / `TargetUriOf(context.Url)` and passes it to `next(...)` as a fixed header; the resumable-upload hook then issues several requests under that header set.
- **Acceptance check:** the three decoded proofs have `htm` OPTIONS, POST, PATCH; `htu` `…/tus`, `…/tus`, `…/files/1`; and three different `jti` values.

### EXT-128: percent-escapes that are not valid UTF-8 in extended-protocol URLs are sent literally, so the transfer acts on a different key, topic, subject, queue or body (exit 0)

- **Severity:** Medium (silent wrong operation; `DEL` removes a different Redis key) · **Confidence:** Confirmed (Redis 4 runs, MQTT 5 2 runs, NATS/STOMP/AMQP/XMPP 1–2 runs) · **Area:** redis, mqtt5, nats, stomp, amqp, xmpp (kafka by code inspection), Windows build.
- **Servers** (all bound to 127.0.0.1): `redis:7.4.12-alpine` on 28379; `eclipse-mosquitto:2.1.2-alpine` on 28883 (`allow_anonymous true`); `nats:2.15.3-alpine --auth s3cret` on 28422; `rabbitmq:4.4.0-alpine` (user `rguest`/`rpass`, `rabbitmq_stomp`) on 28672 (AMQP) and 28613 (STOMP); `ghcr.io/processone/ejabberd:26.09.1` on 28222 (users `bob`/`bobpw`, `carol`/`carolpw`).
- **Repro:**
  1. `curl -sS "redis://127.0.0.1:28379/SET/m2/%FF%00"`, then `redis-cli --no-raw GET m2` → `"%FF\x00"` (`%00` decoded, `%FF` not).
  2. `redis-cli SET 'k%E9' bystander; curl -sS redis://127.0.0.1:28379/DEL/k%E9` → `1`: the key named `k%E9` is deleted.
  3. With `mosquitto_sub -t 'b%FF' -v` running: `curl -sS -d again mqtt5://127.0.0.1:28883/b%FF` → the subscriber prints `b%FF again`, exit 0.
  4. `curl -sS -u s3cret: -d natsmsg nats://127.0.0.1:28422/a%E9` → delivered on the literal subject `a%E9`.
  5. `curl -u rguest:rpass -d smsg stomp://127.0.0.1:28613/queue/s%E9` and `curl -u rguest:rpass -d amsg amqp://127.0.0.1:28672/%2F/q%E9` → `rabbitmqctl list_queues` shows queues `s%E9` and `q%E9`.
  6. `curl -k -u bob:bobpw "xmpp://localhost:28222/carol@localhost?message;body=caf%E9"` → exit 0; carol receives `<body>caf%E9</body>` (the same bytes via `-T` are refused with exit 43).
- **Expected:** the port percent-decodes every other escape (`%20`, `%00`, `%C3%A9`, `%2F`). For binary-safe Redis arguments ("one argument per segment" in `--extended-help`), `%E9` should become the byte 0xE9. For text-only fields (MQTT topic, NATS subject, XMPP body/JID, STOMP destination, AMQP vhost/queue, Kafka topic), the URL should be refused with a message, as the port already does for a NATS subject containing CR LF (exit 3) and for an invalid-UTF-8 XMPP `-T` body (exit 43).
- **Actual (.NET):** exit 0, with the literal text `%E9` / `%FF` used as the name or value.
- **Likely location:** `Uri.UnescapeDataString`, which leaves invalid-UTF-8 escapes undecoded, in `Curl.Extended.Protocol.Redis.UnitLibrary/Client/RedisUrlCommand.cs:31` (should decode to raw bytes), `Curl.Extended.Protocol.Mqtt5.UnitLibrary/Client/Mqtt5UrlTopic.cs:21`, `Curl.Extended.Protocol.Nats.UnitLibrary/NatsSubject.cs:16`, `Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompProtocolHandler.cs:45`, `Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0UrlQueue.cs:25-26`, `Curl.Extended.Protocol.Kafka.UnitLibrary/Client/KafkaAddress.cs:22`, `Curl.Extended.Protocol.Xmpp.UnitLibrary/Client/XmppProtocolHandler.cs:40` and `XmppRequests.cs:29,44`.
- **Acceptance check:** after `curl -sS redis://127.0.0.1:28379/SET/m2/%FF%00`, `redis-cli --no-raw GET m2` prints `"\xff\x00"`; `curl -sS -d x mqtt5://127.0.0.1:28883/b%FF` exits non-zero naming invalid UTF-8 in the topic; the XMPP command exits 43.

### EXT-120: s3:// upload (`-T`) still rewrites an all-digit or hex bucket name into a dotted quad (PARTLY FIXED)

- **Severity:** Low (the upload goes to the wrong bucket; a real server refuses it) · **Confidence:** Confirmed (mock 2 runs, SeaweedFS 1) · **Area:** s3, Windows build.
- **What is fixed:** gs, and s3 GET/list/DELETE, now keep the bucket name.
- **Server:** `docker run -d --name sw -p 127.0.0.1:27300:8333 -v <dir>:/cfg chrislusf/seaweedfs:4.54 server -s3 -s3.config=/cfg/s3.json` with an identity `AKIDS4`/`s4secret` (Admin); create the bucket with `curl -X PUT --aws-sigv4 aws:amz:us-east-1:s3 -u AKIDS4:s4secret http://127.0.0.1:27300/12345678`.
- **Repro:** `AWS_ENDPOINT_URL=http://127.0.0.1:27300 AWS_ACCESS_KEY_ID=AKIDS4 AWS_SECRET_ACCESS_KEY=s4secret AWS_REGION=us-east-1 curl -sv -T up.txt s3://12345678/k` (also `s3://0x10/k`, `s3://127.1/k`, and `s3://12345678/`, which appends the file name).
- **Expected:** `--extended-help` documents `s3://bucket/key`; a GET of the same URL already addresses bucket `12345678`. The upload should go to the same bucket.
- **Actual (.NET):** `> PUT /0.188.97.78/k`, `< HTTP/1.1 400`, exit 22; a later GET of `s3://12345678/k` is 404 NoSuchKey. Against a logging mock the request is `PUT /0.188.97.78/k` with exit 0; `0x10` → `/0.0.0.16/k`, `127.1` → `/127.0.0.1/k`.
- **Likely location:** the `-T` path rebuilds the URL (file-name append, normalisation) before the S3 handler runs, so `context.Url.OriginalString` reaching `S3Endpoint.BucketOf()` (`Curl.Extended.Protocol.S3.UnitLibrary/Client/S3ProtocolHandler.cs:29`) already holds the dotted quad. Keep the URL's original authority text on the upload path.
- **Acceptance check:** the SeaweedFS upload returns 200 and `s3://12345678/k` then downloads `up.txt` byte-identical.

### EXT-111: `--cache-dir` naming a path under an existing file silently caches nothing, exit 0 (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** `--cache-dir`, both platforms.
- **What is fixed:** `--cache-dir <existing file>` now exits 2 with `curl: --cache-dir cannot use '<file>'`.
- **Repro:** `echo x > recfile`, then run `curl -sS --cache-dir recfile/sub http://127.0.0.1:27020/plain -o /dev/null` twice against a server whose `/plain` sends `Cache-Control: max-age=60`, and count the requests it receives.
- **Expected:** the same refusal as the fixed case (a message naming `--cache-dir` and `recfile/sub`, exit 2), or a `Warning:` line; with a real directory, two runs make one request.
- **Actual (.NET):** both runs exit 0 with no message, the server sees 2 requests, and `recfile/sub` does not exist.
- **Likely location:** `Curl.Extension.HttpCache.UnitLibrary/CacheDirectory.cs`: the check only asks whether the path itself is a file, not whether the directory can be created.
- **Acceptance check:** the repro prints a message naming `--cache-dir` and `recfile/sub` and exits 2 (or warns).

### EXT-097: TLS extended protocols report zero `%{time_total}`, empty `%{remote_ip}` and `%{num_connects}` 0 when `-m` ends the TLS handshake; a receive ended by `-m` stamps pretransfer and starttransfer at the end (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `-w` timing for amqps, rediss, stomps, mqtt5s, kafkas, amqp1s, xmpps, grpcs, mcps, socketios; receives on nats, mqtt5, stomp. Windows build.
- **What is fixed:** coap, coaps, dns, nats, grpc, socketio, mcp and signalr timeouts now report the elapsed time, `nc=1` and the server address; a receive no longer reports `starttransfer` 0.
- **Server:** a listener on `127.0.0.1:28950` that accepts TCP and UDP and never answers.
- **Repro:** `curl -sS -m 2 -o out.bin -w "[%{exitcode} c=%{time_connect} t=%{time_total} ip=%{remote_ip}:%{remote_port} nc=%{num_connects}]\n" amqps://127.0.0.1:28950/%2F/q` (and `rediss://…/PING`, `stomps://…/q`, `mqtt5s://…/t`, `kafkas://…/t`, `amqp1s://…/q`, `xmpps://…/a@b`, `grpcs://…/a.B/C`, `mcps://…/`, `socketios://…/`). Receive case: with `nats:2.15.3-alpine --auth s3cret` on 28422, `(sleep 2.5; curl -sS -u s3cret: -d hello nats://127.0.0.1:28422/wo9) & curl -sS -m 5 -u s3cret: -o o1.txt -w "[pt=%{time_pretransfer} st=%{time_starttransfer} t=%{time_total}]\n" nats://127.0.0.1:28422/wo9`.
- **Expected:** as the port's plain-TCP extended protocols and its https: `[28 … t=2.0xx ip=127.0.0.1:28950 nc=1]`. For the receive: `pt` is the setup time (under 1 s) and `st` is when the message arrived (about 2.5–4 s).
- **Actual (.NET):** `curl: (28) Connection timed out after 20xx milliseconds`, `[28 c=0.000000 t=0.000000 ip=:-1 nc=0]`. Receive: `[pt=5.013 st=5.013 t=5.013]`.
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` (`StampTimingsAndUploadSize`, `TransferTimings`): the TLS-connect timeout path does not stamp timings, and the first-byte time is stamped at the end of the transfer.
- **Acceptance check:** the amqps repro prints `t` ≥ 2, `ip=127.0.0.1:28950`, `nc=1`; the NATS receive prints `pt` < 1 and 2 < `st` < `t`.

### EXT-129: `--resumable-upload` with `--digest`, `--ntlm`, `--negotiate` or `--anyauth` sends the creation POST twice, leaving an orphan upload on the server

- **Severity:** Low (a stray empty upload is left; the data itself arrives correctly) · **Confidence:** Confirmed (mock: Digest and NTLM; real tusd: Digest) · **Area:** `--resumable-upload` with multi-pass authentication, Windows build. Next to last round's EXT-115 fix.
- **Server:** `docker run -d --name tusx -p 127.0.0.1:27341:8080 tusproject/tusd:v2.10.3 -host 0.0.0.0 -port 8080 -enable-experimental-protocol`
- **Repro:** `curl -sv --digest -u u:pw --resumable-upload -T up.txt http://127.0.0.1:27341/files -o /dev/null`, then count the uploads: `docker exec tusx sh -c 'ls /srv/tusd-data/data | grep -vc info'`.
- **Expected:** `--extended-help` (resumable-upload): one `-T` body uploaded by tus 1.0, i.e. one creation POST and one upload resource (plain `-u` gives a single POST).
- **Actual (.NET):** `> POST /files` (`Content-Length: 0`) → `201 Created`, then a second `> POST /files` → `201 Created`, then `PATCH` with `Content-Length: 0` and `PATCH` with `Content-Length: 3`; exit 0. tusd now holds two new uploads: the 3-byte one and a 0-byte orphan.
- **Likely location:** the resumable-upload hook (`Curl.Extension.ResumableUpload.UnitLibrary`, transfer code) now sends each request through curl's transfer; the multi-pass authentication probe (an empty request, then a repeat) is applied to the non-idempotent creation POST.
- **Acceptance check:** after the repro the upload count rises by exactly 1, and `-v` shows a single `> POST /files`.
