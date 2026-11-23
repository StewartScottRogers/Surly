# Curl Fitness Review — 2026-11-18T0633

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-18 06:33 (local; testing ran 05:50–06:33) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `ec53afc2ab1e2484a50d66df3fe250ebd891e6f8` ("Merge pull request #378 from StewartScottRogers/factory/merge-20261118-030818"), 154 commits after the previous review's `9561bbe` |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `ec53afc`, the reviewed commit). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`; Linux reports an OpenSSL build. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2, SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP). Used for the Linux build, HTTP/2, SMB and the OpenLDAP dialect. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: a full TLS trust-route pass, HTTP/1.1, HTTP/2, file modes, sockets, config discovery, FTP and TFTP (first Linux pass for both), LDAP, SMB, SFTP/SCP, and Linux reruns of the HTTP, `--segments`, record and abfs findings. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 5 | 8 | 35 | 48 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 1 | 4 | 13 | 18 |

All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all six High findings (STD-113, STD-114, STD-115, STD-116, STD-117, EXT-085) and EXT-091.

Numbering: new findings continue from the previous report (STD-113 onward, EXT-085 onward), so no ID is reused.
Three still-open findings keep their old IDs (STD-074, STD-101, STD-111). Remainders of partly fixed findings get new IDs (noted in each).

### Release readiness verdict

**Not ready for a public release yet.** Every blocker and every "before drop-in" item from the previous report is fixed, and about 33 of the previous 37 findings are fixed. But the new code that fixed them brought six new High problems, each in the same area as a fix from the last round:
three in Windows certificate verification (the new hand-built name-constraint and CRL checks fail open on the cases next to the ones that were tested), two in LDAP (the new DIGEST-MD5 security layer can be stripped, and the Linux build never uses SASL at all), and one in the new Azure emulator mapping (`abfs://` sends the user's token to a third party's storage account).
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-113 | High | Windows: the port's own CRL check (intermediate-only `--cacert`/`--proxy-cacert`) ignores the CRL's scope and critical extensions; an on-path attacker can swap the plain-http CRL and a revoked certificate is accepted in the default configuration |
| STD-114 | High | Windows: name constraints are not applied to the subject CN of a leaf with no DNS SAN; a constrained CA can issue a certificate for an excluded host |
| STD-115 | High | Windows: an IPv4-only permitted IP name constraint does not constrain an IPv6 SAN |
| STD-116 | High | Windows LDAP `--digest` silently falls back to `qop=auth` (no encryption) when the challenge lacks auth-conf/3des; curl refuses, so a MITM can strip the protection |
| STD-117 | High | Linux LDAP ignores `--digest`/`--ntlm`/`--negotiate`/`AUTH=` and sends the password in a cleartext simple bind |
| EXT-085 | High | `abfs://`/`abfss://` with host `localhost` or `[::1]` send the bearer token to `localhost.dfs.core.windows.net`, a real storage account owned by someone else |
| STD-118 | Medium | Windows: directoryName, rfc822Name and URI name constraints are not evaluated (chains Schannel refuses are accepted) |
| STD-129 | Low | Windows: the CRL download follows `http_proxy` and `HTTP_PROXY`, so an environment proxy controls the revocation result |
| STD-131 | Low | Linux: AIA-downloaded certificates are stored under `$HOME` and trusted as intermediates on every later run |
| EXT-090 | Low | `--record` stores URL passwords from `Location` / `Content-Location` in clear |
| EXT-091 | Low | `Link` and `Refresh` URL passwords are written in clear to `--log-file`, `--har` and `--record` |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-123 | `-Z` with a missing `-F @file` sends empty POSTs to every URL but one and reports them as successful |
| STD-124 | `-F` with a missing file in a `--next` run continues and the run exits 0 |
| STD-156 | POP3/SMTP accept a premature SASL success (LOGIN/CRAM-MD5 with `--sasl-ir`) and send or fetch mail where curl stops with "Login denied" |
| STD-134 / STD-136 / STD-137 | Windows LDAP filters (`:dn:` before a named rule, a bare filter with leading spaces, a leading TAB/CR/LF) silently send a different search and exit 0 |
| EXT-086 | `NO_PROXY`/`--noproxy` for s3, gs, az and abfs are matched against the bucket/account name, so traffic silently takes the wrong route |
| EXT-088 | `--segments` ignores `--max-filesize` and writes the whole file, exit 0 |
| EXT-089 | `--segments` with `-H "Range: …"` sends two Range fields and can write the whole file instead of the range, exit 0 |
| EXT-095 | `--record` into an unwritable path records nothing, with no warning and exit 0 |

**Previous blockers (report 2026-11-17T1358), status now:**
- FIXED: STD-092 (DNS name constraints on an intermediate anchor; neighbours remain, see STD-114, STD-115, STD-118), STD-093 (LDAP auth-conf/3des now negotiated and verified against real OpenLDAP; neighbours STD-116, STD-117, STD-122), EXT-073 (SignalR redirect cookies, 10 variants), EXT-077 (log-file Referer), EXT-078 (HAR `Location`/`Content-Location`; `Link`/`Refresh` remain, see EXT-091).
- Previous "before drop-in" items: all FIXED — EXT-074 (`--segments` weak validators), STD-106 (leading-space filter in parentheses; the bare form remains, see STD-136), STD-094 (SOCKS reset → exit 97, ~75 cases), EXT-075 (Kafka first produce to a new topic).

**Strengths:**
- About 1,800 differential and spec cases were run. The HTTP/1.1 and CLI sweep (255 cases), SOCKS (~75 cases) and HTTP/2 vs REF2 (~60) showed no differences beyond the findings listed.
- The new LDAP DIGEST-MD5 `auth-conf` layer works end to end against real OpenLDAP: searches from 62 bytes to 336 KB over multiple SASL buffers are byte-identical to curl.
- Windows revocation below an intermediate anchor (STD-055) and the Linux EKU/verify-reason fixes now match their references; every unusable-CRL variant fails closed.
- Part B against real servers (RabbitMQ 4, Mosquitto 2, Redis 7, NATS 2, Kafka 3.9, Prosody, registry:2, SeaweedFS, Azurite, fake-gcs-server, the MCP SDK): ~470 cases. Every TLS extension scheme exits 60 without `-k` and sends nothing; no password appears in `-v` or `--log-file` for the messaging schemes; SignalR now drops all credentials on a cross-origin redirect.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for TLS, HTTP, files, FTP/TFTP, LDAP, SMB and SFTP, but not for mail, MQTT or most Part B schemes. macOS and arm64 builds were not tested.
- Mostly local mocks. Real servers: OpenLDAP 2.4 (osixia 1.5.0) with SASL, OpenSSH (WSL), pyftpdlib, impacket SMB, mosquitto and the Part B servers above; badssl.com for one Linux system-store check.
- No Kerberos KDC, no Active Directory, no real mail servers, no OCSP responder; system-store routes with a private trusted root were not tested.
- See "Not tested this run" at the end.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged since the previous run.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged since the previous run; `Protocols.md` gained the ADR-1297 proxy rule for HTTPS-carried extension schemes.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

### Previous findings (report 2026-11-17T1358), status now

- **Part A (25):** FIXED — STD-055, STD-081, STD-092, STD-093, STD-094, STD-095, STD-096, STD-098, STD-099, STD-100, STD-102, STD-104, STD-105, STD-106, STD-107, STD-108, STD-109, STD-110, STD-112, and STD-077 / STD-097 (their acceptance checks pass; remaining timing gaps are STD-150 / STD-151). PARTLY FIXED — STD-103 (AIA off on the file and system-store routes; still on for `--capath`, see STD-130, STD-131, STD-132). STILL OPEN — STD-074, STD-101 (narrowed), STD-111 (old check passes only because its mock had no colons).
- **Part B (12):** FIXED — EXT-073, EXT-074, EXT-075, EXT-077, EXT-078, EXT-080, EXT-081, EXT-082, EXT-084; EXT-076 (for oci/s3/gs/az/signalrs; abfs and others remain, see EXT-092, EXT-093); EXT-079 (mostly; `--cache-dir` remains, see EXT-094); EXT-083 (for completed transfers; see EXT-097, EXT-099).

### How to read a finding

"PORT" means the .NET `curl`. "REF" means curl 8.22.0 Schannel (`C:\Program Files\Git\ucrt64\bin\curl.exe`). "REF2" means curl 8.18.0 OpenSSL in WSL Ubuntu.
Mock servers are Python 3, bound to 127.0.0.1. When a finding says "a server that …", any server with exactly that behavior reproduces it.
Port numbers in repros are examples; any free port works.

---

# Part A — Original C curl protocols (judged against REF curl 8.22.0 / REF2 8.18.0)

## What matched (no task needed)

- **Windows TLS (~70 cases):** DNS and IP name constraints in 22 shapes (permitted/excluded, apex, leading dot, case, wildcard SAN, IPv4/IPv6 excluded, non-critical, unsupported registeredID/otherName, constrained intermediate below the anchor and below the root); revocation below an intermediate anchor (good, revoked, revoked intermediate two levels down, 302 redirect, two DPs, future thisUpdate; 16 unusable-CRL variants fail closed with exit 60); `--ssl-no-revoke` does no CRL fetch; HTTPS proxy with good, revoked and name-constrained certificates; the `--ciphers` hand-built TLS path gives the same verdicts; `--pinnedpubkey` (exit 90, multiple pins, PEM), `--proxy-pinnedpubkey`, `-k`, expired / not-yet-valid / CA:FALSE / pathlen / clientAuth-only leaves, `--crlfile`, TLS version limits, `%{ssl_verify_result}`.
- **Linux build vs REF2 (~330 cases):** 17 server configurations × 5 trust routes (76 non-AIA cases match), 18 IP-URL cases, 28 HTTPS-proxy trust cases, 52 HTTP/1.1 cases, output files under 3 umasks and every `-o`/`-O`/`-J`/`--create-dirs`/`--xattr`/`--remove-on-error` shape, write failures (exit 23), Digest, `--anyauth`, netrc, `-T`/`-C` variants, IPv6, unix and abstract sockets, `--interface`, `--resolve`, `.curlrc` discovery (26 cases), file:// (exit 37 cases), HTTP/2 (18), FTP against pyftpdlib (43, first Linux FTP pass), TFTP (12, first Linux TFTP pass).
- **HTTP/1.1, HTTP/2, proxies and CLI (~500):** about 75 SOCKS4/4a/5/5h cases (every handshake step reset, reply codes 1–9, auth, timeouts, `--preproxy`, `--retry`, `-Z`, `--next`); ~90 HTTP/1.1 edge cases (1xx sequences followed by a final response, chunked trailers, HTTP/1.0, short body 18, bad chunk 56, duplicate Content-Length 8, folded headers, LF-only, 120 KB header 100); ~60 HTTP/2 cases vs REF2; 27 CONNECT-proxy cases; a 255-case sweep (redirects, cookies, auth, `-F`/`-d`/`--json`/`--data-urlencode`, resume, `--compressed`, `--fail*`, `--retry*`, `-K`, globbing, `-w %{json}`, `--etag-*`, `--hsts` file reading and writing (first run), `--alt-svc`, `--variable`, `-Z`) with no real differences.
- **LDAP (~250):** a successful SASL DIGEST-MD5 bind against real OpenLDAP with the new `auth-conf`/3DES layer: 10 searches from 62 bytes to 336 KB (65526-byte buffer splits, 63-PDU results, binary values, three URLs per run) byte-identical to REF. Windows filter dialect 61/69 byte-identical on the wire; Linux filter dialect 89/91 vs REF2; LDAP URL variants 32/32 (Windows) and 31/32 (Linux).
- **File transfer, mail and others (~200):** FTP short-download variants (9), explicit FTPS (10) and implicit FTPS (first run), TFTP, SMB on both builds, DICT/Gopher (10), TELNET `-t` (9, identical wire bytes), IMAP SASL early-OK (16) and custom requests (10), CRAM-MD5 bad challenge, STARTTLS that really upgrades on SMTP/IMAP/POP3 and implicit smtps/imaps/pop3s (12, first run), SMTP `--mail-rcpt-allowfails`/VRFY/EXPN/HELP/`--mail-auth`, MQTT against mosquitto, SFTP/SCP on Linux against OpenSSH.

## Findings

### STD-113: Windows: the CRL check below an intermediate-only `--cacert` / `--proxy-cacert` anchor ignores the CRL's scope and critical extensions, so a revoked certificate is accepted
- **Severity:** High (security weakening: the CRL is fetched over plain http, so an on-path attacker can serve another list the same CA signed — its CA-only list, a partition or a delta list — that does not cover the certificate, and a revoked server or proxy certificate is accepted in the default configuration)
- **Confidence:** Confirmed (each variant at least 2 runs by the reviewer; 5 variants re-reproduced twice by the orchestrator)
- **Protocol/area:** HTTPS and HTTPS-proxy certificate revocation, Windows build (the ADR-1294 code path)
- **Repro:**
  1. PKI: `root.pem` self-signed CA. `intA.pem` signed by root: CA:TRUE, keyUsage keyCertSign+cRLSign. Leaves signed by intA: SAN `DNS:localhost`, EKU serverAuth, each with a CRL distribution point `http://127.0.0.1:40080/b/<variant>.crl`. Leaf `rev_idp_other` is also listed as revoked in intA's normal CRL.
  2. For each variant, serve over http at that URL a CRL signed by intA's key, issuer = intA's subject, current thisUpdate/nextUpdate, an AKI and a CRLNumber, and **no revoked entries**:
     - `idp_other`: critical IssuingDistributionPoint whose fullName is `URI:http://127.0.0.1:40080/partition/other.crl` (not the certificate's DP)
     - `caonly`: critical IDP with `onlyContainsCACerts=TRUE`
     - `somereasons`: critical IDP with `onlySomeReasons=keyCompromise`
     - `delta`: critical `deltaCRLIndicator`
     - `unkcrit`: an unknown critical CRL extension `1.3.6.1.4.1.99999.1`, value `05 00`
  3. Serve each leaf + intA over TLS on 127.0.0.1 (Python `ssl.SSLContext(PROTOCOL_TLS_SERVER).load_cert_chain`, answering `HTTP/1.1 200 OK` with body `hello <name>`).
  4. `curl -sS -m 20 https://localhost:<port>/ --cacert intA.pem`
  5. Proxy: an HTTPS forward proxy presenting `rev_idp_other` + intA, then `curl -sS -x https://localhost:<pport> --proxy-cacert intA.pem http://127.0.0.1:40999/x`
- **Expected (REF):** every variant and the proxy case: `curl: (60) schannel: the revocation status is unknown`, exit 60. Baseline: a CRL with only a non-critical unknown extension, or IDP `onlyContainsUserCerts=TRUE`, gives exit 0 in both.
- **Actual (PORT):** every variant prints `hello <name>`, exit 0 (the revoked `rev_idp_other` leaf included). The proxy case prints the proxied body, exit 0. Same through the `--ciphers` hand-built TLS path.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateRevocationList.cs` `Decode` ("Extensions … are read past and not acted on"); `ServerCertificateVerification.AnchorRevocation.cs` `IsCurrentListOf` / `UsableRevocationList`. Treat a list as unusable ("unknown") when it has any unrecognised critical list or entry extension, a deltaCRLIndicator, or an IDP that does not match the certificate (DP name, onlyContainsCACerts / onlyContainsUserCerts against basicConstraints, onlySomeReasons, indirectCRL).
- **Acceptance check:** the five variant commands and the proxy command exit 60 with `schannel: the revocation status is unknown`. A CRL with only non-critical unknown extensions, and one with IDP `onlyContainsUserCerts=TRUE`, still exit 0.

### STD-114: Windows: name constraints are not applied to the subject CN when the leaf has no DNS SAN, so a CN-only certificate escapes permitted and excluded DNS subtrees
- **Severity:** High (name-constraint bypass: Schannel matches the host against the CN when there is no DNS SAN, so a constrained CA can issue a certificate for an excluded host; default configuration and proxy)
- **Confidence:** Confirmed (3+ runs by the reviewer; re-reproduced twice by the orchestrator)
- **Protocol/area:** HTTPS and HTTPS-proxy verification, `--cacert` / `--proxy-cacert` holding a name-constrained intermediate, Windows
- **Repro:**
  1. Root (self-signed CA) issues two intermediates, CA:TRUE, keyCertSign+cRLSign: `ncExclDns.pem` with critical `nameConstraints = excluded;DNS:localhost`, and `ncPermDns.pem` with critical `permitted;DNS:example.com`.
  2. Leaves with subject `CN=localhost`, EKU serverAuth and **no SAN extension**: `ex_cnonly` under ncExclDns, `pd_cnonly` under ncPermDns. Also a leaf `CN=localhost` with only `SAN IP:127.0.0.1` under ncPermDns.
  3. Serve each as leaf + intermediate (Python ssl server answering 200 `hello`).
  4. Run:
     - `curl -sS https://localhost:<p1>/ --cacert ncExclDns.pem`
     - `curl -sS https://localhost:<p2>/ --cacert ncPermDns.pem --ssl-no-revoke`
     - `curl -sS https://127.0.0.1:<p3>/ --cacert ncPermDns.pem --ssl-no-revoke`
     - `curl -sS -x https://localhost:<pp> --proxy-cacert ncExclDns.pem http://127.0.0.1:40999/x` (proxy presents ex_cnonly)
- **Expected (REF):** `curl: (60) schannel: error 0x00008000`; `error 0x00004000`; `error 0x00004000`; proxy `error 0x00008000`; all exit 60. Control: a leaf with only `SAN IP:127.0.0.1` and `CN=www.example.com` under ncPermDns is accepted by both (REF uses the CN when no DNS SAN exists).
- **Actual (PORT):** exit 0 with the body in all four cases.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` `ListNames` reads only SAN DNS and IP entries. When the leaf has no dNSName SAN, add the subject CN(s) as dNSName names for the constraint check, as CryptoAPI does.
- **Acceptance check:** the first three commands exit 60 with `0x00008000`, `0x00004000`, `0x00004000`; the proxy command exits 60 with `0x00008000`; the IP-SAN-only `CN=www.example.com` control still exits 0.

### STD-115: Windows: an IPv4-only permitted iPAddress name constraint does not constrain an IPv6 SAN
- **Severity:** High (a CA constrained to an IPv4 range can issue a certificate valid for any IPv6 address)
- **Confidence:** Confirmed (2+ runs, two leaves; re-reproduced twice by the orchestrator)
- **Protocol/area:** HTTPS verification, `--cacert` holding a name-constrained intermediate, Windows
- **Repro:**
  1. Intermediate `ncPermIp.pem` signed by a root, critical `nameConstraints = permitted;IP:10.0.0.0/255.0.0.0`.
  2. Leaf with SAN `IP:::1` only, EKU serverAuth; serve leaf + intermediate on a dual-stack listener (`::`).
  3. `curl -sS "https://[::1]:<p>/" --cacert ncPermIp.pem --ssl-no-revoke`
- **Expected (REF):** `curl: (60) schannel: error 0x00004000`, exit 60.
- **Actual (PORT):** `hello …`, exit 0.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` `Applies` treats an address subtree as applying only to its own family (`subtree.Value.Length == name.Value.Length * 2`), so `BreaksPermitted` finds no applicable subtree. When permitted iPAddress subtrees exist, an address of the other family must count as not permitted. Excluded subtrees stay as they are (REF and PORT agree that an IPv6-only excluded subtree does not exclude an IPv4 SAN).
- **Acceptance check:** the command exits 60 with `schannel: error 0x00004000`. A leaf with `IP:127.0.0.1` under an excluded `::1/128` constraint still exits 0.

### STD-116: Windows LDAP `--digest` falls back to `qop=auth` (no security layer) when the challenge lacks auth-conf with 3des; curl refuses to bind, so a man-in-the-middle can strip the protection
- **Severity:** High (security downgrade: the session runs unencrypted and unprotected where REF fails closed; the downgrade is silent)
- **Confidence:** Confirmed (server offering only `auth`: 3 runs; MITM rewrite: 2 runs by the reviewer and 2 by the orchestrator)
- **Protocol/area:** LDAP SASL DIGEST-MD5 bind, Windows
- **Repro:**
  1. `docker run -d --name t-ldap -p 127.0.0.1:42389:389 -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=admin -e LDAP_TLS=false osixia/openldap:1.5.0`
  2. Add `ou=people,dc=example,dc=org` and `uid=alice,ou=people,dc=example,dc=org` (inetOrgPerson, `cn: Alice Example`, `sn: Example`, `userPassword: secret` in cleartext, `description: hello world`) with `ldapadd -x -D cn=admin,dc=example,dc=org -w admin`.
  3. Inside the container, `ldapmodify -Y EXTERNAL -H ldapi:///`: on `cn=config` set `olcAuthzRegexp: {0}uid=([^,]*),(cn=[^,]*,)?cn=digest-md5,cn=auth uid=$1,ou=people,dc=example,dc=org` and `olcSaslSecProps: noanonymous,noplain,maxssf=256`; on `olcDatabase={1}mdb,cn=config` set olcAccess `{0}to * by dn.exact=gidNumber=0+uidNumber=0,cn=peercred,cn=external,cn=auth manage by * break`, `{1}to attrs=userPassword by self write by dn="cn=admin,dc=example,dc=org" write by anonymous auth by * none`, `{2}to * by * read`. Check: `ldapwhoami -H ldap://localhost -Y DIGEST-MD5 -U alice -w secret` prints alice's DN.
  4. A MITM TCP relay on 127.0.0.1:42881 → 42389 that, in server-to-client data, replaces the regex `qop="auth,auth-int,auth-conf",cipher="[^"]*"` with a same-length string `qop="auth",x="yyy…y"` (no BER length changes) and logs both directions.
  5. `curl -sS -m 15 -u alice:secret --digest "ldap://127.0.0.1:42881/ou=people,dc=example,dc=org?cn,description?sub?(uid=alice)"`
  6. Without a MITM: set `olcSaslSecProps: noanonymous,maxssf=0` (the server then offers only `qop="auth"`), restart, and run step 5 against a plain logging relay.
- **Expected (REF):** no digest-response is sent; `curl: (38) LDAP local: bind via ldap_win_bind Operations Error`, exit 38; no search data crosses the wire.
- **Actual (PORT):** it answers with `qop=auth`, the bind succeeds, and the SearchRequest and the result (`Alice Example`, `hello world`) travel as plain BER (first byte `0x30`). It prints the entry, exit 0, with no warning.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapDigestMd5Bind.cs` `ChooseQop` ("auth-conf when offered with 3des, else auth"). ADR-1292 chose this fallback, but it contradicts the WinLDAP behaviour the ADR's own context cites. In the WinLDAP dialect refuse the bind when auth-conf with a supported cipher is not offered.
- **Acceptance check:** steps 5 and 6 exit 38 with `curl: (38) LDAP local: bind via ldap_win_bind Operations Error`; the relay log shows no `qop=auth` response and no plaintext SearchRequest. The unmodified server still binds with `qop=auth-conf,cipher=3des`.

### STD-117: Linux LDAP ignores `--digest`, `--ntlm`, `--negotiate` and `--login-options AUTH=…` and sends the password in a cleartext simple bind
- **Severity:** High (credential leak: the user asked for a mechanism that never sends the password, and the password crosses plaintext `ldap://`)
- **Confidence:** Confirmed (5 option variants, 2 runs each; re-reproduced by the orchestrator for `--digest`, `AUTH=DIGEST-MD5` and `--ntlm`)
- **Protocol/area:** LDAP bind, Linux build (OpenLDAP dialect)
- **Repro:**
  1. The OpenLDAP container and SASL setup from STD-116 steps 1–3 (alice with cleartext password `secret`).
  2. In WSL/Linux, a TCP relay on 127.0.0.1:42882 → 127.0.0.1:42389 that logs client-to-server bytes.
  3. `curl -sS -m 15 -u alice:secret --digest 'ldap://127.0.0.1:42882/ou=people,dc=example,dc=org?cn?sub?(uid=alice)'`; also with `--login-options AUTH=DIGEST-MD5`, with `--ntlm`, with `--negotiate`, and with `--login-options AUTH=CRAM-MD5` instead of `--digest`.
  4. Count `secret` in the client-to-server bytes.
- **Expected (REF2, curl 8.18.0 OpenLDAP):** `--digest` and `AUTH=DIGEST-MD5`: a rootDSE read, then a SASL DIGEST-MD5 bind; prints `DN: uid=alice,…` / `cn: Alice Example`, exit 0; `secret` appears 0 times. `--ntlm`, `--negotiate`, `AUTH=CRAM-MD5` (not offered by this server): `curl: (67) Login denied`, exit 67; `secret` appears 0 times.
- **Actual (PORT, Linux):** every variant sends a 25-byte simple BindRequest with name `alice` and password `secret` in clear, then exits 38 `curl: (38) LDAP: cannot bind`. With a DN user (`-u uid=alice,ou=people,dc=example,dc=org:secret --digest`) the cleartext bind succeeds and the search runs.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs` `ChooseBindKind` returns `LdapBindKind.Simple` whenever the dialect is not WinLdap. The OpenLDAP dialect needs curl's SASL selection (the auth mask and `AUTH=` matched against supportedSASLMechanisms), or it must refuse.
- **Acceptance check:** on Linux, the `--digest` command prints alice's entry, exit 0, and the relay log shows a SASL bind (`0xa3`, `DIGEST-MD5`) and no `secret`. The `--ntlm` command exits 67 `Login denied` with no `secret` on the wire.

### STD-118: Windows: directoryName, rfc822Name and URI name constraints are not evaluated
- **Severity:** Medium (security weakening of CA policy: the chain is accepted although Schannel refuses it; host identity is unaffected unless combined with STD-114)
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** HTTPS verification, `--cacert` holding a name-constrained intermediate, Windows
- **Repro:** three intermediates signed by a root with critical name constraints, each with a leaf having SAN `DNS:localhost, IP:127.0.0.1, IP:::1` and EKU serverAuth:
  1. `ncPermDir.pem` (`permitted;dirName:O=Good`), leaf subject `O=Evil, CN=localhost`.
  2. `ncPermEmail.pem` (`permitted;email:example.com`), leaf with extra SAN `email:evil@other.org`.
  3. `ncPermUri.pem` (`permitted;URI:.example.com`), leaf with extra SAN `URI:https://evil.other.org/`.
  Run `curl -sS https://localhost:<p>/ --cacert <int>.pem --ssl-no-revoke` for each.
- **Expected (REF):** `curl: (60) schannel: error 0x00004000`, exit 60, for all three. A control leaf with subject `O=Good` is accepted by both.
- **Actual (PORT):** exit 0 with the body for all three.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` — `ReadSubtrees` keeps only dNSName and iPAddress subtrees, `ListNames` only DNS and IP SANs. Add directoryName (subject DN prefix match), rfc822Name and URI-host matching.
- **Acceptance check:** the three commands exit 60 with `schannel: error 0x00004000`; the `O=Good` leaf still exits 0.

### STD-119: Windows `--ssl-revoke-best-effort` with an intermediate-only `--cacert` and an unreachable or unusable CRL is refused
- **Severity:** Medium (fails closed: best-effort mode does not work for intermediate-only CA bundles)
- **Confidence:** Confirmed (3 leaves, plus the `--ciphers` path)
- **Protocol/area:** HTTPS revocation, Windows
- **Repro:** root → `intA.pem` (CA) → three leaves (SAN localhost, serverAuth), each served as leaf + intA. One leaf's CRL DP returns HTTP 404 (`http://127.0.0.1:40080/g/404.crl`), one has no CRL DP, one's DP points at a refused port (`http://127.0.0.1:40082/x.crl`). Run `curl -sS https://localhost:<p>/ --cacert intA.pem --ssl-revoke-best-effort` for each.
- **Expected (REF):** `hello …`, exit 0, for all three. A leaf listed as revoked in a reachable CRL is still refused with "has been revoked" (PORT matches that).
- **Actual (PORT):** `curl: (60) schannel: the certificate chain is incomplete`, exit 60.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.ChainErrors.cs` — `RevocationBestEffortTolerates` uses `HasOnlyUnavailableRevocationStatus(chain.ChainStatus)`, which fails because the status also carries PartialChain; `HasOnlyMissingRootOrAnchorRevocationStatus` requires `BelowAnchorRevocation.Clean`. Under best-effort, tolerate `Unresolved`.
- **Acceptance check:** the three commands exit 0 with the body; the revoked-leaf command with `--ssl-revoke-best-effort` still exits 60 with the "has been revoked" text.

### STD-120: Windows: a server that also sends the self-signed root is refused as "untrusted root" when `--cacert` holds only the intermediate and revocation is on
- **Severity:** Medium (fails closed; servers that send the full chain including the root are common)
- **Confidence:** Confirmed (2+ runs, both TLS paths)
- **Protocol/area:** HTTPS verification, Windows
- **Repro:** serve leaf (SAN localhost, serverAuth, CRL DP to a valid, empty CRL from intA) + `intA.pem` + `root.pem` (all three in the chain file). `curl -sS https://localhost:<p>/ --cacert intA.pem`
- **Expected (REF):** the body, exit 0.
- **Actual (PORT):** `curl: (60) schannel: the certificate or certificate chain is based on an untrusted root`, exit 60. With `--ssl-no-revoke` the PORT exits 0.
- **Likely location:** `ServerCertificateVerification.ChainErrors.cs` `HasOnlyMissingRootOrAnchorRevocationStatus` requires `!IsSelfSigned(chain.ChainElements[^1])`, but here the chain runs past the listed anchor to the server-sent root. Cut the chain at the first certificate listed in `--cacert` before the anchor checks (revocation and name constraints; see also STD-126).
- **Acceptance check:** the command exits 0 with the body; the same server with a revoked leaf exits 60 with "has been revoked".

### STD-121: Linux `--capath` / `SSL_CERT_DIR` / `--proxy-capath` holding only an intermediate CA refuses chains that OpenSSL curl accepts
- **Severity:** Medium (false refusal of a valid configuration; fails closed)
- **Confidence:** Confirmed (2 runs, 3 routes)
- **Protocol/area:** HTTPS and HTTPS-proxy verification with a CA directory, Linux build
- **Repro (Linux/WSL):**
  1. PKI with openssl: `root.pem` self-signed CA; `int1.pem` CA (basicConstraints critical CA:TRUE, keyUsage keyCertSign,cRLSign) signed by root; `leaf1.pem` signed by int1 (CA:FALSE, EKU serverAuth, SAN `DNS:localhost,IP:127.0.0.1`).
  2. TLS server on 127.0.0.1:41101 serving `leaf1.pem` + `int1.pem` (answers 200 `hello`); a second on 41121 with the same chain answering any request with 200 (used as HTTPS proxy).
  3. `mkdir capath_int; cp int1.pem capath_int/; openssl rehash capath_int`
  4. `curl -sS -w '%{ssl_verify_result}\n' --capath capath_int https://localhost:41101/`; `SSL_CERT_DIR=capath_int curl -sS https://localhost:41101/`; `curl -sS --proxy-capath capath_int -x https://localhost:41121 http://example.invalid/`
- **Expected (REF2):** all three print `hello`, exit 0, `%{ssl_verify_result}` 0 (OpenSSL curl sets `X509_V_FLAG_PARTIAL_CHAIN`). `--cacert int1.pem` exits 0 in both builds.
- **Actual (PORT):** `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`, exit 60, `%{ssl_verify_result}` 20, on all three routes.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.CaCertificates.cs` — `ChainLeadsToAnyOf` / `RebuildAgainstAnchors` / `EndsAtAnchor` accept only a fully built CustomRootTrust chain. The `--cacert` path's partial-chain tolerance (`ServerCertificateVerification.ChainErrors.cs` `CaCertificateFileAnchorsChain`) is missing on the `--capath` path.
- **Acceptance check:** the three commands exit 0 with `hello` and `%{ssl_verify_result}` 0. A directory holding only an intermediate with `nameConstraints=critical,excluded;DNS:localhost`, against a leaf for localhost signed by it, still exits 60.

### STD-122: LDAP DIGEST-MD5 security layer ignores the server's maxbuf; a request larger than maxbuf goes in one oversized SASL buffer and the server drops the connection
- **Severity:** Medium (large requests fail where REF succeeds; fails closed)
- **Confidence:** Confirmed (maxbuf 1024 and the default 65536, 2 runs each)
- **Protocol/area:** LDAP SASL auth-conf layer, Windows
- **Repro:**
  1. The OpenLDAP container and SASL setup from STD-116 steps 1–3 and a logging relay on 127.0.0.1:42880 → 42389.
  2. Default maxbuf 65536: write `big.cfg` containing `url = "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(|(uid=alice)(cn=<70000 × q>))"` and run `curl -sS -m 20 -u alice:secret --digest -K big.cfg`.
  3. maxbuf 1024: set `olcSaslSecProps: noanonymous,noplain,maxssf=256,maxbufsize=1024`, `docker restart` the container, then `curl -sS -m 20 -u alice:secret --digest "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(|(uid=alice)(cn=<1500 × q>))"`.
- **Expected (REF):** the wrapped SearchRequest is split into buffers of at most maxbuf (65534 + 4614 bytes; 1022 + 630). It prints `DN: uid=alice,…`, exit 0.
- **Actual (PORT):** one buffer of 70126 (or 1630) bytes; the server closes; `curl: (39) LDAP remote: Unavailable`, exit 39.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapSaslSecurityLayer.cs` `WriteAsync` and `LdapDigestMd5Bind.SecurityLayerFor`: the challenge's `maxbuf` is never parsed and `Wrap` is applied to the whole PDU.
- **Acceptance check:** both commands print alice's entry, exit 0; the relay log shows no client SASL buffer longer than the challenge's maxbuf.

### STD-123: `-Z` with `-F name=@missing-file` sends empty POST requests to every URL but one, and those transfers report success
- **Severity:** Medium (silent wrong operation: requests curl never sends reach the server, and the form is dropped)
- **Confidence:** Confirmed (4 runs Windows, 1 Linux)
- **Protocol/area:** HTTP multipart, `-Z` parallel; Windows and Linux builds
- **Repro:** an HTTP server on 127.0.0.1:43000 whose `/echo/*` path echoes the request line, headers and body. In a directory without `nofile.txt`:
  `curl -sS -F a=b -F f=@nofile.txt -Z http://127.0.0.1:43000/echo/a http://127.0.0.1:43000/echo/b http://127.0.0.1:43000/echo/c -w "[%{url} %{exitcode}]\n"`
  Also: `curl -sS -F f=@nofile.txt -Z http://127.0.0.1:43000/echo/a --next -F f=@have.txt http://127.0.0.1:43000/echo/b` (with `have.txt` present).
- **Expected (REF and REF2):** nothing is sent. `curl: (26) Failed to open/read local data from file/application` and `[http://127.0.0.1:43000/echo/a 26]`, exit 26. In the `--next` form, nothing runs.
- **Actual (PORT):** `POST /echo/a` and `POST /echo/b` with `Content-Length: 0` and no multipart Content-Type reach the server and print `[… 0]`; only `/echo/c` gets `curl: (26) …`; exit 26. In the `--next` form the second, valid upload is performed.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`. The `-F` open failure from `Curl.Core.UnitLibrary/Multipart/MultipartFormBodyBuilder.cs` (~line 511, `OpenFailedMessage`) is not handled like the `-T` failure (`CannotOpenUploadFileFailure`, ~line 660).
- **Acceptance check:** the first command sends no request (server log empty), prints exactly `[http://127.0.0.1:43000/echo/a 26]`, exit 26.

### STD-124: `-F` with a missing file: `%{conn_id}`/`%{xfer_id}` are 0 instead of -1, and a `--next` run continues and exits 0
- **Severity:** Medium (the run's exit code hides the failed upload)
- **Confidence:** Confirmed (3 runs Windows, 1 Linux)
- **Protocol/area:** HTTP multipart early failure, write-out, `--next`
- **Repro:** HTTP server on 127.0.0.1:43000 serving `/echo/` and `/hello` (body `hello`); no `nofile.txt` in the working directory.
  1. `curl -sS -F f=@nofile.txt -w "%{conn_id} %{xfer_id} %{exitcode}\n" http://127.0.0.1:43000/echo/` (same with `-F 'f=<nofile.txt'`)
  2. `curl -sS -F f=@nofile.txt -w "%{conn_id} %{xfer_id} %{exitcode}\n" http://127.0.0.1:43000/echo/ --next -w "%{conn_id} %{xfer_id} %{exitcode}\n" http://127.0.0.1:43000/hello`
- **Expected (REF/REF2):** (1) `-1 -1 26`, exit 26. (2) `-1 -1 26`, the run stops, exit 26.
- **Actual (PORT):** (1) `0 0 26`. (2) `0 0 26`, `hello`, `1 1 0`, exit **0**. `-T nofile.txt` already matches REF.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` — the `-F` failure is not the `CannotOpenUploadFileFailure` that stops `TransferAllAsync` and that `TakeConnectionId` / `UsedAConnection` map to -1 (the STD-110 fix covers `-T` only).
- **Acceptance check:** (1) prints `-1 -1 26`; (2) prints only `-1 -1 26` and exits 26.

### STD-125: `-f`/`--fail` with a proxy that refuses CONNECT (403/407) exits 7; curl exits 22
- **Severity:** Medium (scripts that test for exit 22 after `--fail` see the wrong code)
- **Confidence:** Confirmed (3 runs Windows, 1 Linux)
- **Protocol/area:** HTTP proxy CONNECT, `--fail`
- **Repro:** a TCP proxy on 127.0.0.1:43052 answering any request with `HTTP/1.1 403 Forbidden\r\nContent-Length: 4\r\nX-Proxy: yes\r\n\r\nnope`; another on 43051 answering `HTTP/1.1 407 Proxy Auth\r\nProxy-Authenticate: Basic realm="p"\r\nContent-Length: 4\r\n\r\nauth`.
  - `curl -sSk -f -x http://127.0.0.1:43052 https://127.0.0.1:43443/hello -w "[%{exitcode} %{http_connect}]\n"`
  - `curl -sS -f -p -x http://127.0.0.1:43052 http://127.0.0.1:43000/hello -w "[%{exitcode}]\n"`
  - `curl -sSk -f -x http://127.0.0.1:43051 https://127.0.0.1:43443/hello -w "[%{exitcode}]\n"`
- **Expected (REF and REF2):** `curl: (22) The requested URL returned error: 403` (or `407`), `[22 403]`, exit 22. Without `-f`, and with `--fail-with-body`, REF gives exit 7 `CONNECT tunnel failed, response 403`.
- **Actual (PORT):** `curl: (7) CONNECT tunnel failed, response 403` (or `407`), `[7 403]`, exit 7, even with `-f`.
- **Likely location:** `Curl.Networking.UnitLibrary/TcpConnector.cs` ~line 2158 (`CONNECT tunnel failed, response {code}` → `CurlExitCode.CouldntConnect`); `--fail` is not applied to a CONNECT status ≥ 400.
- **Acceptance check:** the first command prints `curl: (22) The requested URL returned error: 403` and `[22 403]`, exit 22; without `-f` it still exits 7.

### STD-126: Windows: name constraints of certificates above the `--cacert` anchor (sent by the server) are enforced
- **Severity:** Low (fails closed)
- **Confidence:** Confirmed (2+ runs)
- **Protocol/area:** HTTPS verification, Windows
- **Repro:** root → `ncPermDns.pem` (critical `permitted;DNS:example.com`) → `ncSubBelowPermDns.pem` (CA, critical `permitted;DNS:localhost`) → leaf with SAN `DNS:localhost`. The server sends leaf + ncSubBelowPermDns + ncPermDns. `curl -sS https://localhost:<p>/ --cacert ncSubBelowPermDns.pem --ssl-no-revoke`
- **Expected (REF):** the body, exit 0 (the anchor is trusted; constraints above it do not apply).
- **Actual (PORT):** `curl: (60) schannel: error 0x00004000`, exit 60.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` `FindViolation(X509Chain)` loops over all elements from index 1, including those above the listed anchor; stop at the first element in the custom trust store. `WorkOutBelowAnchorRevocation` has the same over-reach.
- **Acceptance check:** the command exits 0; with `--cacert ncPermDns.pem` it still exits 60 with `0x00004000`.

### STD-127: Windows: a PEM-encoded CRL served at the distribution point is not used (curl accepts it)
- **Severity:** Low (fails closed)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTPS revocation below an intermediate anchor, Windows
- **Repro:** root → `intA.pem` → leaf (SAN localhost, serverAuth) with CRL DP `http://127.0.0.1:40080/g/pem.crl`; that URL returns intA's valid CRL as PEM text (`-----BEGIN X509 CRL-----` …). `curl -sS https://localhost:<p>/ --cacert intA.pem`; repeat with a leaf that this CRL lists as revoked.
- **Expected (REF):** good leaf: the body, exit 0. Revoked leaf: `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (PORT):** `curl: (60) schannel: the certificate chain is incomplete`, exit 60, in both cases.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs` `DecodeOrNothing` expects DER only; strip PEM armour before decoding.
- **Acceptance check:** the good leaf exits 0; the revoked leaf exits 60 with the "has been revoked" text.

### STD-128: Windows: an unusable CRL below an intermediate anchor gives "the certificate chain is incomplete"; curl says "the revocation status is unknown"
- **Severity:** Low (message only; exit 60 matches)
- **Confidence:** Confirmed (more than 15 variants)
- **Protocol/area:** HTTPS and proxy revocation, Windows
- **Repro:** root → `intA.pem` → leaf (SAN localhost) served as leaf + intA, whose CRL DP returns HTTP 404 (variants: garbage, empty body, 11 MB, slow body, expired CRL, wrong signing key, other issuer, https/ldap/file DP, refused port, no CDP). `curl -sS https://localhost:<p>/ --cacert intA.pem`
- **Expected (REF):** `curl: (60) schannel: the revocation status is unknown`, exit 60.
- **Actual (PORT):** `curl: (60) schannel: the certificate chain is incomplete`, exit 60.
- **Likely location:** `ServerCertificateVerification.ChainErrors.cs` / `TlsFailureMessages`: when `ReadBelowAnchorRevocation` is `Unresolved`, report the revocation-unknown text instead of the PartialChain text.
- **Acceptance check:** the 404 variant prints `schannel: the revocation status is unknown`, exit 60.

### STD-129: Windows: the CRL download below an intermediate anchor follows the `http_proxy` and `HTTP_PROXY` environment variables, which changes the verification result
- **Severity:** Low (security-relevant: an environment proxy, including uppercase `HTTP_PROXY` that curl deliberately ignores, receives and controls the CRL request; combined with STD-113 it can hide a revocation)
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** HTTPS revocation, Windows
- **Repro:** a TCP listener on 127.0.0.1:40087 that logs and closes. root → `intA.pem` → a leaf revoked in intA's CRL (CRL DP `http://127.0.0.1:40080/crl/intA.crl`, served correctly). `HTTP_PROXY=http://127.0.0.1:40087 curl -sS https://localhost:<p>/ --cacert intA.pem`, then the same with lowercase `http_proxy`.
- **Expected (REF):** `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`; nothing reaches the listener (CryptoAPI ignores these variables).
- **Actual (PORT):** `curl: (60) schannel: the certificate chain is incomplete`; the listener logs `GET http://127.0.0.1:40080/crl/intA.crl HTTP/1.1` (4 attempts per run).
- **Likely location:** `Curl.Networking.UnitLibrary/RevocationListDownload.cs` `new HttpClient` uses `HttpClient.DefaultProxy`; use a handler with `UseProxy = false` (or the WinHTTP system proxy only).
- **Acceptance check:** with `HTTP_PROXY` or `http_proxy` set, the command prints the "has been revoked" text and the listener logs nothing.

### STD-130: Linux `--capath` / `SSL_CERT_DIR` / `--proxy-capath` still download a missing intermediate via AIA (the STD-103 fix covered only the file and system-store routes)
- **Severity:** Low (fails open only toward a chain that still ends at a trusted root; differs from OpenSSL curl)
- **Confidence:** Confirmed (3 runs; the AIA server logs the fetch every time)
- **Protocol/area:** HTTPS and HTTPS-proxy chain building, Linux build
- **Repro (Linux/WSL):**
  1. PKI as in STD-121, plus `leaf1aia` signed by int1 with `authorityInfoAccess=caIssuers;URI:http://127.0.0.1:41080/int1.der`. `openssl x509 -in int1.pem -outform der -out int1.der`; serve that directory with `python3 -m http.server 41080 --bind 127.0.0.1`.
  2. TLS server on 127.0.0.1:41102 serving `leaf1aia` alone (no intermediate); same certificate on 41122 as an HTTPS proxy answering 200.
  3. `mkdir capath; cp root.pem capath/; openssl rehash capath`. Before each run delete `~/.dotnet/corefx/cryptography/x509stores/ca/<SHA1 of int1>.pfx` (see STD-131).
  4. `curl -sS --capath capath https://localhost:41102/`; `SSL_CERT_DIR=capath curl -sS https://localhost:41102/`; `curl -sS --proxy-capath capath -x https://localhost:41122 http://example.invalid/`
  Public equivalent: `curl -sS -o /dev/null -w '%{http_code}\n' --capath /etc/ssl/certs https://incomplete-chain.badssl.com/`
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`, exit 60; no request reaches 41080. The PORT already does this for `--cacert root.pem`, `SSL_CERT_FILE` and `CURL_CA_BUNDLE`.
- **Actual (PORT):** `hello`, exit 0; 41080 logs `GET /int1.der`. The badssl command prints `200`.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.CaCertificates.cs` `RebuildAgainstAnchors` creates a `new X509Chain()` without `DisableCertificateDownloads = true` (used by `ChainLeadsToAnyOf`, `AnchorsRefuseServerPurpose`, `ReasonChainFromAnchors`). ADR-1296's fix went only into `ReadChainAnchors` and `SystemStoreChainPolicy`.
- **Acceptance check:** with the cache cleared, the three commands exit 60 with `(20)` and the 41080 log stays empty; `--capath capath` against a server sending leaf + int1 still exits 0.

### STD-131: Linux build stores AIA-downloaded certificates in `~/.dotnet/corefx/cryptography/x509stores/ca` and uses them on every later run, so `--cacert` and the default store then accept servers that omit their intermediate
- **Severity:** Low (needs a trusted root; state-dependent acceptance where OpenSSL curl always refuses; the PORT writes server-chosen certificates under `$HOME`, which curl never does)
- **Confidence:** Confirmed (2 runs on a mock, 1 against badssl)
- **Protocol/area:** HTTPS chain building, Linux build
- **Repro (Linux/WSL):** PKI and servers from STD-130, plus `leaf1noaia` (signed by int1, no AIA) served alone on 127.0.0.1:41103.
  1. `rm -f ~/.dotnet/corefx/cryptography/x509stores/ca/*.pfx`
  2. `curl -s --cacert root.pem https://localhost:41103/; echo $?` → 60 (correct)
  3. `curl -s -o /dev/null --capath capath https://localhost:41102/` (downloads int1 via AIA; the store directory now holds `<SHA1(int1)>.pfx`)
  4. `curl -sS --cacert root.pem https://localhost:41103/; echo $?`
  Public: clear the directory, run `curl -s -o /dev/null --capath /etc/ssl/certs https://incomplete-chain.badssl.com/`, then `curl -sS https://incomplete-chain.badssl.com/`.
- **Expected (REF2):** step 4 exits 60 with `unable to get local issuer certificate (20)`; REF2 writes no files. The public default-store run exits 60.
- **Actual (PORT):** step 4 prints `hello`, exit 0; the public run returns the page, exit 0.
- **Likely location:** .NET's Unix `X509Chain` saves downloaded intermediates to the CurrentUser\CA store and reads it on every build. `ServerCertificateVerification.cs` `ReadChainAnchors` / `SystemStoreChainPolicy` and `ServerCertificateVerification.CaCertificates.cs` `RebuildAgainstAnchors` must not use that store on the OpenSSL-flavoured build (e.g. reject a chain element that is neither sent by the peer nor an anchor). Fixing STD-130 stops new writes but not certificates already stored or written by other .NET programs.
- **Acceptance check:** copy any PFX of int1 into `~/.dotnet/corefx/cryptography/x509stores/ca/`, then `curl --cacert root.pem https://localhost:41103/` and `curl --capath capath https://localhost:41103/` both exit 60 with `(20)`.

### STD-132: Linux `-k` still fetches the AIA URL named in the server's certificate
- **Severity:** Low (a request curl never makes, to a URL the server chose)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTPS `-k`, Linux build
- **Repro (Linux/WSL):** the 41102 server and 41080 AIA server from STD-130. `curl -sS -k -o /dev/null https://localhost:41102/`; check the 41080 access log.
- **Expected (REF2):** exit 0, no request to 127.0.0.1:41080.
- **Actual (PORT):** exit 0, but 41080 logs `GET /int1.der`.
- **Likely location:** `ServerCertificateVerification.ReadTrustAnchors` returns a null chain policy when `options.Insecure`, so `SslStream` builds the chain with downloads allowed. On the OpenSSL build pass a policy with `DisableCertificateDownloads = true` (or skip chain building).
- **Acceptance check:** the command exits 0 and the 41080 log stays empty.

### STD-101: Linux: wrong verify-result text when the name-constrained intermediate is itself the trust anchor (STILL OPEN, narrowed: root-anchored cases now report 47/48 correctly)
- **Severity:** Low (fails closed; wrong message and `%{ssl_verify_result}`)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTPS / HTTPS-proxy `--cacert`, `--proxy-cacert`, `--capath`, `SSL_CERT_DIR`, Linux build
- **Repro (Linux/WSL):** openssl PKI: root; `intnc` (CA, signed by root, `nameConstraints=critical,permitted;DNS:example.com`) with `leafnc` (SAN `DNS:localhost,IP:127.0.0.1`, serverAuth) served with intnc on 127.0.0.1:41106 and as an HTTPS proxy answering 200 on 41123; `intexcl` (`excluded;DNS:localhost`) with `leafexcl` on 41107; `intncip` (`permitted;IP:10.0.0.0/255.0.0.0`) with `leafip` (SAN `IP:127.0.0.1`) on 41108. `capath_nc` holds only intnc, `capath_excl` only intexcl (both `openssl rehash`).
  - `curl -sS -w '%{ssl_verify_result}\n' --cacert intnc.pem https://localhost:41106/`
  - `curl -sS --cacert intexcl.pem https://localhost:41107/`
  - `curl -sS --cacert intncip.pem https://127.0.0.1:41108/`
  - `curl -sS --capath capath_nc https://localhost:41106/`; `SSL_CERT_DIR=capath_nc curl -sS https://localhost:41106/`; `curl -sS --capath capath_excl https://localhost:41107/`
  - `curl -sS --proxy-cacert intnc.pem -x https://localhost:41123 http://example.invalid/`
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: permitted subtree violation (47)` (41106, 41108, proxy) and `excluded subtree violation (48)` (41107); `%{ssl_verify_result}` 47 / 48.
- **Actual (PORT):** exit 60 but `unable to get local issuer certificate (20)` and `%{ssl_verify_result}` 20 in every case.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.ChainErrors.cs` `CaCertificateFileAnchorsChain`: when `CertificateNameConstraints.FindViolation(chain)` is non-zero the chain is refused but the reason stays .NET's partial-chain status. Feed 47/48 into `TlsFailureMessages.OpenSslVerifyError` / `OpenSslVerifyResult.cs`; same on the `--capath` path once STD-121 is fixed.
- **Acceptance check:** the 41106, 41108 and proxy commands print `(47)`, the 41107 commands print `(48)`, all exit 60, with `%{ssl_verify_result}` 47 or 48.

### STD-133: Windows LDAP `--digest` against a server that requires auth-conf but offers only rc4 fails; curl binds with rc4
- **Severity:** Low (fails closed; ADR-1292 implements 3des only)
- **Confidence:** Confirmed (3 runs)
- **Protocol/area:** LDAP SASL DIGEST-MD5, Windows
- **Repro:** the OpenLDAP container and SASL setup from STD-116 steps 1–3, then `olcSaslSecProps: noanonymous,minssf=113` (the challenge becomes `qop="auth-conf",cipher="rc4"`; note this locks out ldapi EXTERNAL — undo by editing `/etc/ldap/slapd.d/cn=config.ldif` and restarting). Through a logging relay on 127.0.0.1:42880: `curl -sS -m 15 -u alice:secret --digest "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(uid=alice)"`
- **Expected (REF):** answers `qop=auth-conf,cipher=rc4`, prints `DN: uid=alice,ou=people,dc=example,dc=org` / `cn: Alice Example`, exit 0.
- **Actual (PORT):** sends no answer to the challenge; `curl: (38) LDAP local: bind via ldap_win_bind Local Error`, exit 38.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapDigestMd5Bind.cs` `ChooseQop` and `LdapDigestMd5SecurityLayer.cs` (3des only). Add rc4 (and des / rc4-56 / rc4-40 as WinLDAP does), or record the gap in an ADR.
- **Acceptance check:** the command prints alice's entry, exit 0; the relay shows `cipher=rc4` followed by wrapped PDUs.

### STD-134: Windows LDAP extensible-match filter with `:dn:` before a named matching rule sends the bogus matchingRule `dn:<rule>`; the search silently returns nothing
- **Severity:** Low (silent wrong result, exit 0)
- **Confidence:** Confirmed (5 shapes, 2 runs)
- **Protocol/area:** LDAP filter, WinLDAP dialect, Windows (neighbour of the STD-108 fix)
- **Repro:** the OpenLDAP container from STD-116 steps 1–2 (any server works for the wire check) and a logging relay on 127.0.0.1:42880.
  `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(cn:dn:caseExactMatch:=Alice%20Example)"`; also `(cn:DN:caseExactMatch:=Alice%20Example)`, `(cn:dn:caseIgnoreMatch:=alice%20example)`, `(:dn:caseExactMatch:=Alice%20Example)`.
- **Expected (REF):** filter bytes `a984000000168202636e830d416c696365204578616d706c658401ff` (rule dropped, dnAttributes TRUE); prints `DN: uid=alice,…` / `cn: Alice Example`, exit 0.
- **Actual (PORT):** filter `a98400000029 8111 646e3a6361736545786163744d61746368 8202636e … 8401ff` (matchingRule `dn:caseExactMatch`); nothing printed, exit 0. The OID forms (`(cn:dn:2.5.13.5:=…)`) match REF.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs`, extensible-match parse: the `dn` token is not split from the rule before the ADR-1298 rule drop.
- **Acceptance check:** the first command's filter equals REF's bytes above and it prints alice's entry.

### STD-135: Windows LDAP filter: leading spaces in an assertion value are sent; WinLDAP strips them
- **Severity:** Low (wire difference; results differ for space-significant matching rules)
- **Confidence:** Confirmed (8 shapes, 2 runs)
- **Protocol/area:** LDAP filter, WinLDAP dialect, Windows
- **Repro:** the server and relay from STD-134. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(uid=%20alice)"`; also `(uid=%20%20alice)`, `(%26(uid=%20alice)(sn=Example))`, `(cn=%20Alice*)`, `(cn~=%20Alise)`, `(cn>=%20user050)`, `(description=%20hello%20world)`.
- **Expected (REF):** equality filter `a3840000000c04037569640405616c696365` (value `alice`); the substring initial is `Alice` (`8005416c696365`).
- **Actual (PORT):** `a3840000000d0403756964040620616c696365` (value ` alice`), and likewise for the others; exit 0. (Stdout is the same against OpenLDAP because its rules ignore insignificant spaces.) Trailing spaces already match REF.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs` (WinLDAP dialect), value parse after `=`, `~=`, `>=`, `<=`.
- **Acceptance check:** the first command's filter bytes equal `a3840000000c04037569640405616c696365`.

### STD-136: Windows LDAP bare filter (no parentheses) with leading spaces sends attribute ` uid`; curl trims and finds the entry
- **Severity:** Low (silent wrong result: empty output, exit 0)
- **Confidence:** Confirmed (2 shapes, 2 runs)
- **Protocol/area:** LDAP filter, WinLDAP dialect, Windows (neighbour of the STD-106 fix)
- **Repro:** the server and relay from STD-134. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?%20uid=alice"`; also `?cn?sub?%20%20cn=user001` (with a `cn=user001` entry).
- **Expected (REF):** filter `a3840000000c04037569640405616c696365`; prints `DN: uid=alice,ou=people,dc=example,dc=org` and `cn: Alice Example`, exit 0.
- **Actual (PORT):** filter `a3840000000d0404207569640405616c696365` (attribute ` uid`); no output, exit 0.
- **Likely location:** `LdapFilterEncoder.cs`, the bare `attr=value` path (the STD-106 trim covers only the parenthesised form).
- **Acceptance check:** the command prints alice's entry and its filter bytes equal REF's.

### STD-137: Windows LDAP filter with a leading or trailing TAB/CR/LF: curl exits 3 "Bad LDAP URL"; the port sends a garbage filter (exit 0) or exits 39
- **Severity:** Low
- **Confidence:** Confirmed (4 shapes, 2 runs)
- **Protocol/area:** LDAP URL/filter, WinLDAP dialect, Windows
- **Repro:** the server and relay from STD-134. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?%09(uid=alice)"`; also `%0a(uid=alice)`, `%0d(uid=alice)` and `(uid=alice)%09`.
- **Expected (REF):** `curl: (3) Bad LDAP URL: No Memory`, exit 3, nothing sent.
- **Actual (PORT):** the leading forms send an equalityMatch with attribute `\t(uid` and value `alice)` (`040509287569640406616c69636529`), exit 0, no output. The trailing TAB gives `curl: (39) LDAP remote: Filter Error`, exit 39.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/WinLdapUrlReader.cs` and `LdapFilterEncoder.cs`.
- **Acceptance check:** each command exits 3 with `curl: (3) Bad LDAP URL: No Memory`.

### STD-138: Windows LDAP filter: a one-digit hex escape (`\2`, `\4`) is sent literally; WinLDAP decodes it
- **Severity:** Low
- **Confidence:** Confirmed (3 shapes, 2 runs)
- **Protocol/area:** LDAP filter escapes, WinLDAP dialect, Windows
- **Repro:** the server and relay from STD-134. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(cn=a\2)"`; also `(cn=a\2g)` and `(cn=\4)`.
- **Expected (REF):** values `a\x02` (`04026102`), `a\x02g` (`0403610267`), `\x04` (`040104`).
- **Actual (PORT):** values `a\2` (`0403615c32`), `a\2g`, `\4`; exit 0 in both. Two-digit escapes already match.
- **Likely location:** `LdapFilterEncoder.cs` / `LdapHexEscape.cs`.
- **Acceptance check:** the first command's filter ends in `04026102`.

### STD-139: Windows LDAP filter: malformed filters that curl rejects with "Filter Error" are sent
- **Severity:** Low
- **Confidence:** Confirmed (3 shapes, 2 runs)
- **Protocol/area:** LDAP filter, WinLDAP dialect, Windows
- **Repro:** the server and relay from STD-134. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(cn=**)"`; also `(cn:=)` and `(cn:dn:=)`.
- **Expected (REF):** `curl: (39) LDAP remote: Filter Error`, exit 39, no search sent.
- **Actual (PORT):** sends substrings with an empty sequence (`a4840000000a0402636e308400000000`) or an extensible match with an empty value (`…8300840100`, `…83008401ff`); exit 0, no output. `(cn=a**)` and `(cn=**a)` match REF.
- **Likely location:** `LdapFilterEncoder.cs`.
- **Acceptance check:** each command exits 39 with `curl: (39) LDAP remote: Filter Error`.

### STD-140: Windows LDAP filter `(attr:rule:dn:=v)` (dn after the rule) loses dnAttributes; WinLDAP sets it
- **Severity:** Low (wire difference; results can differ for DN-component matches)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** LDAP filter, WinLDAP dialect, Windows
- **Repro:** the server and relay from STD-134. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:42880/ou=people,dc=example,dc=org?cn?sub?(cn:caseExactMatch:dn:=Alice%20Example)"`
- **Expected (REF):** `a984000000168202636e830d416c696365204578616d706c658401ff` (dnAttributes TRUE).
- **Actual (PORT):** ends in `840100` (dnAttributes FALSE). Both print the entry, exit 0.
- **Likely location:** `LdapFilterEncoder.cs`, extensible-match parse.
- **Acceptance check:** the filter bytes end in `8401ff`.

### STD-141: Linux LDAP filter with whitespace after the closing parenthesis is accepted; libldap rejects it
- **Severity:** Low
- **Confidence:** Confirmed (2 shapes, 2 runs)
- **Protocol/area:** LDAP filter, OpenLDAP dialect, Linux build
- **Repro:** the OpenLDAP container from STD-116 steps 1–2 on 127.0.0.1:42389; from Linux/WSL: `curl -sS -u cn=admin,dc=example,dc=org:admin 'ldap://127.0.0.1:42389/ou=people,dc=example,dc=org?cn?sub?(uid=alice)%20'`; also `(cn=user0*)%20`.
- **Expected (REF2):** `curl: (39) LDAP local: ldap_search_ext Bad search filter`, exit 39.
- **Actual (PORT, Linux):** the search runs, prints the entries, exit 0.
- **Likely location:** `LdapFilterEncoder.cs` (OpenLDAP dialect) or `OpenLdapUrlReader.cs`.
- **Acceptance check:** the command exits 39 with `curl: (39) LDAP local: ldap_search_ext Bad search filter`.

### STD-142: Windows `ldaps://` with `-u` and an untrusted server certificate exits 38 "Server Down"; curl exits 60
- **Severity:** Low (both fail closed; wrong exit code and message)
- **Confidence:** Confirmed (3 option variants, 2 runs)
- **Protocol/area:** LDAPS, Windows
- **Repro:** `docker run -d -p 127.0.0.1:42636:636 -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=admin osixia/openldap:1.5.0` (serves its own self-signed certificate, not in the Windows store). `curl -sS -m 15 -u cn=admin,dc=example,dc=org:admin "ldaps://127.0.0.1:42636/ou=people,dc=example,dc=org?cn?sub?(uid=alice)"`; also with `-u alice:secret --digest`, and with `--ssl-no-revoke`.
- **Expected (REF):** `curl: (60) schannel: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.`, exit 60. Without `-u` the PORT already matches.
- **Actual (PORT):** `curl: (38) LDAP local: bind via ldap_win_bind Server Down`, exit 38. This contradicts ADR-0994's stated consequence ("failures of curl's own first connection … still exit 60").
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs` around `winLdapChecksCertificate` (~line 170): with credentials, curl's own first handshake result is not reported.
- **Acceptance check:** the command exits 60 with the `SEC_E_UNTRUSTED_ROOT` message.

### STD-143: Windows `ldaps://` simple bind with a wrong password says "Protocol Error"; curl says "Invalid Credentials"
- **Severity:** Low (stderr text only; exit 38 on both)
- **Confidence:** Confirmed (2 users, 2 runs)
- **Protocol/area:** LDAPS simple bind, Windows
- **Repro:** the container from STD-142. `curl -sS -m 15 -k -u cn=admin,dc=example,dc=org:wrong "ldaps://127.0.0.1:42636/ou=people,dc=example,dc=org?cn?sub?(uid=alice)"`; also `-u cn=nobody,dc=example,dc=org:x`.
- **Expected (REF):** `curl: (38) LDAP local: bind via ldap_win_bind Invalid Credentials`. (On plain `ldap://`, REF retries LDAPv2 after result 49 and reports `Protocol Error`, which the PORT matches.)
- **Actual (PORT):** `curl: (38) LDAP local: bind via ldap_win_bind Protocol Error` — the plaintext v2-retry behaviour is applied over ldaps too.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapBind.cs` (v3→v2 retry) and its ldaps caller in `LdapProtocolHandler.cs`.
- **Acceptance check:** the command prints `… Invalid Credentials`, exit 38; plain `ldap://` still prints `Protocol Error`.

### STD-144: After a refused CONNECT, `%{num_headers}` and `%{size_header}` are 0
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTP proxy CONNECT, write-out
- **Repro:** a TCP proxy on 127.0.0.1:43052 answering any request with `HTTP/1.1 403 Forbidden\r\nContent-Length: 4\r\nX-Proxy: yes\r\n\r\nnope`. `curl -sSk -x http://127.0.0.1:43052 https://127.0.0.1:43443/hello -w "[%{exitcode} %{num_headers} %{size_header}]\n"`
- **Expected (REF):** `[7 2 59]`.
- **Actual (PORT):** `[7 0 0]`.
- **Likely location:** `Curl.Networking.UnitLibrary/TcpConnector.cs` CONNECT-refused path (~line 2150): the proxy reply's header lines and bytes are not added to the transfer's header counters.
- **Acceptance check:** the command prints `[7 2 59]`.

### STD-145: When a connection fails after the TCP connect (proxy handshake, refused CONNECT, TLS verify failure, timeout through SOCKS), `%{time_namelookup}` and `%{time_connect}` are 0, and for TLS/timeout `%{num_connects}` is 0
- **Severity:** Low
- **Confidence:** Confirmed (2+ runs per case, Windows and Linux)
- **Protocol/area:** write-out timings (neighbour of the BL-5421 change)
- **Repro:** HTTP server on 127.0.0.1:43000 (`/hello`); HTTPS server with a self-signed certificate on 43443; a SOCKS5 mock on 43013 that replies `05 00` to the greeting, reads the CONNECT request, then sends a TCP RST (`SO_LINGER {1,0}`); a SOCKS5 mock on 43015 that replies `05 00`, reads the CONNECT request and never answers; a CONNECT proxy on 43052 that answers 403. `F='%{time_namelookup} %{time_connect} %{time_pretransfer} %{num_connects}\n'`
  1. `curl -s -o NUL -x socks5://127.0.0.1:43013 http://127.0.0.1:43000/hello -w "$F"`
  2. `curl -s -o NUL https://127.0.0.1:43443/hello -w "$F"` (no `-k`; exit 60)
  3. `curl -s -o NUL -m 2 -x socks5://127.0.0.1:43015 http://127.0.0.1:43000/hello -w "$F"`
  4. `curl -s -o NUL -k -x http://127.0.0.1:43052 https://127.0.0.1:43443/hello -w "$F"`
- **Expected (REF):** (1) `0.000832 0.000690 0.001261 1`; (2) `0.000107 0.000837 0.005973 1`; (3) `0.000857 0.000000 2.009735 1`; (4) non-zero namelookup and connect, `1`. (REF2 on Linux, case 2: non-zero namelookup and connect, num_connects 1.)
- **Actual (PORT, Windows and Linux):** namelookup and connect `0.000000` in all four; `%{num_connects}` 0 in (2) and (3). Successful transfers match REF's pattern.
- **Likely location:** `Curl.Engine.UnitLibrary` timing stamping (BL-5421) with `Curl.Networking.UnitLibrary/TcpConnector.cs`: the DNS and connect timestamps are discarded when `ConnectResult.Failed` is returned after the TCP connect.
- **Acceptance check:** (1) and (2) print non-zero namelookup and connect and num_connects `1`; (3) prints non-zero namelookup and `1`.

### STD-146: A rejected HTTP/0.9 reply (exit 1) reports `%{conn_id}` -1 and a non-zero `%{time_starttransfer}`
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTP/1.1 response parsing, write-out
- **Repro:** a TCP server on 127.0.0.1:43001 that reads the request, sends `garbage\r\n\r\n` and closes. `curl -s -o NUL http://127.0.0.1:43001/nostatus -w "%{exitcode} %{conn_id} %{time_starttransfer}\n"`
- **Expected (REF):** `curl: (1) Received HTTP/0.9 when not allowed`, `1 0 0.000000`.
- **Actual (PORT):** same stderr, `1 -1 0.0028…`.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` `UsedAConnection` treats every exit 1 as "no connection"; limit that to URL-rejection failures.
- **Acceptance check:** the command prints `1 0 0.000000`.

### STD-147: When a response ends after only 1xx heads, `%{header_json}` and `%header{}` show the 1xx header fields; curl shows none
- **Severity:** Low
- **Confidence:** Confirmed (2 runs, Windows and Linux)
- **Protocol/area:** HTTP/1.1 interim responses, write-out (neighbour of STD-109)
- **Repro:** a TCP server on 127.0.0.1:43001 that reads the request, sends exactly `HTTP/1.1 103 Early\r\nLink: </a>\r\nX-A: 1\r\n\r\n` and closes. `curl -sS -o NUL http://127.0.0.1:43001/c103only -w "%{header_json}|%header{link}|%header{x-a}"`. Also with the response `HTTP/1.1 100 Continue\r\n\r\nHTTP/1.1 103 Early\r\nLink: </a>\r\n\r\n`.
- **Expected (REF and REF2):** `{` newline `}||`, then `curl: (52) Empty reply from server`, exit 52.
- **Actual (PORT):** `{"link":["</a>"],` newline `"x-a":["1"]` newline `}|</a>|1`, same stderr and exit.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs` lone-1xx reporting with `Curl.Engine.UnitLibrary/TransferHeaderStore.cs`: the 1xx lines are stored with normal-header origin instead of 1xx origin.
- **Acceptance check:** the command prints `{` newline `}||`.

### STD-148: Three 102 heads then close: `%{num_headers}` is 0; curl reports 1
- **Severity:** Low
- **Confidence:** Confirmed (2 runs, Windows and Linux)
- **Protocol/area:** HTTP/1.1 interim responses, write-out (neighbour of STD-109)
- **Repro:** a TCP server on 127.0.0.1:43001 that sends exactly `HTTP/1.1 102 Processing\r\n\r\nHTTP/1.1 102 Processing\r\nA: b\r\n\r\nHTTP/1.1 102 Processing\r\n\r\n` and closes. `curl -sS -i http://127.0.0.1:43001/c102x3 -w "[%{http_code} %{response_code} %{size_header} %{num_headers}]"`
- **Expected (REF):** `[102 102 87 1]`, `curl: (52) Empty reply from server`.
- **Actual (PORT):** `[102 102 87 0]`.
- **Likely location:** `HttpProtocolHandler.cs` lone-1xx `num_headers` count takes the last head's count; curl's comes from the non-empty middle head.
- **Acceptance check:** the command prints `[102 102 87 1]`.

### STD-149: HTTP/2 `-I`: a trailer HEADERS frame right after the response head (no DATA) is dropped from `-I`, `-i` and `-D` output
- **Severity:** Low
- **Confidence:** Confirmed (3 runs, Linux build; Windows not run because the h2 mock was in WSL)
- **Protocol/area:** HTTP/2 HEAD (neighbour of STD-098)
- **Repro:** a Python `h2` prior-knowledge server on 127.0.0.1:43101; for `/headtrail` it sends HEADERS `:status 200`, `content-length: 5` (no END_STREAM), then HEADERS `x-t: trailerval` with END_STREAM. `curl -sS --http2-prior-knowledge -I http://127.0.0.1:43101/headtrail -w "[%{http_code} %{num_headers} %{exitcode}]\n"`; also over TLS h2 and with `-I -i` or `-I -D hd.txt`.
- **Expected (REF2 8.18):** `HTTP/2 200`, `content-length: 5`, blank line, `x-t: trailerval`, `[200 1 0]`, exit 0; `hd.txt` contains `x-t: trailerval`.
- **Actual (PORT):** the trailer line is missing from stdout and from `hd.txt`; `[200 1 0]`. With DATA before the trailer the PORT matches.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs`, the BL-5426 path that ends `-I` at the final head and stops before the trailer frame is written.
- **Acceptance check:** stdout includes `x-t: trailerval` before `[200 1 0]`.

### STD-074: `-Z` does not abort the other transfers when one fails at setup with exit 43 (RTSP) or 48 (TELNET) (STILL OPEN; TELNET 48 newly found)
- **Severity:** Low
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** parallel transfers (`-Z`), fatal errors, Windows
- **Repro:** an RTSP mock on 127.0.0.1:44542 answering every request `RTSP/1.0 200 OK` with the request's `CSeq`, `Session: 2`, `Content-Length: 0`; `python -m http.server 44080` serving a file `hello` (content `hello\n`); any TCP server on 127.0.0.1:44170.
  1. `curl -sS -Z rtsp://127.0.0.1:44542/m -H "Session: 1" --next http://127.0.0.1:44080/hello -w "[%{exitcode}]\n"`
  2. `curl -sS -Z http://127.0.0.1:44080/hello -w "[%{exitcode}]\n" --next rtsp://127.0.0.1:44542/m -H "Session: 1" -w "[%{exitcode}]\n"`
  3. `curl -sS -m 5 -Z telnet://127.0.0.1:44170 -t BOGUS=1 -w "[%{exitcode}]\n" --next http://127.0.0.1:44080/hello -w "[%{exitcode}]\n" </dev/null` (same with `--fail-early`)
- **Expected (REF):** (1) stdout `[42]`; stderr `curl: (43) Session ID cannot be set as a custom header.` then `curl: (42) Transfer aborted due to critical error in another transfer`; exit 43. (2) `[43]` `[42]`, no `hello`. (3) `[48]` `[42]` and the (42) line, exit 48. With `--parallel-max 1` REF runs the HTTP transfer first, and the PORT matches that.
- **Actual (PORT):** the HTTP transfer runs and prints `hello` and `[0]`; no (42) line; exit 43 / 48.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` (~lines 2309, 2511, 3904, 3925: `IsFatalFailure`, `RecordEnd`). curl detects these errors while setting transfers up, before any starts. Validate the RTSP `Session:` header and the `-t` options at setup and treat a failure there as run-ending.
- **Acceptance check:** (1) prints `[42]` and the (42) line, exit 43; (3) prints `[48]` `[42]`, exit 48; neither prints `hello`.

### STD-111: FTP `%{num_headers}` does not count server reply lines; curl counts every header-stream line that contains a colon (STILL OPEN; the old acceptance check passes only because its mock had no colons)
- **Severity:** Low
- **Confidence:** Confirmed (2 runs, two servers)
- **Protocol/area:** ftp:// write-out, Windows
- **Repro:** an FTP mock on 127.0.0.1:44030 (passive data ports 44031–44059) whose replies contain colons: greeting `220 hello: ready`; `USER` → `331 pass: please`; `PASS` → `230 login: ok`; `PWD` → `257 "/" is cwd`; `TYPE x` → `200 type: x`; `SIZE` → `213 10`; `MDTM` → `213 20200101000000`; `REST n` → `350 rest: n`; `EPSV` → `229 Entering Extended Passive Mode (|||p|)`; `RETR` → `150 opening: data`, 10 bytes on the data connection, `226 done`; `NOOP` → `200 noop: ok`.
  - `curl -sS -o NUL -w "%{num_headers}\n" ftp://colon:p@127.0.0.1:44030/f.txt`
  - `curl -sS -I -o NUL -w "%{num_headers}\n" ftp://colon:p@127.0.0.1:44030/f.txt`
  - `curl -sS -o NUL -Q NOOP -Q -NOOP -w "%{num_headers}\n" ftp://colon:p@127.0.0.1:44030/f.txt`
- **Expected (REF):** `5`, `8`, `7`. (Against pyftpdlib, REF `-I` prints `4`: three header lines plus `200 Type set to: Binary.`)
- **Actual (PORT):** `1`, `3`, `1` (pyftpdlib `-I`: `3`). The `-D` output is byte-identical to REF's.
- **Likely location:** `Curl.Output.UnitLibrary/TransferWriteOutVariables.cs` (~line 146) counts `report.ResponseHeaders` / `PseudoHeaders`; `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` and `FtpHeadHeaderLines.cs` must count every reply line written to the header stream that contains a colon.
- **Acceptance check:** the three commands print `5`, `8`, `7`.

### STD-150: TFTP and FILE uploads report a non-zero `%{time_connect}` (TFTP) and a 0 `%{time_posttransfer}`; TFTP downloads stamp `%{time_pretransfer}` at the start
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** tftp://, file:// write-out, Windows
- **Repro:** a Python TFTP server on 127.0.0.1:44100 (RFC 1350 with blksize/tsize OACK) serving `big.bin` (300000 bytes) and storing uploads; a local `f.txt` (10 bytes). `W='c=%{time_connect} pre=%{time_pretransfer} post=%{time_posttransfer} st=%{time_starttransfer} tot=%{time_total}\n'`
  - `curl -sS -T f.txt -w "$W" tftp://127.0.0.1:44100/u.bin`
  - `curl -sS -T f.txt -w "$W" file:///C:/<dir>/u.bin`
  - `curl -sS -o got.bin -w "$W" tftp://127.0.0.1:44100/big.bin`
- **Expected (REF):** TFTP upload `c=0.000000 pre=0.001226 post=0.001227 st=0.000000 tot=0.001262`; FILE upload `c=0` with `post` ≈ `tot`; TFTP download `pre=0.053619 post=0.053619 st=0.002039 tot=0.053692` (pre ≈ total, st < pre).
- **Actual (PORT):** TFTP upload `c=0.001975 pre=0.001975 post=0.000000 st=0 tot=0.003252`; FILE upload `c=0.000001 … post=0.000000`; TFTP download `pre=0.001852 st=0.001852 post=tot`.
- **Likely location:** `Curl.Original.Protocol.Tftp.UnitLibrary/TftpTransferTimings.cs` `Stamp()` — the upload branch builds `ConnectTimings(started, channelReady, channelReady, null)` and passes null posttransfer; the FILE upload path in `Curl.Original.Protocol.File.UnitLibrary` does the same.
- **Acceptance check:** both uploads print `c=0.000000` and `post` > 0 ≈ `tot`; the TFTP download prints `pre` ≈ `tot`.

### STD-151: DICT, GOPHER and TELNET report `%{time_pretransfer}` and `%{time_posttransfer}` as 0 and `%{time_starttransfer}` equal to `%{time_total}`
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** dict://, gopher://, telnet:// write-out, Windows (remainder of STD-097)
- **Repro:** a DICT server on 127.0.0.1:44628 (greeting `220 ready`; `CLIENT` → `250 ok`; any other command → `150 1 definitions\r\n151 "x" db "Db"\r\nhello\r\n.\r\n250 ok\r\n`; `QUIT` → `221 bye`); a TCP server on 127.0.0.1:44170 that reads one line, sends `hello gopher\r\n.\r\n` and closes. `W` as in STD-150.
  - `curl -sS -m 5 -o NUL -w "$W" dict://127.0.0.1:44628/d:x`
  - `curl -sS -m 3 -o NUL -w "$W" gopher://127.0.0.1:44170/0x`
  - `echo x | curl -sS -m 3 -o NUL -w "$W" telnet://127.0.0.1:44170`
- **Expected (REF):** DICT `c=0.000657 pre=0.000705 post=0.000705 st=0.001355 tot=0.001817`; Gopher `pre=0.000751 post=0.000751 st=0.000736 tot=0.001971`; TELNET `pre=0.103077 post=0.103077 st=0.102997 tot=0.103266`.
- **Actual (PORT):** DICT `c=0.002352 pre=0.000000 post=0.000000 st=0.003331 tot=0.003331`; Gopher and TELNET the same pattern.
- **Likely location:** `StampTimings` in `Curl.Original.Protocol.Dict.UnitLibrary/DictProtocolHandler.cs:139`, `Curl.Original.Protocol.Gopher.UnitLibrary/GopherProtocolHandler.cs:155`, `Curl.Original.Protocol.Telnet.UnitLibrary/TelnetProtocolHandler.cs:185` — each calls `new TransferTimings(started, connect, null, null, completed, completed)`. Pass pretransfer/posttransfer when the request is sent and the first byte received as starttransfer.
- **Acceptance check:** the three commands print non-zero `pre` and `post` with `c ≤ pre`, and `st` < `tot`.

### STD-152: POP3, IMAP, SMTP (plain and TLS) and RTSP report `%{time_pretransfer}`, `%{time_posttransfer}` and `%{time_starttransfer}` as 0
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** pop3/pop3s/imap/smtp/rtsp write-out, Windows
- **Repro:** mocks: POP3 on 127.0.0.1:44212 (`+OK` greeting; `CAPA` lists `USER`; `USER`/`PASS` → `+OK`; `RETR` → a 36-byte message); IMAP on 44203 (`* OK`; `CAPABILITY` with `AUTH=CRAM-MD5`; auth accepted; `SELECT` → `* 1 EXISTS`; `UID FETCH` → a 36-byte literal); SMTP on 44222 (`220`; `EHLO`; `MAIL`/`RCPT` → `250`; `DATA` → `354`/`250`); POP3S on localhost:44312 (implicit TLS, certificate from a test CA `ca.pem`); the RTSP mock from STD-074. `W` as in STD-150.
  - `curl -s -u u:p -o NUL -w "$W" pop3://127.0.0.1:44212/1`
  - `curl -s -u u:p -o NUL -w "$W" "imap://127.0.0.1:44203/INBOX/;UID=1"`
  - `curl -s -u u:p -T a.txt --mail-rcpt c@d -w "$W" smtp://127.0.0.1:44222`
  - `curl -s --cacert ca.pem --ssl-no-revoke -u u:p -o NUL -w "$W" pop3s://localhost:44312/1`
  - `curl -s -o NUL -w "$W" rtsp://127.0.0.1:44542/m`
- **Expected (REF):** POP3 `c=0.000800 pre=0.005770 post=0.005770 st=0.005779 tot=0.005820`; IMAP `pre=0.002799 post=0.002799 st=0.002808`; SMTP `pre=0.002472 post=0.002576 st=0.002639`; POP3S `pre=0.029231 post=0.029231 st=0.029258`; RTSP `pre=0.000843 post=0.000843 st=0.001246`.
- **Actual (PORT):** all five print `pre=0.000000 post=0.000000 st=0.000000` with non-zero `c` and `tot` (`time_appconnect` is correct for POP3S).
- **Likely location:** the report builders in `Curl.Original.Protocol.{Pop3,Imap,Smtp,Rtsp}.UnitLibrary` (`*Session.cs` / `*ProtocolHandler.cs`) build `TransferReport` without those stamps; FTP's `TimingsAt` and SMB's `StampReport` show the pattern.
- **Acceptance check:** all five print non-zero `pre`, `post` and `st` with `c ≤ pre ≤ st ≤ tot`.

### STD-153: FTP reports `%{time_posttransfer}` as 0 for downloads, uploads and `-I`
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** ftp:// write-out, Windows
- **Repro:** pyftpdlib on 127.0.0.1:44021, user `x`/`p`, serving `big.bin` (300000 bytes) and `a.txt`. `W2='pre=%{time_pretransfer} post=%{time_posttransfer} st=%{time_starttransfer} tot=%{time_total}\n'`
  - `curl -sS -o NUL -w "$W2" ftp://x:p@127.0.0.1:44021/big.bin`
  - `curl -sS -T a.txt -w "$W2" ftp://x:p@127.0.0.1:44021/up_t.txt`
  - `curl -sS -I -o NUL -w "$W2" ftp://x:p@127.0.0.1:44021/a.txt`
- **Expected (REF):** download `pre=0.003032 post=0.003032 st=0.003196 tot=0.003479`; `post` ≥ `pre` in all three.
- **Actual (PORT):** `post=0.000000` in all three; `pre`, `st`, `tot` non-zero.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs:403` `TimingsAt` passes null as posttransfer.
- **Acceptance check:** all three print `post` > 0 and ≥ `pre`.

### STD-154: MQTT write-out: a subscribe that ends in a timeout reports every `%{time_*}` as 0; a publish reports pretransfer/posttransfer 0 and `%{size_upload}` = payload length
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** mqtt:// write-out, Windows
- **Repro:** `docker run -d --name t-mq -p 127.0.0.1:44883:1883 eclipse-mosquitto:2 mosquitto -c /mosquitto-no-auth.conf`; `docker exec t-mq mosquitto_pub -t a5/r -m retainedmsg -r`.
  - `curl -sS -m 2 -o NUL -w "sz=%{size_download} c=%{time_connect} pre=%{time_pretransfer} st=%{time_starttransfer} tot=%{time_total} sp=%{speed_download}\n" mqtt://127.0.0.1:44883/a5/r`
  - `curl -sS -m 5 -d x -w "up=%{size_upload} c=%{time_connect} pre=%{time_pretransfer} post=%{time_posttransfer} tot=%{time_total}\n" mqtt://127.0.0.1:44883/a5/t`
- **Expected (REF):** subscribe: `curl: (28) …` then `sz=17 c=0.001017 pre=2.008849 st=0.046107 tot=2.008852 sp=8`, exit 28. Publish: `up=0 c=0.001141 pre=0.002439 post=0.002440 tot=0.002489`, exit 0.
- **Actual (PORT):** subscribe: `sz=17 c=0.000000 pre=0.000000 st=0.000000 tot=0.000000 sp=0`, exit 28. Publish: `up=1 c=0.002540 pre=0.000000 post=0.000000 tot=0.004116`. Payloads and exit codes match.
- **Likely location:** `Curl.Original.Protocol.Mqtt.UnitLibrary/MqttProtocolHandler.cs` / `MqttSession.cs` — no `TransferTimings` is built; the timeout path loses the connect timings; the publish payload is counted as upload.
- **Acceptance check:** the subscribe prints non-zero `c`, `st` and `tot` (≈ 2) and non-zero speed; the publish prints `up=0` and non-zero `pre`/`post`.

### STD-155: SMB timings: an upload reports a non-zero `%{time_starttransfer}`, and `%{time_pretransfer}` is stamped right after connect instead of near the end
- **Severity:** Low
- **Confidence:** Confirmed (2 runs, Windows and Linux builds)
- **Protocol/area:** smb:// write-out (compared with REF2; REF has SMB disabled)
- **Repro:** in Linux/WSL: `smbserver.py -smb2support -port 44445 -username alice -password secret SHARE ~/share` with `big.bin` (100000 bytes) in the share.
  - `curl -sS -u alice:secret -T h.txt -w "up=%{size_upload} c=%{time_connect} pre=%{time_pretransfer} st=%{time_starttransfer} tot=%{time_total}\n" smb://127.0.0.1:44445/SHARE/up3.txt`
  - `curl -sS -u alice:secret -o /dev/null -w "c=%{time_connect} pre=%{time_pretransfer} st=%{time_starttransfer} tot=%{time_total}\n" smb://127.0.0.1:44445/SHARE/big.bin`
- **Expected (REF2):** upload `up=5 c=0.000144 pre=0.004678 st=0.000000 tot=0.004681`; download `c=0.000087 pre=0.005367 st=0.003626 tot=0.005369` (pre ≈ tot).
- **Actual (PORT, Linux; Windows the same):** upload `up=5 c=0.001169 pre=0.001199 st=0.002752 tot=0.006641`; download `pre=0.001434 st=0.003018 tot=0.008202`.
- **Likely location:** `Curl.Original.Protocol.Smb.UnitLibrary/SmbProtocolHandler.cs` `StampReport`.
- **Acceptance check:** the upload prints `st=0.000000`; both print `pre` ≈ `tot`.

### STD-156: POP3 and SMTP accept an early SASL success before the client has finished (LOGIN with `--sasl-ir`; POP3 CRAM-MD5 with `--sasl-ir`); curl fails with "Login denied"
- **Severity:** Low (neighbour of the fixed IMAP issue STD-105; a server that skips authentication gets mail sent or retrieved where curl stops)
- **Confidence:** Confirmed (2 runs, two servers each)
- **Protocol/area:** POP3 / SMTP SASL, Windows
- **Repro:** POP3 mock on 127.0.0.1:44211 (greeting `+OK ready <1.2@x>`; `CAPA` → `+OK`, `SASL PLAIN LOGIN CRAM-MD5 XOAUTH2 OAUTHBEARER`, `USER`, `.`; any `AUTH …` → `+OK auth` at once, no `+ ` continuation; `RETR` → a message). SMTP mock on 127.0.0.1:44220 (`220 ready`; `EHLO` → `250-hi`, `250-AUTH PLAIN LOGIN CRAM-MD5 XOAUTH2 OAUTHBEARER`, `250 SIZE 1000`; any `AUTH …` → `235 ok` at once; `MAIL`/`RCPT` → `250`; `DATA` → `354`/`250`).
  - `curl -sS -m 10 --sasl-ir -u user:pw --login-options AUTH=LOGIN pop3://127.0.0.1:44211/1`
  - `curl -sS -m 10 --sasl-ir -u user:pw --login-options AUTH=CRAM-MD5 pop3://127.0.0.1:44211/1`
  - `curl -sS -m 10 --sasl-ir -u user:pw --login-options AUTH=LOGIN --mail-from a@b --mail-rcpt c@d -T a.txt smtp://127.0.0.1:44220`
- **Expected (REF):** each prints `curl: (67) Login denied`, exit 67, sending nothing after `AUTH LOGIN dXNlcg==` / `AUTH CRAM-MD5`.
- **Actual (PORT):** POP3 sends `RETR 1` and `QUIT`, prints the message, exit 0. SMTP sends `MAIL FROM`, `RCPT TO`, `DATA` and the body, exit 0. Without `--sasl-ir`, and for PLAIN/OAUTHBEARER and SMTP CRAM-MD5, the PORT matches.
- **Likely location:** `Curl.Original.Protocol.Pop3.UnitLibrary/Pop3Login.cs` `NtlmUnfinished` (~line 316) guards only NTLM; `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSaslAuthentication.cs` `Outcome` (~line 376). Apply the IMAP fix (`HasFinished`): LOGIN is finished only after the password prompt is answered, CRAM-MD5 only after its challenge.
- **Acceptance check:** the three commands exit 67 with `curl: (67) Login denied`; the servers see no `RETR` or `MAIL`.

### STD-157: FTPS with `PROT P` in passive mode starts the data-connection TLS handshake only after the `150` reply, so a server that completes the handshake before sending `150` hangs
- **Severity:** Low
- **Confidence:** Confirmed (2 runs; with and without `--ftp-pasv`)
- **Protocol/area:** ftps:// (implicit) and FTP with `--ssl-reqd`, passive data connection, Windows
- **Repro:** an implicit-TLS FTP mock on localhost:44060 with a certificate from a test CA `ca.pem`: TLS at accept on the control connection; `USER` → `331`, `PASS` → `230`, `PBSZ` → `200 PBSZ=0`, `PROT P` → `200`, `PWD` → `257`, `TYPE` → `200`, `SIZE` → `213 10`, `EPSV` → `229 (|||p|)` (data ports 44061–44089). For user `early`, the server accepts the data connection and completes the server-side TLS handshake on it **before** sending `150`, then sends `150`, 10 bytes over TLS, `226`. For user `late`, it sends `150` first and then handshakes (vsftpd behaviour).
  - `curl -sS -m 6 --cacert ca.pem --ssl-no-revoke -w "[%{response_code} %{size_download}]" ftps://early:p@localhost:44060/f.txt`
  - the same with `late`
- **Expected (REF):** both print `0123456789[226 10]`, exit 0 (REF sends its ClientHello as soon as the data TCP connection opens).
- **Actual (PORT):** `early` → `curl: (28) Operation timed out after 6013 milliseconds with 0 bytes received`, `[000 0]`, exit 28. `late` matches REF.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` `ReadyDataConnectionAsync` (~line 1860) / `SecureDataConnectionAsync` (~line 1990), which deliberately wait for the transfer command's reply before starting TLS (CGR-005/BL-3534). Start the handshake at connect without blocking on that reply, as curl does.
- **Acceptance check:** the `early` command prints `0123456789[226 10]`, exit 0; `late` still passes.

---

# Part B — .NET extension protocols and options (judged against the port's own docs and specs)

## What matched (no task needed)

- **Previous-finding neighbours (~120 cases):** SignalR negotiate redirects in 10 variants (cross-host, port-only, https→http, userinfo, `--oauth2-bearer`, `-H Authorization`, `-b`, `-H Cookie`): cross-origin drops Cookie and Authorization on both the negotiate POST and the upgrade; same-origin, case-only host change and `--location-trusted` keep them, as ADR-1286 says. socketio, mcp (HTTP) and webtransport follow no redirects. `--log-file` at every level (21 credential shapes, plus failure paths) leaks nothing except EXT-091; `--har` redacts `url`, `redirectURL`, `Location`, `Content-Location`, `Referer`. `--segments` in 17 shapes (strong-ETag join with `If-Range`, weak/no validator → plain GET, server ignoring Range, wrong Content-Range, short or stalled segment leaves the `-o` file untouched, `-L`, `-C -`).
- **Messaging against real brokers (~150):** Kafka 3.9 (auto-create on first produce now works, partitions, 1.5 MB records, SASL PLAIN on SASL_PLAINTEXT/SASL_SSL, kafkas), NATS 2 (no-responders now fails fast, request/HPUB, 1 MB replies, injection refused), Redis 7, RabbitMQ 4 AMQP 0-9-1 and 1.0, STOMP, MQTT5 (mosquitto), XMPP (Prosody); every TLS extension scheme (kafkas, natss, rediss, amqps, amqp1s, stomps, mqtt5s, xmpps, mcps, socketios, signalrs, grpcs) exits 60 without `-k` and sends nothing; no password in `-v`, `--trace-ascii` or `--log-file`; plugin helpers in 17 misbehaviours; MCP over HTTP, SSE and stdio; DNS; CoAP.
- **Storage, registry and options (~200):** S3 on SeaweedFS (signing from `-u`/URL/env, `AWS_ENDPOINT_URL`, region and virtual-host, 9 MiB multipart); az on Azurite (path-style emulator now lists, SAS, bearer, special blob names, 9 MiB); gs GET on fake-gcs-server; oci on registry:2 TLS; `HTTPS_PROXY` order for oci/s3/gs/az/signalrs per ADR-1297 with credentials only inside the CONNECT tunnel; all 59 value options give "requires parameter" with exit 2; ~25 bad values refused cleanly; `--dane` fails closed; `--zsync`, `--resumable-upload` (tus), `--dpop` with real EC and RSA keys, `--oauth2` client-credentials and device flows (no bearer on a cross-host `-L`), `--ratelimit-pace`.

## Findings

### EXT-085: `abfs://` / `abfss://` with host `localhost` or `[::1]` send the user's bearer token to the public Azure storage account named `localhost`
- **Severity:** High (credential leak to a third party: a real Entra storage token, audience `storage.azure.com`, valid for all of the user's storage accounts)
- **Confidence:** Confirmed (reviewer: Windows twice, Linux once; orchestrator re-reproduced twice)
- **Protocol/area:** abfs, abfss (Azure Data Lake Gen2), Windows and Linux builds
- **Repro:**
  1. Show the request without leaving the machine: a TLS server on 127.0.0.1:47010 that logs the request head (any certificate; use `-k`, or a certificate with SAN `*.dfs.core.windows.net` and `--cacert`):
     `curl -sS -k --oauth2-bearer FAKETOKEN123 --connect-to localhost.dfs.core.windows.net:443:127.0.0.1:47010 "abfss://fs@localhost/x"`
  2. `curl -sS -v -m 8 --oauth2-bearer FAKE "abfs://ctr@localhost:47010/d1/"` (no `--connect-to`)
  3. `curl -sS --oauth2-bearer FAKE "abfss://fs@[::1]/x"`
  4. `nslookup localhost.dfs.core.windows.net`
- **Expected:** `--extended-help` (azure-storage), `Documentation/Conformance/Extended/AzureStorage.md` and ADR-1291: an emulator host given as an IP address or `localhost` is used as given, with no `.core.windows.net` suffix; AzureStorage.md says a port in an `abfs://`/`abfss://` URL is honoured "so an Azurite-style emulator works". `abfss://fs@127.0.0.1/x` is already used as given. `localhost` and `[::1]` must be too (or be refused with exit 3); a token must never be sent to `localhost.dfs.core.windows.net`.
- **Actual (PORT):** (1) the server logs `GET /fs/x HTTP/1.1`, `Host: localhost.dfs.core.windows.net`, `Authorization: Bearer FAKETOKEN123`. (2) `-v` shows `Host localhost.dfs.core.windows.net:47010 was resolved` and `Trying 20.60.80.4:47010...` (public Azure), exit 28. (3) `curl: (6) Could not resolve host: [::1].dfs.core.windows.net`. (4) resolves (alias of `dfs.sjc21prdstr10a.store.core.windows.net`, 20.60.80.4): a storage account called `localhost` exists and belongs to someone else. With no port (443) the token is delivered to it over valid TLS. Linux: `Failed to connect to localhost.dfs.core.windows.net:10000`.
- **Likely location:** `Curl.Extended.Protocol.AzureStorage.UnitLibrary/Requests/AzureStorageUrlMapping.cs` — `MapDfs` calls `AccountHost`, which appends `DfsHostSuffix` whenever the host has no `.` (that includes `localhost` and IPv6 literals). `MapBlob` uses `IsPathStyleHost`; `MapDfs` does not.
- **Acceptance check:** step 1 logs `Host: localhost` (or the command exits 3 saying abfs has no emulator form) and never `localhost.dfs.core.windows.net`; step 3 connects to `[::1]`; `abfss://fs@acct/x` still maps to `acct.dfs.core.windows.net`.

### EXT-086: `NO_PROXY` / `--noproxy` for s3, gs, az and abfs are matched against the bucket or account name, not the host actually connected to
- **Severity:** Medium (silent wrong route: the common `NO_PROXY=localhost,127.0.0.1` sends emulator traffic, including signed requests, through the corporate proxy; entries for real cloud hosts have no effect; a bucket name can match an unrelated entry and skip the proxy)
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** s3, gs, az, abfs, abfss proxy selection
- **Repro:** a proxy on 127.0.0.1:47051 that logs each request head and tunnels CONNECT; SeaweedFS S3 (`chrislusf/seaweedfs`) on http 127.0.0.1:47040 with bucket `bkt` holding `a.txt` = `hello`; fake-gcs-server on https 127.0.0.1:47020 (test CA `ca.pem`) with bucket `gbkt`.
  1. `HTTPS_PROXY=http://127.0.0.1:47051 NO_PROXY=localhost,127.0.0.1 AWS_ENDPOINT_URL=http://127.0.0.1:47040 AWS_ACCESS_KEY_ID=AKIDB3TEST AWS_SECRET_ACCESS_KEY=b3secretkey curl -sS s3://bkt/a.txt`
  2. The same with `--noproxy 127.0.0.1` instead of `NO_PROXY`.
  3. `HTTPS_PROXY=http://127.0.0.1:47051 NO_PROXY=127.0.0.1 STORAGE_EMULATOR_HOST=https://127.0.0.1:47020 curl -sS --cacert ca.pem --ssl-no-revoke gs://gbkt/a.txt`
  4. `HTTPS_PROXY=http://127.0.0.1:47051 NO_PROXY=amazonaws.com curl -sS s3://bkt/a.txt`; also `gs://gbkt/a.txt` with `NO_PROXY=googleapis.com` (or `--noproxy googleapis.com`), `az://acct/ctr/x` with `NO_PROXY=windows.net`, `abfss://fs@acct/x` with `ALL_PROXY=http://127.0.0.1:47051 NO_PROXY=windows.net`.
  5. Control: `NO_PROXY=bkt` (or `gbkt`, `acct`) with step 4's commands makes them go direct.
- **Expected:** ADR-1297: "`--noproxy` and `NO_PROXY` apply as before"; the port's own rule for oci hops (ADR-1290, `HopNoProxyMatcher`) decides by the host actually connected to. Steps 1–4 connect directly.
- **Actual (PORT):** the proxy logs `CONNECT 127.0.0.1:47040`, `CONNECT 127.0.0.1:47020`, `CONNECT bkt.s3.us-east-1.amazonaws.com:443`, `CONNECT storage.googleapis.com:443`, `CONNECT acct.blob.core.windows.net:443`, `CONNECT acct.dfs.core.windows.net:443`. Only the bucket or account name (step 5) exempts a request.
- **Likely location:** `Curl.Core.UnitLibrary/ProxySelector.cs` `IsReachedDirectly` uses `HostName(url)` (the URL host); the endpoint mapping happens later in `S3Endpoint.For`, `GcsEndpoint.For` and `AzureStorageUrlMapping`. Match against the mapped endpoint host (as `HopNoProxyMatcher` does for oci), or let the scheme handler supply the effective host.
- **Acceptance check:** steps 1–4 leave the proxy log empty and behave as direct connections (step 1 prints `hello`, exit 0); step 5 goes through the proxy (`CONNECT bkt.s3.us-east-1.amazonaws.com:443`).

### EXT-087: `--segments` with `--compressed` fails with exit 61 on a gzip-encoded resource that downloads fine without `--segments`
- **Severity:** Medium (a working download fails when the option is added)
- **Confidence:** Confirmed (Windows 3 runs, Linux 1 run)
- **Protocol/area:** `--segments` (HTTP), Windows and Linux
- **Repro:** an HTTP/1.1 server on 127.0.0.1:45020 whose `/gzip` serves a fixed byte string `GZ` = gzip of the 20,000 lines `line %06d hello world\n` (51,830 bytes), always with `Content-Encoding: gzip`, `Content-Type: text/plain`, `ETag: "g"`, `Accept-Ranges: bytes`; it answers `Range: bytes=a-b` with 206, `Content-Range: bytes a-b/51830` and `GZ[a..b]`, and no Range with 200 and all of `GZ` (how S3 or nginx `gzip_static` serve stored compressed objects).
  - `curl -sS -m15 --compressed http://127.0.0.1:45020/gzip -o g2.out` → exit 0, 480,000 bytes.
  - `curl -sS -m15 --segments 4 --compressed http://127.0.0.1:45020/gzip -o g.out`
- **Expected:** ADR-1087: "Without `--segments`, and for every transfer it does not split, curl's behaviour is unchanged", and a segment that does not fit "runs the transfer again as curl runs it". The ranges are byte ranges of the encoded representation, so they must be joined before decoding (or the transfer not split). Result: exit 0, `g.out` = `g2.out`.
- **Actual (PORT):** `curl: (61) Error while processing content unencoding: incorrect header check`, exit 61, no output file — each segment is decoded on its own.
- **Likely location:** `Curl.Extension.SegmentedDownload.UnitLibrary/SegmentedDownloadTransferHook.cs` (`DownloadSegmentsAsync`, `CapturedResponse.CaptureAsync`). Capture segments with decoding off (`Curl.Extension.Abstractions.UnitLibrary/Transfer/TransferContextContentDecoding.cs`) and decode the joined body once, or exclude `--compressed` in `SegmentableRequest.Is` / fall back to a plain GET when a segment carries `Content-Encoding`.
- **Acceptance check:** the `--segments 4 --compressed` command exits 0 and `g.out` equals `g2.out` byte for byte (480,000 bytes).

### EXT-088: `--segments` ignores `--max-filesize` and writes the whole file with exit 0
- **Severity:** Medium (a size limit the user set is silently bypassed)
- **Confidence:** Confirmed (Windows 3 runs, Linux 1 run)
- **Protocol/area:** `--segments` (HTTP), Windows and Linux
- **Repro:** an HTTP/1.1 server on 127.0.0.1:45020 whose `/strong` serves a fixed 300,000-byte body (`byte[i] = (i*13+5) % 256`) with `ETag: "s"` and `Accept-Ranges: bytes`, answering `Range` with a correct 206 and `Content-Range: bytes a-b/300000`, and no Range with 200 and the full body.
  - `curl -sS -m15 --max-filesize 100000 http://127.0.0.1:45020/strong -o m2.out` → `curl: (63) Maximum file size exceeded`, exit 63.
  - `curl -sS -m15 --segments 4 --max-filesize 100000 http://127.0.0.1:45020/strong -o m.out -w "%{http_code} %{size_download}\n"`
- **Expected:** ADR-1087's list of unsplit transfers does not include `--max-filesize`, and split transfers keep curl's behaviour. The probe's `Content-Range` gives the complete length (300,000), above the limit: exit 63, nothing written.
- **Actual (PORT):** `206 300000`, exit 0; `m.out` holds 300,000 bytes (each 75,000-byte segment is under the limit).
- **Likely location:** `Curl.Extension.SegmentedDownload.UnitLibrary/SegmentedDownloadTransferHook.cs` `ExecuteAsync` / `DownloadSegmentsAsync`: compare `first.CompleteLength` with `context.MaxFileSize` before splitting and fail with exit 63 (or run `next(context)`).
- **Acceptance check:** the `--segments` command prints `curl: (63) Maximum file size exceeded`, exits 63, and the server logs only the one-byte probe (or one plain GET).

### EXT-089: `--segments` with `-H "Range: …"` sends two `Range` fields per request and can write the whole file instead of the requested range
- **Severity:** Medium (silent wrong output with exit 0 on servers that take the last `Range`; a malformed request on all servers)
- **Confidence:** Confirmed (Windows 2 runs, Linux 1 run)
- **Protocol/area:** `--segments` (HTTP), Windows and Linux
- **Repro:** the `/strong` server from EXT-088, logging request heads and using the last value of a repeated header.
  - Without the option: `curl -sS -m15 -H "Range: bytes=0-99" http://127.0.0.1:45020/strong -o hr.out -w "%{http_code} %{size_download}\n"` → `206 100`, one request.
  - `curl -sS -m15 --segments 4 -H "Range: bytes=0-99" http://127.0.0.1:45020/strong -o hr.out -w "%{http_code} %{size_download}\n"`
- **Expected:** ADR-1087 splits "only a plain GET of the whole resource" and excludes range requests. A request with a user `Range` header runs as without `--segments`: one request, one `Range: bytes=0-99`, 100 bytes written. Range is a single-value field (RFC 9110 §14.2).
- **Actual (PORT):** `206 300000`, exit 0, `hr.out` holds 300,000 bytes. The server got 5 requests, each with two Range fields (`Range: bytes=0-99` then `Range: bytes=0-0`; `Range: bytes=0-99` then `Range: bytes=0-74999`; …).
- **Likely location:** `Curl.Extension.SegmentedDownload.UnitLibrary/SegmentableRequest.cs` `AsksForTheWholeResource` checks only `context.Range`; also reject a `-H` `Range` (and `If-Range`) field in `context.Http.Headers`. `WithRequestHeaders` (`Curl.Extension.Abstractions.UnitLibrary/Transfer`) appends instead of replacing a same-named field.
- **Acceptance check:** the `--segments 4` command prints `206 100`, writes 100 bytes, and the server logs exactly one request with a single `Range: bytes=0-99`.

### EXT-090: `--record` stores URL passwords from response `Location` and `Content-Location` headers in clear
- **Severity:** Low (a credential in a file the ADR says holds no password)
- **Confidence:** Confirmed (Windows 2 runs, Linux 1 run)
- **Protocol/area:** `--record` (record-replay), Windows and Linux
- **Repro:** an HTTP server on 127.0.0.1:45020: `/redir` answers 302 with `Location: http://u:LOCSECRET8@127.0.0.1:45020/plain`, `Content-Location: http://cu:CLSECRET9@127.0.0.1:45020/x`, `Content-Length: 0`; `/plain` answers 200 `hello\n`.
  - `curl -sS -m5 --record rec -L http://127.0.0.1:45020/redir -o NUL`
  - `grep -ac 'LOCSECRET8\|CLSECRET9' rec/*`
- **Expected:** ADR-1135 (BL-5323) redacts user info to `REDACTED:REDACTED` "so the recording holds no password"; `--har` and `--log-file` already redact `Location` and `Content-Location` (BL-5379). Replay keys the next hop on the redacted URL, so redaction does not break `--replay -L`.
- **Actual (PORT):** exit 0; the recorded head of the `/redir` exchange contains `Location: http://u:LOCSECRET8@…` and `Content-Location: http://cu:CLSECRET9@…` (grep counts 2). An IPv6 `Location` (`http://u6:V6SECRET@[::1]:…`) is also stored in clear.
- **Likely location:** the recording writer in `Curl.Extension.RecordReplay.UnitLibrary`, which writes the head bytes; apply the user-info redaction to `Location`, `Content-Location`, `Link` and `Refresh` lines.
- **Acceptance check:** the grep prints 0 for every file; `curl --replay rec -L http://127.0.0.1:45020/redir -w "%{http_code} %{num_redirects}"` still ends `200 1`.

### EXT-091: Server-sent `Link` and `Refresh` headers with URL passwords are written in clear to `--log-file`, `--har` and `--record`
- **Severity:** Low (credential in a log the ADR says never holds one)
- **Confidence:** Confirmed (exact repro run twice by the orchestrator on Windows; log case also seen once on Linux)
- **Protocol/area:** `--log-file`, `--har`, `--record` (Windows and Linux)
- **Repro:** an HTTP server on 127.0.0.1:45020 whose `/links` answers 200 with `Link: <http://lu:LINKSECRET@127.0.0.1:45020/a>; rel="next"`, `Refresh: 5; url=http://fu:REFRESHSECRET@127.0.0.1:45020/b` and body `hello`.
  - `curl -sS -o NUL --log-level verbose --log-file l.txt --har h.har --record rec http://127.0.0.1:45020/links`
  - `grep -ac 'LINKSECRET\|REFRESHSECRET' l.txt h.har rec/*`
- **Expected:** ADR-0222 rule 7: "Never logged: … URL user-info passwords"; ADR-1146 and ADR-1135 redact URL user info in the HAR and recording. Every count is 0 (values shown as `REDACTED:REDACTED`).
- **Actual (PORT):** each file contains both secrets in clear.
- **Likely location:** the URL-bearing header list in `Curl.Original.Protocol.Http.UnitLibrary/HttpExchangeLog.cs`, `Curl.Extension.Har.UnitLibrary/HarDocument.cs` and the `Curl.Extension.RecordReplay.UnitLibrary` writer: add `Link` and `Refresh` (redact each URL inside them).
- **Acceptance check:** the grep prints 0 for all files.

### EXT-092: `abfs://` and `abfss://` ignore `HTTPS_PROXY`, although `az://` in the same extension honours it
- **Severity:** Low (with only `HTTPS_PROXY` set, the request bypasses the proxy)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** abfs, abfss proxy
- **Repro:** a logging CONNECT proxy on 127.0.0.1:47051. `HTTPS_PROXY=http://127.0.0.1:47051 curl -sS -m 5 "abfss://fs@acct/x"` (also `abfs://`). Controls: `ALL_PROXY=…` or `abfss_proxy=…` use the proxy; `HTTPS_PROXY=… curl -sS -m 5 az://acct/c/x` uses it.
- **Expected:** AzureStorage.md: "The request is always HTTPS" for az, abfs, abfss; ADR-1297 and `Documentation/Protocols.md`: HTTPS-carried extension schemes use `https_proxy`/`HTTPS_PROXY`. The proxy logs `CONNECT acct.dfs.core.windows.net:443`.
- **Actual (PORT):** a direct connection to `acct.dfs.core.windows.net:443` (here `curl: (60) … untrusted root`); the proxy log is empty.
- **Likely location:** `Curl.Core.UnitLibrary/ProxySelector.cs` `HttpsProxySchemes = ["wss", "oci", "s3", "gs", "az", "signalrs"]` lacks `abfs` and `abfss`; also update the azure-storage `--extended-help` sentence that names only `az_proxy`.
- **Acceptance check:** the command makes the proxy log `CONNECT acct.dfs.core.windows.net:443`; `http_proxy` alone still connects directly.

### EXT-093: `mcps://`, `grpcs://` and `socketios://` ignore `HTTPS_PROXY`; `mcp://`, `grpc://`, `socketio://` and `signalr://` ignore `http_proxy`
- **Severity:** Low (consistency; `ALL_PROXY` works)
- **Confidence:** Confirmed
- **Protocol/area:** mcp(s), grpc(s), socketio(s), signalr proxy selection
- **Repro:** a logging CONNECT proxy on 127.0.0.1:47051; `reg.test` does not resolve.
  - `HTTPS_PROXY=http://127.0.0.1:47051 curl -sS -m 5 mcps://reg.test/mcp`; same for `grpcs://reg.test/a.B/C` and `socketios://reg.test/`
  - `http_proxy=http://127.0.0.1:47051 curl -sS -m 5 mcp://reg.test/mcp`; same for `grpc://reg.test/a.B/C`, `socketio://reg.test/`, `signalr://reg.test/hub`
  - Controls: `wss://reg.test/x` with `HTTPS_PROXY` and `ws://reg.test/x` with `http_proxy` use the proxy; `ALL_PROXY` works for all.
- **Expected:** ADR-1297's reason ("always speak HTTPS … as for wss") applies equally: socketios runs over wss, mcps is Streamable HTTP over HTTPS, grpcs is HTTP/2 over TLS. They should honour `https_proxy`/`HTTPS_PROXY`, and their cleartext forms `http_proxy` as `ws` does — or `Documentation/Protocols.md` and each scheme's help must say only `<scheme>_proxy`/`ALL_PROXY` apply.
- **Actual (PORT):** `curl: (6) Could not resolve host: reg.test` (direct); the proxy log is empty.
- **Likely location:** `Curl.Core.UnitLibrary/ProxySelector.cs` (`HttpsProxySchemes` and the `ws` branch in `ProxyVariableNames`).
- **Acceptance check:** each command makes the proxy log `CONNECT reg.test:443` (`:80` for cleartext forms), or an ADR plus help text state the narrower rule.

### EXT-094: `--cache-dir` with an invalid path prints .NET exception text and the full local path
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** extension option errors, Windows
- **Repro:** any HTTP server on 127.0.0.1:47060. `curl -sS -o NUL --cache-dir "<>:|bad" http://127.0.0.1:47060/x`. Also `curl -sS --sigstore-bundle x.json http://127.0.0.1:47060/x` and, for comparison, `curl -sS --sigstore-root x http://127.0.0.1:47060/x`.
- **Expected:** ADR-1289 and ADR-1295: an extension option error carries no .NET exception text or directory and names the option, e.g. `curl: --cache-dir cannot use '<>:|bad'` plus the try-help line, exit 2. Companion checks are made at activation with the same style (`curl: --sigstore-root needs --sigstore-bundle` plus try-help).
- **Actual (PORT):** `curl: (2) The filename, directory name, or volume label syntax is incorrect. : 'C:\Users\<user>\…\<>:|bad\7d690d98f2…5af2.entry'.`, exit 2 (user name and working directory exposed). `--sigstore-bundle x.json` alone prints `curl: (2) --sigstore-bundle needs --sigstore-identity and --sigstore-root` with no try-help line.
- **Likely location:** `Curl.Extension.HttpCache.UnitLibrary/CacheDirectory.cs` (catches only `FileNotFoundException`/`DirectoryNotFoundException`); the activation check in `Curl.Extension.Sigstore.UnitLibrary`.
- **Acceptance check:** the first command prints one message naming `--cache-dir` and `'<>:|bad'`, with no `C:\Users` text and no OS sentence; `--sigstore-bundle x.json` alone prints `curl: --sigstore-bundle needs …` plus the try-help line, exit 2.

### EXT-095: `--record <dir>` that cannot be written records nothing, with no warning and exit 0
- **Severity:** Low (silent loss of the recording; a later `--replay` fails)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** record-replay extension
- **Repro:** any HTTP server on 127.0.0.1:47060.
  1. `echo x > recfile; curl -sS -o NUL --record recfile http://127.0.0.1:47060/x; echo $?` (also `--record "<>bad"`)
  2. `curl -sS --replay recfile http://127.0.0.1:47060/x`
  3. Control: `curl -sS -o NUL --har recfile/x.har http://127.0.0.1:47060/x` → `curl: (23) Failed writing the HAR file recfile/x.har`, exit 23.
- **Expected:** `--extended-help`: "Records HTTP exchanges to a directory". When it cannot, the user is told, consistent with `--har` (exit 23) or the `Warning: Failed to open …` style of `--log-file`.
- **Actual (PORT):** step 1 exits 0 with no output; step 2 gives `curl: (7) No recorded exchange for GET http://127.0.0.1:47060/x in recfile`.
- **Likely location:** `Curl.Extension.RecordReplay.UnitLibrary/RecordReplayTransferHook.cs` `TryRecordAsync` (`catch (IOException) { }`).
- **Acceptance check:** step 1 prints a warning or error naming `--record` and `recfile` (exit 23, or exit 0 with a `Warning:` line).

### EXT-096: `gs://` listing fails against fake-gcs-server because `IsTruncated` is treated as required
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** gs with `STORAGE_EMULATOR_HOST`
- **Repro:**
  1. `docker run -d -p 127.0.0.1:47020:4443 -v <certs>:/certs fsouza/fake-gcs-server -scheme https -cert-location /certs/srv.pem -private-key-location /certs/srv.key -port 4443 -public-host 127.0.0.1:47020`
  2. Create bucket `gbkt` (`POST /storage/v1/b` with `{"name":"gbkt"}`) and upload `a.txt` (`POST /upload/storage/v1/b/gbkt/o?uploadType=media&name=a.txt`).
  3. `STORAGE_EMULATOR_HOST=https://127.0.0.1:47020 curl -sS --cacert ca.pem --ssl-no-revoke gs://gbkt/`
- **Expected:** `--extended-help`: "STORAGE_EMULATOR_HOST names an emulator", and an empty object name lists. The emulator's `<ListBucketResult>` has no `IsTruncated`; absent means false. Prints `a.txt`, exit 0.
- **Actual (PORT):** `curl: (8) Cloud Storage sent a body curl cannot read: The element ListBucketResult has no IsTruncated.`, exit 8. `gs://gbkt/a.txt` downloads fine.
- **Likely location:** `Curl.Extended.Protocol.GoogleCloudStorage.UnitLibrary/Xml/GcsListBucketResultParser.cs:23` (`RequiredBoolean(root, "IsTruncated")`).
- **Acceptance check:** step 3 prints `a.txt`, exit 0.

### EXT-097: Write-out reports zero times, no remote address and `num_connects` 0 when `-m` ends a messaging transfer that was connected and receiving
- **Severity:** Low
- **Confidence:** Confirmed (nats, mqtt5, stomp twice each; also redis and kafka)
- **Protocol/area:** write-out for nats, mqtt5, stomp, redis, kafka subscribe/consume ended by a timeout
- **Repro:**
  1. `docker run -d -p 127.0.0.1:46222:4222 nats:2-alpine --auth s3cret`; `docker run -d -p 127.0.0.1:46883:1883 eclipse-mosquitto:2 sh -c 'printf "listener 1883\nallow_anonymous true\n" > /tmp/m.conf; exec mosquitto -c /tmp/m.conf'`
  2. `(sleep 1; curl -sS -u s3cret: -d hello nats://127.0.0.1:46222/wo9) & curl -sS -m 3 -u s3cret: -o NUL -w "[%{exitcode} c=%{time_connect} t=%{time_total} down=%{size_download} ip=%{remote_ip}:%{remote_port} nc=%{num_connects}]\n" nats://127.0.0.1:46222/wo9`
  3. The same with `mqtt5://127.0.0.1:46883/wo9` (publishing with `mqtt5://` and `-d hello`).
  4. Control: a TCP listener on 127.0.0.1:46999 that never answers; `curl -sS -m 3 -o NUL -w "<same format>" http://127.0.0.1:46999/` → `[28 c=0.002533 t=3.007497 down=0 ip=127.0.0.1:46999 nc=1]`.
- **Expected:** subscribing until `-m` is the normal way to stop a nats or mqtt5 subscription (`--extended-help`: nats subscribes "until the server closes or ?count=N"; mqtt5 "until the broker sends DISCONNECT"). The write-out gives the real connect time, a total of about 3 s, the remote address and num_connects 1, as the port does for HTTP.
- **Actual (PORT):** `curl: (28) Operation timed out after 3005 milliseconds with 6 bytes received`, `[28 c=0.000000 t=0.000000 down=6 ip=:-1 nc=0]`; mqtt5 and stomp the same shape.
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` `StampTimingsAndUploadSize`: `if (result.Report is null && !result.IsSuccess) return result;` (BL-5421) drops the timings and end points even after `recorder.FirstConnectTimings` was recorded. Stamp a report whenever the recorder saw a connection.
- **Acceptance check:** step 2 prints `[28 c=0.00… t=3.0… down=6 ip=127.0.0.1:46222 nc=1]` with c > 0 and t ≥ 3.

### EXT-098: `%{size_upload}` reports the `-d` data as uploaded when the broker refused the login before anything was published
- **Severity:** Low
- **Confidence:** Confirmed (4 protocols, twice each)
- **Protocol/area:** write-out for redis, amqp, mqtt5, kafka (SASL)
- **Repro:** brokers: `redis:7-alpine --requirepass rpw` on 127.0.0.1:46379; `rabbitmq:4-alpine` with `default_user=rguest` on 46672; mosquitto with a password file (user `mu`) on 46884; kafka SASL_PLAINTEXT with PLAIN user `alice` on 46095.
  - `curl -sS -m 5 -u :WRONG -d PAYLOAD12 -o NUL -w "[%{exitcode} up=%{size_upload}]\n" redis://127.0.0.1:46379/SET/k`
  - the same with `-u rguest:WRONG amqp://127.0.0.1:46672/%2F/q1`, `-u mu:WRONG mqtt5://127.0.0.1:46884/t`, `-u alice:WRONG kafka://127.0.0.1:46095/t`
- **Expected:** `size_upload` is the bytes actually uploaded; a login refused before SET / basic.publish / PUBLISH / Produce sent no body, so 0 — the port's own rule in `UploadSizeOf` ("one that never connected sent nothing") and its HTTP behaviour.
- **Actual (PORT):** `curl: (67) …` and `[67 up=9]` for all four.
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` `UploadedBy` returns `context.PostData.Length` whenever there is `-d` data; have handlers report bytes actually published (`report.UploadSize`), or report 0 on failure.
- **Acceptance check:** the redis command prints `[67 up=0]`; with `-u :rpw` it prints `[0 up=9]`.

### EXT-099: `%{time_pretransfer}` and `%{time_starttransfer}` are always 0 for extension schemes; UDP schemes report `%{local_port}` 0, an empty `%{local_ip}` and `%{time_connect}` 0
- **Severity:** Low
- **Confidence:** Confirmed (twice per scheme)
- **Protocol/area:** write-out for redis, kafka, mcp, dns, coap (all messaging schemes show the same zeros)
- **Repro:** redis as in EXT-098 (key `k` set); kafka plaintext on 127.0.0.1:46092 with topic `wo` holding one record; any MCP Streamable HTTP server on 46904; a CoAP server on 127.0.0.1:46905 answering 2.05 `hello coap`; a DNS server on 127.0.0.1:46908 answering one A record.
  - `curl -sS -m 5 -u :rpw -o NUL -w "[pt=%{time_pretransfer} st=%{time_starttransfer} t=%{time_total} down=%{size_download} lp=%{local_port} li=%{local_ip}]\n" redis://127.0.0.1:46379/GET/k`
  - the same format with `kafka://127.0.0.1:46092/wo`, `coap://127.0.0.1:46905/res`, `dns://127.0.0.1:46908/example.com`, `mcp://127.0.0.1:46904/mcp`
- **Expected:** consistent with the port's HTTP (`[pt=0.002834 st=0.003140 t=0.003250 …]`) and curl's definitions: a transfer that received bytes has 0 < pt ≤ st ≤ t; a UDP transfer has a real local port and address.
- **Actual (PORT):** redis `[pt=0.000000 st=0.000000 t=0.004349 down=4 lp=61330 li=127.0.0.1]`; coap `[pt=0.000000 st=0.000000 t=0.003136 down=10 lp=0 li=]`; dns over UDP `lp=0 li=` and `%{time_connect}` 0; mcp `pt=0 st=0`.
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` builds `new TransferTimings(started, recorder.FirstConnectTimings, null, null, null, now)`; `ConnectionEndPointRecorder` / `Curl.Networking.UnitLibrary/UdpDatagramConnector.cs` do not record the UDP local end point.
- **Acceptance check:** the redis command prints pt > 0 and st > 0 with st ≤ t; the coap command prints `lp=<non-zero> li=127.0.0.1`.

### EXT-100: `dns://localhost` and `coap://localhost` fail with exit 7 against a server listening only on 127.0.0.1; the IPv4 address is never tried
- **Severity:** Low
- **Confidence:** Confirmed (dns twice, coap twice)
- **Protocol/area:** dns (UDP), coap (and probably every UDP extension scheme)
- **Repro:** a UDP DNS server bound to 127.0.0.1:46908 only (also listening on TCP for the control) and a CoAP server bound to 127.0.0.1:46905 only.
  - `curl -sS -m 5 dns://localhost:46908/example.com`
  - `curl -sS -m 5 --dns-transport tcp dns://localhost:46908/example.com` (control)
  - `curl -sS -m 4 coap://localhost:46905/res`
  - Control: `curl -sS -m 4 tftp://localhost:46905/f` reaches the IPv4 server.
- **Expected:** consistent with the port's TCP schemes and TFTP, which move on to 127.0.0.1 after `::1` refuses; `--extended-help` (dns: "sends an RFC 1035 query over UDP"; coap: "Makes CoAP requests over UDP") makes no exception for localhost.
- **Actual (PORT):** `curl: (7) Failed to connect to localhost:46908 after 2 ms: Could not connect to server`, exit 7; `-v` shows `Established connection to localhost (::1 port 46905)` then exit 7. The TCP control and `127.0.0.1` URLs succeed.
- **Likely location:** `Curl.Networking.UnitLibrary/UdpDatagramConnector.cs` `OpenFirstAvailable` (~line 210) opens only the first resolved address; `DatagramPortUnreachableException` becomes exit 7 in `EndPointReportingProtocolHandler` without trying the next address.
- **Acceptance check:** `curl -sS -m 5 dns://localhost:46908/example.com` prints the answer section, exit 0, with the server bound only to 127.0.0.1.

### EXT-101: Kafka reports broker error 17 (and other unlisted codes) as `UNNAMED`, and echoes control characters from the topic
- **Severity:** Low
- **Confidence:** Confirmed (twice, two topic names)
- **Protocol/area:** kafka, kafkas
- **Repro:** `apache/kafka:3.9.0` single-node KRaft with a plaintext listener advertised as 127.0.0.1:46092. `curl -sS -m 10 -d x "kafka://127.0.0.1:46092/bad%20topic"`; also `kafka://127.0.0.1:46092/a%0D%0Ab`.
- **Expected:** Kafka.md row Kafka:Guide-Errors-1 (SHOULD): "Error codes are reported by their name in the error codes table" — 17 is `INVALID_TOPIC_EXCEPTION`. A message should not carry raw CR/LF.
- **Actual (PORT):** `curl: (8) Kafka broker answered error 17 (UNNAMED) for topic bad topic partition 0`, exit 8. With `a%0D%0Ab` the raw CR/LF is echoed into the message.
- **Likely location:** `Curl.Extended.Protocol.Kafka.UnitLibrary/Client/KafkaClientMessages.cs` — `ErrorNames` holds only -1, 1, 2, 3, 5, 6, 7, 10, 19, 29, 87. Add the rest of the protocol guide's table (at least 4, 9, 13, 17, 18, 20, 21, 22, 36, 58) and escape control characters in the topic.
- **Acceptance check:** the first command prints `… error 17 (INVALID_TOPIC_EXCEPTION) for topic bad topic partition 0`; the second shows no raw CR/LF.

### EXT-102: STOMP CONNECT copies a line feed from `--user` or `-H host:` into the frame, adding headers that override `login`
- **Severity:** Low (needs the user's own command-line input; URL user info with `%0A` is already refused with exit 3)
- **Confidence:** Confirmed (twice, against a frame-logging mock and against RabbitMQ)
- **Protocol/area:** stomp, stomps
- **Repro:** a TCP mock on 127.0.0.1:46901 that logs each NUL-terminated frame, answers CONNECT with `CONNECTED\nversion:1.2\n\n\0`, and answers a frame carrying `receipt:` with a RECEIPT.
  - `curl -sS -m 3 -u $'rguest\npasscode:forged:ignored' -d x stomp://127.0.0.1:46901/queue/a`
  - `curl -sS -m 3 -H $'host: /\nlogin:x' -u rguest:rpass -d x stomp://127.0.0.1:46901/queue/a`
  - Against RabbitMQ 4 with the STOMP plugin on 46613 (user `rguest:rpass`): `curl -sS -m 5 -u rguest:rpass -H $'host: /\nlogin:x' -d x stomp://127.0.0.1:46613/queue/sq1`
- **Expected:** STOMP 1.2 "Value Encoding": CONNECT/CONNECTED headers are not escaped, so a value with LF or CR cannot be sent. The port already escapes the SEND destination and refuses control characters in URL user info. Refuse such a value before connecting (exit 2 or 3) with a message naming the field.
- **Actual (PORT):** the mock logs `CONNECT\naccept-version:1.2\nhost:/\nheart-beat:0,0\nlogin:rguest\npasscode\npasscode:forged:ignored\n\n` and `CONNECT\naccept-version:1.2\nhost:/\nlogin:x\nheart-beat:0,0\nlogin:rguest\npasscode:rpass\n\n`. RabbitMQ answers `curl: (67) STOMP server sent ERROR: Bad CONNECT: Access refused for user 'x'` (the injected `login` wins).
- **Likely location:** `Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompProtocolHandler.cs` (CONNECT header building for `login`, `passcode`, `host`).
- **Acceptance check:** both mock commands exit non-zero before connecting with a message such as `STOMP login holds a line break`, and the mock logs no frame.

## Documented deliberate deviations (not reported)

- Cache-dir cross-credential reuse (ADR-1069).
- `HTTPS_PROXY` for oci/s3/gs/az/signalrs now follows ADR-1297; only the remaining schemes are reported (EXT-092, EXT-093).
- Path-style mapping for an `az://` IP or `localhost` host (ADR-1291): `az://127.0.0.1:10000/c/x` means account `c`, container `x`.
- natss requires `handshake_first` (ADR-1065), so a default NATS TLS server (INFO first) is not supported; its exit-35 hint "use natss://" is misleading for that case.
- `--har` writes `-H Authorization`, `-b` / `-H Cookie` values and query-string tokens in clear (documented in ADR-1146).
- Azure Shared Key (`-u account:key`) is documented as not implemented; the request goes anonymous.

## Observations to check next run (not confirmed enough to report)

- `--resumable-upload` sent neither `Authorization` (from `-u`) nor `User-Agent` on OPTIONS, POST or PATCH in two runs, unlike a plain `-T`; not confirmed whether that is intended.
- `-c` writes no cookies after a SignalR negotiate that sets `Set-Cookie`; no doc covers it.
- Kafka, nats, redis, stomps, amqp1s, xmpps and mqtt5 use `ALL_PROXY` via CONNECT and ignore `HTTPS_PROXY`; webtransport and coap ignore `ALL_PROXY` (UDP). No documented rule to judge against.

---

## Not tested this run (candidates for the next review)

- **Platform:** macOS and arm64 builds; Linux runs of mail, MQTT, DICT/Gopher/TELNET timings and most Part B schemes; HTTP/2 with the Windows PORT (the h2 mock ran in WSL).
- **Part A:** Windows and Linux system-store routes with a private trusted root; OCSP stapling with an intermediate anchor; indirect CRLs (`certificateIssuer`) and RSA-PSS-signed CRLs; the CRL fetch budget with several CRLs pending; `--proxy-crlfile` / `--proxy-capath` on Windows; hand-built TLS 1.3, ECH and session resumption; Kerberos/Negotiate with a KDC; LDAP against AD, GSS-SPNEGO, DIGEST-MD5 `auth-int` and des/rc4-40/rc4-56-only servers, StartTLS with SASL; NTLM against a real challenge; HTTP/3; real SMTP/POP3/IMAP servers; GSSAPI/NTLM/SCRAM SASL; MQTT with credentials and mqtts; RTSP beyond OPTIONS; SFTP from the Windows build.
- **Part B:** coaps/DTLS; Kafka multi-broker and leader changes; mqtt5+ws delivery to a subscriber; SignalR and socketio hub calls to completion; WebTransport; `--segments` over HTTPS, with `-Z` and with several URLs; `--oauth2-pkce` end to end; `--resumable-upload` interrupted resume and the IETF-draft path; Data Lake operations (Azurite has no DFS endpoint); gs HMAC signing; S3 virtual-host routing against a real router.
