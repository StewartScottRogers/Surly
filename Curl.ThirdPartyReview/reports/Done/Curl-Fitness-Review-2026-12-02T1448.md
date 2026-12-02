# Curl Fitness Review — 2026-12-02T1448

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-02 14:48 (local; testing ran 12:16–14:45) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `12af970d993db177efb132be864b1e36cf7eaf31` ("Merge pull request #453 from StewartScottRogers/gap"), 343 commits after the previous review's `e3ec942` (72 fix/feat commits) |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `12af970`). |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2 or HTTP/3, no Digest SHA-256 (SSPI), SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2 1.11.1, MIT krb5). Used for the Linux build, HTTP/2, SMB, Digest SHA-256 and Kerberos. Where 8.18 and 8.22 differ, the port was judged against 8.22. |
| HTTP/3 references | curl 8.23 (`i81b4u/byo-curl:8.23.0-2026120101`) and Fedora curl 8.21 (`curlreview/curl-fedora:1`), run in containers against the same servers. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS trust and CRLs, DoH, LDAP, HTTP/1.1, HTTP/2, HTTP/3, state files and FIFOs, HTTP auth and proxies, FTP/FTPS, SFTP/SCP, SMB, TFTP, TELNET, MQTT, mail (210-case sweep), and Part B reruns. |
| Test servers | Pinned, smoke-tested real servers from the review workspace's `TestServers.md`, including the round 3 additions: Caddy and Traefik (HTTP/3), h2-negative, tlsanvil, Cyrus, Exim, Stalwart, Dovecot 2.3/2.4 + Keycloak, OpenDJ, Samba AD, OpenLDAP, gssftpd, asyncssh, geomyidae, live555, inetutils-telnetd, gost, go-httpbin, httpbun, lighttpd, apache-gssapi + MIT KDC, squid, HAProxy, Toxiproxy, vsftpd, SFTPGo, atmoz/sftp, mosquitto, EMQX, s3proxy, kafka-oauth (Strimzi + Keycloak), Redis, NATS, Autobahn, tusd and others, alongside Python mocks for malformed replies. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 6 | 4 | 25 | 35 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 1 | 4 | 3 | 8 |

About 4,500 differential and spec cases were run by 8 parallel reviewers. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all seven High findings (STD-245, STD-246, STD-247, STD-248, STD-249, STD-273, EXT-133).

Numbering: new findings continue from the previous report (STD-245 onward, EXT-133 onward). The partly fixed finding keeps its old ID (STD-238).

### Release readiness verdict

**Not ready for a public release yet — but every previous blocker and every previous "before drop-in" item is fixed.** Of the 18 findings in the previous report, **17 are fully fixed** and 1 is partly fixed (STD-238, a write-out counter). STD-201 (the TELNET data loss open for several rounds) is fixed.
As in every earlier round, most new Highs sit right next to the last fixes: the Linux CRL code (CRL scope, next to STD-232/STD-233), the Windows intermediate-anchor code (an AIA-only OCSP responder next to STD-234; constraints on intermediate names next to STD-235), and credential handling on redirect (`--proxy-header`, `--user-from-keychain`). Two Highs are in areas newly reachable this round: Windows LDAP logon binds against a non-AD server (STD-246), and large HTTP/3 downloads (STD-273), now testable with container HTTP/3 references.
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim: STD-273 (High, HTTP/3 downloads over ~128 KB fail) and the items in the second table must be fixed too.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-245 | High | Linux: a CRL's scope (IssuingDistributionPoint) is ignored, so an out-of-scope CRL hides the CRL that revokes the leaf |
| STD-246 | High | Windows LDAP without `-u`: the logged-on user's NTLMv2 response is sent to any server offering SASL GSSAPI |
| STD-247 | High | `--proxy-header` `Authorization` / `Cookie` are sent to a cross-host redirect target through a forwarding proxy |
| STD-248 | High | Windows, intermediate anchor: a delegated OCSP responder whose only revocation pointer is AIA OCSP is trusted, even when revoked |
| STD-249 | High | Windows, intermediate anchor: name constraints are not applied to intermediate CA names |
| EXT-133 | High | `--user-from-keychain` sends the stored password to any redirect target |
| STD-259 | Low | Linux `--negotiate` does not request Kerberos mutual authentication (a mild weakening; listed because it touches authentication) |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-275 | Under `-Z`, a `-D` file shared across `--next` groups keeps only the last group's headers |
| EXT-134 | `gs://` drops `?generation=N`: the live object is read or overwritten instead of the named generation, exit 0 |
| EXT-135 | `-d` / `-F` / `--json` are ignored on s3, gs, az, abfs and oci: a GET is sent, nothing is uploaded, exit 0 |
| EXT-136 | OAuth2 / DPoP add a second `Authorization` header next to a user `-H "Authorization: …"`, exit 0 |

**Previous blockers (report 2026-11-28T1301), status now:** all FIXED — STD-232, STD-233, STD-234, STD-235, EXT-130.
**Previous "before drop-in" items:** all FIXED — STD-201, STD-236, EXT-131.

**Strengths:**
- Windows TLS (~400 cases): every previous finding fixed with its proxy and best-effort variants; ~150 OCSP-below-intermediate cases (25 responder kinds, 17 RSA-PSS variants) and ~80 name-constraint cases mostly match Schannel; a partial tlsanvil client run gives the same outcomes and the same client feature set as curl.
- Linux TLS, DoH and LDAP (~330): the previous CRL bypasses (proxy `--crlfile`, hashed `--capath` CRLs) are fixed; LDAP StartTLS, `--ssl-reqd` refusal and DoH inheritance match OpenSSL curl.
- HTTP/CLI (~1,450): all 68 malformed HTTP/1.1 replies, 161 zstd stream variants, 40 `--libcurl` cases and the 374-case Linux sweep match; the port refuses corrupted zstd bodies that libzstd curl silently accepts; HTTP/2 matches on all h2-negative cases.
- File transfer (~640) and mail (~680): FTP/FTPS, SFTP/SCP, TFTP, TELNET, DICT, GOPHER(S), MQTT and FILE match byte-for-byte outside the Low findings; the 210-case Linux mail sweep is identical; no mail case sends credentials in plaintext under `--ssl-reqd`, even when STARTTLS is hidden, refused or preceded by PREAUTH.
- Part B (~660): EXT-130/131/132 and EXT-097 fixed; Autobahn passes `--ws-repl` ping and close handling; resumable uploads match tusd; no Part B credential leak apart from EXT-133.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for the areas in the run header. macOS and arm64 were not tested.
- `--user-from-keychain` was not tested on Linux (no libsecret in WSL); EXT-133 may affect Linux too.
- HTTP/3 beyond plain GET, HEAD and POST (Alt-Svc upgrade, 0-RTT, multiplexing) was not tested, because STD-273 blocks larger transfers.
- Not tested: Windows client-certificate success paths (REF1 cannot authenticate with a P12 against the OpenSSL test servers), Windows certificate-store client certs, Windows `--negotiate` with Kerberos (non-domain PC), DoH3 / DoQ, smbs, mqtts on mosquitto TLS, gssftpd with a KDC (the port's `--krb` is a no-op by design, like curl 8.22), SHA-1-signed OCSP, and only ~115 of 452 tlsanvil templates.
- Observed, not reported: C curl 8.22 prints nothing for IMAP `-X "FETCH 1:2 FLAGS"` (a likely curl regression; the port prints the FETCH lines like curl 8.18). The Windows port silently falls back from `::1` to `127.0.0.1` for TFTP where curl 8.22 fails with exit 7 (a deliberate port design, `PortUnreachableReportingDatagramChannel`).

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Previous findings, status (report 2026-11-28T1301)

- **FIXED (17):** STD-201, STD-232, STD-233, STD-234, STD-235, STD-236, STD-237, STD-239, STD-240, STD-241, STD-242, STD-243, STD-244, EXT-097, EXT-130, EXT-131, EXT-132.
- **PARTLY FIXED:** STD-238 (`%{http_code}` and `%{http_connect}` are now right, and https counts one connection; a TLS failure inside the tunnel for imaps/pop3s/smtps/ftps/ldaps/mqtts/wss still reports `%{num_connects}` 2). Updated below.
- Earlier fixes rechecked as still fixed: STD-023, STD-025, STD-035, STD-051, STD-105, STD-111, STD-152, STD-156, STD-161, STD-166, STD-180, STD-183, STD-199, STD-200, STD-215, STD-216, STD-217, STD-218, STD-219, STD-220, STD-221, STD-222, STD-223, STD-227, STD-231, EXT-105, EXT-107, EXT-108, EXT-111, EXT-112, EXT-113, EXT-114, EXT-116, EXT-120, EXT-128, EXT-129.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`. `--httpsig-*` is curl 8.22's own option and is judged in Part A.

---

## Part A — Original C curl protocols

### Shared test PKI for the Linux CRL-scope finding (STD-245)

A self-signed `root.pem` signs `int1.pem`, which signs `leaf1` (SAN `localhost`, `127.0.0.1`). A TLS server in WSL sends leaf1 + int1 and answers `hello`, e.g. `openssl s_server -quiet -accept 49010 -cert leaf1.pem -key leaf1.key -cert_chain int1.pem -www`. CRL files:
- `root.crl.pem`: an empty root CRL. `rootrevint.crl.pem`: a root CRL listing int1.
- `int1rev.crl.pem`: an int1 CRL listing leaf1. `int1_empty.crl`: an empty int1 CRL.
- `i_onlyca_empty.pem`: an empty int1 CRL with a critical IssuingDistributionPoint `onlyContainsCACerts=TRUE`, `thisUpdate` about 2 minutes later than `int1rev.crl.pem`.
- `i_dpname_empty.pem` (IDP fullName `http://crl.test/int1.crl`; leaf1 has no CDP), `i_indirect_empty.pem` (IDP `indirectCRL=TRUE`), `i_unkcrit_empty.pem` (unknown critical extension `1.2.3.4.5`), `r_onlyuser_empty.pem` (root CRL with IDP `onlyContainsUserCerts`).

The reviewer's generators are `gen.py` and `gen3.py` (Python `cryptography`). All commands run in WSL with the Linux build; the reference is REF2 (OpenSSL curl 8.18).

### STD-245: Linux: a CRL's scope (IssuingDistributionPoint) is ignored, so an out-of-scope CRL hides the in-scope CRL that revokes the leaf

- **Severity:** High (revocation bypass) · **Confidence:** Confirmed (2 runs, 5 transports: direct, `--capath` hashed with `.r0`/`.r1`, HTTPS proxy with `--proxy-crlfile`, LDAPS, DoH; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy / LDAPS / DoH CRL checks, Linux build. Next to the STD-232/STD-233 fixes.
- **Repro (WSL, PKI above):**
  - Case A: `cat root.crl.pem int1rev.crl.pem i_onlyca_empty.pem > xA.pem; curl -sS -o /dev/null --cacert root.pem --crlfile xA.pem https://localhost:49010/`
  - Case A2: `cat rootrevint.crl.pem r_onlyuser_empty.pem int1_empty.crl > xA2.pem`, same command with `--crlfile xA2.pem`.
  - Case B: `cat root.crl.pem i_onlyca_empty.pem > xB.pem`, same command with `--crlfile xB.pem` (also with `i_dpname_empty.pem`, `i_indirect_empty.pem`, `i_unkcrit_empty.pem` in place of `i_onlyca_empty.pem`).
- **Expected (REF2 8.18):**
  - A and A2: `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)`, exit 60 (DoH: exit 6).
  - B: exit 60 with `different CRL scope (44)`; `unable to get certificate CRL (3)` for the indirect CRL; `unhandled critical CRL extension (36)` for the unknown critical extension.
- **Actual (.NET Linux):** `hello`, exit 0, empty stderr, in every case.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateRevocationListFile.cs`, `Refusal()` / `ListsFromTheIssuerOf()`: they pick a CRL by issuer and newest `thisUpdate`, and never apply the scope check (`CertificateRevocationList.CoversScopeOf`). The Windows path already applies scope (the STD-113 fix). OpenSSL's `get_crl_sk` scores scope first, then time; unknown critical extensions and indirect CRLs make the CRL unusable.
- **Acceptance check:** case A prints `curl: (60) SSL certificate OpenSSL verify result: certificate revoked (23)` and exits 60; case B prints `different CRL scope (44)` and exits 60.

### STD-246: Windows LDAP without `-u`: the port sends the logged-on Windows user's NTLMv2 response to any server that offers SASL GSSAPI, where curl (WinLDAP) never sends NTLM

- **Severity:** High (credential exposure: the logged-on user's NTLMv2 response, usable for offline cracking or relay, goes to an untrusted server) · **Confidence:** Confirmed (2 runs with the mock; seen against OpenDJ; re-verified by the orchestrator) · **Area:** LDAP bind, Windows build.
- **Mock server** (Python, run in WSL; the reviewer's script is `ldapmock.py <port> "" GSSAPI <logfile>`): an LDAPv3 server on `127.0.0.1:49096`. Its rootDSE answers `supportedSASLMechanisms: GSSAPI` and lists no Active Directory capability OID. It answers a sicilyNegotiate bind (`[10]`) with success and an NTLM CHALLENGE in matchedDN, answers SASL binds (`[3]`) with invalidCredentials, and logs every bind (tag and whether an `NTLMSSP\0\3` AUTHENTICATE message was received).
- **Repro (Windows):** `curl -sS "ldap://127.0.0.1:49096/dc=mock??base"` (no `-u`). Also: a mock offering `GSSAPI,PLAIN,DIGEST-MD5` with `supportedCapabilities: 1.2.3.4`; and OpenDJ (`ldap://127.0.0.1:1389/dc=example,dc=com?cn?sub?(uid=alice)`).
- **Expected (REF1 8.22, WinLDAP):** for the GSSAPI-only mock, two SASL GSSAPI binds (`[3]`) and no NTLM message at all; stderr `curl: (38) LDAP local: bind via ldap_win_bind Invalid Credentials`, exit 38. For GSSAPI+PLAIN and OpenDJ: no bind, four rounds of capability searches, then exit 38.
- **Actual (.NET Windows):** a sicilyNegotiate bind, then a sicilyResponse (`[11]`) carrying a full NTLM AUTHENTICATE message for the logged-on user (domain `.`, a 294-byte NTLMv2 response), twice per run (the LDAPv2 retry). The same stderr and exit 38 hide it. Against OpenDJ: `bind via ldap_win_bind Timeout`. (For a server offering only PLAIN, both curls send NTLM; that case matches.)
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/WinLdapLogonBind.cs` falls back to Sicily NTLM whenever GSS-SPNEGO is not offered. WinLDAP's logon bind uses SASL GSSAPI when it is offered and never falls back to NTLM in that case.
- **Acceptance check:** run the repro against the GSSAPI-only mock: the mock log shows no `NTLMSSP\0\3` message from the port, only SASL `[3]` binds, and stderr is `curl: (38) LDAP local: bind via ldap_win_bind Invalid Credentials`.

### STD-247: `--proxy-header` `Authorization` and `Cookie` values are sent to the redirect target on a cross-host or cross-port redirect through a forwarding proxy

- **Severity:** High (credential leak to a third-party host) · **Confidence:** Confirmed (Windows and Linux, real servers and a mock; re-verified by the orchestrator) · **Area:** HTTP redirects through an HTTP proxy, both platforms.
- **Real servers** (one Docker network `n`): `gogost/gost:3.3.3 -L "http://:8080"` published on `127.0.0.1:43140`; `mccutchen/go-httpbin:2.26.0` named `r3-httpbin` (port 8080); `sharat87/httpbun:e6260370f331ac1a5c150ff6aa516a9ca1ca34c8` named `r3-httpbun` (port 80).
- **Repro:**
  - `curl -s -L -x http://127.0.0.1:43140 --proxy-header "Authorization: Bearer SECRET" --proxy-header "Cookie: sid=SECRET" "http://r3-httpbin:8080/redirect-to?url=http%3A%2F%2Fr3-httpbun%2Fheaders"`
  - Mock variant: a forwarding proxy on `127.0.0.1:43010` and an origin on `127.0.0.1:43080` whose `/r?to=<url>` answers 302 to `<url>` and which echoes request headers: `curl -s -L -x http://127.0.0.1:43010 --proxy-header "Authorization: Bearer SECRET" --proxy-header "Cookie: sid=SECRET" "http://127.0.0.1:43080/r?to=http%3A%2F%2Flocalhost%3A43080%2Fx"`
- **Expected (REF1 8.22 and REF2 8.18):** the second hop carries neither header; httpbun echoes only `Accept`, `Connection`, `Host` and `User-Agent`. With `--location-trusted` both curls send them.
- **Actual (.NET):** both `Authorization: Bearer SECRET` and `Cookie: sid=SECRET` reach and are echoed by the redirect target, also when only the port changes. A redirect to `https://` adds the `Authorization` header to the new CONNECT. `-H` credentials are stripped correctly.
- **Likely location:** `Curl.Core.UnitLibrary/RedirectFollower.cs`, `HopHttp`, filters `Headers` with `IsCredentialHeader` but not `ProxyHeaders`; `Curl.Original.Protocol.Http.UnitLibrary/HttpRequestHeadFormatter.Format` appends `options.ProxyHeaders` to every request sent to a forwarding proxy.
- **Acceptance check:** on Windows and Linux, the gost/httpbun repro prints a header list without `Authorization` or `Cookie`; the mock logs `GET http://localhost:43080/x` without them; with `--location-trusted` both are still sent.

### Shared test PKI for the Windows TLS findings (STD-248, STD-249, STD-252, STD-254)

A self-signed root "R1 Root" (`root.pem`) signs every intermediate. Each leaf has SAN `DNS:localhost, IP:127.0.0.1, IP:::1` plus any extra names stated, and is served by its own TLS server (on 127.0.0.1 and `::1`) answering `hello <leaf>`. CRLs and OCSP are served over HTTP on `127.0.0.1:41000`. **Before each run, delete every cached URL** (`certutil -urlcache http://127.0.0.1:41000/<path> delete`): Windows shares fetched CRL and OCSP answers across processes. The reviewer's generators are `gen.py`…`gen4.py` (Python `cryptography`), the server is `srv.py` and the comparison script `cmp.sh`.

### STD-248: Windows, intermediate anchor: a delegated OCSP responder without `id-pkix-ocsp-nocheck` whose only revocation pointer is an AIA OCSP URL is trusted, even when its own OCSP answer says it is revoked

- **Severity:** High (weakens revocation checking) · **Confidence:** Confirmed (2 runs direct, 2 via proxy; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy OCSP, Windows build. Next to the STD-234 fix.
- **Certificates:** delegated responders issued by intermediate `intOC3` (under root), EKU `id-kp-OCSPSigning`, **no OCSPNoCheck and no CRL distribution point**, with an AIA id-ad-ocsp URL:
  - `r_aia_only`: AIA `http://127.0.0.1:41000/ocsp/none_aia`, which returns 404.
  - `r_aia_g`, `r_aia_r`, `r_aia_u`: AIA points at a responder that answers good / **revoked** / unknown for the responder certificate itself, signed by intOC3.
  - Leaves `o_aia_only_good`, `o2_aia_g_good`, `o2_aia_r_good`, `o2_aia_u_good`: no CDP; AIA OCSP `http://127.0.0.1:41000/ocsp/<leaf>` answering "good", signed by the matching responder, responder certificate included. Twins `*_rev` answer "revoked".
  - Controls: `o_nocdp_check_good` (responder with no CDP and no AIA), `o2_aia_nc_good` (responder with AIA and OCSPNoCheck), `o_fresh_only_good` (responder with freshestCRL only).
- **Repro:**
  - `curl -sS --cacert intOC3.pem https://localhost:<port of o2_aia_r_good>/`
  - `curl -sS --cacert intOC3.pem https://localhost:<port of o_aia_only_good>/`
  - `curl -sS -x https://localhost:<port of o2_aia_r_good> --proxy-cacert intOC3.pem http://target.invalid/`
  - `curl -sS --cacert intOC3.pem --ssl-revoke-best-effort https://localhost:<port of o2_aia_g_rev>/`
- **Expected (REF1 8.22 Schannel):** exit 60 `curl: (60) schannel: the revocation status is unknown` for every good leaf, direct and through the proxy; Schannel never fetches the responder's AIA URL. The `*_rev` twins exit 60 "unknown", and exit 0 with `--ssl-revoke-best-effort`. The controls exit 0.
- **Actual (.NET Windows):** `hello o2_aia_r_good` (and likewise for the other good leaves), exit 0, also through the proxy. The `*_rev` twins exit 60 "…has been revoked", even with best-effort.
- **Likely location:** `Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, `NeedsRevocationCheck` (`responder.HasCrlDistributionPoints && !responder.HasOcspNoCheck`) ignores the AIA OCSP pointer; `OcspCertificateFields.cs` has no AIA flag. A responder carrying AIA id-ad-ocsp (`1.3.6.1.5.5.7.1.1` / `1.3.6.1.5.5.7.48.1`) without OCSPNoCheck must also count as needing a check (answer "unknown" for Schannel). Leave freshestCRL-only responders as they are: Schannel accepts them too.
- **Acceptance check:** the four good leaves exit 60 "the revocation status is unknown", direct and via `-x https://… --proxy-cacert intOC3.pem`; `o2_aia_g_rev --ssl-revoke-best-effort` exits 0; `o_nocdp_check_good`, `o_fresh_only_good` and `o2_aia_nc_good` still exit 0.

### STD-249: Windows, intermediate anchor: name constraints are not applied to the names of intermediate CAs below the anchor

- **Severity:** High (weakens trust checking: a sub-CA whose own names break the anchor's constraints is accepted) · **Confidence:** Confirmed (2 runs each plus root-anchor controls; re-verified by the orchestrator) · **Area:** HTTPS name constraints, Windows build. Next to the STD-235 fix.
- **Certificates:** each "top" CA is under root and carries critical nameConstraints; each "mid" CA is issued by its top with the names below; each leaf is issued by its mid with the base SAN only. The server sends leaf + mid + top. Anchor: `--cacert <top>.pem`.

| Top (constraint) | Mid | Mid's names |
| --- | --- | --- |
| `t_dx` (excluded DNS `evil.test`) | `m_dx_dnsbad` / `m_dx_edi` | SAN `DNS:evil.test` / SAN ediPartyName |
| `t_dp` (permitted DNS `localhost`, IP `127.0.0.0/8`, `::1/128`) | `m_dp_dnsbad` | SAN `DNS:evil.test` |
| `t_dirp` (permitted dirName `O=Good`; leaf subject `CN=localhost,O=Good`) | `m_dirp_subjbad` | subject `CN=mid,O=Evil` |
| `t_ipx` (excluded IP `10.0.0.0/8`) | `m_ipx_bad` | SAN IP `10.1.1.1` |
| `t_ex` (excluded email `evil.test`) | `m_ex_bad` | SAN `email:ca@evil.test` |
| `t_upn` (excluded UPN `evil.test`) | `m_upn_bad` | SAN UPN `ca@evil.test` |
| `nc2top` (excluded DNS `evil.test`) | `n_2mid_rid` / `n_2mid_x400` | SAN registeredID `1.2.3.4` / SAN x400Address |

- **Repro:**
  - `curl -sS --ssl-no-revoke --cacert t_dx.pem https://localhost:<port of m_dx_dnsbad>/`
  - `curl -sS --ssl-no-revoke --cacert t_dirp.pem https://localhost:<port of m_dirp_subjbad>/`
  - `curl -sS --ssl-no-revoke --cacert nc2top.pem https://localhost:<port of n_2mid_rid>/`
- **Expected (REF1 8.22 Schannel), exit 60:** `schannel: error 0x00008000` for m_dx_dnsbad, m_ipx_bad, m_ex_bad, m_upn_bad; `0x00004000` for m_dp_dnsbad, m_dirp_subjbad; `0x00001000` for m_dx_edi, n_2mid_rid, n_2mid_x400. Schannel does not check a mid's CN as a DNS name, a mid's subject emailAddress, or an unknown otherName (controls `m_dp_uri`, `m_ex_subj`, `m_dx_other` exit 0, and the port matches). With `--cacert root.pem` the port already matches in every case.
- **Actual (.NET Windows):** `hello <leaf>`, exit 0, for every case in the table.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`, `FindViolationAmong`: the Schannel branch calls `FindViolationAgainst(certificates.Skip(1), () => ReadSchannelNames(certificates[0]))`, checking only the leaf's names (the class comment says so). For each constrained CA, also check the SAN names and subject DN of every intermediate below it (no CN-as-DNS and no subject emailAddress for intermediates; `0x1000` for x400 / EDI / registeredID).
- **Acceptance check:** the three repros exit 60 with `0x00008000`, `0x00004000` and `0x00001000`; `m_dx_dnsok` (mid SAN `DNS:good.test`), `m_dirp_subjok`, `m_dp_uri`, `m_ex_subj` and `m_dx_other` still exit 0.

### STD-250: a TLS 1.2 server that requires a client certificate, when none is sent, gives exit 60 (untrusted chain) instead of exit 35 (handshake alert)

- **Severity:** Medium (wrong exit code and error class) · **Confidence:** Confirmed (Linux 4 runs, Windows 2) · **Area:** HTTPS client-certificate failure, both platforms.
- **Server (WSL):** PKI root → int1 → leaf1 (SAN `localhost`); `openssl s_server -quiet -accept 42041 -cert leaf1.pem -key leaf1.key -cert_chain int1.pem -Verify 1 -CAfile clientca.pem -www -tls1_2` (`clientca.pem` is any CA).
- **Repro:**
  - Linux: `curl -sS -o /dev/null --cacert root.pem https://localhost:42041/`
  - Windows: `curl -sS -o out.tmp --ssl-no-revoke --cacert root.pem https://localhost:42041/`
- **Expected:** REF2 8.18: `curl: (35) TLS connect error: error:0A000410:SSL routines::ssl/tls alert handshake failure`. REF1 8.22: `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_ILLEGAL_MESSAGE (0x80090326) …`.
- **Actual (.NET):** Linux: `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`, `%{ssl_verify_result}` 20 (with `-v` it reports the correct exit 35). Windows: `curl: (60) schannel: the certificate chain is incomplete`. With a client certificate, or with TLS 1.3, the port matches.
- **Likely location:** `Curl.Networking.UnitLibrary/SslStreamTlsProvider.cs` / `ServerCertificateVerification.cs`: after the server's alert, the chain is verified without the intermediate the server sent, and that verdict is reported first.
- **Acceptance check:** the Linux repro prints `curl: (35) TLS connect error: error:0A000410:SSL routines::ssl/tls alert handshake failure` and exits 35; the Windows repro exits 35.

### STD-251: Linux: `--retry` with `-o /dev/null` fails with exit 2 "Invalid argument" when a retry happens

- **Severity:** Medium (a common scripting idiom, `--retry N -o /dev/null -w "%{http_code}"`, breaks: wrong exit code, no retry, no `-w` output) · **Confidence:** Confirmed (found independently by two reviewers, 2+ runs each) · **Area:** `--retry` / output file, Linux build only (Windows `-o NUL` works).
- **Server:** any HTTP server answering 503, e.g. `mccutchen/go-httpbin:2.26.0` or `sharat87/httpbun:e6260370f331ac1a5c150ff6aa516a9ca1ca34c8` on `127.0.0.1:43110` (`/status/503`).
- **Repro:**
  - `curl -sS -o /dev/null -w "%{exitcode} %{http_code} nr=%{num_retries}
" --retry 1 --retry-delay 1 http://127.0.0.1:43110/status/503; echo rc=$?`
  - also `--retry 1 --retry-all-errors -o /dev/null` against a server that cuts the body short
- **Expected (REF2 8.18):** `0 503 nr=1`, `rc=0`, after one retry; for the cut body, the transfer is retried and the final exit is 18.
- **Actual (.NET Linux):** `curl: (2) Invalid argument : '/dev/null'`, `rc=2`; no retry and no `-w` output. For the cut body: `curl: (18) …` then `curl: (2) Invalid argument : '/dev/null'`, exit 2. A regular file, a FIFO, a stdout redirect, and runs without a retry work.
- **Likely location:** `Curl.Console/DeferredOutputFileStream.cs`, `TruncateForRetry()` (~line 595; called from `Curl.Console/CurlCommandRunner.Retry.cs:252`), calls `SetLength` on every seekable stream; .NET reports the `/dev/null` character device as seekable and `ftruncate` fails with EINVAL. Truncate only regular files, as curl does.
- **Acceptance check:** the first repro prints `0 503 nr=1` and `rc=0` on Linux; `-o out.txt` with a retry still leaves a single copy of the body.

### STD-252: Windows, intermediate anchor: an OCSP answer signed by an Ed25519 delegated responder is used, where Schannel reports the status unknown

- **Severity:** Low (a valid signature: a divergence, not a forgery) · **Confidence:** Confirmed (2 runs direct, 2 via proxy) · **Area:** HTTPS OCSP, Windows build.
- **Certificates:** a self-signed root signs intermediate `intOC3` (RSA, SHA-256). Responder `r_ed25519` has an Ed25519 key, is issued by intOC3, with EKU OCSPSigning and OCSPNoCheck. Leaves `o_ed25519_good` / `o_ed25519_rev` (under intOC3, no CDP, AIA OCSP to `127.0.0.1:41000`) get answers good / revoked signed by `r_ed25519`.
- **Repro:** `curl -sS --cacert intOC3.pem https://localhost:<port of o_ed25519_good>/`
- **Expected (REF1 8.22):** exit 60 `curl: (60) schannel: the revocation status is unknown`, also via `-x https://… --proxy-cacert intOC3.pem`; `o_ed25519_rev --ssl-revoke-best-effort` exits 0. Responders with P-256, P-521 and brainpoolP256 keys exit 0 in both builds.
- **Actual (.NET Windows):** `hello o_ed25519_good`, exit 0; the `_rev` twin exits 60 "revoked" even with best-effort.
- **Likely location:** `Curl.Tls.UnitLibrary/OcspStapleVerifier.cs`, `Verifies`, with `OcspSignatureAlgorithm.Rules` (Ed25519 entry): treat `TlsSignatureKind.Ed25519` as unverifiable when `forSchannel` is set, as is already done for RSA-PSS with a mismatched MGF1 hash.
- **Acceptance check:** the repro exits 60 "the revocation status is unknown"; `o_ed25519_rev --ssl-revoke-best-effort` exits 0; a P-521 responder's good leaf still exits 0.

### STD-253: Windows: a TLS 1.3 server that requires a client certificate, when none is sent: different error text (same exit 56)

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** HTTPS client-certificate failure reporting, Windows build.
- **Server:** a Python `ssl` server on `127.0.0.1:41200`, `verify_mode=CERT_REQUIRED`, TLS 1.3 enabled, any server certificate trusted via `--cacert` (here a leaf under `ncDnsExcl.pem`).
- **Repro:** `curl -sS --ssl-no-revoke --cacert ncDnsExcl.pem https://localhost:41200/` (also with `--ssl-auto-client-cert`).
- **Expected (REF1 8.22):** `curl: (56) Recv failure: Connection was aborted`, exit 56, in both forms.
- **Actual (.NET Windows):** exit 56 with `curl: (56) schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) - …`; with `--ssl-auto-client-cert`: `curl: (56) Failure when receiving data from the peer`. With `--tls-max 1.2` both builds give the same exit 35.
- **Likely location:** the post-handshake receive-error mapping in the port's Schannel read path (`Curl.Tls` / `Curl.Networking`): the TLS 1.3 post-handshake alert is reported as a TLS error instead of the socket-abort text.
- **Acceptance check:** both commands print exactly `curl: (56) Recv failure: Connection was aborted` and exit 56.

### STD-254: Windows: an untrusted chain that also breaks a name constraint reports the constraint error instead of the untrusted-root error

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** HTTPS error reporting, Windows build.
- **Certificates:** a self-signed `rootNC` (critical nameConstraints, excluded DNS `localhost`) issues `intUnderNC`, which issues leaf `n_above_plain` (SAN `localhost`). The server sends all three. `rootNC` is not trusted; `root.pem` is an unrelated root.
- **Repro:** `curl -sS --ssl-no-revoke --cacert root.pem https://localhost:<port of n_above_plain>/`
- **Expected (REF1 8.22):** exit 60, `curl: (60) schannel: the certificate or certificate chain is based on an untrusted root`. Without `--cacert` both builds give the untrusted-root error; with `--cacert intUnderNC.pem` both exit 0.
- **Actual (.NET Windows):** exit 60, `curl: (60) schannel: error 0x00008000`.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`, `FindViolation`, is applied before (or instead of) the untrusted-root status when the chain does not end at the `--cacert` anchor.
- **Acceptance check:** the repro prints `…is based on an untrusted root` and exits 60.

### STD-255: Linux LDAP: `%{response_code}` is 000 on LDAP errors; curl reports the LDAP result code

- **Severity:** Low · **Confidence:** Confirmed · **Area:** LDAP write-out, Linux build (Windows matches REF1, which also prints 000).
- **Servers:** `osixia/openldap:1.5.0 -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=adminpw` on `127.0.0.1:42390`; OpenDJ on `127.0.0.1:42389` (base `dc=example,dc=com`, with a referral entry `ou=elsewhere`).
- **Repro:**
  - `curl -sS -u cn=admin,dc=example,dc=org:adminpw -w "%{response_code}\n" "ldap://127.0.0.1:42390/dc=nonexist??sub"`
  - the same with a wrong password
  - `curl -sS -w "%{response_code}\n" "ldap://127.0.0.1:42389/ou=elsewhere,dc=example,dc=com??base"`
- **Expected (REF2 8.18):** `032` (exit 39), `049` (exit 67), `010` (exit 39).
- **Actual (.NET Linux):** `000` in all three; exit codes and stderr match.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary`, the OpenLDAP dialect's result handling: store the LDAP result code as the response code.
- **Acceptance check:** the first repro prints `032` and exits 39.

### STD-256: Windows LDAP `--ntlm` against Samba AD: "Timeout" instead of "Unavailable"

- **Severity:** Low · **Confidence:** Confirmed · **Area:** LDAP bind error text, Windows build.
- **Server:** `docker run -d --privileged --name sambadc -h dc1 -e DOMAIN=REVIEW.TEST -e DOMAINPASS='Passw0rd!Review' -e HOSTIP=127.0.0.1 -e INSECURELDAP=true -p 127.0.0.1:42391:389 nowsci/samba-domain:20261101025201`
- **Repro:** `curl -sS -u "Administrator:Passw0rd!Review" --ntlm "ldap://127.0.0.1:42391/dc=review,dc=test?cn?base"` (also `--digest`).
- **Expected (REF1 8.22):** `curl: (38) LDAP local: bind via ldap_win_bind Unavailable`.
- **Actual (.NET Windows):** `curl: (38) LDAP local: bind via ldap_win_bind Timeout`.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapBind.cs` / `WinLdapResultText`.
- **Acceptance check:** the repro prints `…ldap_win_bind Unavailable`.

### STD-257: `--proxy-http2` with an HTTPS proxy: forwarded `http://` requests are sent over HTTP/1.1, not HTTP/2

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTPS proxy, both platforms.
- **Servers:** `gogost/gost:3.3.3 -L "http2://:8444"` published on `127.0.0.1:43144`, and `mccutchen/go-httpbin:2.26.0` named `r3-httpbin` on the same Docker network.
- **Repro:** `curl -sS -o /dev/null -w "%{exitcode} %{http_code} v=%{http_version} hs=%{size_header}\n" -x https://127.0.0.1:43144 --proxy-insecure --proxy-http2 http://r3-httpbin:8080/get`
- **Expected (REF2 8.18, and curl 8.23 from `curlreview/byo-curl`):** `0 200 v=2 hs=192`; `-v` shows ALPN offering `h2,http/1.1` and `GET http://r3-httpbin:8080/get HTTP/2`.
- **Actual (.NET):** `0 200 v=1.1 hs=196`; ALPN offers `http/1.1` only. CONNECT tunnels (`-p`, or `https://` targets) do use HTTP/2.
- **Likely location:** `Curl.Engine.UnitLibrary/EngineComposition.Proxy.cs`: `ProxyHttp2` is applied only to tunnels (`TcpConnector.Http2ProxyTunnel.cs`), not to forwarded requests.
- **Acceptance check:** the repro prints `v=2`, and `-v` shows ALPN `h2,http/1.1`.

### STD-258: CONNECT through an HTTP/2 proxy: `%{http_connect}` is 200 where curl reports 000

- **Severity:** Low · **Confidence:** Confirmed · **Area:** write-out over an HTTP/2 proxy tunnel, both platforms.
- **Servers:** `gogost/gost:3.3.3 -L "http2://:8444"` on `127.0.0.1:43144`; `curlreview/lighttpd:1` named `r3-lighttpd` and `mccutchen/go-httpbin:2.26.0` named `r3-httpbin` on the same Docker network.
- **Repro:** `curl -sS -o /dev/null -w "%{exitcode} %{http_code} cn=%{http_connect}\n" -x https://127.0.0.1:43144 --proxy-insecure --proxy-http2 -k https://r3-lighttpd/hello.txt` (also `-p http://r3-httpbin:8080/get`).
- **Expected (REF2 8.18):** `0 200 cn=000` for both.
- **Actual (.NET):** `0 200 cn=200`.
- **Likely location:** `Curl.Networking.UnitLibrary/TcpConnector.Http2ProxyTunnel.cs` / `Http2ProxyTunnelConnection.cs` set `ProxyConnectResponseCode`; curl does not record it for HTTP/2 tunnels.
- **Acceptance check:** both commands print `cn=000`.

### STD-259: Linux `--negotiate`: the Kerberos AP-REQ does not request mutual authentication

- **Severity:** Low (curl requests mutual auth; the port's request lets the server skip proving itself, and the response headers differ) · **Confidence:** Confirmed · **Area:** HTTP Negotiate, Linux build.
- **Servers:** `curlreview/krb5-kdc:1` (network alias `kdc`) and `curlreview/apache-gssapi:1` (alias `web.test.local`, published on `127.0.0.1:43180`). In a `debian:bookworm-slim` container on the same network: `kinit test` (password `test`), `kvno HTTP/web.test.local`; copy the ccache to the host and set `KRB5CCNAME` to it.
- **Repro:** `curl -s --resolve web.test.local:43180:127.0.0.1 -o /dev/null -w "%{http_code} hs=%{size_header}\n" --negotiate -u : http://web.test.local:43180/negotiate/hello.txt`; decode the `Authorization: Negotiate` token from `-v` and read the AP-REQ `ap-options`.
- **Expected (REF2 8.18):** `200 hs=506`; `ap-options` `0x20000000` (mutual-required); the server returns an AP-REP (`WWW-Authenticate: Negotiate oYG3…`).
- **Actual (.NET Linux):** `200 hs=290`; `ap-options` 0; the server answers only `WWW-Authenticate: Negotiate oRQwEqADCgEAoQsGCSqGSIb3EgECAg==`. `/both/` and `--anyauth` give `hs=507` vs curl's 723.
- **Likely location:** `Curl.Kerberos.UnitLibrary`, AP-REQ / GSS checksum flags: set mutual-required and `GSS_C_MUTUAL_FLAG`, as `Curl_gss_init_sec_context` does with `mutual_auth=TRUE`.
- **Acceptance check:** the repro prints `200 hs=506`, and the AP-REQ `ap-options` is `0x20000000`.

### STD-260: a CONNECT reply with a header line that has no colon: curl keeps the tunnel for non-HTTP schemes; the port fails every scheme and loses the CONNECT status

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP proxy CONNECT, both platforms.
- **Mock proxy:** on `127.0.0.1:43995`: reads the request head, sends `HTTP/1.1 200 OK\r\nbad header\r\n\r\n`, and keeps the connection open.
- **Repro:**
  - `curl -sS -m 4 -o /dev/null -w "[%{exitcode} cn=%{http_connect} hs=%{size_header} nc=%{num_connects}]\n" -p -x http://127.0.0.1:43995 ftp://127.0.0.1:43080/x`
  - the same with `http://127.0.0.1:43080/x`
- **Expected (REF1 8.22 and REF2 8.18):** ftp (also imap, dict): `[28 cn=200 hs=31 nc=1]` (the tunnel is kept and the transfer times out); http: `curl: (43) Invalid response header`, `[43 cn=200 hs=17 nc=1]`.
- **Actual (.NET):** every scheme `curl: (43) …`, `[43 cn=000 hs=0 nc=1]`; on Linux non-HTTP schemes show `nc=0`.
- **Likely location:** `Curl.Networking.UnitLibrary/HttpProxyTunnelReply.cs` / `TcpConnector.HttpProxyTunnel.cs`.
- **Acceptance check:** the ftp command prints `[28 cn=200 hs=31 nc=1]`; the http command prints `[43 cn=200 hs=17 nc=1]`.

### STD-261: Windows: a redirect to a one-letter scheme (`X:/y`) exits 3 instead of 1

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP redirects, Windows build (Linux matches).
- **Mock origin:** `127.0.0.1:43080`, `/r?to=<url>` answers 302 with `Location: <url>`.
- **Repro:** `curl -sS -L -o /dev/null "http://127.0.0.1:43080/r?to=X%3A%2Fy"` (also `c:/win/x`, `X:y`).
- **Expected (REF1 8.22):** `curl: (1) The redirect target URL could not be parsed: Unsupported URL scheme`, exit 1.
- **Actual (.NET Windows):** `curl: (3) … No host present`, exit 3; `X:y` gives `Unsupported number of slashes following scheme`, exit 3.
- **Likely location:** `Curl.Core.UnitLibrary/RedirectFollower.cs`, `NamesSchemeCurlCannotParse` (the `driveLetterIsNotScheme` rule).
- **Acceptance check:** the repro prints the REF1 line and exits 1.

### STD-262: Windows: a proxy that sends junk and then resets during CONNECT: different error text (same exit 56)

- **Severity:** Low · **Confidence:** Probable · **Area:** HTTP proxy CONNECT error text, Windows build (Linux: both builds give `(43) Invalid response header`).
- **Mock proxy:** `127.0.0.1:43992`: reads 10 bytes, sends `garbage garbage…\r\n` four times, then closes with data unread (a reset).
- **Repro:** `curl -sS -o /dev/null -x http://127.0.0.1:43992 -p http://x/`
- **Expected (REF1 8.22):** `curl: (56) Recv failure: Connection was reset`.
- **Actual (.NET Windows):** `curl: (56) Proxy CONNECT aborted`.
- **Likely location:** `Curl.Networking.UnitLibrary/TcpConnector.HttpProxyTunnel.cs`, the read-error mapping while reading the CONNECT reply.
- **Acceptance check:** the repro prints `curl: (56) Recv failure: Connection was reset`.

### STD-263: TFTP through an HTTP proxy (CONNECT-UDP): no `-v` lines, and the connect-failure message names the proxy's port instead of the target's

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** TFTP via `-x http://`, both platforms.
- **Servers:** any TFTP server on `127.0.0.1:45069`; nothing listening on `127.0.0.1:45099`; a Python mock on `127.0.0.1:45098` that reads the request headers, answers `HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\n\r\n` and closes.
- **Repro:**
  - `curl -sS -v -o /dev/null -x http://127.0.0.1:45099 tftp://127.0.0.1:45069/hello.txt`
  - `curl -sS -v -o /dev/null -x http://127.0.0.1:45098 tftp://127.0.0.1:45069/hello.txt`
  - `curl -sS -v -o /dev/null -x http://localhost:45099 tftp://127.0.0.1:45069/hello.txt`
- **Expected (REF1 8.22):**
  - Dead proxy: `* Trying 127.0.0.1:45099...`, `* connect to 127.0.0.1 port 45099 from  port 0 failed: Connection refused`, `* Failed to connect to 127.0.0.1:45069 over proxy 127.0.0.1 after 0 ms: …`, `* closing connection #0`, then `curl: (7) Failed to connect to 127.0.0.1:45069 over proxy 127.0.0.1 after 0 ms: Could not connect to server`. With `localhost`, also the resolve lines and both Trying attempts.
  - 403 proxy: 17 `-v` lines, including `* CONNECT-UDP: no ALPN negotiated`, `* Establishing HTTP proxy UDP tunnel to 127.0.0.1:45069`, the `> GET …/.well-known/masque/udp/127.0.0.1/45069/` request headers, `< HTTP/1.1 403 Forbidden` and `* CONNECT-UDP tunnel failed, response 403`.
- **Actual (.NET):** only the final stderr line. Dead proxy: `curl: (7) Failed to connect to 127.0.0.1:45099 over proxy 127.0.0.1 after 1 ms: …` (the proxy's port); with `localhost`: `…to localhost:45099 over proxy localhost…`. 403 proxy: only `curl: (7) CONNECT-UDP tunnel failed, response 403`. Exit codes and the bytes sent to the proxy match.
- **Likely location:** `Curl.Original.Protocol.Tftp.UnitLibrary/TftpProtocolHandler.cs`, `FailThroughHttpProxyAsync` (~line 297): returns `connected.ErrorMessage` unchanged and passes no transfer events into the proxy connect, the request write or `TftpMasqueReply.ReadAsync`.
- **Acceptance check:** the three repros give REF's stderr apart from `ms` values; the first ends with `Failed to connect to 127.0.0.1:45069 over proxy 127.0.0.1 …`; the second prints 17 lines.

### STD-264: TFTP `-v` is missing the name-resolution lines for the target host

- **Severity:** Low · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** TFTP verbose output, both platforms. The SOCKS-proxy part of this (BL-6136) is fixed.
- **Server:** any TFTP server on `127.0.0.1:45069` serving `hello.txt`.
- **Repro:**
  - `curl -sS -v -o /dev/null tftp://localhost:45069/hello.txt`
  - `curl -sS -v -o /dev/null --resolve localhost:45069:127.0.0.1 tftp://localhost:45069/hello.txt`
- **Expected (REF1 8.22 and REF2 8.18):** the first prints `* Host localhost:45069 was resolved.`, `* IPv6: ::1`, `* IPv4: 127.0.0.1` before `* Trying [::1]:45069...`. The second prints `* [DNS] added localhost:45069:127.0.0.1 to cache`, `* Hostname localhost was found in DNS cache`, `* Host localhost:45069 was resolved.`, `* IPv6: (none)`, `* IPv4: 127.0.0.1`.
- **Actual (.NET):** the first starts with `* Trying [::1]:45069...`; the second prints only `* [DNS] added …` and then `* Trying 127.0.0.1:45069...`. The port prints these lines for dict, gopher and ftp.
- **Likely location:** `Curl.Networking.UnitLibrary/UdpDatagramConnector.cs` (~line 152) sends `_log.Resolved(...)` only to the diagnostic log, not to the transfer events; alternatively `Curl.Original.Protocol.Tftp.UnitLibrary/TftpTransferEvents.cs` (which writes `Trying`) should emit them.
- **Acceptance check:** both repros print the same resolve and DNS-cache lines as REF, in the same order, before `Trying`.

### STD-265: FTP active mode: when the server closes the control connection after `150` without opening the data connection, the port waits for the accept timeout instead of failing at once with exit 8

- **Severity:** Low · **Confidence:** Confirmed (Windows, 4 runs) · **Area:** FTP `-P`, Windows build (Linux not run).
- **Mock server (Python, `127.0.0.1:45037`):** answers USER 331, PASS 230, PWD `257 "/home/x"`, TYPE 200, SIZE `213 1`, EPRT/PORT `200 ok`. On `RETR a150close.txt` it sends `150 opening`, sleeps 0.3 s, and closes the control socket without connecting to the client's data port.
- **Repro:** `curl -sS -u a:b -P 127.0.0.1 -m 20 -w "[%{response_code}|%{num_connects}|%{exitcode}]" ftp://127.0.0.1:45037/a150close.txt` (also without `-m`, and with `--connect-timeout 3`).
- **Expected (REF1 8.22):** `curl: (8) response reading failed (errno: 0)`, `[000|1|8]`, after about 0.5 s.
- **Actual (.NET Windows):** with `-m 20`: `curl: (28) Operation timed out after 20015 milliseconds with 0 bytes received`, `[150|1|28]`, after 20 s. Without `-m`: `curl: (12) Accept timeout occurred while waiting server connect`, `[150|1]`, after 60 s. (`150` then `425`, and a direct `425`, match REF with exits 10 and 19.)
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, the accept wait after the transfer reply (~line 2004, the `FtpAcceptTimeout` CancellationTokenSource / `AcceptDataConnectionAsync`): it waits on accept only and does not watch the control connection for EOF, as curl's `AllowServerConnect` state machine does.
- **Acceptance check:** the repro prints `curl: (8) response reading failed (errno: 0)` and `[000|1|8]`, in under 2 seconds.

### STD-266: FTP/FTPS: a `-m` timeout under `--limit-rate` reports far fewer bytes in the error message than were received and written

- **Severity:** Low · **Confidence:** Confirmed (Windows FTP 4 runs, FTPS 1; Linux FTP 1) · **Area:** FTP/FTPS timeout message, both platforms. HTTP is correct.
- **Server:** `docker run -d --name vsftpd -p 127.0.0.1:45021:21 -p 127.0.0.1:45100-45109:45100-45109 -e PASV_MIN=45100 -e PASV_MAX=45109 -e FTPS=off curlreview/vsftpd:1` with a 300000-byte `/home/test/big.bin` (user `test`/`test`). FTPS: the same with `-e FTPS=required`, and `-k --ssl-reqd` on the command line.
- **Repro:** `curl -sS -u test:test -m 2 --limit-rate 50k -o x.bin -w "[%{size_download}|%{exitcode}]" ftp://127.0.0.1:45021/big.bin; stat -c %s x.bin`
- **Expected (REF1 8.22):** e.g. `curl: (28) Operation timed out after 2008 milliseconds with 118784 out of 300000 bytes received`, `[118784|28]`, file 118784 bytes: the count in the message equals `size_download` and the file size.
- **Actual (.NET):** Windows: `… with 14480 out of 300000 bytes received`, `[116880|28]`, file 116880 bytes (another run: 32768 vs 135168). FTPS: 98304 vs 114688. Linux: 57344 vs 147936.
- **Likely location:** `Curl.Core.UnitLibrary/MaxTimeWatchdog.cs` (~line 193) builds the message from `bytesReceived`, which the FTP data path does not keep up to date under rate limiting (unlike `HttpTransferMessages`).
- **Acceptance check:** after the repro, the number before "out of" equals the printed `%{size_download}` and the file size, for FTP and FTPS on Windows and Linux.

### STD-267: under `-Z`, FTP `%{num_connects}` is the connection count of the whole parallel batch instead of each transfer's own

- **Severity:** Low · **Confidence:** Confirmed (Windows, 3 runs) · **Area:** FTP write-out with `-Z`, Windows build (Linux not run).
- **Server:** the vsftpd container from STD-266 with `hello.txt`, `dir/a.txt` and `dir/sub/in.txt`.
- **Repro:** `curl -sS -u test:test -w "[%{num_connects}]" -Z -o /dev/null -o /dev/null -o /dev/null ftp://127.0.0.1:45021/hello.txt ftp://127.0.0.1:45021/dir/a.txt ftp://127.0.0.1:45021/dir/sub/in.txt`
- **Expected (REF1 8.22):** `[2][2][2]` (one control and one data connection per transfer).
- **Actual (.NET Windows):** `[6][6][6]` in one run, `[4][4][4]` in another. HTTP `-Z` prints `[1][1][1]`; FTP `-Z --parallel-max 1` matches REF.
- **Likely location:** the FTP connection counter in parallel mode is shared across transfers: `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` / `Curl.Engine.UnitLibrary/ConnectionEndPointRecorder`.
- **Acceptance check:** the repro prints `[2][2][2]`.

### STD-268: under `-Z`, an SFTP/SCP transfer that fails with exit 2 ("Could not find a known_hosts file") does not end the run as curl does

- **Severity:** Low · **Confidence:** Confirmed (Windows, 2 runs) · **Area:** SFTP/SCP with `-Z`, Windows build.
- **Server:** `atmoz/sftp:alpine` on `127.0.0.1:45222` (user `test:test`, file `upload/ep.txt`). The user profile has no `.ssh/known_hosts`, and `-k` is not given.
- **Repro:**
  - `curl -sS -w "[%{exitcode}]\n" -Z -o o1 -o o2 sftp://test:test@127.0.0.1:45222/upload/ep.txt scp://test:test@127.0.0.1:45222/upload/ep.txt; echo rc=$?`
  - the same with `-Z --parallel-max 1`
- **Expected (REF1 8.22):** in both modes one `curl: Could not find a known_hosts file`, one `curl: (2) Failed initialization`, one `[2]`, `rc=2` (the same as sequential mode).
- **Actual (.NET Windows):** `-Z`: both error lines twice and `[2]` twice, `rc=2`. `-Z --parallel-max 1`: `[2]`, then `curl: (42) Transfer aborted due to critical error in another transfer` and `[42]`. Sequential mode matches.
- **Likely location:** the parallel runner in `Curl.Console/CurlCommandRunner.cs` (fail-early / abort handling): curl treats exit 2 (`CURLE_FAILED_INIT`) as ending the whole run without reporting the queued transfers.
- **Acceptance check:** both repros print one error pair and one `[2]`, and exit 2.

### STD-269: SFTP/SCP and MQTT `-w` timings differ from curl (pretransfer/starttransfer on failure, appconnect after a login failure, MQTT starttransfer)

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs each; Linux checked against REF2) · **Area:** SFTP/SCP and MQTT write-out, both platforms.
- **Servers:** `atmoz/sftp:alpine` on `127.0.0.1:45222` (user `test:test`, `upload/ep.txt`); `curlreview/asyncssh:1 -e HOSTKEY=rsa` on `127.0.0.1:45223`; `eclipse-mosquitto:2.1.2-alpine` (`listener 1883`, `allow_anonymous true`) on `127.0.0.1:45883`, after `mosquitto_pub -t ret/a -m retained-A -r`.
- **Repro** (with `W="[%{exitcode}|ct=%{time_connect}|ac=%{time_appconnect}|pt=%{time_pretransfer}|st=%{time_starttransfer}|tt=%{time_total}]\n"`):
  - (a) `curl -s -k -o /dev/null -w "$W" sftp://test:test@127.0.0.1:45222/upload/nope` (also `scp://test:test@127.0.0.1:45223/nope`)
  - (b) `curl -s -k -o /dev/null -w "$W" sftp://test:wrong@127.0.0.1:45222/upload/ep.txt`
  - (c) `curl -s -m 2 -o /dev/null -w "$W" mqtt://127.0.0.1:45883/ret/a`
  - (d) `curl -s -m 2 -d hi -o /dev/null -w "$W" mqtt://127.0.0.1:45883/pub/a`
- **Expected:** (a) REF1 8.22: `pt` and `st` equal the total (e.g. `pt=0.291119|st=0.291119|tt=0.291122`). (b) both references: `ac` ≈ `ct` (e.g. `ct=0.000948|ac=0.000950`). (c) both references: `st` is when the retained PUBLISH arrived (e.g. `st=0.0448`). (d) both references: `st=0.000000`.
- **Actual (.NET):** (a) `pt=0.000000|st=0.000000`; (b) `ac=0.000000`; (c) `pt` and `st` both equal the moment after CONNECT (`0.0042`); (d) `st` equals `pt` (`0.0029`). On successful SFTP downloads the port's `pt` equals `ac` (end of the SSH handshake); in both references `pt` comes later, after SFTP init.
- **Likely location:** SSH: `Curl.Original.Protocol.Ssh.UnitLibrary/SshProtocolHandler.cs`, `SshTransferClock.Stamp` (~line 565; it drops `authenticated` on an auth failure). MQTT: `Curl.Original.Protocol.Mqtt.UnitLibrary/MqttProtocolHandler.cs`, `StampTimings` (~line 244), which passes `requestStarted` as `starttransfer`.
- **Acceptance check:** (a) prints `pt` = `st` ≈ `tt`; (b) prints `ac` ≈ `ct`, not 0; (c) prints `st` at the PUBLISH arrival (about 0.04 s, greater than the connect time); (d) prints `st=0.000000`.

### STD-270: Windows: when SASL NTLM cannot build its type-3 message, IMAP/POP3/SMTP exit 67 "Login denied" instead of 94, without the handshake-failure line

- **Severity:** Low · **Confidence:** Confirmed (IMAP, POP3, SMTP; 2+ runs each) · **Area:** mail SASL NTLM, Windows build (the Linux build logs in with NTLM like REF2).
- **Servers:** `docker run -d --name cyrus -p 127.0.0.1:46143:143 -p 127.0.0.1:46110:110 curlreview/cyrus:1` (wait for `cyrus ready`); for SMTP `docker run -d --name exim -p 127.0.0.1:46025:25 curlreview/exim:1`. Both send an NTLM type-2 message without target information, which Windows SSPI cannot answer.
- **Repro:**
  - `curl -sS -u test:test --login-options AUTH=NTLM "imap://127.0.0.1:46143/INBOX/;UID=1"`
  - `curl -sS -u test:test --login-options AUTH=NTLM pop3://127.0.0.1:46110/1`
  - `curl -sS -u test:test --login-options AUTH=NTLM --mail-from sender@test.local --mail-rcpt test@test.local -T mail.txt smtp://127.0.0.1:46025/client.test.local`
- **Expected (REF1 8.22):** exit 94, `curl: (94) An authentication function returned an error`; with `-v`, `* NTLM handshake failure (type-3 message): Status=0x80090302`.
- **Actual (.NET Windows):** exit 67, `curl: (67) Login denied`, no handshake-failure line. Like REF1, no type-3 message is sent.
- **Likely location:** `Curl.Authentication.UnitLibrary/SecurityContextSaslExchange.cs`: when `StepAsync` fails on the challenge, `RespondAsync` returns `null` and the mail SASL driver reports "Login denied". Raise `SaslAuthenticationFailedException(CurlExitCode.AuthError, …)` and report `NtlmHandshakeLines.Type3Failure(status)`, as `NtlmHttpAuthenticator` does.
- **Acceptance check:** the IMAP repro prints `curl: (94) An authentication function returned an error` and exits 94; with `-v` it also prints the handshake-failure line.

### STD-271: IMAP/POP3/SMTP: `%{time_pretransfer}` is taken right after the TCP connect, and `%{time_appconnect}` is 0 after STARTTLS

- **Severity:** Low · **Confidence:** Confirmed (2 runs per platform) · **Area:** mail write-out timers, both platforms. (STD-152, the earlier all-zero timers, stays fixed.)
- **Servers:** Dovecot `docker run -d --name dovecot -p 127.0.0.1:46144:31143 -p 127.0.0.1:46111:31110 -e USER_PASSWORD=pass -v <review workspace>/docker/dovecot24/zz-curlreview.conf:/etc/dovecot/conf.d/zz-curlreview.conf:ro dovecot/dovecot:2.4.5` (load a message with `curl -u alice:pass -T mail.txt imap://127.0.0.1:46144/INBOX`); Cyrus `curlreview/cyrus:1` (`143→46143`, `110→46110`); Exim `curlreview/exim:1` (`587→46587`).
- **Repro:** `W="conn=%{time_connect} app=%{time_appconnect} pre=%{time_pretransfer} start=%{time_starttransfer}\n"`, then
  - `curl -sS -u alice:pass "imap://127.0.0.1:46144/INBOX/;UID=1" -w "$W" -o /dev/null` (any existing UID)
  - `curl -sS -k --ssl-reqd -u test:test "imap://127.0.0.1:46143/INBOX/;UID=1" -w "$W" -o /dev/null`
  - `curl -sS -k --ssl-reqd -u test:test --mail-from sender@test.local --mail-rcpt test@test.local -T mail.txt smtp://127.0.0.1:46587/c -w "$W" -o /dev/null`
- **Expected (REF1 8.22; REF2 the same):** `pre` comes after the greeting, STARTTLS and login, far later than `conn` (e.g. IMAP `conn=0.0008 pre=0.0162`); after STARTTLS `app` is non-zero (e.g. IMAP `app=0.0686 pre=0.1261`; SMTP `app=0.0169`).
- **Actual (.NET, both platforms):** `pre` is `conn` plus about 0.05 ms (e.g. `conn=0.0028 pre=0.0029 start=0.0170`); `app=0.000000` after every STARTTLS. On Windows, a failed IMAP fetch (exit 78) shows `start=0.000000` where REF1 shows `start` = `pre`.
- **Likely location:** `StampTimings` in `Curl.Original.Protocol.Imap.UnitLibrary/ImapProtocolHandler.cs` (~line 345), `Pop3ProtocolHandler.cs` (~221) and `SmtpProtocolHandler.cs` (~348) pass `connectEnded` as pretransfer, and `connected.Timings` has no STARTTLS handshake time. Stamp pretransfer when the protocol's connect phase (login) ends, and record the STARTTLS handshake end as appconnect.
- **Acceptance check:** the STARTTLS IMAP repro prints `app` > 0 and `pre` > `app` on Windows and Linux; the first repro prints `pre` at least 5 times `conn`.

### STD-272: SMTP: `%{response_code}` is 000 when the server closes after the end-of-data mark; curl reports 354

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs, Linux 2) · **Area:** SMTP write-out, both platforms.
- **Mock server:** `127.0.0.1:46416`: sends `220 mock ready`; answers EHLO with `250-mock` / `250 8BITMIME` and every other command with `250 ok`; answers DATA with `354 go`, reads lines up to `.`, then closes without replying.
- **Repro:** `curl -sS --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:46416/c -w "[%{response_code} %{exitcode}]"`
- **Expected (REF1 8.22 and REF2 8.18):** `[354 56]`, stderr `curl: (56) response reading failed (errno: 0)`.
- **Actual (.NET):** `[000 56]`, with the same stderr and exit code.
- **Likely location:** `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpMailTransaction.cs` (~line 240) sets `responseCode = 0;` before reading the reply to the message; its comment says curl reports 000 here, but both reference curls keep 354.
- **Acceptance check:** the repro prints `[354 56]` on Windows and Linux.

### STD-273: HTTP/3 downloads fail with exit 56 after about 100–137 KB per connection

- **Severity:** High (every HTTP/3 download larger than about 128 KB fails, on both platforms, with two server implementations) · **Confidence:** Confirmed (more than 15 runs; re-verified by the orchestrator) · **Area:** HTTP/3 (`--http3`, `--http3-only`), Windows and Linux.
- **Servers:**
  - Caddy: `docker run -d --name caddy -p 127.0.0.1:44130:44130 -p 127.0.0.1:44130:44130/udp -v <dir>/Caddyfile:/etc/caddy/Caddyfile:ro -v <dir>/www:/srv:ro caddy:2.11.9-alpine`, with the Caddyfile `{ local_certs skip_install_trust servers { protocols h1 h2 h3 } }` followed by `https://localhost:44130 { tls internal root * /srv file_server }`; `www/big.bin` is 1,000,000 random bytes.
  - Traefik: `traefik:v3.8.0` in front of `traefik/whoami:v1.12.0` as in the review workspace's `docker/traefik/README.md`, HTTPS and HTTP/3 on `127.0.0.1:44112` (443/tcp and 443/udp).
- **Repro:**
  - `curl -sS -k --http3-only -o p.bin -w "[%{exitcode} %{size_download} %{http_version}]\n" https://localhost:44130/big.bin` (the same with `--http3`)
  - `curl -sS -k --http3-only -o p.bin -w "[%{exitcode} %{size_download}]\n" "https://127.0.0.1:44112/data?size=200000"`
  - two 100 KB downloads on one connection: `curl -sS -k --http3-only -o a.bin -o b.bin -w "[%{exitcode} %{size_download}]" "https://127.0.0.1:44112/data?size=100000" "https://127.0.0.1:44112/data?size=100000"`
- **Expected (curl 8.23 `i81b4u/byo-curl:8.23.0-2026120101` and Fedora curl 8.21 `curlreview/curl-fedora:1`, the HTTP/3-capable references):** `docker run --rm i81b4u/byo-curl:8.23.0-2026120101 -sS -k --http3-only -o /dev/null -w "[%{exitcode} %{size_download} %{http_version}]" --connect-to ::host.docker.internal:44130 https://localhost:44130/big.bin` prints `[0 1000000 3]`; Traefik `size=200000` prints `[0 200000 …]`; a 300 KB `--data-binary` POST to Traefik's echo prints `[0 200 up=300000 dl=300466]`.
- **Actual (.NET):** `curl: (56) Failure when receiving data from the peer`, exit 56. Caddy: `[56 118400 3]`, `[56 120505 3]` (orchestrator: `[56 114683 3]`, `[56 104079 3]`, `[56 121866 3]`). Traefik 200000: `[56 131579]`; 1000000: `[56 136680]`; 120000 succeeds in 1 of 3 runs. Two 100 KB downloads: the first succeeds, the second fails `[56 32710]`. POST echo: `[56 200 up=300000 dl=65523]`. Linux build: `[56 136498]`. Downloads up to 100 KB, and HTTP/2 to the same server (`[0 1000000 2]`), work. Traefik's access log shows the response cut short (`200 128628`).
- **Likely location:** QUIC receive flow control in `Curl.Quic.UnitLibrary`: `QuicTransportParameters.cs` advertises `InitialMaxStreamDataBidiLocal = 32768`; `QuicReceiveCredit.cs` (`TakeRaise`) and `QuicStreamSet.cs` raise the limits and send MAX_STREAM_DATA / MAX_DATA. The connection fails after about four windows and the failure carries over to the next request on the same connection, so check the raise-and-send path and the connection-level (MAX_DATA) accounting.
- **Acceptance check:** the Caddy command prints `[0 1000000 3]` and `cmp p.bin www/big.bin` succeeds; the two-download Traefik command prints `[0 100000][0 100000]`; the same on the Linux build.

### STD-274: HTTP/2 over TLS opens more streams than the server's MAX_CONCURRENT_STREAMS, and a `-Z` download of 9 or more URLs hangs

- **Severity:** Medium (the run never ends without `-m` or a kill) · **Confidence:** Confirmed (Windows hung in 15 of 18 runs with 12+ parallel, Linux 3 of 5) · **Area:** HTTP/2 multiplexing with `-Z`, Windows and Linux.
- **Server:** `docker run -d --name lt -p 127.0.0.1:44100:80 -p 127.0.0.1:44101:443 curlreview/lighttpd:1`, then `docker cp lt:/certs/ca.crt lt-ca.crt`. lighttpd sends `MAX_CONCURRENT_STREAMS: 8`; `big.txt` is 98890 bytes.
- **Repro:** `timeout 40 curl -sS -Z --cacert lt-ca.crt -o "b#1.txt" "https://localhost:44101/big.txt?[1-30]" -w "%{exitcode}"` (on Windows add `--ssl-no-revoke`). Narrower: `--parallel-max 12` with `[1-12]`.
- **Expected (REF2 8.18):** 30 transfers, exit 0, every file 98890 bytes, 4 of 4 runs; REF2 respects the limit (2 connections for 12 URLs). With `--http1.1`, and against Caddy's HTTP/2, the port also completes.
- **Actual (.NET):** the run hangs until killed (rc 124) with 0–7 transfers done. `--trace-ascii t.txt --trace-config http/2` shows `[HTTP/2] [0] MAX_CONCURRENT_STREAMS: 8`, yet streams 1 to 23 (12 streams) are opened on one connection; eight files stall at 65500 bytes. `--parallel-max 8` always completes; 9 hangs sometimes; 12 and 16 almost always.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/Http2Session.cs`: the stream-admission check (~lines 159 and 490, `Frames.PeerSettings.MaxConcurrentStreams ?? int.MaxValue`) runs before the server's first SETTINGS frame is read, so every waiting transfer is admitted. Also check queueing in `Curl.Engine.UnitLibrary/ManagedMultiTransfer.Queueing.cs`.
- **Acceptance check:** the repro exits 0 within 10 seconds in 10 of 10 runs on Windows and Linux, and a trace shows at most 8 open streams per connection at any time.

### STD-275: under `-Z`, a `-D` file shared across `--next` groups keeps only the last group's headers

- **Severity:** Medium (data loss: earlier header dumps are overwritten) · **Confidence:** Confirmed (4 runs, 2 variants) · **Area:** `-D` with `-Z` and `--next`, Windows build. Next to the BL-6174 / ADR-1520 fix.
- **Server:** any HTTP/1.1 server; e.g. `mccutchen/go-httpbin:2.26.0` on `127.0.0.1:P` (`/status/201`, `/status/202`, `/status/203`).
- **Repro:** `curl -sS -Z -D h.txt -o NUL http://127.0.0.1:P/status/201 --next -D h.txt -o NUL http://127.0.0.1:P/status/202 --next -D h.txt -o NUL http://127.0.0.1:P/status/203; grep HTTP h.txt` (also with `--parallel-max 1`).
- **Expected (REF1 8.22):** `h.txt` holds three status lines (`HTTP/1.1 201`, `202`, `203`), 120 bytes. (Without `-Z`, both curls keep only the last head; the port matches there.)
- **Actual (.NET Windows):** `h.txt` holds only `HTTP/1.1 203 …` (38 bytes); the 201 and 202 heads are lost. Within one group (`-D h.txt` for each URL) the port matches curl.
- **Likely location:** `Curl.Console`, where `-D` is opened per transfer under `-Z`: the first transfer of each later `--next` group still opens the file with truncation, while curl's later groups append.
- **Acceptance check:** under `-Z`, `grep -c HTTP h.txt` prints `3`.

### STD-276: TLS options in a later `--next` group stop reuse of a plain-HTTP connection, while `--ssl-reqd` does not

- **Severity:** Low (an extra connection; `%{num_connects}` and `%{local_port}` differ) · **Confidence:** Confirmed · **Area:** connection reuse with `--next`, Windows and Linux. Next to the STD-242 fix.
- **Server:** any HTTP/1.1 server on `127.0.0.1:P` with `/hello`.
- **Repro:** `curl -sS -o /dev/null -w "[%{num_connects}]" http://127.0.0.1:P/hello --next -k -o /dev/null -w "[%{num_connects}]\n" http://127.0.0.1:P/hello`; repeat with each of `--tlsv1.2`, `--tlsv1.3`, `--tls-max 1.2`, `--ssl-no-revoke`, `--ssl-revoke-best-effort`, `--cacert <file>`, `--ciphers AES`, `--ssl-allow-beast`, `--curves x25519`, `--no-sessionid`, `--pinnedpubkey sha256//x`, `--proxy-insecure`, and `--ssl-reqd` in place of `-k`.
- **Expected (REF1 8.22 and REF2 8.18):** `[1][0]` for every option except `--ssl-reqd`, which gives `[1][1]`.
- **Actual (.NET):** `[1][1]` for every TLS option listed; `[1][0]` for `--ssl-reqd`. Linux the same.
- **Likely location:** `Curl.Networking.UnitLibrary/ConnectionPoolKey.cs`: `Configuration` (the TLS settings) is compared even when `UseTls` is false. curl ignores TLS settings for a non-TLS connection but does count `--ssl-reqd`.
- **Acceptance check:** the `-k`, `--tlsv1.2` and `--cacert` variants print `[1][0]`; `--ssl-reqd` prints `[1][1]`.

### STD-277: write-out variables after an `-o` write failure (exit 23) differ from curl

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `-w`, Windows build.
- **Mock server (Python, `127.0.0.1:44000`):** `/redir?code=302&to=/echo` answers 302 with `Location: /echo` and body `moved\n`; `/status?code=200&body=` answers 200 with an empty body.
- **Repro** (the directory `nodir` does not exist):
  - (a) `curl -sS -o nodir/x -w "[%{redirect_url}|%{http_code}]" "http://127.0.0.1:44000/redir?code=302&to=/echo"`
  - (b) `curl -sS -o nodir/x -w "[%{http_code}|%{num_connects}|%{remote_port}|%{errormsg}]" "http://127.0.0.1:44000/status?code=200&body="`
- **Expected (REF1 8.22):** (a) `[|302]`, exit 23, stderr `curl: (23) client returned ERROR on write of 6 bytes`; (b) `[200|1|44000|Failed writing received data to disk/application]`, exit 23.
- **Actual (.NET Windows):** (a) `[http://127.0.0.1:44000/echo|302]` (also in `%{json}`, and with `--max-filesize 2` or `-D -`); (b) `[000|0|-1|]`, exit 23, although the request was sent and the 200 received (the server log shows it).
- **Likely location:** `Curl.Console` write-out reporting when a transfer fails on a body write (`CurlCommandRunner.OutputFileTransfer.cs`, `ReportAsync`).
- **Acceptance check:** (a) prints `[|302]`; (b) prints `[200|1|44000|Failed writing received data to disk/application]`.

### STD-278: Linux: `-C - -o <FIFO>` and `--etag-save <FIFO>` hang

- **Severity:** Low (rare) · **Confidence:** Confirmed (2 runs) · **Area:** named-pipe output, Linux build. Next to the recent named-pipe and append fixes.
- **Server:** any HTTP server on `127.0.0.1:P` serving a 100-byte file and a URL that sends an `ETag`.
- **Repro (bash):**
  - `mkfifo p; (cat p > got.txt) & timeout 10 curl -sS -C - -o p http://127.0.0.1:P/<100-byte file>; echo rc=$?; wc -c < got.txt`
  - the same FIFO setup with `timeout 10 curl -sS --etag-save p -o /dev/null http://127.0.0.1:P/<URL with ETag>; echo rc=$?`
- **Expected (REF2 8.18):** `-C -`: rc=0 and `got.txt` holds 100 bytes. `--etag-save`: `curl: (23) client returned ERROR on write of 16 bytes`, rc=23. (`-C 10 -o p` works in both.)
- **Actual (.NET Linux):** rc=124 (killed by `timeout`) in both cases; `got.txt` is empty.
- **Likely location:** `-C -`: the append open (`EndAppendingStream` / `PhysicalFileSystem` `FileWriteMode.Append`, ADR-1520) or the resume-size probe in `Curl.Console/DeferredOutputFileStream.cs` blocks on a FIFO. `--etag-save`: `Curl.Console/CurlCommandRunner.EtagFiles.cs`.
- **Acceptance check:** the `-C -` repro gives rc=0 with 100 bytes received; the `--etag-save` repro ends within 2 seconds.

### STD-238: a TLS failure inside an HTTP-proxy CONNECT tunnel for a non-https scheme reports `%{num_connects}` 2 instead of 1 (PARTLY FIXED)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** write-out over a CONNECT tunnel: imaps, pop3s, smtps, ftps, ldaps, mqtts, wss. `%{http_code}` and `%{http_connect}` are now right; https now gives `nc=1`.
- **Mock servers:** a no-auth HTTP proxy on `127.0.0.1:43010` that answers CONNECT with 200 and pipes; a listener on `127.0.0.1:43992` that reads 10 bytes, sends garbage and closes.
- **Repro:** `curl -s -m 3 -p -o /dev/null -w "[%{exitcode} hc=%{http_code} cn=%{http_connect} nc=%{num_connects}]\n" -x http://127.0.0.1:43010 imaps://127.0.0.1:43992/` (also `pop3s`, `smtps`, `ftps`, `ldaps`, `mqtts`, `wss`).
- **Expected (REF1 8.22 and REF2 8.18):** `[35 hc=000 cn=200 nc=1]`.
- **Actual (.NET, both platforms):** `[35 hc=000 cn=200 nc=2]`; only one CONNECT reaches the proxy.
- **Likely location:** `Curl.Engine.UnitLibrary/ManagedEasyTransfer.Finish.cs`, `WithConnectionEndPoints`, adds 1 on top of a connection the protocol handler already counted.
- **Acceptance check:** the imaps repro prints `[35 hc=000 cn=200 nc=1]` on Windows and Linux.

---

## Part B — .NET extended protocols and extension options

Judged against the port's own documentation (`curl --extended-help`, `Documentation/`, ADRs), the relevant specs, and its handling of original protocols; never against C curl.

### EXT-133: `--user-from-keychain` sends the stored user name and password to any redirect target, cross-host or cross-port, without `--location-trusted`

- **Severity:** High (credential leak) · **Confidence:** Confirmed (Windows, 2 runs, 6 cases; re-verified by the orchestrator) · **Area:** extension option `--user-from-keychain` (`Curl.Extension.OsCredentialStore`), with `-L`. Windows build (Linux not tested: no libsecret in WSL).
- **Mock servers:** `127.0.0.1:48001`, where `/redir?to=<url>[&code=307]` answers 302 (or 307) with `Location: <url>`; `127.0.0.1:48002`, which answers 200 and logs every request head.
- **Repro (PowerShell):**
  1. `cmdkey /generic:r8-curlreview-test /user:kuser /pass:KCPW9`
  2. `curl.exe -sS --user-from-keychain r8-curlreview-test -L "http://127.0.0.1:48001/redir?to=http://localhost:48002/kcA" -o $null`
  3. `curl.exe -sS --user-from-keychain r8-curlreview-test -L "http://127.0.0.1:48001/redir?to=http://127.0.0.1:48002/kcD&code=307" -o $null` (same host, different port)
  4. Control: `curl.exe -sS -u kuser:KCPW9 -L "http://127.0.0.1:48001/redir?to=http://localhost:48002/uC" -o $null`
  5. `cmdkey /delete:r8-curlreview-test`
- **Expected (port's own docs):** ADR-1144 and `CredentialedTransferContext` say the stored credential is used "in place of any `-u`", so `-u`'s redirect rule applies: no credential to another host or port unless `--location-trusted` (the OAuth2 hook already follows this rule, BL-5011). The control (step 4) sends no `Authorization` to 48002.
- **Actual (.NET Windows):** 48002 logs `GET /kcA` and `GET /kcD` with `Authorization: Basic a3VzZXI6S0NQVzk=` (`kuser:KCPW9`), exit 0. The control sends none.
- **Likely location:** `Curl.Extension.OsCredentialStore.UnitLibrary/OsCredentialStoreTransferHook.cs` with `CredentialedTransferContext.cs`: the credential is applied on every hop. Apply it only where `-u` would be sent (honour `SendsCookieStrings == false` / the origin check, as `OAuth2TransferHook` does).
- **Acceptance check:** steps 2 and 3 log no `Authorization` header on 48002; adding `--location-trusted` sends it; a same-origin redirect still sends it.

### EXT-134: `gs://` downloads and uploads drop the URL query (`?generation=N`), so the live object is read or overwritten instead of the named generation, with exit 0

- **Severity:** Medium (silent wrong operation) · **Confidence:** Confirmed · **Area:** extended protocol gs, both platforms.
- **Mock server:** an HTTPS server on `127.0.0.1:47010` that logs request lines (any host is routed to it with `--connect-to ::127.0.0.1:47010`). `up.txt` is any small file.
- **Repro:**
  - `curl -sS -k --connect-to ::127.0.0.1:47010 --oauth2-bearer T "gs://bkt/obj?generation=1700000000000001" -o out.bin`
  - `curl -sS -k --connect-to ::127.0.0.1:47010 --oauth2-bearer T -T up.txt "gs://bkt/obj2?generation=5"`
- **Expected:** the query is sent (`GET /bkt/obj?generation=1700000000000001`, `PUT /bkt/obj2?generation=5`), as the port already does for s3 and az and for gs listings; with HMAC signing, the canonical query includes it.
- **Actual (.NET):** `GET /bkt/obj` and `PUT /bkt/obj2`, exit 0.
- **Likely location:** `Curl.Extended.Protocol.GoogleCloudStorage.UnitLibrary/Client/GcsProtocolHandler.cs`, `TransferAsync`: only `ListAsync` passes `GcsEndpoint.QueryOf`; pass it for object transfers too, and to `GcsRequestSigner`.
- **Acceptance check:** the mock logs `GET /bkt/obj?generation=1700000000000001` and `PUT /bkt/obj2?generation=5`.

### EXT-135: `-d`, `--data-binary`, `-F` and `--json` are silently ignored on s3, gs, az, abfs/abfss and oci: a plain GET is sent, nothing is uploaded, exit 0

- **Severity:** Medium (silent non-upload) · **Confidence:** Confirmed · **Area:** extended protocols s3, gs, az, abfs/abfss, oci, both platforms.
- **Mock server:** the HTTPS logger on `127.0.0.1:47010` from EXT-134; `up.txt` any small file.
- **Repro:**
  - `curl -sS -k --connect-to ::127.0.0.1:47010 --oauth2-bearer T -d data s3://bkt/obj -o /dev/null -w "%{exitcode}\n"`
  - the same with `--data-binary @up.txt gs://bkt/obj`, `-d x az://acct/ctr/b`, `--data-binary @up.txt abfss://fs@acct/x`, `-F f=@up.txt s3://bkt/obj`, `--json '{}' gs://bkt/obj`, and `-d x` on an `oci://` URL
- **Expected:** the port's own rule for these schemes refuses methods it cannot honour: `-X POST` and `-I` already exit 4 with a message pointing to `-T`. Request-body options should be refused the same way (or uploaded), never ignored.
- **Actual (.NET):** each sends a plain GET (logged by the mock) and exits 0; the data is not uploaded.
- **Likely location:** `GcsRequestMethod.RefusalOf` and the S3 / Azure / OCI equivalents check `-X` and `-I` but not `PostData` / form / JSON.
- **Acceptance check:** `curl -d data s3://bkt/obj` exits 4 with a message naming `-T`, and the mock logs no request; the same for each scheme and option listed.

### EXT-136: OAuth2 flows and `--dpop` add their own `Authorization` header next to a user `-H "Authorization: …"`, so two `Authorization` headers are sent; `-H "Authorization:"` does not remove the generated one

- **Severity:** Medium (silent wrong request) · **Confidence:** Confirmed (Windows 3 runs, Linux 1) · **Area:** extension options `--oauth2-client-credentials` (and the other OAuth2 flows) and `--dpop`, both platforms.
- **Mock servers:** a token endpoint on `127.0.0.1:48001`: `POST /token` answers `{"access_token":"ACCESSTOK-n","token_type":"Bearer","expires_in":3600}`; a raw request logger on `127.0.0.1:48003`. `ec-p256-pkcs8.pem` is any P-256 private key in PKCS#8.
- **Repro:**
  1. `curl -sS --oauth2-token-cache "" --oauth2-client-credentials http://127.0.0.1:48001/token --oauth2-client-id cid -H "Authorization: Bearer HDRTOK7" http://127.0.0.1:48003/res`
  2. the same with `-H "Authorization:"` and URL `http://127.0.0.1:48003/b`
  3. `curl -sS --dpop ec-p256-pkcs8.pem --oauth2-bearer BTOK -H "Authorization: Bearer HDRTOK7" http://127.0.0.1:48003/a`
- **Expected (port's own rules):** a `-H` header of the same name wins over a generated one: `--oauth2-bearer` with `-H "Authorization: …"` already sends only the `-H` value; ADR-1146 says the "-H field of same name" wins; ADR-1347 refuses a conflicting `-H DPoP:` with exit 2; RFC 9110 §11.6.2 allows one `Authorization` value. So request 1 has one `Authorization: Bearer HDRTOK7` (or the run exits 2 naming the conflict), request 2 has none, request 3 has one.
- **Actual (.NET):** request 1 carries both `Authorization: Bearer HDRTOK7` and `Authorization: Bearer ACCESSTOK-9`; request 2 still carries `Authorization: Bearer ACCESSTOK-11`; request 3 carries `Authorization: Bearer HDRTOK7`, a `DPoP` proof and `Authorization: DPoP BTOK`. All exit 0; `--har` records both headers.
- **Likely location:** `Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2TransferHook.cs` (~lines 117–125): `context.WithRequestHeaders([authorization])` without checking `context.Http.Headers`; the same in the DPoP hook.
- **Acceptance check:** request 1 has exactly one `Authorization` header (`Bearer HDRTOK7`) or exits 2 naming the conflict; request 2 has none; request 3 has exactly one.

### EXT-137: `--cache-dir` (fresh hit or 304 revalidation) and `--replay` write the header block twice to `-D`

- **Severity:** Medium (wrong output file) · **Confidence:** Confirmed (Windows 5 runs, Linux 2) · **Area:** extension options `--cache-dir` and `--record` / `--replay`, both platforms.
- **Mock server:** `127.0.0.1:48001`: `/cache?...&cc=max-age=0&etag=e1` answers 200 with `Cache-Control: max-age=0` and `ETag: "e1"`, and 304 when `If-None-Match: "e1"` is sent; `/x` answers 200 `ok`.
- **Repro:**
  - `U="http://127.0.0.1:48001/cache?t=6&cc=max-age=0&etag=e1"; curl -sS --cache-dir cd3 "$U" -o /dev/null; curl -sS --cache-dir cd3 "$U" -D h1.txt -o /dev/null; grep -c "^HTTP" h1.txt`
  - `curl -sS --record rr1 http://127.0.0.1:48001/x -o /dev/null; curl -sS --replay rr1 http://127.0.0.1:48001/x -D r1.txt -o /dev/null; grep -c "^HTTP" r1.txt`
- **Expected (ADR-1069, ADR-1135):** one header block per response: both `grep -c` print `1`. A fresh hit (`cc=max-age=60`) also writes one block.
- **Actual (.NET):** both print `2` (also with `-D -`). With `-i -D h2 -o o2`, `o2` has one block and `h2` two.
- **Likely location:** `Curl.Extension.HttpCache.UnitLibrary/StoredResponseOutput.cs` (lines 17–18) and `Curl.Extension.RecordReplay.UnitLibrary/RecordReplayTransferHook.cs` (~lines 80/84) write to both `HeaderOutput` and `DumpHeaderOutput`, but `TransferContextFactory.HeaderOutputOf` (`Curl.Engine.UnitLibrary`) already makes `HeaderOutput` the `-D` stream or a tee. Check `DeltaDownload` / `CapturedResponse.WriteHeadersAsync` too.
- **Acceptance check:** both `grep -c` commands print `1`; with `-i -D h -o o`, each file has one block.

### EXT-138: kafka ignores `--oauth2-bearer`: against an OAUTHBEARER-only broker it fails with exit 56 "Connection disconnected" instead of authenticating or refusing clearly

- **Severity:** Low · **Confidence:** Confirmed · **Area:** extended protocol kafka, SASL.
- **Server:** the review workspace's `docker/kafka-oauth` (Strimzi `1.3.1-0-kafka-4.3.0` + Keycloak 26.8.2), external listener on `127.0.0.1:47160`, Keycloak on `127.0.0.1:47140`. Token: `TOKEN=$(curl -s -u curl-confidential:curl-secret -d grant_type=client_credentials http://127.0.0.1:47140/realms/curlreview/protocol/openid-connect/token | jq -r .access_token)`.
- **Repro:** `curl -sS -m 20 --oauth2-bearer "$TOKEN" -d hello kafka://127.0.0.1:47160/t1`
- **Expected:** SASL OAUTHBEARER (RFC 7628, KIP-255) with the token, record produced, exit 0; or a clear refusal with exit 67 naming OAUTHBEARER, as `-u` already gives (`Kafka broker does not enable SASL PLAIN, it enables: OAUTHBEARER`).
- **Actual (.NET):** `curl: (56) Connection disconnected`; the broker logs a METADATA request during the SASL handshake.
- **Likely location:** `Curl.Extended.Protocol.Kafka.UnitLibrary`, SASL mechanism selection: no OAUTHBEARER, and `context.Http?.BearerToken` is never read.
- **Acceptance check:** the repro produces the record and exits 0, or exits 67 with a message naming OAUTHBEARER / `--oauth2-bearer`.

### EXT-139: uploads from standard input (`-T -`) report `%{size_upload}` 0 on s3, gs, az/abfss, oci, mqtt5 and redis

- **Severity:** Low (the data arrives intact) · **Confidence:** Confirmed · **Area:** write-out for extended-protocol uploads, both platforms.
- **Servers:** `andrewgaul/s3proxy:4.3.0` with `AWS_ENDPOINT_URL=http://127.0.0.1:47100`; `redis:7.4.12-alpine` on `127.0.0.1:47200`. `crlf.bin` is a 20-byte file.
- **Repro:**
  - `cat crlf.bin | curl -sS -T - s3://bkt1/stdin2 -o /dev/null -w "%{size_upload}\n"`
  - `cat crlf.bin | curl -sS -T - redis://127.0.0.1:47200/SET/sk -o /dev/null -w "%{size_upload}\n"`
- **Expected:** `20`, as with `-T crlf.bin`, and as amqp1 already reports for `--data-binary @-`.
- **Actual (.NET):** `0` (and `%{speed_upload}` 0).
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs`, `UploadPosition`, returns `Position` only when the stream `CanSeek`; count bytes read instead.
- **Acceptance check:** both commands print `20` on Windows and Linux.

### EXT-140: `--ws-repl` echoes an invalid or reserved server close code (999, 1005, 1006, 0) instead of answering 1002

- **Severity:** Low · **Confidence:** Confirmed (Windows 2 runs plus Autobahn, Linux 2) · **Area:** extension option `--ws-repl`, both platforms.
- **Servers:** a mock WebSocket server on `127.0.0.1:48021` that sends text `hi`, a ping `p1`, and after 1 s a close frame with code 1006 (a second one on `127.0.0.1:48022` uses 999), logging the client's frames; Autobahn TestSuite 25.10.1 cases 7.9.1–7.9.9.
- **Repro:** `(sleep 4) | curl -sS -m 8 --ws-repl ws://127.0.0.1:48021/ -w "[%{exitcode}]\n"`
- **Expected:** the help text says the REPL "answers pings and closes"; RFC 6455 §7.4.1 forbids codes 0–999, 1004, 1005, 1006 and 1015 on the wire, so the client must answer a protocol error (1002). The session already answers 1007 / 1002 in other error cases (`WebSocketReplEnding`).
- **Actual (.NET):** the client's close frame carries `\x03\xee` (1006) or `\x03\xe7` (999); exit 0. Autobahn 7.9.1–7.9.9 report WRONG CODE.
- **Likely location:** `Curl.Extension.WebSocketRepl.UnitLibrary/Session/WebSocketReplSession.cs`, `AnswerCloseAsync`, echoes `closePayload[..2]`; `EndOnServerCloseAsync` checks only UTF-8 validity.
- **Acceptance check:** against the 1006 mock the client's close carries `\x03\xea` (1002); Autobahn 7.9.1–7.9.9 pass.
