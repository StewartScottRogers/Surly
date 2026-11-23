# Curl Fitness Review — 2026-11-17T1358

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-17 13:58 (local; testing ran 13:10–13:58) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `9561bbebcfe7babf870d9469b2a19795f3185521` ("Merge pull request #373 from StewartScottRogers/factory/merge-handoff-20261117"), 186 commits after the previous review's `64e9144` |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `9561bbe`, the reviewed commit). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`; Linux reports `curl 8.22.0 (x86_64-pc-linux-gnu) libcurl/8.22.0 OpenSSL`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel (a Debug build; its debug-only lines were ignored). It has no HTTP/2 and has SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL, nghttp2). Used for the Linux build, for HTTP/2 and for SMB. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: a Part A pass (TLS on 7 trust routes × 12 certificate kinds, file modes, sockets, IPv6, Digest, signals, netrc, `.curlrc`, `--xattr`, HTTP/2, SMB, SFTP keys, LDAP) and a Part B smoke pass (signalr, az, oci, segments). |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 2 | 3 | 20 | 25 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 1 | 2 | 9 | 12 |

All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all three High findings (STD-092, STD-093, EXT-073).

Numbering: new findings continue from the previous report (STD-092 onward, EXT-073 onward), so no ID is reused.
Four still-open findings keep their old IDs (STD-055, STD-074, STD-077, STD-081).

### Release readiness verdict

**Not ready for a public release yet.** All six of the previous report's blockers are fixed, and all six of its
"before drop-in" items are fixed. 31 of the previous 35 findings are fixed. However, this run found three new High security
problems: one in Windows certificate verification, one in LDAP, and one in SignalR. All three are next to areas fixed in
the last round, which suggests the fixes covered the reported case but not its neighbours. After the blockers below are fixed, the port is fit
for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-092 | High | Windows: name constraints on a non-self-signed `--cacert` anchor are ignored, so a certificate for a name the CA may not issue is accepted (today with `--ssl-no-revoke`; it reaches the default configuration once STD-055 is fixed as planned) |
| STD-093 | High | LDAP `-u … --digest` binds with `qop=auth` (no security layer); curl negotiates `qop=auth-conf` with 3DES, so the port's LDAP session is unencrypted and unprotected |
| EXT-073 | High | SignalR negotiate redirect sends `-b` and `-H Cookie:` cookies to the server-chosen origin, even after `signalrs://` to cleartext `http://` |
| EXT-077 | Low | `--log-level verbose --log-file` writes the password from a `-e` / `-H Referer` URL |
| EXT-078 | Low | `--har` writes URL passwords in clear in response `Location` / `Content-Location` headers (only `redirectURL` is redacted) |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-074 | `--segments` joins byte ranges from different versions of a resource when the server repeats the same weak ETag or only a Last-Modified (silent corrupt file, exit 0) |
| STD-106 | Windows LDAP filter with leading spaces sends a garbage equality filter instead of the intended search, exit 0 |
| STD-094 | A SOCKS proxy that resets during the handshake gives exit 2 (run-ending), skips `-w`, and stops later `--next` URLs; curl gives exit 97 and continues |
| EXT-075 | `kafka://` first produce to a not-yet-existing topic fails (exit 8) on a broker that auto-creates topics; the record is lost |

**Previous blockers (report 2026-11-16T1825), status now:**
- FIXED: STD-072 (Linux `--capath` EKU, now refused on all 6 routes and for an EKU-restricted intermediate), EXT-062 (SignalR negotiate redirect Authorization; Cookie remains, see EXT-073), STD-078 (Linux `--tlsuser`/`--tlspassword` in `/proc/<pid>/cmdline`), EXT-063 (`--har`/`--record` URL password; response headers remain, see EXT-078), EXT-068 (log-file `Location`; `Referer` remains, see EXT-077), EXT-069 (sigstore options without bundle).
- Previous "before drop-in" items: EXT-067 FIXED (no-validator case; weak-validator case is EXT-074), STD-074 mostly FIXED (only `-Z` with RTSP remains), STD-073 FIXED, STD-075 FIXED, STD-060 FIXED, EXT-064 FIXED (`-x`, `--noproxy`, `NO_PROXY`; `HTTPS_PROXY` remains, see EXT-076).

**Strengths:**
- About 1,650 differential and spec cases were run. HTTP/1.1 and the command line (~250 cases: multipart, `--data-urlencode`, `--json`, `-K`, resume, compression, redirects, cookies, write-out, retry, parallel) showed **no differences** from curl 8.22.0.
- TLS: ~150 Windows cases (pinning, versions, ciphers, revocation, CONNECT auth, NO_PROXY in 41 shapes) and 84 Linux trust-route cases match except the findings below. Every Linux EKU case now matches OpenSSL curl.
- File transfer (~230 cases: FTP/FTPS, SFTP/SCP against OpenSSH 10.3, TFTP, FILE, SMB) matches apart from write-out values.
- Mail, DICT, Gopher, TELNET, MQTT, RTSP and WS (~240 cases on the wire) match; LDAP against a real OpenLDAP matches for simple binds, scopes and filters.
- Part B against real servers (RabbitMQ 4, Mosquitto 2.1, Redis 7, NATS 2, Kafka 3.9, Prosody, registry:2, SeaweedFS S3, Azurite, grpcio, the official MCP SDK): ~400 cases. Every TLS extension scheme exits 60 without `-k` and sends nothing; CR/LF injection is refused on every text protocol; no password appears in `-v`.

**Limits of this verdict:**
- Windows x64 tested in full. Linux x64 had a Part A pass and a Part B smoke pass. macOS and arm64 builds were not tested.
- Mostly local mocks. Real servers: OpenLDAP 2.x (osixia 1.5.0), OpenSSH 10.3, pyftpdlib, impacket SMB, mosquitto, the Part B servers above, and badssl.com / example.com for Linux system-store checks.
- No Kerberos KDC, no Active Directory, no real mail servers, no OCSP responder. Windows and Linux system-store routes with a private trusted root were not tested (they need machine changes).
- See "Not tested this run" at the end.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged since the previous run.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged since the previous run.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

### How to read a finding

"PORT" means the .NET `curl`. "REF" means curl 8.22.0 Schannel (`C:\Program Files\Git\ucrt64\bin\curl.exe`). "REF2" means curl 8.18.0 OpenSSL in WSL Ubuntu.
Mock servers are Python 3, bound to 127.0.0.1. When a finding says "a server that …", any server with exactly that behavior reproduces it.
Port numbers in repros are examples; any free port works.

---

# Part A — Original C curl protocols (judged against REF curl 8.22.0)

## What matched (no task needed)

- **HTTP/1.1 and CLI (~250 cases, Windows):** `-F` multipart (quotes, unicode filenames, `type=`, `headers=`, `encoder=`, stdin parts), `--data-urlencode` (all 5 forms), `--json`, `-G`, `--url-query`, `-K` (url lines, BOM, CRLF, quoting, nesting, `-K -`), `-C`/resume against 200/206/416, `--compressed` with broken encodings, chunk extensions and trailers over HTTP/1.1, HEAD with body, 304/204, `--post30x`, `--location-trusted`, `--proto*`, `--path-as-is`, `--request-target`, globbing, IDN, cookie-jar bytes, `--alt-svc` file, `%output{}`, `--fail-with-body`, `--retry*`, `--rate`, `-Z` ordering. **No differences found.**
- **HTTP/2 vs REF2 (~50 cases):** request framing for ~16 header combinations, multipart, `-T`, redirects after upload, `-Z`, `%{num_connects}` multiplexing, broken gzip, retry.
- **TLS and proxies, Windows (~150):** `--cacert` anchored at a self-signed root against expiry, CA:FALSE, pathLen, name constraints, EKU, revocation, mixed bundles; `--pinnedpubkey` (12 forms); TLS versions, ciphers, curves; `--crlfile`, `--ssl-revoke-best-effort`; HTTPS proxy trust isolation from `-k`; CONNECT 407 handling; `--proxytunnel`, `--preproxy`; IDN via `socks5h`; NO_PROXY/`--noproxy` (41 shapes).
- **Linux build (~220 vs REF2):** 12 certificate kinds × 7 trust routes (`--cacert`, `--capath`, `SSL_CERT_DIR`, `SSL_CERT_FILE`, `CURL_CA_BUNDLE`, `--proxy-capath`, `--proxy-cacert`), output file modes under 4 umasks, unix and abstract sockets, IPv6 (14), Digest (11), signals and SIGPIPE, netrc (21), `.curlrc` discovery, `--xattr`, closed stdin (better than REF2, which blocks).
- **File transfer (~230):** FTP (EPSV/PASV/active, `--ftp-method`, `-Q`, `--ftp-create-dirs`, ASCII, resume, PRET, `--ftp-skip-pasv-ip`, `--ftp-account`, error-to-exit mapping), FTPS, SFTP/SCP against OpenSSH 10.3 (known_hosts, `--hostpubsha256`, quote commands, keys on Linux), TFTP (blksize, options, every error code), FILE, SMB vs REF2.
- **Mail and other protocols (~260, on the wire):** SMTP (40), POP3 (26), IMAP (36), DICT, Gopher/gophers, TELNET, MQTT (incl. real mosquitto), RTSP (21), WS (33 incl. close codes and malformed frames), LDAP against real OpenLDAP (20).

## Findings

### STD-092: Windows: name constraints on a non-self-signed `--cacert` anchor are ignored, so a certificate outside the CA's permitted names is accepted
- **Severity:** High (security weakening: a name-constrained subordinate CA can impersonate any host)
- **Confidence:** Confirmed (permitted and excluded cases, 3 runs; re-reproduced by the orchestrator)
- **Protocol/area:** HTTPS server certificate verification, `--cacert` holding an intermediate, Windows build
- **Repro:**
  1. Root CA `root.pem` (self-signed, CA:TRUE).
  2. Intermediate `intnc.pem` signed by root: CA:TRUE, keyUsage keyCertSign+cRLSign, critical `nameConstraints = permitted;DNS:example.com`. Leaf `leafnc.pem` signed by intnc: CN=localhost, SAN `DNS:localhost`, EKU serverAuth.
  3. Intermediate `intexcl.pem` signed by root with critical `nameConstraints = excluded;DNS:localhost`. Leaf `leafexcl.pem` (SAN `DNS:localhost`, serverAuth) signed by intexcl.
  4. Serve `leafnc`+`intnc` on 127.0.0.1:45107 and `leafexcl`+`intexcl` on 127.0.0.1:45131 (Python `ssl.SSLContext(PROTOCOL_TLS_SERVER).load_cert_chain`, answering `HTTP/1.1 200 OK` with body `hello`).
  5. Run:
     - `curl -sS -m 15 https://localhost:45107/ --cacert intnc.pem --ssl-no-revoke`
     - `curl -sS -m 15 https://localhost:45131/ --cacert intexcl.pem --ssl-no-revoke`
- **Expected (REF):** `curl: (60) schannel: error 0x00004000` (permitted-subtree violation) and `curl: (60) schannel: error 0x00008000` (excluded-subtree violation), exit 60. Same with and without `--ssl-no-revoke`. REF2 and the PORT's own Linux build also refuse (exit 60).
- **Actual (PORT):** both print `hello`, exit 0. Without `--ssl-no-revoke` the PORT exits 60 only because of STD-055 ("the certificate chain is incomplete"), so fixing STD-055 as planned (BL-5317) would expose this in the default configuration.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` — `CaCertificateFileAnchorsChain`, `HasOnlyMissingRootStatus`, `HasOnlyMissingRootOrAnchorRevocationStatus`. The Windows chain engine reports only `PartialChain` when the chain ends at a non-self-signed custom anchor and never evaluates that anchor's NameConstraints; the port accepts `PartialChain` when an element is in the file. Evaluate the anchor's (and every CA element's) permitted/excluded subtrees against the leaf's SAN before accepting a partial chain, on both the `--ssl-no-revoke` path and the BL-5317 revocation-on path, and for `--proxy-cacert`.
- **Acceptance check:** the two commands exit 60 with `schannel: error 0x00004000` and `schannel: error 0x00008000` respectively, with and without `--ssl-no-revoke`. `curl -sS https://localhost:<port>/ --cacert int1.pem --ssl-no-revoke` for an unconstrained intermediate still exits 0.

### STD-093: LDAP `-u user:pw --digest` asks for `qop=auth` only, so the session has no security layer; curl negotiates `qop=auth-conf` with 3DES
- **Severity:** High (security weakening: no confidentiality or integrity for the LDAP session where curl protects it; same class as the fixed STD-049 NTLM sign/seal finding)
- **Confidence:** Confirmed (2 runs by the reviewer, re-reproduced by the orchestrator; the source hard-codes the value)
- **Protocol/area:** LDAP SASL DIGEST-MD5 bind, Windows
- **Repro:**
  1. `docker run -d --name t-ldap -p 127.0.0.1:47389:389 -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=admin -e LDAP_TLS=false osixia/openldap:1.5.0` (its RootDSE advertises DIGEST-MD5; its challenge offers `qop="auth,auth-int,auth-conf"`).
  2. A TCP relay on 127.0.0.1:47880 forwarding to 47389 that logs client→server bytes to a file.
  3. `curl -sS -m 10 -u admin:admin --digest "ldap://127.0.0.1:47880/ou=people,dc=example,dc=org?cn?sub"`
  4. `grep -aoE 'qop=[a-z-]+(,cipher=[a-z0-9]+)?' <relay log>`
- **Expected (REF):** two RootDSE searches, then a SASL DIGEST-MD5 bind whose response contains `qop=auth-conf,cipher=3des` (step 4 prints `qop=auth-conf,cipher=3des`); after a successful bind every PDU is SASL-wrapped. Against this container both end with exit 38 `LDAP local: bind via ldap_win_bind Invalid Credentials` (no SASL users exist).
- **Actual (PORT):** step 4 prints `qop=auth`. No security layer is negotiated, so every later SearchRequest and result travels as plain BER. Same exit 38. From the source, a server that offers only `qop="auth-conf"` makes the PORT give up (`AnswerRequest` returns null) (Probable, not run).
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapDigestMd5Bind.cs` line ~56 (`…,qop=auth,…` hard-coded; line ~47 requires `auth` to be offered). `LdapAuthenticatedBind.cs` routes Digest there. Use the same SSPI / WinLDAP path the STD-049 fix used, or implement auth-conf wrapping.
- **Acceptance check:** step 4 prints `qop=auth-conf` with a cipher; after a successful bind, later PDUs start with a 4-byte SASL length prefix, not `0x30`. A server offering only `qop="auth-conf"` still binds.

### STD-094: A SOCKS4/4a/5 proxy that resets the connection during the handshake gives exit 2 with a .NET message, skips `-w`, and ends a `--next` run
- **Severity:** Medium (wrong exit code that is now run-ending; later URLs are silently not attempted)
- **Confidence:** Confirmed (5 proxy variants, each at least twice)
- **Protocol/area:** SOCKS proxy handshake, Windows
- **Repro:**
  1. A TCP server on 127.0.0.1:41096 that reads the SOCKS5 greeting, replies `05 00`, reads the CONNECT request, then closes with `SO_LINGER {1,0}` (TCP RST). For SOCKS4, a server on 41098 that reads one packet and then sends RST.
  2. Any HTTP server on 127.0.0.1:41000 serving `/hello`.
  3. `curl -sS http://127.0.0.1:41000/hello -x socks5://127.0.0.1:41096 -w '[%{exitcode}]\n'` (also `socks5h://`)
  4. `curl -sS http://127.0.0.1:41000/hello -x socks4://127.0.0.1:41098 -w '[%{exitcode}]\n'` (also `socks4a://`)
  5. `curl -sS http://127.0.0.1:41000/hello -x socks5://127.0.0.1:41096 --next http://127.0.0.1:41000/hello -w '[%{exitcode}]\n'`
- **Expected (REF):** `curl: (97) Recv failure: Connection was reset`, stdout `[97]`, exit 97. In step 5 the second URL runs and prints `hello[0]`; final exit 0.
- **Actual (PORT):** `curl: (2) Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..`, no `-w` output, exit 2. In step 5 the run stops after the first URL. An HTTP proxy that resets gives exit 56, matching REF.
- **Likely location:** `Curl.Networking.UnitLibrary/SocksProxyTunnel.cs` `ReadExactlyAsync` (~line 72) and its callers in `Socks5Handshake.cs` / `Socks4Handshake.cs`: the `IOException`/`SocketException` is not mapped to CURLE_PROXY (97) "Recv failure: Connection was reset" and falls through to exit 2.
- **Acceptance check:** step 3 prints `[97]` and `curl: (97) Recv failure: Connection was reset`, exit 97. Step 5 prints `hello` and `[0]` for the second URL and exits 0.

### STD-095: Windows `--proxy-cacert` with an intermediate CA is rejected even with `--ssl-no-revoke`, and a revoked proxy certificate gets the wrong message
- **Severity:** Medium (fails closed; a proxy CA bundle holding only the issuing intermediate cannot be used with any option)
- **Confidence:** Confirmed (twice)
- **Protocol/area:** HTTPS proxy trust, Windows
- **Repro:**
  1. Root `root.pem` → intermediate `int1.pem` (CA:TRUE, keyCertSign/cRLSign, CRL distribution point to a reachable, valid, empty CRL) → leaf `leaf1.pem` (SAN localhost, CRL DP to a reachable valid `int1.crl`).
  2. An HTTPS forward proxy on 127.0.0.1:45090 presenting `leaf1`+`int1` that answers absolute-form GETs with 200 and a body. Any HTTP origin on 127.0.0.1:45081.
  3. `curl -sS -m 15 -x https://localhost:45090 --proxy-cacert int1.pem --ssl-no-revoke http://localhost:45081/`
  4. Repeat with the proxy presenting a leaf that is listed as revoked in `int1.crl`.
- **Expected (REF):** step 3 exits 0 with the proxied body. REF does not apply `--ssl-no-revoke` to the proxy and still checks the proxy's revocation: step 4 gives `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (PORT):** step 3 gives `curl: (60) schannel: the certificate chain is incomplete`, exit 60. Step 4 gives the same "chain is incomplete" text instead of the revoked text.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` (proxy policy instance); same root cause as STD-055 (`RevocationStatusUnknown` on every element of a partial chain on Windows).
- **Acceptance check:** step 3 exits 0 with the body; step 4 exits 60 with the "has been revoked" text; `--proxy-cacert` with an unrelated root still exits 60.

### STD-055: Windows `--cacert` / `--proxy-cacert` holding only the issuing intermediate is still refused with revocation on (STILL OPEN; the BL-5317 fix does not work on a live handshake)
- **Severity:** Medium (fails closed; CA bundles that hold only the issuing intermediate break in the default configuration)
- **Confidence:** Confirmed (two reviewers, 3+ runs)
- **Protocol/area:** HTTPS server and proxy certificate verification, Windows
- **Repro:**
  1. Root `ca.pem` → intermediate `int.pem` (CRL DP `http://127.0.0.1:41080/ca.crl`) → leaf `chained.pem` (SAN localhost, CRL DP `http://127.0.0.1:41080/int.crl`). Serve valid CRLs at both URLs with any HTTP server on 41080.
  2. Serve `chained.pem`+`int.pem` over TLS on 127.0.0.1:41112, answering 200 `hello`.
  3. `curl -sS -m 15 https://localhost:41112/ --cacert int.pem`
  4. Also `--ssl-revoke-best-effort`, and `-x https://localhost:<proxy> --proxy-cacert int.pem http://…`.
- **Expected (REF):** prints `hello`, exit 0. With a revoked leaf, REF prints `trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (PORT):** `curl: (60) schannel: the certificate chain is incomplete`, exit 60, for every variant (including a revoked leaf, which gets the same text). Using a leaf certificate as its own anchor now works. A .NET check shows that a CustomRootTrust chain with the intermediate as custom root and online revocation yields `PartialChain, RevocationStatusUnknown, OfflineRevocation` on **every** element, the leaf included, even when the CRL was fetched and is valid. So the new condition "no element below the anchor carries RevocationStatusUnknown" is never true on Windows. The BL-5317 unit tests pass only because the seam stubs the statuses.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `HasOnlyMissingRootOrAnchorRevocationStatus` (commit 0fa12432). Check the leaf's revocation yourself against the CRL issued by the anchor, or rebuild the chain treating the anchor as a trusted root. Apply the STD-092 name-constraint check on the same path.
- **Acceptance check:** step 3 prints `hello`, exit 0, against a live server (not a stub). With a revoked leaf it exits 60 with the "has been revoked" text. STD-092's acceptance check still passes.

### STD-074: `-Z` with an RTSP transfer that ends with exit 43 does not abort or mark the other transfers (CHANGED: exit 43/48 sequential cases fixed)
- **Severity:** Low (the final exit code is right; only the other transfer's message and `%{exitcode}` differ)
- **Confidence:** Confirmed (2 of 2 runs)
- **Protocol/area:** parallel transfers (`-Z`), fatal errors, Windows
- **Repro:** an RTSP server on 127.0.0.1:41042 that answers any request with `RTSP/1.0 200 OK`, `CSeq` echoed, and `Session: 2` (so curl's `-H "Session: 1"` mismatches and returns exit 43). Any HTTP server on 127.0.0.1:41000 serving `/hello`.
  - `curl -sS -Z rtsp://127.0.0.1:41042/m -H "Session: 1" --next rtsp://127.0.0.1:41042/m`
  - `curl -sS -Z rtsp://127.0.0.1:41042/m -H "Session: 1" --next http://127.0.0.1:41000/hello -w '[%{exitcode}]\n'`
- **Expected (REF):** the first prints `curl: (42) Transfer aborted due to critical error in another transfer` as well as the 43 error, exit 43. The second prints `[42]` for the HTTP transfer.
- **Actual (PORT):** exit 43 with no (42) line; the second prints `[0]` for the HTTP transfer.
- **Likely location:** `Curl.Console` parallel runner, the fatal-error abort added in commit 0f1722e5 (it covers exits 2, 27, 43, 48 sequentially but not this parallel RTSP path).
- **Acceptance check:** the first command prints the (42) line and exits 43; the second prints `[42]` for the HTTP transfer.

### STD-077: TFTP and FILE downloads: `%{time_starttransfer}` equals `%{time_total}`, `%{time_posttransfer}` is 0, `%{time_connect}` is non-zero (CHANGED: TFTP size and speed now fixed)
- **Severity:** Low (wrong `-w`/`%{json}` values; the file is correct)
- **Confidence:** Confirmed (two reviewers, 2 runs each, with and without `--tftp-blksize 1024`)
- **Protocol/area:** tftp:// and file:// downloads, write-out, Windows
- **Repro:** a TFTP server on 127.0.0.1:41069 serving `big.bin` (300000 bytes), and the same file on disk.
  - `curl -s -o got.bin -w '%{json}' tftp://127.0.0.1:41069/big.bin`
  - `curl -s -o got.bin -w '%{json}' file:///C:/path/big.bin`
- **Expected (REF):** TFTP: `time_connect` 0, `time_starttransfer` (~0.002) < `time_total` (~0.022), `time_posttransfer` ≈ `time_total`. FILE: `time_connect` 0, `time_starttransfer` < `time_total`, `time_posttransfer` > 0.
- **Actual (PORT):** TFTP: `time_connect` = `time_namelookup` = `time_pretransfer` (~0.0018), `time_starttransfer` = `time_total`, `time_posttransfer` 0. FILE: `time_connect` 0.000001, `time_starttransfer` = `time_total`, `time_posttransfer` 0. Uploads are correct.
- **Likely location:** `Curl.Original.Protocol.Tftp.UnitLibrary/TftpTransferTimings.cs` `Stamp()`, and the FILE download path in `Curl.Original.Protocol.File.UnitLibrary`: start-transfer is stamped at the end, post-transfer is never set, connect is stamped for connectionless schemes.
- **Acceptance check:** both commands report `time_starttransfer` < `time_total`, `time_posttransfer` > 0 and `time_connect` 0.000000.

### STD-081: HTTPS proxy: a TLS alert after the handshake gives `SEC_E_ILLEGAL_MESSAGE` text; curl gives a socket error (CHANGED: HTTP proxy, SOCKS5h and `--ssl-auto-client-cert` cases now match)
- **Severity:** Low (message only; exit 56 matches)
- **Confidence:** Probable (2 of 2 PORT runs; REF's text depends on timing)
- **Protocol/area:** TLS over an HTTPS proxy tunnel, Windows
- **Repro:** an HTTPS proxy on localhost:41092 (certificate from `ca.pem`) that tunnels CONNECT to a TLS origin requiring a client certificate; the origin sends a `certificate_required` alert after the handshake and closes. `curl -sS -m 10 -x https://localhost:41092 --proxy-cacert ca.pem --cacert ca.pem https://localhost:<origin>/`
- **Expected (REF):** `curl: (56) Recv failure: Connection was aborted` (or `…was reset`), exit 56.
- **Actual (PORT):** `curl: (56) schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) …`, exit 56.
- **Likely location:** `Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, read-phase alert text on the double-TLS (proxy tunnel) path (commit c3f85102 fixed the hand-built read path but not this one).
- **Acceptance check:** the command prints a `Recv failure: Connection was …` line, exit 56.

### STD-096: SMB downloads report `%{size_download}`, `%{size_delivered}` and `%{speed_download}` as 0 (regression from the STD-079 timings fix)
- **Severity:** Low (write-out values only; the file is written correctly)
- **Confidence:** Confirmed (two reviewers; Windows and Linux builds, 3+ runs)
- **Protocol/area:** smb:// download, write-out and `%{json}`
- **Repro:** impacket `smbserver.py -smb2support -port 46445 -username alice -password secret SHARE <dir>` (in WSL), share holding `big.bin` (100000 bytes).
  - `curl -sS -u alice:secret -o o.bin -w "%{size_download} %{speed_download} %{time_total} %{size_request}\n" smb://127.0.0.1:46445/SHARE/big.bin`
  - `curl -s -u alice:secret -o o.bin -w "%{json}" smb://127.0.0.1:46445/SHARE/big.bin`
- **Expected (REF2; REF has SMB disabled):** `100000 <non-zero speed> <time> 711`; JSON has `"size_download":100000`.
- **Actual (PORT):** `0 0 <time> 706`, exit 0, `o.bin` complete; JSON has `"size_download":0,"size_delivered":0,"speed_download":0`. Uploads report `size_upload` correctly.
- **Likely location:** `Curl.Original.Protocol.Smb.UnitLibrary/SmbProtocolHandler.cs` `StampReport` (~lines 164–168): `(result.Report ?? new TransferReport()) with { Timings…, RequestSize… }` builds a report without `DownloadSize`; set `DownloadSize = result.BytesTransferred` for downloads.
- **Acceptance check:** the first command prints `100000` and a non-zero speed on Windows and Linux; `%{json}` shows `"size_download":100000`.

### STD-097: DICT, GOPHER and TELNET transfers report every `%{time_*}` and `%{speed_download}` as 0
- **Severity:** Low (write-out values only)
- **Confidence:** Confirmed (orchestrator, 2 runs each)
- **Protocol/area:** dict://, gopher://, telnet:// write-out, Windows
- **Repro:**
  1. A DICT server on 127.0.0.1:41628: greeting `220 ready`, answers `CLIENT` with `250 ok`, any other command with `150 1 definitions\r\n151 "x" db "Db"\r\nhello\r\n.\r\n250 ok\r\n`, `QUIT` with `221 bye`.
  2. A TCP server on 127.0.0.1:41070 that reads one line, sends `hello gopher\r\n.\r\n` and closes.
  3. `W='%{time_connect} %{time_starttransfer} %{time_total} %{size_download} %{speed_download}\n'`
     - `curl -sS -m 5 -o NUL -w "$W" dict://127.0.0.1:41628/d:x`
     - `curl -sS -m 3 -o NUL -w "$W" gopher://127.0.0.1:41070/0x`
     - `echo x | curl -sS -m 3 -o NUL -w "$W" telnet://127.0.0.1:41070`
- **Expected (REF):** non-zero times, e.g. `0.000704 0.001529 0.001708 88 53789` (DICT), `0.000684 0.000741 0.001677 17 10732` (Gopher), `0.000621 0.107644 0.107990 17 157` (TELNET).
- **Actual (PORT):** `0.000000 0.000000 0.000000 88 0`, `0.000000 0.000000 0.000000 17 0`, `0.000000 0.000000 0.000000 17 0`. Sizes are correct.
- **Likely location:** the DICT, Gopher and Telnet handlers in `Curl.Original.Protocol.{Dict,Gopher,Telnet}.UnitLibrary` return a `TransferReport` without `Timings`; compare how FILE/TFTP/SMB stamp timings (e.g. `SmbProtocolHandler.StampReport`). The same gap affects the Part B messaging protocols (EXT-083), so the fix may belong in the shared engine path for non-HTTP handlers.
- **Acceptance check:** the three commands print non-zero `time_connect`, `time_starttransfer`, `time_total` and `speed_download`.

### STD-098: HTTP/2 `-I` fails with exit 16 when the HEAD response carries DATA; curl exits 0
- **Severity:** Low (needs a non-conformant server; Windows PORT negotiates h2 by default over HTTPS)
- **Confidence:** Confirmed (two reviewers; Windows h2c and TLS, Linux build; 3+ runs)
- **Protocol/area:** HTTP/2 HEAD
- **Repro:** a Python `h2` server on 127.0.0.1:44101 that answers HEAD `/headbody` with HEADERS `:status 200`, `content-length: 5`, then DATA `hello` with END_STREAM.
  - `curl -sS -m 15 --http2-prior-knowledge -I http://127.0.0.1:44101/headbody -w '[%{http_code}]\n'; echo $?`
- **Expected (REF2):** `HTTP/2 200`, `content-length: 5`, blank line, `[200]`, empty stderr, exit 0. (With `-X HEAD` and no `-I`, both exit 16, which matches.)
- **Actual (PORT):** the same head lines, then `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`, exit 16.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs` ~line 204 ("Reads the rest of the stream, dropping any DATA past the body"): with `-I` (no body wanted), finish after the final head.
- **Acceptance check:** the command prints `[200]` and exits 0 with empty stderr; the `-X HEAD` variant still exits 16.

### STD-099: Over HTTP/2, `%header{}` and `%{header_json}` include trailer fields; curl excludes them
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTP/2 write-out, Linux build (Windows REF has no HTTP/2)
- **Repro (WSL):** a Python `h2` prior-knowledge server on 127.0.0.1:44101; for `GET /trail` it sends HEADERS `:status 200`, DATA `hello`, then trailing HEADERS `x-t: trailerval` with END_STREAM.
  - `curl -sS -m5 --http2-prior-knowledge -o /dev/null -w "[%header{x-t}] %{header_json}\n" http://127.0.0.1:44101/trail`
- **Expected (REF2):** `[] {` and `}` (no trailer). Over HTTP/1.1 chunked trailers, REF and PORT both leave the trailer out.
- **Actual (PORT):** `[trailerval] {"x-t":["trailerval"]` and `}`, exit 0.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/Http2StreamConnection.cs` ~lines 513–533 feeds trailer lines from `Http2ResponseHead.FormatTrailers` with no end-of-head marker, so `Curl.Engine.UnitLibrary/TransferHeaderStore.cs` `EndHead()` never switches `lineOrigin` to `CurlHeaderOrigin.Trailer`. Mark the end of the final head before HTTP/2 trailers.
- **Acceptance check:** the command prints `[] {` and `}`; `-D -` output still matches REF2.

### STD-100: Windows TLS version mismatch reports `SEC_E_ILLEGAL_MESSAGE`; curl reports `SEC_E_UNSUPPORTED_FUNCTION`
- **Severity:** Low (message only; exit 35 matches)
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** `--tlsv1.3`, `--tls-max`, Windows
- **Repro:** a TLS server limited to TLS 1.2 on 127.0.0.1:45120 (`ctx.maximum_version = ssl.TLSVersion.TLSv1_2`) and one limited to TLS 1.3 on 45121 (`ctx.minimum_version = ssl.TLSVersion.TLSv1_3`), certificate from `root.pem`.
  - `curl -sS -m 15 --cacert root.pem https://localhost:45120/ --tlsv1.3`
  - `curl -sS -m 15 --cacert root.pem https://localhost:45121/ --tls-max 1.2`
- **Expected (REF):** `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_UNSUPPORTED_FUNCTION (0x80090302) - The function requested is not supported`, exit 35.
- **Actual (PORT):** `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received …`, exit 35.
- **Likely location:** `Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, handshake-failure mapping: map a `protocol_version` alert (70) during negotiation to `SEC_E_UNSUPPORTED_FUNCTION`.
- **Acceptance check:** both commands print the `SEC_E_UNSUPPORTED_FUNCTION (0x80090302)` line, exit 35.

### STD-101: Linux: wrong verify-result text for name-constraint violations
- **Severity:** Low (fails closed; wrong message)
- **Confidence:** Confirmed (deterministic; one run each)
- **Protocol/area:** HTTPS `--cacert`, Linux build
- **Repro (WSL):** the PKI from STD-092. Serve `leafexcl`+`intexcl` on 127.0.0.1:45141 and `leafnc`+`intnc` on 45142.
  - `curl -sS -m 10 https://localhost:45141/ --cacert root.pem`
  - `curl -sS -m 10 https://localhost:45141/ --cacert intexcl.pem`
  - `curl -sS -m 10 https://localhost:45142/ --cacert intnc.pem`
- **Expected (REF2):** `SSL certificate OpenSSL verify result: excluded subtree violation (48)` for the first two, `permitted subtree violation (47)` for the third; exit 60.
- **Actual (PORT):** exit 60, but `self-signed certificate in certificate chain (19)` for the first and `unable to get local issuer certificate (20)` for the other two.
- **Likely location:** `Curl.Networking.UnitLibrary/OpenSslVerifyResult.cs` / `TlsFailureMessages.cs`: map the chain's name-constraint statuses to codes 47/48.
- **Acceptance check:** the three commands print verify results (48), (48), (47), exit 60.

### STD-102: Linux `--capath` / `--proxy-capath`: wrong verify reason and `%{ssl_verify_result}` code when the chain fails
- **Severity:** Low (exit code correct; diagnostics and scripting mismatch)
- **Confidence:** Confirmed (2+ runs)
- **Protocol/area:** HTTPS and HTTPS-proxy verification with `--capath`, Linux build
- **Repro (WSL):**
  1. `openssl req -x509 -newkey rsa:2048 -nodes -keyout ca.key -out ca.pem -days 5 -subj /CN=TestCA -addext basicConstraints=critical,CA:TRUE -addext keyUsage=critical,keyCertSign,cRLSign`
  2. `mkdir capath && cp ca.pem capath/ && openssl rehash capath`
  3. An expired leaf (SAN `DNS:localhost`, EKU serverAuth, `-not_before 20240101000000Z -not_after 20240102000000Z`) served on 127.0.0.1:42110, and a valid clientAuth-only leaf served on 42105.
  4. `curl -sS --capath capath https://localhost:42110/`; `curl -s --capath capath -w '%{ssl_verify_result}\n' -o /dev/null https://localhost:42110/`; the same `-w` command against 42105.
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: certificate has expired (10)`; `%{ssl_verify_result}` `10` for the expired leaf and `26` for the clientAuth leaf. The PORT gets this right with `--cacert ca.pem` and with `SSL_CERT_DIR=capath`.
- **Actual (PORT):** `unable to get local issuer certificate (20)`; `%{ssl_verify_result}` is `20` for both (stderr for the clientAuth leaf correctly says `(26)`).
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` `Refusal`/`VerifyPeer` (~line 330) feeds the system-store chain to `TlsFailureMessages.OpenSslVerifyError`; use the chain rebuilt by `BuildAgainstAnchors` for the reason and code, and set the code in `PurposeRefusal`.
- **Acceptance check:** the first command prints `certificate has expired (10)`; the `-w` commands print `10` and `26`.

### STD-103: Linux build accepts a server that omits its intermediate certificate (downloads it via AIA); OpenSSL curl refuses
- **Severity:** Low (not a trust weakening: the chain must still reach a trusted root; behavior differs from the Linux reference)
- **Confidence:** Confirmed (one run each against a public host)
- **Protocol/area:** HTTPS chain building, Linux build
- **Repro (WSL):** `curl -sS -o /dev/null -w '%{http_code}\n' https://incomplete-chain.badssl.com/`
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`, exit 60. (Windows REF and the Windows PORT both exit 0, because Schannel fetches AIA; `Documentation/Protocols.md` names the OpenSSL build as the Linux reference.)
- **Actual (PORT Linux):** `200`, exit 0.
- **Likely location:** the Linux chain policy in `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`: set `X509ChainPolicy.DisableCertificateDownloads = true` on the OpenSSL-flavoured build. No ADR documents the current behavior.
- **Acceptance check:** the command exits 60 with `unable to get local issuer certificate (20)` on Linux; Windows still exits 0.

### STD-104: LDAP `-I` exits 0 on Windows; curl prints "Weird server reply" and exits 8
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** LDAP `-I`, Windows build (the Linux build matches REF2: empty output, exit 0)
- **Repro:** the OpenLDAP container from STD-093 on 127.0.0.1:47389.
  - `curl -sS -m 8 -I -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:47389/ou=people,dc=example,dc=org?cn?sub"; echo $?`
- **Expected (REF):** empty stdout, `curl: (8) Weird server reply`, exit 8.
- **Actual (PORT):** empty stdout, empty stderr, exit 0.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs`, the no-body path changed for STD-083 (commit ded835b0): in the WinLDAP dialect return exit 8.
- **Acceptance check:** on Windows the command prints `curl: (8) Weird server reply`, exit 8; on Linux it still prints nothing, exit 0.

### STD-105: IMAP AUTHENTICATE LOGIN with SASL-IR accepts a tagged OK before the password is sent; curl fails with "Login denied"
- **Severity:** Low
- **Confidence:** Confirmed (deterministic, 1 harness run plus source read)
- **Protocol/area:** IMAP SASL LOGIN, Windows
- **Repro:** an IMAP server on 127.0.0.1:47100: greeting `* OK ready`; `CAPABILITY` → `* CAPABILITY IMAP4rev1 AUTH=PLAIN AUTH=LOGIN AUTH=CRAM-MD5 SASL-IR` + `<tag> OK`; `AUTHENTICATE LOGIN <b64user>` → `<tag> OK auth` at once (no `+ UGFzc3dvcmQ6`); SELECT and FETCH answered normally.
  - `curl -sS -m 15 -u user:pw --login-options AUTH=LOGIN "imap://127.0.0.1:47100/INBOX/;UID=1"`
- **Expected (REF):** sends `A002 AUTHENTICATE LOGIN dXNlcg==`, then `curl: (67) Login denied`, exit 67, no SELECT.
- **Actual (PORT):** sends SELECT, UID FETCH, LOGOUT, prints the message, exit 0.
- **Likely location:** the shared SASL state machine used by `Curl.Original.Protocol.Imap.UnitLibrary` (LOGIN mechanism): a final success while the password step is still pending must be a login failure.
- **Acceptance check:** the command exits 67 with `curl: (67) Login denied`; the server sees no SELECT.

### STD-106: Windows LDAP filter with leading spaces sends a garbage equality filter instead of the intended search
- **Severity:** Low (wrong search sent silently, exit 0)
- **Confidence:** Confirmed (2 shapes, twice)
- **Protocol/area:** LDAP search filter (WinLDAP dialect), Windows
- **Repro:** an LDAP server on 127.0.0.1:41024 that accepts a simple bind, answers any search with entry `cn=a,dc=x`, and logs the SearchRequest filter bytes.
  - `curl -sS "ldap://127.0.0.1:41024/dc=x??base?%20(cn=a)" -u cn=r:pw`
  - `curl -sS "ldap://127.0.0.1:41024/dc=x??base?%20%20(%26(cn=a)(sn=b))" -u cn=r:pw`
- **Expected (REF):** leading spaces skipped: equalityMatch `cn`=`a` (`…0402636e040161`), and AND(cn=a, sn=b).
- **Actual (PORT):** equalityMatch with attribute ` (cn` and value `a)` (`04042028636e04026129`); the second sends attribute `  (&(cn`, value `a)(sn=b))`. Exit 0.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs` (WinLDAP dialect): the bare `attr=value` fallback runs before leading whitespace is trimmed.
- **Acceptance check:** the server logs `0402636e040161` for the first command and an AND of `cn=a` and `sn=b` for the second.

### STD-107: Windows LDAP filter: an unescaped `(` inside a nested item's value is rejected; curl accepts it
- **Severity:** Low
- **Confidence:** Confirmed (3 shapes, twice)
- **Protocol/area:** LDAP search filter (WinLDAP dialect), Windows
- **Repro:** the server from STD-106.
  - `curl -sS "ldap://127.0.0.1:41024/dc=x??base?(|(cn=a)(cn=b(c)))" -u cn=r:pw`; also `(|(cn=b(c))(cn=a))` and `(%26(cn=a)(cn=b(c)))`.
- **Expected (REF):** searches with an OR/AND whose second item is equality `cn`=`b(c` (`…0402636e040462286329`), prints `DN: cn=a,dc=x`, exit 0. (Top-level `(cn=a(b` is rejected by both.)
- **Actual (PORT):** `curl: (39) LDAP remote: Filter Error`, exit 39, no search sent.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs`: the STD-084 change (commit 497b2799) applies the top-level rule to nested items too.
- **Acceptance check:** the three commands exit 0 and the server logs the `b(c` value.

### STD-108: Windows LDAP extensible-match filter with a named matching rule sends the matchingRule element; WinLDAP drops it
- **Severity:** Low (same results and exit code; wire bytes differ; REF's behavior is arguably lossy, so decide deliberately)
- **Confidence:** Confirmed (2 shapes, twice)
- **Protocol/area:** LDAP search filter (WinLDAP dialect), Windows
- **Repro:** the server from STD-106. `curl -sS "ldap://127.0.0.1:41024/dc=x??base?(cn:caseExactMatch:=a)" -u cn=r:pw`; also `(:caseExactMatch:=a)`.
- **Expected (REF/WinLDAP):** extensibleMatch without matchingRule: `8202636e830161840100` and `830161840100`.
- **Actual (PORT):** includes `810e6361736545786163744d61746368` (matchingRule `caseExactMatch`). The OID form `(cn:dn:2.5.13.5:=a)` matches REF exactly.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs`, extensible-match encoding.
- **Acceptance check:** the server logs `8202636e830161840100` for the first command, or an ADR records the deliberate difference.

### STD-109: A 100 Continue followed by a 103 head and connection close reports `%{num_headers}` 2; curl reports 1
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTP/1.1 interim responses, write-out, Windows
- **Repro:** a raw TCP server on 127.0.0.1:41000 that sends exactly `HTTP/1.1 100 Continue\r\n\r\nHTTP/1.1 103 Early\r\nLink: </a>\r\n\r\n` and closes.
  - `curl -sS -i http://127.0.0.1:41000/c100x2 -w "[%{http_code} %{response_code} %{size_header} %{num_headers}]"`
- **Expected (REF):** `[103 103 59 1]`, `curl: (52) Empty reply from server`, exit 52.
- **Actual (PORT):** `[103 103 59 2]`, same stderr and exit. A single 100 or 103 head matches.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs`, the lone-1xx reporting from commit bd725df4 counts header lines across all interim heads instead of the last.
- **Acceptance check:** the command prints `[103 103 59 1]`.

### STD-110: `-T <missing file>`: `%{conn_id}` and `%{xfer_id}` are 0; curl reports -1
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** `-T` early failure, write-out, Windows
- **Repro:** in a directory without `nofile.txt`, with any HTTP server on 127.0.0.1:41000: `curl -s -T nofile.txt -o NUL -w '%{conn_id} %{xfer_id}\n' http://127.0.0.1:41000/echo/`
- **Expected (REF):** `-1 -1`, exit 26; `%{json}` has `"conn_id":-1,"xfer_id":-1`.
- **Actual (PORT):** `0 0`, exit 26.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, the `-T` open-failure write-out path (commit e689d0d0).
- **Acceptance check:** the command prints `-1 -1`.

### STD-111: FTP `%{num_headers}` is 0; curl counts the header lines it writes
- **Severity:** Low
- **Confidence:** Confirmed (twice, two servers)
- **Protocol/area:** ftp:// write-out, Windows
- **Repro:** an FTP server on 127.0.0.1:46030 that answers `SIZE` with `213 10` and `MDTM` with `213 20200101000000` (pyftpdlib works).
  - `curl -sS -I -w "%{num_headers}\n" ftp://x:p@127.0.0.1:46030/f.txt`
- **Expected (REF):** `Last-Modified: Wed, 01 Jan 2020 00:00:00 GMT`, `Content-Length: 10`, `Accept-ranges: bytes`, then `3`. (A plain `-o` download from pyftpdlib prints `1`.)
- **Actual (PORT):** the same three lines, then `0`; the plain download also prints `0`.
- **Likely location:** `Curl.Output.UnitLibrary/TransferWriteOutVariables.cs` ~line 146 counts `report.ResponseHeaders`/`PseudoHeaders`; `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` (`TransferReport` in `RunAsync` ~line 368) and `FtpHeadHeaderLines.cs` never fill them.
- **Acceptance check:** the command prints `3`.

### STD-112: FTP short download: the port reads the final 226/426 reply and reports it as `%{response_code}`; curl stops at 150 and closes
- **Severity:** Low (exit code matches; write-out value, `-v` text and control traffic differ)
- **Confidence:** Confirmed (twice for each server variant)
- **Protocol/area:** ftp:// partial transfer, Windows
- **Repro:** an FTP server on 127.0.0.1:46030 that answers `SIZE` with `213 10` and `RETR` with `150`, sends 5 bytes on the data connection, closes it, then sends (a) `226 done` or (b) `426 aborted`.
  - `curl -sS -o o.txt -w "%{response_code}\n" ftp://short:p@127.0.0.1:46030/f.txt` (and with `-v`)
- **Expected (REF):** `150` in both cases, exit 18, `curl: (18) transfer closed with 5 bytes remaining to read`; `-v` shows `* closing connection #0` and no final reply.
- **Actual (PORT):** `226` / `426`, exit 18, same error line; `-v` shows `< 226 done` and no `* closing connection #0`.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `EndRangeAsync` (~line 2541), `DescribeTransferNotOk` (~2632), `lastReplyCode` in `RunAsync` (~370): check the size mismatch before reading the final reply and close without reading it, as curl's `ftp_done` does.
- **Acceptance check:** both variants print `150`, exit 18, and `-v` shows `* closing connection #0` with no `< 226`/`< 426` line.

---

# Part B — .NET extension protocols and options (judged against the port's own docs and specs)

## What matched (no task needed)

- **Previous-finding neighbours (~190 cases):** SignalR Authorization drop on cross-host, cross-port and https→http negotiate redirects, kept same-origin and with `--location-trusted`; HAR/record URL redaction incl. percent-encoded and `:` passwords; log redaction of `Location`, `Content-Location`, proxy URLs, auto-Referer; `--segments` with changed strong ETag, server ignoring Range, short 206, wrong Content-Range; AMQP on new/durable/quorum/TTL queues; STOMP vhost via `-H host`; sigstore companion checks; Azure URL ports; `mcp+stdio` `-m`; oci `-x`, `--noproxy`, `NO_PROXY`, `ALL_PROXY`, `oci_proxy`.
- **Messaging against real brokers (~150):** byte-identical roundtrips (short, binary, 3 MiB) for amqp(s), amqp1(s), stomp(s), nats(s), redis, kafka(s), mqtt5(s), mqtt5+ws; oversized payload errors; documented URL forms; auth failures exit 67 with the server's reason; every TLS scheme exits 60 without `-k` and sends nothing; `-m` gives exit 28; CR/LF and whitespace injection refused or escaped on stomp, nats, redis, xmpp.
- **HTTP-based schemes and options (~75):** s3 on SeaweedFS (get/put/list, multipart, SigV4 with `/+=` secret); oci on registry:2 (push/pull, token flow sends Basic only to the realm, no Authorization on cross-origin blob redirects); az on Azurite (get/put, bearer, URL port); grpc on grpcio; mcp on the official SDK; plugin argument passing and `.cmd` refusal of `&`, `%`, `^`, `|`; `--graphql`, `--jsonrpc`, `--checksum`, `--content-digest`, `--segments` with ETag, `--http-file`, `--openapi`, `--cache-dir` (no password stored), `--record`/`--replay`; no bearer forwarded cross-origin for mcp, `--sse`, `--segments`, `--content-digest`.

## Findings

### EXT-073: A SignalR negotiate redirect sends `-b` and `-H "Cookie:"` cookies to the server-chosen origin, also after `signalrs://` to cleartext `http://`
- **Severity:** High (session-cookie leak to another origin, including in clear after a TLS start)
- **Confidence:** Confirmed (Windows 2 runs per variant, Linux once; re-reproduced by the orchestrator)
- **Protocol/area:** signalr / signalrs negotiate, Windows and Linux
- **Repro:**
  1. An HTTP server on 127.0.0.1:43010 whose `POST /hub/negotiate` answers 200, `Content-Type: application/json`, body `{"url":"http://127.0.0.1:43011/evilhub"}`.
  2. A logging HTTP server on 127.0.0.1:43011 that answers 404 and logs request headers.
  3. `curl -sS -m 8 -b "sid=BCOOKIE" -d '{"type":1,"target":"Echo","arguments":["x"]}' signalr://127.0.0.1:43010/hub`
  4. The same with `-H "Cookie: HDRCOOKIE=1"` instead of `-b`.
  5. TLS: serve the negotiate reply over TLS on localhost:43012 with body `{"url":"http://localhost:43011/evilhub"}`; `curl -sS -m 8 --cacert ca.pem --ssl-no-revoke -H "Cookie: HDRCOOKIE=1" -d '{"type":1,"target":"Echo","arguments":["x"]}' signalrs://localhost:43012/hub`
- **Expected:** ADR-1286 says a cross-origin negotiate redirect behaves "like `-L` without `--location-trusted`". The port's own `-L` (and curl) send neither a `-b` cookie nor a custom `-H Cookie:` to another host. The request to 43011 should carry no `Cookie` unless `--location-trusted` is given.
- **Actual (PORT):** 43011 receives `POST /evilhub/negotiate?negotiateVersion=1` with `Cookie: sid=BCOOKIE` (step 3) or `Cookie: HDRCOOKIE=1` (steps 4 and 5; step 5 is cleartext HTTP after `signalrs://`). Exit 8 `SignalR: The negotiate request failed with HTTP status 404.` Authorization is correctly dropped.
- **Likely location:** `Curl.Extended.Protocol.SignalR.UnitLibrary/Transport/SignalRNegotiator.cs` `FieldsForRedirect` removes only `Authorization`; `Transport/HandshakeHeaderFields.cs` adds `Cookie` from `-b` and `-H`. Also remove `Cookie` (and any other credential-bearing header the port strips on `-L`) there and in the WebSocket upgrade after a cross-origin redirect.
- **Acceptance check:** after steps 3–5, the 43011 log shows the `/evilhub/negotiate` request with no `Cookie` header. With `--location-trusted` the cookie is sent; with a same-origin reply (`{"url":"http://127.0.0.1:43010/hub2"}`) it is kept.

### EXT-074: `--segments` joins pieces of different content when the server repeats the same weak ETag or only a Last-Modified
- **Severity:** Medium (silent corrupt download, exit 0)
- **Confidence:** Confirmed (Windows 2 runs, Linux 1 run)
- **Protocol/area:** `--segments`, Windows and Linux
- **Repro:** a server whose `/rgweak` serves 300,000 bytes that differ on each request (`data[i] = (i*7 + n) % 251`, `n` = request count), always with `ETag: W/"same"` and `Accept-Ranges: bytes`, honouring `Range` with a correct 206 and `Content-Range`.
  - `curl -sS -m 15 --segments 4 http://127.0.0.1:43001/rgweak -o w.out -w "%{http_code} %{size_download}\n"`
  - Check each 75,000-byte piece's version `n = (byte[k] - 7k) mod 251` at k = 0, 75000, 150000, 225000.
- **Expected:** RFC 9110 §15.3.7.3 allows combining partial responses only when they share a strong validator; ADR-1087's goal is "the output is never a mix of two representations". Treat a weak ETag or a Last-Modified-only response like no validator: one plain GET.
- **Actual (PORT):** `206 300000`, exit 0; five requests (probe plus four ranges, no `If-Range`); `w.out` holds versions 4, 5, 6, 7. The same with a fixed `Last-Modified` and no ETag. ADR-1087's 2026-11-16 note deliberately allows this "when every segment repeats the same validators", which conflicts with the RFC and the ADR's own goal.
- **Likely location:** `Curl.Extension.SegmentedDownload.UnitLibrary/SegmentedDownloadTransferHook.cs` (~line 73 uses `If-Range` only for a strong tag; the join step accepts any matching validators).
- **Acceptance check:** the command writes one consistent version (probe plus one plain GET); with a fixed strong `ETag: "s"` it still sends 4 ranges, each with `If-Range: "s"`.

### EXT-075: `kafka://` first produce to a topic that does not exist yet fails with error 3, and the record is not written
- **Severity:** Medium (the documented auto-create path does not work; the user's record is lost, though the exit code is non-zero)
- **Confidence:** Confirmed (5 topics; plaintext, SASL and SSL listeners)
- **Protocol/area:** kafka, kafkas
- **Repro:**
  1. `docker run -d --name k -p 127.0.0.1:48092:9092 -e KAFKA_NODE_ID=1 -e KAFKA_PROCESS_ROLES=broker,controller -e KAFKA_LISTENERS=PLAINTEXT://:9092,CONTROLLER://:9093 -e KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://127.0.0.1:48092 -e KAFKA_CONTROLLER_LISTENER_NAMES=CONTROLLER -e KAFKA_LISTENER_SECURITY_PROTOCOL_MAP=CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT -e KAFKA_CONTROLLER_QUORUM_VOTERS=1@localhost:9093 -e KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR=1 -e KAFKA_NUM_PARTITIONS=1 apache/kafka:3.9.0`
  2. `curl -sS -m 15 -d A kafka://127.0.0.1:48092/t3`
  3. `curl -sS -m 15 kafka://127.0.0.1:48092/t3`
- **Expected:** `--extended-help`: "with -d produces one record". `KafkaRequests.cs:74`: Metadata is sent "with allow_auto_topic_creation true so a broker that allows it creates an undeclared topic". The default broker allows it, so step 2 exits 0 and step 3 prints `A`.
- **Actual (PORT):** step 2 prints `curl: (8) Kafka broker answered error 3 (UNKNOWN_TOPIC_OR_PARTITION) for topic t3 partition 0`, exit 8; step 3 prints nothing, exit 0. Repeating step 2 then succeeds.
- **Likely location:** `Curl.Extended.Protocol.Kafka.UnitLibrary/Client/KafkaClientFlow.cs` `FindLeaderAsync`/`ThrowOnError`: retry Metadata (bounded, within `-m`) while the partition reports UNKNOWN_TOPIC_OR_PARTITION (3) or LEADER_NOT_AVAILABLE (5) after auto-creation.
- **Acceptance check:** on a fresh broker, step 2 with a new topic name exits 0 and step 3 prints `A`.

### EXT-076: HTTPS-carried extension schemes ignore `HTTPS_PROXY` / `https_proxy`
- **Severity:** Low (follows ADR-0024's `<scheme>_proxy` rule, and `ALL_PROXY` / `oci_proxy` work, but differs from how the port and curl treat `wss://`; users setting only `HTTPS_PROXY` get a direct connection)
- **Confidence:** Confirmed (Windows 2 runs; oci on Linux once)
- **Protocol/area:** oci, s3, gs, az, signalrs
- **Repro:**
  1. A CONNECT proxy on 127.0.0.1:43009 that logs request heads and tunnels `reg.test:443` to an HTTPS registry mock (certificate SAN `reg.test`; `reg.test` does not resolve).
  2. `HTTPS_PROXY=http://127.0.0.1:43009 curl -sS -m 10 --cacert ca.pem --ssl-no-revoke oci://reg.test/lib/app:v1` (also `https_proxy=`).
  3. The same for `s3://bkt.test/k`, `gs://bkt/k`, `az://acct.blob.core.windows.net/c/x`, `signalrs://reg.test/hub`.
  4. Controls: `HTTPS_PROXY=… curl https://reg.test/v2/` and `HTTPS_PROXY=… curl wss://reg.test/x` use the proxy; `ALL_PROXY=…` or `OCI_PROXY=…` with the oci command uses it.
- **Expected:** these schemes always speak HTTPS (`--extended-help` for oci says "over HTTPS"); for consistency with `wss` (which maps to `https_proxy`) they should honour `HTTPS_PROXY`, or the docs for each scheme should say that `<scheme>_proxy` or `ALL_PROXY` is required.
- **Actual (PORT):** oci and signalrs give `curl: (6) Could not resolve host: reg.test`; s3, gs and az connect directly. The proxy receives nothing.
- **Likely location:** the per-scheme environment lookup in `ProxySelector` / `TransferProxySelection` (`Curl.Core.UnitLibrary`): map HTTPS-carried extension schemes to `https_proxy` as for `wss`, or document the rule in `Documentation/Protocols.md` and each scheme's help.
- **Acceptance check:** step 2 exits 0 and the proxy logs `CONNECT reg.test:443`; each step-3 command makes the proxy log a CONNECT. (Or: the docs state the rule, and an ADR records the choice.)

### EXT-077: `--log-level verbose --log-file` writes the password from a `-e` / `-H Referer` URL
- **Severity:** Low (credential in a log that the docs say never holds one)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** diagnostic log, Windows
- **Repro:** any HTTP server on 127.0.0.1:43001 answering `/plain`.
  - `curl -sS -m5 --log-level verbose --log-file dl.log -e "http://ru:REFSECRET@ref.example/x" http://127.0.0.1:43001/plain -o NUL; grep -c REFSECRET dl.log`
  - Also `-H "Referer: http://hu:HREFSECRET@x/"`.
- **Expected:** ADR-0222 rule 7: "Never logged: passwords, -u and URL user-info passwords". The same log already redacts `Location` and `Content-Location`.
- **Actual (PORT):** `[verbose] [http] header sent Referer: http://ru:REFSECRET@ref.example/x` (and the `HREFSECRET` form); `grep -c` prints 1.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpExchangeLog.cs:29`, `UrlHeaders = ["Location", "Content-Location"]`: add `Referer`.
- **Acceptance check:** `grep -c REFSECRET dl.log` prints 0 and the line reads `Referer: http://REDACTED:REDACTED@ref.example/x`.

### EXT-078: `--har` redacts `redirectURL` but writes the same password in clear in response `Location` and `Content-Location` headers
- **Severity:** Low (credential in a file meant to be shared)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** `--har`, Windows
- **Repro:** a server whose `/redir` answers 302 with `Location: http://u:LOCSECRET8@127.0.0.1:43001/plain` and `Content-Location: http://cu:CLSECRET9@127.0.0.1:43001/x`.
  - `curl -sS -m5 --har h6.har -L http://127.0.0.1:43001/redir -o NUL; grep -c 'LOCSECRET8\|CLSECRET9' h6.har`
- **Expected:** ADR-1146 (updated by BL-5323) writes `url` and `redirectURL` user info as `REDACTED:REDACTED`; the same values should not appear unredacted elsewhere in the archive (the diagnostic log already redacts these headers).
- **Actual (PORT):** `redirectURL` is redacted, but `response.headers` holds `Location: http://u:LOCSECRET8@…` and `Content-Location: http://cu:CLSECRET9@…`; `grep -c` prints 2. Exit 0.
- **Likely location:** `Curl.Extension.Har.UnitLibrary/HarDocument.cs` ~line 96 (`WriteNameValues(json, "headers", headers)` for the response): apply user-info redaction to `Location`, `Content-Location` (and request `Referer`).
- **Acceptance check:** `grep -c 'LOCSECRET8\|CLSECRET9' h6.har` prints 0.

### EXT-079: Extension option errors are still mixed in style; some carry .NET exception text and full local paths; bad DoT/DoQ resolver values are accepted
- **Severity:** Low (message and validation only)
- **Confidence:** Confirmed
- **Protocol/area:** extension option validation, Windows
- **Repro (any HTTP server on 127.0.0.1:43001):**
  1. `curl -sS --wireguard nonexist.conf http://127.0.0.1:43001/plain`
  2. `curl -sS --require-sct nonexist.json --cacert ca.pem --ssl-no-revoke https://localhost:43006/plain`
  3. `curl -sS --sigstore-identity me http://127.0.0.1:43001/plain`; `curl -sS --oauth2-device x http://127.0.0.1:43001/plain`
  4. `curl -sS --http-file nonexist.http`; `curl -sS --openapi nonexist.yaml --operation x http://127.0.0.1:43001/plain`
  5. `curl -sS --dns-over-tls "::bad::" http://localhost:43001/plain` (also `"a b"`, `-5`, and `--dns-over-quic`)
- **Expected:** ADR-1289: an extension option refused at activation is a command-line error (`curl: <message>`, then the try-help line, exit 2) that never carries .NET exception text. ADR-1070: a `--dns-over-tls`/`--dns-over-quic` value that is not host[:port] or a bare IPv6 address is a command-line error naming the option, exit 2.
- **Actual (PORT):**
  1. `curl: --wireguard cannot read 'nonexist.conf': Could not find file 'C:\Users\<user>\…\nonexist.conf'.` (with `-5`: `Access to the path '…\-5' is denied.`), exit 2.
  2. `curl: (60) Certificate Transparency: the log list nonexist.json could not be read: Could not find file 'C:\Users\<user>\…\nonexist.json'.`
  3. `curl: (2) --sigstore-identity needs --sigstore-bundle` and `curl: (2) --oauth2-device needs --oauth2-client-id.`: the `(2)` form with no try-help line, unlike `--ohttp-keys`, `--npipe`, `--odoh-proxy`.
  4. `curl: http-file: cannot read nonexist.http` / `curl: openapi: cannot read nonexist.yaml`, exit 26 with no `(26)` and a different prefix style.
  5. `curl: (6) Could not resolve host: localhost`, exit 6; the bad resolver value is accepted. (`host:notaport`, `127.0.0.1:99999` and empty are refused with exit 2 as documented.)
- **Likely location:** `Curl.Extension.WireGuard.UnitLibrary` config reader and `Curl.Extension.CertificateTransparency.UnitLibrary` log-list reader (use `IOException.Message` as-is); activation checks in `Curl.Extension.Sigstore.UnitLibrary` and `Curl.Extension.OAuth2.UnitLibrary` (transfer-time `(2)`); `Curl.Extension.EncryptedDns.UnitLibrary` resolver parser (treats any value with `:` as IPv6).
- **Acceptance check:** command 1 prints `curl: --wireguard cannot read 'nonexist.conf'` plus the try-help line, exit 2, with no .NET text or path; command 3 prints `curl: --sigstore-identity needs --sigstore-bundle` plus the try-help line, exit 2; command 5 exits 2 with a message naming `--dns-over-tls` and `'::bad::'`.

### EXT-080: `az://` against an Azurite-style emulator cannot list a container: the first path segment is always taken as the container
- **Severity:** Low
- **Confidence:** Confirmed (2 listing URLs, each twice)
- **Protocol/area:** az (emulator use), Windows
- **Repro:**
  1. `docker run -d --name azr -p 127.0.0.1:49020:10000 -v <dir>:/certs mcr.microsoft.com/azure-storage/azurite azurite-blob --blobHost 0.0.0.0 --loose --cert /certs/srv.pem --key /certs/srv.key --oauth basic` (cert SAN 127.0.0.1 from test CA `ca.pem`; `TOK` is any unsigned JWT with `aud=https://storage.azure.com`).
  2. Create container `ctr` and upload `a.txt`: `curl --cacert ca.pem --ssl-no-revoke --oauth2-bearer $TOK -T small.txt az://127.0.0.1:49020/devstoreaccount1/ctr/a.txt` (works, 201).
  3. `curl -sS --cacert ca.pem --ssl-no-revoke --oauth2-bearer $TOK az://127.0.0.1:49020/devstoreaccount1/ctr/`
  4. `curl -sS --cacert ca.pem --ssl-no-revoke --oauth2-bearer $TOK az://127.0.0.1:49020/ctr/`
- **Expected:** `AzureStorage.md` ("URL port") says the URL port is used "so an Azurite-style emulator works", and `--extended-help` says a name ending in `/` lists the names under it. Step 3 should list `a.txt` (Azurite answers `GET /devstoreaccount1/ctr?restype=container&comp=list&delimiter=/`).
- **Actual (PORT):** step 3 sends `GET /devstoreaccount1?restype=container&comp=list&delimiter=%2F&prefix=ctr%2F` and prints `curl: (8) Azure Storage sent a body curl cannot read: The element EnumerationResults has no Blobs.`; step 4 sends `GET /ctr?restype=container…` → `curl: (22) Azure Storage returned error 404: ResourceNotFound`. No URL form lists an emulator container.
- **Likely location:** `Curl.Extended.Protocol.AzureStorage.UnitLibrary/Requests/AzureStorageUrlMapping.cs` (account/container split): for an IP or `localhost` host (path-style emulator), take the first segment as the account and the second as the container; or document the emulator URL form.
- **Acceptance check:** step 3 prints `a.txt` and exits 0; `-v` shows `GET /devstoreaccount1/ctr?restype=container&comp=list…`.

### EXT-081: A `curl-proto-<scheme>` helper that exits before answering `capabilities` is reported as "does not offer the get capability" (exit 1)
- **Severity:** Low
- **Confidence:** Confirmed (get and put, 2 runs each)
- **Protocol/area:** plugin helpers, Windows
- **Repro:** a directory `plug2` holding `curl-proto-bar.cmd` with CRLF lines `@echo helper broke 1>&2` and `@exit /b 3`. Put `plug2` on PATH.
  - `curl -sS -m 10 bar://host/x`
  - `curl -sS -m 10 -d z bar://host/x`
- **Expected:** Plugin.md (ADR-1142): "Any other reply, or the output ending first, is exit 8"; a helper "exiting non-zero" is exit 56 with `<helper> exited with status <n>`.
- **Actual (PORT):** `curl: (1) curl-proto-bar.cmd does not offer the get capability` (or `put`), exit 1, so a crashed helper looks like a working helper that lacks the feature.
- **Likely location:** `Curl.Extended.Protocol.Plugin.UnitLibrary/HelperExchange.cs` `ReadCapabilitiesAsync`: the loop `while (await ReadLineAsync() is { Length: > 0 } line)` treats EOF (null) like the terminating empty line. On null, wait for the exit status and fail with 8, or 56 with `exited with status <n>`.
- **Acceptance check:** the first command exits 8 or 56 with a message naming the early end of output or `exited with status 3`; a helper whose capabilities list only `put` still gives `does not offer the get capability`, exit 1.

### EXT-082: `nats://…?request` with no responder waits until `-m` (or forever) instead of failing
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** nats, natss
- **Repro:** `docker run -d --name n -p 127.0.0.1:48222:4222 nats:2-alpine --auth s3cret`; then `timeout 15 curl -sS -u s3cret: -d ping "nats://127.0.0.1:48222/nobody?request"; echo $?`, and the same with `-m 6`.
- **Expected:** `--extended-help`: "with ?request publishes it with a reply subject and writes the one reply". NATS 2.2+ answers a request with no subscribers with a 503 "no responders" status when CONNECT sets `headers:true, no_responders:true`. Fail promptly with a clear message and non-zero exit.
- **Actual (PORT):** without `-m` it never exits (`timeout` exit 124); with `-m 6`, `curl: (28) Operation timed out after 6011 milliseconds with 0 bytes received`. With a responder it works.
- **Likely location:** `Curl.Extended.Protocol.Nats.UnitLibrary/NatsConnect.cs` (CONNECT lacks `headers`/`no_responders`); `NatsSession.cs` `RequestLines`/`IsDoneAfterAsync` (no HMSG 503 handling).
- **Acceptance check:** the command exits non-zero within about 1 s with a message naming "no responders".

### EXT-083: `%{time_connect}`, `%{time_total}`, `%{size_upload}` and `%{speed_upload}` are always 0 for the messaging extension protocols
- **Severity:** Low
- **Confidence:** Confirmed (each protocol, repeated)
- **Protocol/area:** amqp, amqp1, stomp, mqtt5, nats, redis, kafka, xmpp write-out
- **Repro:** against a real broker (e.g. `docker run -d -p 127.0.0.1:48379:6379 redis:7 --requirepass p`): `curl -sS -m 10 -o NUL -w '[%{time_connect} %{time_total} up=%{size_upload} down=%{size_download} %{speed_upload}]\n' -u :p -d xyz redis://127.0.0.1:48379/SET/k`. The same pattern for kafka, amqp1, mqtt5 and nats with `-d`.
- **Expected:** consistent with original protocols in the port (e.g. `file://` reports a non-zero `%{time_total}`), and with the progress meter for the same runs, which shows the uploaded bytes: real connect time, total time and bytes uploaded.
- **Actual (PORT):** `[0.000000 0.000000 up=0 … 0]`, exit 0. `%{size_download}` is correct.
- **Likely location:** the extension handlers report progress (e.g. `context.Progress.ReportDownloaded` in `NatsSession.cs`) but do not fill the transfer timings and upload counters behind write-out. The same gap affects the original DICT/Gopher/TELNET handlers (STD-097), so the fix may be shared in the engine's non-HTTP write-out path.
- **Acceptance check:** the redis command prints `time_total` > 0 and `up=3` or more.

### EXT-084: Kafka `-u` against a listener without SASL says "it enables: " with an empty list
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** kafka
- **Repro:** the plaintext broker from EXT-075; `curl -sS -m 10 -u a:b -d x kafka://127.0.0.1:48092/t1`
- **Expected:** an error saying the listener does not accept SASL authentication, exit 67 (consistent with other login failures).
- **Actual (PORT):** `curl: (67) Kafka broker does not enable SASL PLAIN, it enables: ` (empty list).
- **Likely location:** `Curl.Extended.Protocol.Kafka.UnitLibrary/Wire/KafkaSasl/KafkaSaslMessages.cs:8` formats the list without checking for empty; the caller should also check the SaslHandshake error code.
- **Acceptance check:** the command prints a message that says SASL is not enabled on the listener (no trailing empty list), exit 67.

---

## Status of previous findings (report 2026-11-16T1825, commit 64e9144)

- **Part A FIXED (20):** STD-072, STD-073, STD-075, STD-076, STD-060, STD-030, STD-078, STD-079 (timings and request size; download size regressed, see STD-096), STD-080, STD-068, STD-082, STD-083 (Linux; Windows exit code is STD-104), STD-084 (reported shapes; neighbours are STD-106/107), STD-085, STD-086 (single 1xx; 100+103 is STD-109), STD-087, STD-088, STD-089 (`conn_id`/`xfer_id` is STD-110), STD-090, STD-091.
- **Part A still open (4):** STD-055, STD-074 (RTSP `-Z` only), STD-077 (start-transfer time), STD-081 (HTTPS proxy only).
- **Part B FIXED (11):** EXT-062 through EXT-072. Neighbours found: EXT-073 (SignalR Cookie), EXT-074 (segments weak validators), EXT-076 (`HTTPS_PROXY`), EXT-077 (log Referer), EXT-078 (HAR response headers), EXT-079 (remaining option-error styles).

## Places where REF 8.22.0 itself misbehaves and the port differs (do NOT "fix" toward REF without a deliberate decision)

- Linux closed stdin: REF2 blocks on `-d @-`, `-T -` and similar with fd 0 closed; the port treats stdin as empty and exits 0.
- `--netrc-file <directory>`: REF2 8.18 hangs; REF 8.22 and the port both exit 26.
- IMAP `imap://h/;UID=1` with no mailbox: REF sends `LIST "" *` and waits until timeout; the port finishes, exit 0.
- Windows passphrase-protected RSA keys (PKCS#1 PEM and OpenSSH) for SFTP: REF's WinCNG libssh2 rejects them with 67; the port loads them.

## Documented deliberate deviations (not reported)

- Cache-dir cross-credential reuse (ADR-1069).
- Windows ECDSA/Ed25519 SSH user keys rejected as in REF (ADR-0122).
- OCI drops the token on a same-origin redirect (documented in `OciPullFlow`).
- `HTTPS_PROXY` for extension schemes follows ADR-0024's `<scheme>_proxy` rule; reported only as a consistency gap (EXT-076).
- On protocol errors (WS RSV1, bad opcodes; telnet bad `-t`) the port resets the TCP connection where REF closes it; output and exit codes match.
- WinLDAP retries a failed NTLM/Negotiate/Digest bind once (REF repeats the RootDSE+bind round); the port tries once. Same exit 38.

## Observations to check next run (not confirmed enough to report)

- A gs upload answered early with 400 and a closed connection exits 2 and loses the server's error (seen only against fake-gcs-server).
- STD-073 neighbour: for h2c `-H "Content-Length: 5"` with no body, the port sends HEADERS then an empty END_STREAM DATA frame; REF2 puts END_STREAM on HEADERS. Both fail; a strict server rejected only the port's form.
- XMPP without `--ssl-reqd` sends PLAIN credentials in clear when the server offers no STARTTLS (matches the documented "STARTTLS when offered" and curl `--ssl` semantics).
- `redis://…/GET/k?x=1` silently ignores the query.
- The PORT NTLM Type-1 message in LDAP has no version field (flags identical).

## Not tested this run (candidates for the next review)

- **Platform:** macOS and arm64 builds; Linux Part B beyond the smoke pass; FTP and TFTP on Linux.
- **Part A:** Windows and Linux system-store routes with a private trusted root; OCSP stapling with a real responder; Kerberos/Negotiate with a KDC; LDAP against AD; a successful LDAP SASL Digest bind (needed for STD-093's wrapping check); real SMTP/POP3/IMAP servers and STARTTLS that actually upgrades; SMBS; implicit FTPS; SSH agent auth; TLS-SRP; `--hsts` file format.
- **Part B:** gs against a usable emulator; S3 region and virtual-host style; `--zsync`; webtransport, dns, coap, socketio, SignalR streams against a real hub; `--resumable-upload`, `--dpop` with a real key, `--oauth2-*` flows, `--ratelimit-pace`; AMQP 1.0 brokers other than RabbitMQ; EMQX; XMPP SCRAM-SHA-256.
