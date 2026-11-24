# Curl Fitness Review — 2026-11-24T0708

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-24 07:08 (local; testing ran 06:45–07:08) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `1e5d59104fcb7089af39602e7f3c69e27375e042` ("Merge pull request #430 from StewartScottRogers/factory/merge-20261122-230604"), 106 commits after the previous review's `bef3629` (31 fix/feat commits) |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `1e5d591`, the reviewed commit). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2, SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP 2.6.10, libssh2). Used for the Linux build, HTTP/2, SMB and the OpenLDAP dialect. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS trust routes, CRL, name constraints, OCSP stapling, HTTPS proxy, HTTP/1.1 sanity, HTTP/2, H2→H1 redirect credentials, LDAP, FTP/FTPS, TFTP, SMB, FILE, mail retests, coaps, and Linux reruns of the Part B Highs. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 3 | 5 | 21 | 29 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 1 | 3 | 7 | 11 |

About 2,370 differential and spec cases were run by 8 parallel reviewers. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all four High findings (STD-181, STD-159, STD-161, EXT-115).

Numbering: new findings continue from the previous report (STD-181 onward, EXT-115 onward), so no ID is reused.
Still-open findings keep their old IDs; each says whether it is unchanged or partly fixed.

### Release readiness verdict

**Not ready for a public release yet — but closer than any previous round.** 23 of the previous 43 findings are fully fixed and 2 more partly, including 7 of the 10 previous blockers and every previous "before drop-in" item.
The pattern of earlier rounds holds: the new Highs sit next to this round's fixes. The directoryName fix missed UniversalString (STD-181), and the EXT-104 fix that now sends `-u` on resumable uploads sends it as cleartext Basic regardless of the chosen auth method (EXT-115). Two Windows CRL/name-constraint Highs from last round (STD-159, STD-161) are unchanged.
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-181 | High | Windows: an excluded directoryName name constraint is bypassed when the leaf's subject attribute is a UniversalString |
| STD-159 | High | Windows: a CRL distribution point limited to some reasons is treated as a complete CRL; curl says "revocation status is unknown" |
| STD-161 | High | Windows: rfc822Name name constraints ignore the emailAddress attribute in the leaf's subject |
| EXT-115 | High | `--resumable-upload` sends `-u user:password` as cleartext `Authorization: Basic` even with `--aws-sigv4`, `--digest`, `--ntlm`, `--negotiate` or `--anyauth` |
| STD-184 | Medium | Linux LDAP: a malformed `--login-options` value makes the port send the password in a cleartext simple bind; curl refuses with exit 49 before connecting |
| EXT-116 | Medium | `--dpop` with `--resumable-upload` sends the DPoP-bound token as a plain `Bearer` with no proof |
| EXT-117 | Medium | az/abfs/abfss treat account names like `0xstore` or `12345678` as emulator hosts and send the bearer token to that bare host name |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-183 | `-Z --parallel-max` with a TELNET `-t` or RTSP `Session:` setup failure crashes with "Index was out of range" (exit 2) and skips valid transfers |
| STD-182 | Linux `--capath`/`SSL_CERT_DIR` holding root and intermediate rejects a valid chain when the server sends only its leaf (regression from this round's `--capath` fix) |
| EXT-118 | socketio emit stops 1 s after any earlier event, so a later reply is silently lost, exit 0 |
| EXT-120 | s3/gs rewrite an all-digit or hex bucket name to a dotted quad, so `-T s3://12345678/k` writes to bucket `0.188.97.78` |

**Previous blockers (report 2026-11-23T0923), status now:**
- FIXED: STD-158 (delta CRLs, direct and proxy), STD-117 (every valid `AUTH=` form and `--anyauth`, ldap and ldaps; neighbour remains: STD-184), EXT-103 (also `-u`, bearer, `-b`, userinfo cross-origin and https→http), EXT-105 (15 IPv4 spellings; neighbour remains: EXT-117), STD-131 (neighbour regression: STD-182), STD-178, EXT-110.
- PARTLY FIXED: STD-160 (UTF8String and case fixed; UniversalString remains as STD-181).
- STILL OPEN: STD-159, STD-161.
- Previous "before drop-in" items: all FIXED — STD-166, STD-170, EXT-104 (neighbours: EXT-115, EXT-116, EXT-119), EXT-106, EXT-107 (neighbour: EXT-118), EXT-112, EXT-113.
- Other previous findings FIXED: STD-074, STD-145, STD-164, STD-165 (neighbour: STD-190), STD-167, STD-171, STD-172, STD-174, STD-175.

**Strengths:**
- Windows TLS (~150 cases): delta CRL variants (revoked, 404, ldap, clean, wrong issuer, wrong key, older number), indirect CRLs, certificateHold, directoryName whitespace/BMP/T61/IA5/multi-valued RDNs, trailing-dot SANs and wildcards, client-certificate-request servers, pinning, `-k`, `--ca-native` all match REF.
- Linux TLS (~190 cases): `~/.dotnet` intermediate store no longer completes chains, proxy and server legs use the right bundles even through a CONNECT tunnel, OCSP stapling (13 cases), dirName normalisation and client-certificate handling match REF2.
- HTTP/CLI (~900 cases): 239 Windows and 27 Linux HTTP/2→HTTP/1.1 redirect-credential cases leak nothing; no data loss in any output option including `-Z` and stalled-server variants; connect-failure write-out variables match for every proxy type; HTTP/2 matches REF2 in 42 cases.
- Mail (~420 cases): an 8-mechanism × `--sasl-ir` × 3-protocol × 6-server-mode SASL matrix matches REF; STARTTLS `--ssl-reqd`, injection and CRLF handling match; uploads byte-identical.
- LDAP (~230 cases): no cleartext password on any valid SASL request on Linux; Windows auth wire-identical to REF; filter PDUs byte-identical on both platforms.
- FTP/FTPS/TFTP/SFTP/SCP/SMB/FILE (~160 cases): the active PROT P fix holds on both platforms; Linux FTP and TFTP (first Linux pass) match REF2 apart from write-out values; known_hosts matches libssh2.
- Part B (~320 cases against RabbitMQ, Mosquitto, NATS, Redis, registry:2, Azurite, fake-gcs-server, aioquic, an openssl DTLS server): the new `.cmd`/`.bat` quoting withstands every cmd.exe metacharacter probe (`& | < > ^ " % !`, `::$DATA`, trailing dot/space, CWD planting); oci push/pull against a real registry works and never forwards tokens on blob redirects; coaps and webtransport (first run) verify certificates and names.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for TLS, HTTP/1.1 sanity, HTTP/2, LDAP, FTP, TFTP, SMB, FILE, mail retests and Part B Highs. macOS and arm64 builds were not tested.
- Mostly local mocks. Real servers: OpenLDAP 2.4 (osixia 1.5.0), OpenSSH (WSL), pyftpdlib, impacket SMB (accepts any password), Mosquitto, RabbitMQ, NATS, Redis, registry:2, Azurite, fake-gcs-server, aioquic.
- Not tested: Kerberos/Active Directory, real mail servers, real HTTPS/Digest/NTLM proxies, SOCKS GSSAPI, HTTP/2 through proxies, private roots in the Windows system store, OCSP on Windows, real AWS/GCS/Azure, Kafka/XMPP/gRPC/DNS real servers this round, coaps from the Windows build.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged since the previous run.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged since the previous run.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

## Part A — Original C curl protocols

### Shared test PKI for the Windows TLS findings (STD-181, STD-159, STD-161, STD-162, STD-163, STD-188, STD-189, STD-190)

Each of these findings names its own certificates, but they share one harness. A `root.pem` self-signed CA signs every other CA: `intA.pem` (plain intermediate), `ncExclDir.pem` (critical nameConstraints `excluded: directoryName O=Evil`, PrintableString), `ncPermDir.pem` (`permitted: directoryName O=Good`), `ncPermEmail.pem` (`permitted: rfc822Name example.com`), `ncExclEmail.pem` (`excluded: rfc822Name other.org`), `ncExclEmailDot.pem` (`excluded: rfc822Name .other.org`), `ncExclDns.pem` (`excluded: dNSName localhost`). A plain HTTP server on `127.0.0.1:21080` serves CRLs. Each leaf has SAN `DNS:localhost, IP:127.0.0.1, IP:::1` unless stated, and is served by its own TLS server (leaf + issuing CA) answering `hello <leaf>`. `--ssl-no-revoke` is used where a leaf has no CDP. The reviewer's generator is `gen.py` and the servers are `servers.py` in the review scratchpad.

### STD-181: Windows: an excluded directoryName name constraint is bypassed when the leaf's subject attribute is a UniversalString

- **Severity:** High · **Confidence:** Confirmed (4 runs; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy name constraints, Windows build, intermediate-only `--cacert` / `--proxy-cacert` anchor. Next to last round's STD-160 fix.
- **Certificates:** CA `ncExclDir.pem` (excluded `O=Evil`, PrintableString). Leaf `xdir_univ`: subject `O=Evil` encoded as **UniversalString (ASN.1 tag 28)**, `CN=localhost`. Leaf `xdir_univ_case`: subject `O="eVIL "` as UniversalString. Leaf `pxdir_univ`: as `xdir_univ` plus a CDP `http://127.0.0.1:21080/b3/ncExclDir.crl` serving a valid, empty CRL.
- **Repro:**
  - `curl -sS https://localhost:<port of xdir_univ>/ --cacert ncExclDir.pem --ssl-no-revoke`
  - `curl -sS https://localhost:<port of xdir_univ_case>/ --cacert ncExclDir.pem --ssl-no-revoke`
  - `curl -sS -x https://localhost:<port of pxdir_univ> --proxy-cacert ncExclDir.pem http://127.0.0.1:21999/x`
- **Expected (REF 8.22.0 Schannel):** `curl: (60) schannel: error 0x00008000`, exit 60, for all three.
- **Actual (.NET):** `hello xdir_univ` / `hello xdir_univ_case` / `hello pxdir_univ`, exit 0. The PrintableString, UTF8String, BMPString, T61String and IA5String forms of `O=Evil` are refused correctly; `--cacert root.pem` is refused correctly (Windows enforces the constraint itself). The reverse case also fails: leaf `dir_good_univ` (UniversalString `O=Good`) under `ncPermDir.pem` is accepted by REF (exit 0) but refused by the port (exit 60, `schannel: error 0x00004000`).
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`: `StringTagValues = [12, 19, 20, 22, 30]` omits UniversalString (28), so `NormalisedValue` falls back to hex and never compares equal. Add tag 28 and decode it as UTF-32BE.
- **Acceptance check:** `curl -sS https://localhost:<port of xdir_univ>/ --cacert ncExclDir.pem --ssl-no-revoke` exits 60 with `schannel: error 0x00008000` (same for `xdir_univ_case` and the proxy form), and `dir_good_univ` under `ncPermDir.pem` exits 0.

### STD-159: Windows: a CRL distribution point limited to some reasons is treated as a complete CRL (STILL OPEN, unchanged)

- **Severity:** High · **Confidence:** Confirmed (direct and proxy; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy CRL revocation, Windows build, intermediate-only anchor.
- **Certificates:** leaf `reason_cdp` signed by `intA.pem`; its CRLDistributionPoints has fullName `http://127.0.0.1:21080/b/plainclean2.crl` and `reasons={keyCompromise}`; that URL serves a valid, empty CRL from intA. `reason_allcdp`: the same with all 8 reasons set. `reason_rev`: the same, pointing to an intA CRL that lists it.
- **Repro:**
  - `curl -sS https://localhost:<p>/ --cacert intA.pem`
  - `curl -sS -x https://localhost:<p> --proxy-cacert intA.pem http://127.0.0.1:21999/x`
- **Expected (REF):** `curl: (60) schannel: the revocation status is unknown`, exit 60, for all three leaves.
- **Actual (.NET):** `reason_cdp` and `reason_allcdp`: `hello …`, exit 0, direct and proxy. `reason_rev`: exit 60 but "…has been revoked".
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs`, around `AddUrisOfPoint`: the DistributionPoint `reasons` [1] field is ignored. A point with `reasons` present covers only part of the revocation reasons, so it cannot make the status "clean".
- **Acceptance check:** `reason_cdp` and `reason_allcdp` exit 60 with `schannel: the revocation status is unknown`, direct and via `--proxy-cacert`; a normal leaf with a full CDP and a clean CRL still exits 0.

### STD-161: Windows: rfc822Name name constraints ignore the emailAddress attribute in the leaf's subject (STILL OPEN, unchanged)

- **Severity:** High · **Confidence:** Confirmed (6 leaves, direct and proxy; re-verified by the orchestrator) · **Area:** HTTPS / HTTPS-proxy name constraints, Windows build, intermediate-only anchor.
- **Certificates** (no email SAN on any leaf):

  | CA | Constraint | Leaf | Subject emailAddress |
  |---|---|---|---|
  | `ncPermEmail.pem` | permitted `example.com` | `em_subj` | `evil@other.org` |
  | `ncExclEmail.pem` | excluded `other.org` | `xem_subj` | `evil@other.org` |
  | `ncExclEmail.pem` | excluded `other.org` | `xem_case` | `evil@OTHER.ORG` |
  | `ncExclEmail.pem` | excluded `other.org` | `xem_mvrdn` | in multi-valued RDN `CN=localhost+emailAddress=evil@other.org` |
  | `ncExclEmail.pem` | excluded `other.org` | `pxem_subj` | `evil@other.org`, plus a CDP to a clean CRL |
  | `ncExclEmailDot.pem` | excluded `.other.org` | `xemd_sub` | `evil@mail.other.org` |

- **Repro:**
  - `curl -sS https://localhost:<p>/ --cacert ncPermEmail.pem --ssl-no-revoke` (`em_subj`)
  - `curl -sS https://localhost:<p>/ --cacert ncExclEmail.pem --ssl-no-revoke` (`xem_subj`, `xem_case`, `xem_mvrdn`)
  - `curl -sS https://localhost:<p>/ --cacert ncExclEmailDot.pem --ssl-no-revoke` (`xemd_sub`)
  - `curl -sS -x https://localhost:<p> --proxy-cacert ncExclEmail.pem http://127.0.0.1:21999/x` (`pxem_subj`)
- **Expected (REF):** `em_subj`: exit 60, `schannel: error 0x00004000`. All others: exit 60, `schannel: error 0x00008000`.
- **Actual (.NET):** `hello <leaf>`, exit 0, for every one. Leaves with an email SAN are handled correctly.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`, `ListNames`. Per RFC 5280 §4.2.1.10, add each subject emailAddress (OID 1.2.840.113549.1.9.1, including inside multi-valued RDNs) as an rfc822Name. `EmailMatches` already compares case-insensitively.
- **Acceptance check:** the commands above give the REF results; `em_okcase` (subject `a@EXAMPLE.COM` under `ncPermEmail.pem`) still exits 0.

### STD-182: Linux `--capath` / `SSL_CERT_DIR` holding both root and intermediate rejects a valid chain when the server sends only its leaf

- **Severity:** Medium (a valid chain is refused; an important trust route is broken) · **Confidence:** Confirmed (2 runs, 4 variants) · **Area:** HTTPS chain building, Linux build. Regression from this round's BL-5827 (`--capath` refuses chains completed with an unsent intermediate).
- **Setup:** `root.pem` signs CA `int1.pem`; int1 signs leaf `leaf1noaia` (SAN `localhost`, `127.0.0.1`, no AIA). A TLS server on port 26103 sends **only the leaf** and answers `hello`. Directory: `mkdir -p /tmp/a6cp_both; cp root.pem int1.pem /tmp/a6cp_both/; openssl rehash /tmp/a6cp_both`.
- **Repro (Linux):**
  - `curl -sS -w '%{ssl_verify_result}\n' --capath /tmp/a6cp_both https://localhost:26103/`
  - `SSL_CERT_DIR=/tmp/a6cp_both curl -sS -w '%{ssl_verify_result}\n' https://localhost:26103/`
  - Same with a leaf that has an AIA URL (server sends leaf only).
- **Expected (REF2, OpenSSL):** `hello` then `0`, exit 0.
- **Actual (.NET Linux):** `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`, `%{ssl_verify_result}` 20, exit 60. Still working: `--capath` with int1 only, `--cacert root+int1.pem`, `--proxy-capath /tmp/a6cp_both`.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `AnchoredChainRelyingOnAnIntermediateTheServerDidNotSend` / `RelyingOnAnIntermediateTheServerDidNotSend`: they flag any chain element the server did not send, even one that is itself in the configured `--capath`. Exempt elements found in `--capath`; refuse only intermediates that came from .NET's own store or AIA.
- **Acceptance check:** `curl -sS --capath /tmp/a6cp_both https://localhost:26103/` prints `hello`, exit 0. With int1 planted only in `~/.dotnet/corefx/cryptography/x509stores/ca` and a `--capath` that holds only root, the same URL still exits 60 `(20)`.

### STD-183: `-Z --parallel-max` with a TELNET `-t` or RTSP `Session:` setup failure crashes with "Index was out of range" (exit 2) and skips valid transfers

- **Severity:** Medium (internal error; transfers REF completes are skipped) · **Confidence:** Confirmed (Windows and Linux builds) · **Area:** TELNET / RTSP setup failure under `-Z`. Next to this round's STD-074 fix.
- **Mocks:** a TCP server on 127.0.0.1:25120 that accepts telnet connections; an RTSP server on 25130; an HTTP server on 25080 serving `/hello` = `hello\n` (e.g. `python -m http.server 25080 --bind 127.0.0.1` in a directory containing `hello`).
- **Repro 1:** `curl -sS -m 5 -Z --parallel-max 1 -w "[%{exitcode}]\n" telnet://127.0.0.1:25120 -t NEW_ENV=nocomma --next -w "[%{exitcode}]\n" http://127.0.0.1:25080/hello`
  - **Expected (REF):** stdout `[43]` `[43]`; stderr `curl: (43) A libcurl function was given a bad argument` twice; exit 43.
  - **Actual (.NET):** stdout `[43]` `[42]`; stderr `(43)`, `curl: (42) Transfer aborted due to critical error in another transfer`, then `curl: (2) Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')`; exit 2.
- **Repro 2:** `curl -sS -m 5 -Z --parallel-max 1 -w "[%{exitcode}]\n" http://127.0.0.1:25080/hello --next -w "[%{exitcode}]\n" telnet://127.0.0.1:25120 -t NEW_ENV=x --next -w "[%{exitcode}]\n" http://127.0.0.1:25080/hello`
  - **Expected (REF):** `hello`, `[0]`, `[43]`, `[43]`; exit 43.
  - **Actual (.NET):** `[43]` `[42]` — the first, valid download never runs — plus the same "Index was out of range" error; exit 2.
- **Also:** `-t BOGUS=1 --parallel-max 1` (REF `[48][48]` exit 48; port exit 2); `--parallel-max 2` with three transfers (REF `[43][42][43]` exit 43; port exit 2); RTSP `... http://127.0.0.1:25080/hello --next -H "Session: x" rtsp://127.0.0.1:25130/s` (REF `hello [0] [43]` exit 43; port exit 2). Without `--parallel-max`, `-Z` matches REF.
- **Likely location:** `Curl.Console/ParallelRun.cs`: `NoteFatalSetupFailureOfLastHeld` stores `fatalSetupFailureIndex = heldTransfers.Count - 1` and `AbandonFirstBatchOnFatalFailureAsync` later indexes `heldTransfers[fatalSetupFailureIndex]` after the held list changed. `Curl.Console/CurlCommandRunner.cs` ~2245–2266 (`FatalSetupFailureOf`, `run.HoldInFirstBatch`) treats the failure as part of the first batch even when `--parallel-max` moved it later.
- **Acceptance check:** Repro 1 prints `[43]` `[43]`, stderr has no `Index was out of range`, exit 43. Repro 2 prints `hello` and `[0]` before `[43]`, exit 43.

### STD-184: Linux LDAP: a malformed `--login-options` value makes the port send the password in a cleartext simple bind; curl refuses with exit 49 before connecting

- **Severity:** Medium (security-relevant: the user asked for SASL and the port falls back to sending the password in clear; listed as a blocker) · **Confidence:** Confirmed (2 runs, several shapes) · **Area:** LDAP bind option parsing, Linux build. Next to this round's STD-117 fix.
- **Setup:** OpenLDAP (osixia/openldap:1.5.0) on 127.0.0.1:22389 with user `uid=alice,ou=people,dc=example,dc=org` password `secret`; a logging TCP relay on 22890 forwarding to 22389 that counts occurrences of `secret` in client-to-server bytes.
- **Repro (Linux):**
  - `curl -sS -m 15 -u alice:secret --login-options AUTH:DIGEST-MD5 'ldap://127.0.0.1:22890/ou=people,dc=example,dc=org?cn?sub?(uid=alice)'`
  - Same with `--login-options` values `DIGEST-MD5`, `AUTHDIGEST-MD5`, `SASL=DIGEST-MD5`, `FOO=bar`.
  - `curl -sS -m 15 -u uid=alice,ou=people,dc=example,dc=org:secret --login-options AUTH:DIGEST-MD5 'ldap://127.0.0.1:22890/ou=people,dc=example,dc=org?cn?sub?(uid=alice)'`
- **Expected (REF2):** `curl: (49) Malformed option provided in a setopt`, exit 49, no connection made. REF2 also returns 49 for `AUTH=BOGUS`, `AUTH=`, `AUTH=+LOGIN`, `"AUTH=DIGEST-MD5 AUTH=PLAIN"`, `" AUTH=DIGEST-MD5"`, `;AUTH=DIGEST-MD5`, `AUTH=DIGEST-MD5;FOO=1`, `AUTH=DIGEST-MD5;AUTH=BOGUS`.
- **Actual (.NET Linux):** the first group sends a simple BindRequest with `secret` in clear (relay count 1) then `curl: (38) LDAP: cannot bind`, exit 38. With the full DN as user the cleartext bind succeeds and alice's entry is printed, exit 0. The second group gives exit 67 or a successful SASL bind (no password sent) instead of 49.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapOpenLdapSaslBind.cs`: `HasAuthOption` and `SplitOptions` ignore unknown, empty or non-mechanism items. Validate like curl's `Curl_sasl_parse_url_auth_option`: only `AUTH=<known mechanism or *>` items, no empty items; otherwise fail with CURLE_SETOPT_OPTION_SYNTAX (49) before connecting.
- **Acceptance check:** the first repro prints `curl: (49) Malformed option provided in a setopt`, exits 49, and the relay sees no connection.

### STD-185: Linux LDAP never uses SASL PLAIN (or LOGIN, CRAM-MD5, NTLM); curl binds with PLAIN when the server offers it

- **Severity:** Medium (an important feature is broken; fails closed) · **Confidence:** Confirmed (2 runs, 3 option shapes) · **Area:** LDAP SASL mechanism choice, Linux build.
- **Setup:** a mock LDAP server on 22501 whose root DSE advertises `supportedSASLMechanisms: PLAIN`, accepts any SASL bind, and returns entry `cn=one,dc=example,dc=org` (`cn: one`).
- **Repro (Linux):** `curl -sS -m 10 -u alice:secret --anyauth ldap://127.0.0.1:22501/dc=example,dc=org`; also with `--login-options AUTH=*`, `--login-options AUTH=PLAIN`, and a server advertising `PLAIN,DIGEST-MD5` with `AUTH=PLAIN`.
- **Expected (REF2):** a SASL bind with mechanism `PLAIN` and credentials `\0alice\0secret`, then `DN: cn=one,dc=example,dc=org` / `\tcn: one`, exit 0. With LOGIN-, CRAM-MD5- or NTLM-only servers REF2 attempts those mechanisms.
- **Actual (.NET Linux):** `curl: (67) Login denied`, exit 67; no bind is sent.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapOpenLdapSaslBind.cs`: `BindAsync` / `AllowsDigest` consider only `LdapDigestMd5Bind.Mechanism` (ADR-1299 "limited to DIGEST-MD5", which differs from curl). Add PLAIN (and LOGIN etc.) with curl's SASL preference order and `AUTH=`/`--anyauth` allowance rules.
- **Acceptance check:** the first repro prints `DN: cn=one,dc=example,dc=org`, exit 0, and the server log shows a SASL bind with mechanism `PLAIN`.

### STD-186: Windows `ldaps://` with `--digest` fails with exit 38 "Operations Error"; curl binds with DIGEST-MD5 `qop=auth` over TLS and succeeds

- **Severity:** Medium (an important feature is broken; fails closed) · **Confidence:** Confirmed (3 runs) · **Area:** LDAP DIGEST-MD5 over LDAPS, Windows build.
- **Setup:** osixia/openldap:1.5.0 with ldaps on 127.0.0.1:22636 (self-signed), `olcSaslSecProps: noanonymous,noplain,maxssf=256`, user `alice` / `secret` (`uid=alice,ou=people,dc=example,dc=org`, `cn: Alice Example`). Over TLS the server offers only `qop="auth"`.
- **Repro:** `curl -sS -m 10 -k --digest -u alice:secret "ldaps://127.0.0.1:22636/ou=people,dc=example,dc=org?cn?sub?(uid=alice)"`
- **Expected (REF):** `DN: uid=alice,ou=people,dc=example,dc=org` / `\tcn: Alice Example`, exit 0.
- **Actual (.NET):** `curl: (38) LDAP local: bind via ldap_win_bind Operations Error`, exit 38. slapd logs the first SASL step answered (challenge) and then `SASL bind in progress`; the client gives up. The same over plain `ldap://` and the Linux build over ldaps both succeed.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapDigestMd5Bind.cs` `ChooseQop` and `LdapAuthenticatedBind.DigestAsync(..., acceptsQopAuth = false)` (ADR-1302). Accept `qop=auth` when the connection is already TLS; keep refusing it on plain `ldap://`.
- **Acceptance check:** the repro prints alice's entry, exit 0; a plain-`ldap://` relay that strips `auth-int`/`auth-conf` from the challenge still fails as REF does.

### STD-187: Linux build rejects a SAN dNSName with a trailing dot (`localhost.`); OpenSSL curl accepts it

- **Severity:** Low (fails closed on a valid certificate) · **Confidence:** Confirmed (2 runs, 6 variants) · **Area:** HTTPS / HTTPS-proxy host-name check, Linux build. This round's BL-5808 fixed it only on Windows.
- **Setup:** leaf `leafdot` with `subjectAltName=DNS:localhost.`, issued by `int1.pem` (signed by `root.pem`), served with int1 on 26150 answering `hello`.
- **Repro (Linux):**
  - `curl -sS -w '%{ssl_verify_result}\n' --cacert root.pem https://localhost:26150/`
  - `curl -sS --cacert root.pem https://localhost.:26150/`
  - `curl -sS --proxy-cacert root.pem -x https://localhost:26150 http://example.invalid/`
- **Expected (REF2):** `hello`, `0`, exit 0 for each.
- **Actual (.NET Linux):** `curl: (60) SSL: no alternative certificate subject name matches target hostname 'localhost'`, verify result 1, exit 60.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.NameChecks.cs` `WithTheNameCheckCurlRuns` relies on .NET's `RemoteCertificateNameMismatch`; the trailing-dot handling exists only in `SchannelCommonNameCheck.cs` (`WithoutTrailingDot`).
- **Acceptance check:** `curl -sS --cacert root.pem https://localhost:26150/` prints `hello`, exit 0, on Linux.

### STD-188: Windows: a delta CRL entry with reason removeFromCRL does not lift a certificateHold in the base CRL

- **Severity:** Low (fails closed) · **Confidence:** Confirmed (direct and proxy) · **Area:** delta CRLs, Windows build, intermediate-only anchor. Next to this round's STD-158 fix.
- **Certificates:** leaf `d_remove` signed by `intA.pem`, CDP `http://127.0.0.1:21080/b3/base_drm.crl`. Base CRL: CRLNumber 5, lists the leaf with reason certificateHold, FreshestCRL → `/b3/delta_rm.crl`. Delta: CRLNumber 6, critical DeltaCRLIndicator(5), lists the leaf with reason removeFromCRL.
- **Repro:** `curl -sS https://localhost:<p>/ --cacert intA.pem` and `curl -sS -x https://localhost:<p> --proxy-cacert intA.pem http://127.0.0.1:21999/x`
- **Expected (REF):** `hello d_remove`, exit 0.
- **Actual (.NET):** `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`, exit 60. Control `d_hold` (hold in base, no delta) exits 60 in both.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs` ~line 122: `list.Revokes(certificate) ? Revoked : DeltaRevocationOf(...)` returns Revoked from the base without consulting the delta.
- **Acceptance check:** `d_remove` exits 0, direct and proxy; `d_hold` still exits 60.

### STD-189: Windows: an expired delta CRL, or one whose base number is above the base CRL's, gives "revocation status is unknown" where curl says "has been revoked"

- **Severity:** Low (message only; both exit 60) · **Confidence:** Confirmed (direct and proxy) · **Area:** delta CRLs, Windows build.
- **Certificates** (all under `intA.pem`): `d_expired` — base CRL (number 5) whose FreshestCRL delta lists the leaf with thisUpdate now−5d, nextUpdate now−1d; `d_leafexp` — the leaf's own FreshestCRL points to a similarly expired delta; `d_bigind` — base number 5, delta with DeltaCRLIndicator(10), CRLNumber 12, listing the leaf.
- **Repro:** `curl -sS https://localhost:<p>/ --cacert intA.pem` (and the `-x … --proxy-cacert intA.pem` form).
- **Expected (REF):** `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`.
- **Actual (.NET):** `curl: (60) schannel: the revocation status is unknown`.
- **Likely location:** `ServerCertificateVerification.AnchorRevocation.cs` ~line 146: `DeltaRevocationOf` filters with `delta.NextUpdate >= now && delta.IsDeltaOf(...)` and reports Unresolved.
- **Acceptance check:** the three leaves print the "has been revoked" text, exit 60.

### STD-190: Windows: a name-constraint violation is reported as "revocation status is unknown" even when the leaf's CRL was fetched and is clean

- **Severity:** Low (message only; exit 60 in both) · **Confidence:** Confirmed (direct and proxy) · **Area:** HTTPS, Windows build. Neighbour of this round's STD-165 fix.
- **Certificates:** leaf `pxdir_evil` under `ncExclDir.pem` (excluded `O=Evil`), subject `O=Evil` (PrintableString), `CN=localhost`, CDP `http://127.0.0.1:21080/b3/ncExclDir.crl` serving a valid, empty CRL.
- **Repro:** `curl -sS https://localhost:<p>/ --cacert ncExclDir.pem` and the `-x … --proxy-cacert ncExclDir.pem http://127.0.0.1:21999/x` form.
- **Expected (REF):** `curl: (60) schannel: error 0x00008000`.
- **Actual (.NET):** `curl: (60) schannel: the revocation status is unknown`, although the port fetched the CRL. With `--ssl-no-revoke` it prints `0x00008000`.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.ChainErrors.cs`, `RevocationStatusIsUnknownAndChecked` (~line 108): it checks only the .NET chain's RevocationStatusUnknown flags, not whether the port's own below-anchor check resolved the status (`ReadBelowAnchorRevocation(chain) is Clean`).
- **Acceptance check:** `pxdir_evil` prints `schannel: error 0x00008000`; a leaf with no CDP under `ncExclDns.pem` still prints "the revocation status is unknown".

### STD-191: Linux build reports "unable to get local issuer certificate (20)" for an excluded-subtree violation through a subject UniversalString or emailAddress

- **Severity:** Low (fails closed with the wrong message) · **Confidence:** Confirmed (2 runs) · **Area:** TLS name constraints, Linux build.
- **Certificates:** the Windows TLS PKI above, served inside WSL: `xdir_univ` (UniversalString `O=Evil` under `ncExclDir.pem`) and `xem_subj` (subject email `evil@other.org` under `ncExclEmail.pem`).
- **Repro (Linux):** `curl -sS https://localhost:<xdir_univ port>/ --cacert ncExclDir.pem` and `curl -sS https://localhost:<xem_subj port>/ --cacert ncExclEmail.pem`
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: excluded subtree violation (48)`.
- **Actual (.NET Linux):** `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`. The PrintableString `O=Evil` leaf correctly prints `(48)`.
- **Likely location:** the Linux verify-result mapping, plus the `CertificateNameConstraints.cs` gaps described in STD-181 and STD-161.
- **Acceptance check:** both commands print `excluded subtree violation (48)`.

### STD-192: Windows: with `-k`, a server that requires a client certificate gives a different exit-56 message

- **Severity:** Low (message only) · **Confidence:** Probable (one run) · **Area:** Schannel TLS.
- **Setup:** a TLS server that requires a client certificate (`ssl.CERT_REQUIRED`); none is sent.
- **Repro:** `curl -sS -k https://localhost:<p>/`
- **Expected (REF):** `curl: (56) schannel: failed to read data from server: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received (e.g. handshake failed). …`
- **Actual (.NET):** `curl: (56) Recv failure: Connection was aborted`.
- **Acceptance check:** the port prints the schannel `SEC_E_ILLEGAL_MESSAGE` text, exit 56.

### STD-162: Windows: a CRL entry with a certificateIssuer extension or an unknown critical entry extension makes the whole CRL unusable (STILL OPEN, unchanged)

- **Severity:** Low (fails closed) · **Confidence:** Confirmed · **Area:** CRL revocation, Windows build.
- **Certificates:** leaves `v_entrycrit` and `v_certissuer` under `intA.pem`, CDPs `/b/entrycrit.crl` and `/b/certissuer.crl`. Each CRL has one entry for an unrelated serial 123456789 carrying a critical unknown extension (1.3.6.1.4.1.99999.2) or a critical certificateIssuer.
- **Repro:** `curl -sS https://localhost:<p>/ --cacert intA.pem`
- **Expected (REF):** `hello v_entrycrit` / `hello v_certissuer`, exit 0.
- **Actual (.NET):** `curl: (60) schannel: the revocation status is unknown`.
- **Likely location:** `RevocationListScope.EntryExtensionsAreUnusable`, via `CertificateRevocationList.ReadRevokedSerialNumbers`.
- **Acceptance check:** both exit 0; a CRL with an unknown critical extension at list level still exits 60.

### STD-163: Windows: when one of a leaf's two CRL distribution points lists it as revoked and the other is clean, the port refuses (STILL OPEN, unchanged)

- **Severity:** Low (fails closed) · **Confidence:** Confirmed · **Area:** CRL revocation, Windows build.
- **Certificates:** leaf `multi2_rev` under `intA.pem` with two CDP URIs: `/b/plainclean.crl` (valid, empty) and `/crl/intA.crl` (lists the leaf).
- **Repro:** `curl -sS https://localhost:<p>/ --cacert intA.pem`
- **Expected (REF):** `hello multi2_rev`, exit 0.
- **Actual (.NET):** exit 60, "…has been revoked".
- **Likely location:** `ServerCertificateVerification.AnchorRevocation.cs`, `RevocationOf` (Any/Revokes across points).
- **Acceptance check:** exit 0 (the maintainers may decide to keep the stricter behaviour and document it).

### STD-179: Linux, intermediate anchor: name constraints are applied to a dotless subject CN; OpenSSL curl ignores it (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** HTTPS / HTTPS-proxy name constraints, Linux build.
- **Certificates:** CA `intexcl.pem` (signed by root, `nameConstraints=critical,excluded;DNS:localhost`) issuing leaf `leafcnexcl` (`CN=localhost`, no SAN, EKU serverAuth) on 26110. CA `intnc.pem` (`permitted;DNS:example.com`) issuing `leafcnnc` (`CN=localhost`, no SAN) on 26111. `capath_excl/` and `capath_nc/` hold those CAs, rehashed.
- **Repro (Linux):**
  - `curl -sS -w '%{ssl_verify_result}\n' --cacert intexcl.pem https://localhost:26110/`
  - `curl -sS --capath capath_excl https://localhost:26110/`
  - `curl -sS --proxy-cacert intexcl.pem -x https://localhost:26110 http://example.invalid/`
  - `curl -sS --cacert intnc.pem https://localhost:26111/` and `--capath capath_nc`
- **Expected (REF2):** `hello`, `0`, exit 0 for all five.
- **Actual (.NET Linux):** exit 60 `excluded subtree violation (48)` (first three) and `permitted subtree violation (47)` (last two).
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs`, `ListNames` → `DnsNamesOrCommonNames`: the CryptoAPI CN rule also runs on the OpenSSL build. There, only check a CN that contains a dot and is a valid hostname.
- **Acceptance check:** all five exit 0 with `hello`; a dotted CN `www.example.com` under `excluded;DNS:example.com` still exits 60 `(48)`.

### STD-180: Linux `--crlfile` with an intermediate-only anchor reports the wrong verify result; OpenSSL reports "unable to get issuer certificate (2)" (STILL OPEN, wider)

- **Severity:** Low (exit code matches; message and `%{ssl_verify_result}` differ) · **Confidence:** Confirmed (2 runs) · **Area:** HTTPS / HTTPS-proxy CRL check, Linux build.
- **Setup:** `root.pem` → `int1.pem` → `leaf1`, served with int1 on 26101 (and as a proxy on 26121). `int1.crl.pem` revokes leaf1; `int1_empty.crl` is an empty int1 CRL; `capath_int/` holds int1. Leaf `leafdelta` (CDP + freshestCRL) on 26158 with `delta_base.pem` (empty base), `delta_delta.pem` (delta revoking it), `delta_both.pem` (base + delta + root CRL).
- **Repro and actual (.NET Linux):**

  | Command | .NET result |
  |---|---|
  | `curl -sS -w '%{ssl_verify_result}\n' --cacert int1.pem --crlfile int1.crl.pem https://localhost:26101/` | `certificate revoked (23)`, 23 |
  | `curl -sS --capath capath_int --crlfile int1.crl.pem https://localhost:26101/` | `(23)` |
  | `curl -sS --cacert int1.pem --crlfile int1_empty.crl https://localhost:26101/` | `unable to get certificate CRL (3)` |
  | `curl -sS --cacert int1.pem --crlfile delta_both.pem https://localhost:26158/` | `CRL signature failure (8)` |
  | `curl -sS --cacert int1.pem --crlfile delta_base.pem https://localhost:26158/` | `(3)` |
  | `curl -sS --cacert int1.pem --crlfile delta_delta.pem https://localhost:26158/` | `(23)` |
  | `curl -sS --proxy-cacert int1.pem --proxy-crlfile int1.crl.pem -x https://localhost:26121 http://example.invalid/` | `(23)` |
  | `curl -sS -w '%{ssl_verify_result}\n' --cacert root.pem --crlfile int1.crl https://localhost:26101/` (DER CRL) | exit 82, verify result 0 |

- **Expected (REF2):** every intermediate-anchor command: exit 60, `curl: (60) SSL certificate OpenSSL verify result: unable to get issuer certificate (2)`, verify result 2. The DER command: exit 82, verify result 1.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` `Refusal`, partial-chain CRL path used by `CaCertificateFileAnchorsChain` and `--capath`: with `--crlfile` and a non-self-signed anchor, report OpenSSL result 2 before any CRL lookup; set verify result 1 before exit 82.
- **Acceptance check:** every intermediate-anchor row prints `(2)` / `2`, exit 60; the DER row prints `1`, exit 82.

### STD-173: Linux LDAP output still base64-encodes values that start with `:`, `<`, CR or LF, or contain VT or FF; OpenLDAP curl prints them raw (STILL OPEN, partly fixed)

- **Severity:** Low (output format) · **Confidence:** Confirmed (2 runs) · **Area:** LDAP entry formatting, Linux build. Interior TAB/CR/LF are now raw (fixed part).
- **Setup:** a mock LDAP server on 22513 returning entry `cn=ctl2,dc=example,dc=org` whose `description` values are `:colon`, `<lt`, `x<VT>y`, `x<FF>y`, `<CR>lead`, `<LF>lead`.
- **Repro (Linux):** `curl -sS -u cn=x,dc=example,dc=org:pw ldap://127.0.0.1:22513/dc=example,dc=org`
- **Expected (REF2):** raw lines `\tdescription: :colon`, `\tdescription: <lt`, `\tdescription: x\vy`, `\tdescription: x\fy`, `\tdescription: \rlead`, `\tdescription: \nlead` (curl's openldap.c base64-encodes only when the first or last byte is space/TAB, or a byte is neither ISPRINT nor ISSPACE).
- **Actual (.NET Linux):** `description:: OmNvbG9u`, `PGx0`, `eAt5`, `eAx5`, `DWxlYWQ=`, `CmxlYWQ=`. Windows output is byte-identical to REF.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapEntryFormatter.cs`: `StartsUnsafe` / `UnsafeFirstOctets` (`0x3A, 0x3C, 0x0A, 0x0D`) apply in both dialects; `IsInteriorWhitespaceControl` covers only 0x09/0x0D/0x0A. In the OpenLDAP dialect only a leading blank is unsafe and 0x0B/0x0C count as whitespace.
- **Acceptance check:** the repro output is byte-identical to REF2.

### STD-193: `-Y`/`-y` low-speed abort zeroes `%{time_pretransfer}`, `%{time_starttransfer}` and `%{num_headers}`

- **Severity:** Low · **Confidence:** Confirmed (Windows twice, Linux) · **Area:** HTTP write-out / `--speed-limit`.
- **Mock:** an HTTP server on 127.0.0.1:23001 where `/hold6` sends `HTTP/1.1 200` with `Content-Length: 10` and 3 body bytes, waits 6 s, then sends the remaining 7.
- **Repro:** `curl -s -o NUL -Y 5 -y 2 http://127.0.0.1:23001/hold6 -w "[%{time_starttransfer} %{time_pretransfer} %{num_headers} %{size_header} %{http_code} %{exitcode}]\n"`
- **Expected (REF):** `[0.003366 0.000943 1 39 200 28]` (non-zero timings, `num_headers` 1); stderr `curl: (28) Operation too slow. Less than 5 bytes/sec transferred the last 2 seconds`.
- **Actual (.NET):** `[0.000000 0.000000 0 39 200 28]`, same stderr. Also under `-Z` and through an HTTP proxy. With `-m 2` instead, the port matches REF.
- **Likely location:** `Curl.Core.UnitLibrary/LowSpeedWatchdog.cs` (~line 112): the watchdog's failure result does not carry the transfer's timings and header count as the `-m` deadline path does.
- **Acceptance check:** the repro prints non-zero `time_starttransfer` and `time_pretransfer` and `num_headers` 1.

### STD-194: the progress meter skips seconds while a server holds a transfer

- **Severity:** Low (display only) · **Confidence:** Confirmed (several runs) · **Area:** progress meter. Neighbour of this round's BL-5796.
- **Mock:** an HTTP server on 127.0.0.1:23001 where `/holdhead6` waits 6 s before sending a response.
- **Repro:** `curl -o o.txt http://127.0.0.1:23001/holdhead6`; split stderr on CR and read the "Time Spent" column.
- **Expected (REF):** one meter line per second: `00:01 00:02 00:03 00:04 00:05 00:06`.
- **Actual (.NET):** seconds are missing, e.g. `00:01 00:03 00:04 00:05 00:06` or `00:01 00:03 00:05 00:06`. Final line and `%{time_total}` match.
- **Likely location:** `Curl.Engine.UnitLibrary/ProgressHoldTicker.cs`: its `PeriodicTimer` ticks every `EasyPauseGate.PausedTickInterval` (1 s) and the console meter's at-least-1-second throttle drops ticks that arrive a few ms early.
- **Acceptance check:** five runs of the repro each show every Spent value from 00:01 to 00:06.

### STD-195: `--trace` writes a multipart `-F` body with file parts as one "Send data" block, where curl splits it per part

- **Severity:** Low (trace format) · **Confidence:** Confirmed (serial and `-Z`) · **Area:** `--trace` / `-F`. Neighbour of this round's BL-5800.
- **Setup:** an HTTP server echoing requests on 127.0.0.1:23000; files `f1.txt` = `AAAA`, `f2.txt` = `BBBBBBBB`, `f3.txt` = `CC`.
- **Repro:** `curl -sS -o NUL -F "a=@f1.txt,f2.txt" -F "b=@f3.txt" -F "c=<f2.txt" --trace t1.txt http://127.0.0.1:23000/echo/1`, then `grep "=> Send data" t1.txt`
- **Expected (REF):** `Send data, 448`, `203`, `98`, `62` bytes.
- **Actual (.NET):** a single `Send data, 811 bytes`. Also `-F b=@f3.txt -F c=<f2.txt`: REF 237 + 62, port 299; `-F a=@f1.txt,f2.txt`: REF 448 + 116, port 564. Single-file `-F a=@f1.txt` matches (197). Wire bytes are identical.
- **Likely location:** the HTTP mime body sender / trace-size hand-off (BL-5800): one debug callback per request body instead of one per mime read chunk that breaks at each file part.
- **Acceptance check:** the repro's trace shows four Send data blocks: 448, 203, 98, 62.

### STD-123: `-Z` with an unreadable `-F` file fails every URL separately (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** HTTP `-F` / `-Z`.
- **Repro:** `curl -sS -F a=b -F f=@nofile.txt -Z http://127.0.0.1:23000/echo/a http://127.0.0.1:23000/echo/b http://127.0.0.1:23000/echo/c -w "[%{url} %{exitcode}]\n"` (`nofile.txt` absent; any HTTP server). Also with `-F 'f=<nofile.txt'`, `--parallel-max 1`, and `-F "a=@f1.txt,nofile.txt"`.
- **Expected (REF):** one `curl: (26) Failed to open/read local data from file/application` line; stdout only `[http://127.0.0.1:23000/echo/a 26]`; exit 26.
- **Actual (.NET):** three `(26)` lines and three write-out lines; exit 26. No request is sent.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` `HoldInFirstBatchAsync` (~line 2238) → `FormSetupFailureAsync` → `ParallelRun.AbandonFirstBatchAsync(formFailure)` (`ParallelRun.cs` ~line 170), which reports the failure for every held transfer.
- **Acceptance check:** exactly one `(26)` line and exactly `[http://127.0.0.1:23000/echo/a 26]`, exit 26.

### STD-124: `%{conn_id}` / `%{xfer_id}` are 0, 1, 2 instead of -1 when `-F` setup fails under `-Z` (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** write-out / `-Z`.
- **Repro:** `curl -sS -Z -F f=@nofile.txt http://127.0.0.1:23000/echo/a -w "%{http_code}|%{num_connects}|%{conn_id}|%{xfer_id}|%{errormsg}\n"`
- **Expected (REF):** `000|0|-1|-1|Failed to open/read local data from file/application`
- **Actual (.NET):** `000|0|0|0|Failed to open/read local data from file/application` (a second URL shows `|1|1|`). The serial form (no `-Z`) is correct.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, parallel `conn_id`/`xfer_id` assignment on the `AbandonFirstBatchAsync` / `ReportSkippedAsync` path.
- **Acceptance check:** the repro prints `000|0|-1|-1|Failed to open/read local data from file/application`.

### STD-168: `--proxy-anyauth` against a proxy that sends 407 then closes: `http_connect`, `num_headers`, `size_header` are 0 (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** HTTP proxy CONNECT / write-out.
- **Mock:** an HTTP proxy on 127.0.0.1:23051 that answers `HTTP/1.1 407` with `Proxy-Authenticate: Basic` and closes; an HTTPS server on 23443.
- **Repro:** `curl -sSk --proxy-anyauth -U a:b -x http://127.0.0.1:23051 https://127.0.0.1:23443/hello -w "[%{exitcode} %{http_connect} %{num_headers} %{size_header}]\n"`
- **Expected (REF):** `curl: (56) Recv failure: Connection was reset`, then `[56 407 2 83]`.
- **Actual (.NET):** same stderr, then `[56 000 0 0]`. `--proxy-basic`, `--proxy-digest`, `--proxy-ntlm` and no auth all match REF.
- **Likely location:** the CONNECT auth-retry path in `TcpConnector.cs` / proxy tunnel code: the first 407's info is dropped when the anyauth retry fails on the closed connection.
- **Acceptance check:** the repro prints `[56 407 2 83]`.

### STD-169: `-Z --parallel-max 1` with a missing `-T` file in a later `--next` group skips the earlier transfer and prints (26) twice (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed · **Area:** `-Z` / `--next` / `-T`.
- **Repro:** `curl -sS -Z --parallel-max 1 http://127.0.0.1:23000/hello --next -T nofile.txt http://127.0.0.1:23000/echo/ --next http://127.0.0.1:23000/json -w "[%{exitcode}]\n"` (`/hello` returns `hello`).
- **Expected (REF 8.22):** stdout `hello`; stderr `curl: cannot open 'nofile.txt'`, `curl: try 'curl --help' or 'curl --manual' for more information`, one `curl: (26) Failed to open/read local data from file/application`; exit 26.
- **Actual (.NET):** empty stdout, `(26)` printed twice, exit 26. The hello transfer never runs.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` `HoldInFirstBatchAsync`: the first batch holds `--parallel-max` + 1 transfers and `AbandonFirstBatchAsync(CannotOpenUploadFileFailure)` abandons the valid one too.
- **Acceptance check:** stdout `hello`, exactly one `(26)` line, exit 26.

### STD-111: FTP `%{num_headers}` is 0 for uploads and for transfers that end in a data-connection timeout (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** FTP write-out.
- **Mocks:** pyftpdlib on 127.0.0.1:24021 (user `x`, password `p`, writable `up/`); a scripted FTP server on 24030 whose every reply contains a colon, with user `badip` receiving a PASV reply pointing at 10.255.255.1 and EPSV refused. `loc.txt` is 17 bytes.
- **Repro:**
  - `curl -sS -T loc.txt -w "%{num_headers}\n" ftp://x:p@127.0.0.1:24021/up/nh1.txt` — REF `1`, .NET `0`
  - `curl -sS -T loc.txt -w "%{num_headers}\n" ftp://colon:p@127.0.0.1:24030/u.txt` — REF `5` (REF2 `5`), .NET `0`
  - `curl -sS -m 8 --no-ftp-skip-pasv-ip -w "[%{num_headers}]\n" ftp://badip:p@127.0.0.1:24030/f.txt` — REF `[4]` exit 28, .NET `[0]` exit 28
- **Expected:** the REF values above. Downloads already match.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` `PseudoHeadersOf` (`uploaded ? [] : …` drops `control.ColonReplyLines`; the data-timeout path drops them too); `FtpControlChannel.cs` holds `ColonReplyLines`.
- **Acceptance check:** the three commands print `1`, `5`, `[4]`.

### STD-176: TFTP `--max-filesize` abort reports `%{size_download}` 0 although 1000 bytes were written (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** TFTP write-out.
- **Mock:** a TFTP server on UDP 127.0.0.1:24069 with blksize/tsize OACK support serving `big.bin` (300000 bytes).
- **Repro:** `curl -sS -m 5 -o mf.bin --max-filesize 1000 -w "%{size_download}\n" tftp://127.0.0.1:24069/big.bin`
- **Expected (REF and REF2):** stderr `curl: (63) Exceeded the maximum allowed file size (1000) with 1000 bytes`, stdout `1000`, exit 63, `mf.bin` 1000 bytes.
- **Actual (.NET):** identical except stdout `0`.
- **Likely location:** `Curl.Original.Protocol.Tftp.UnitLibrary/TftpDownload.cs` ~lines 432–446: `TransferResult.Failure(CurlExitCode.FilesizeExceeded, message, bytesTransferred)` does not reach `%{size_download}`.
- **Acceptance check:** the repro prints `1000`, exit 63.

### STD-177: file:// download: `%{time_pretransfer}` and `%{time_starttransfer}` are stamped at the start, and `%{time_posttransfer}` differs from `pretransfer` (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** FILE write-out.
- **Repro:** `curl -sS -o NUL -w "pre=%{time_pretransfer} post=%{time_posttransfer} st=%{time_starttransfer} tot=%{time_total}\n" file:///C:/<dir>/big.bin` (any 300000-byte file).
- **Expected (REF):** e.g. `pre=0.001206 post=0.001206 st=0.000998 tot=0.001262` — pre equals post and is close to tot; st ≤ pre.
- **Actual (.NET):** `pre=0.000001 post=0.023742 st=0.000001 tot=0.023742` (Linux the same pattern). Uploads match.
- **Likely location:** `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs:213`: `new TransferTimings(started, new ConnectTimings(started, resolved, null, null), resolved, completed, resolved, completed)`.
- **Acceptance check:** pre equals post, both close to tot, and st ≤ pre.

---

## Part B — .NET extension protocols and options

Part B is judged against the port's own documentation (`curl --extended-help`, `Documentation/`, ADRs) and against how the port handles original protocols. It is never compared with C curl.

**Shared mock for EXT-115, EXT-116, EXT-119, EXT-109, EXT-111** (HTTP, port 27020, logs every request line and header to a file): `OPTIONS /tus` → 204 with tus 1.0.0 headers offering `creation`; `POST /tus` → 201 with `Location: /files/1`; `PATCH /files/1` → 204; `/strong` → 300,000 bytes where `byte[i] = (i*13+5) % 256`, with ETag and Range support; `/plain` → a body with `Cache-Control: max-age=60`. `up.txt` is a 6-byte file.

### EXT-115: `--resumable-upload` sends `-u user:password` as cleartext `Authorization: Basic` even with `--aws-sigv4`, `--digest`, `--ntlm`, `--negotiate` or `--anyauth`

- **Severity:** High (credential leak: the password or AWS secret key is sent in clear) · **Confidence:** Confirmed (Windows twice, Linux once; re-verified by the orchestrator) · **Area:** `--resumable-upload`. Neighbour of this round's EXT-104 fix.
- **Repro:**
  - `curl -sS --aws-sigv4 aws:amz:us-east-1:s3 -u AKID:SECRETKEY99 --resumable-upload -T up.txt -o NUL http://127.0.0.1:27020/tus`, then check the server's `Authorization` headers.
  - Repeat with `--digest -u u:pw`, `--ntlm`, `--negotiate`, `--anyauth` instead of `--aws-sigv4 …`.
  - Control (no `--resumable-upload`): `curl -sS --aws-sigv4 aws:amz:us-east-1:s3 -u AKID:SECRETKEY99 -T up.txt -o NUL http://127.0.0.1:27020/x`
- **Expected (port's own behaviour and ADR-1151, "takes over an HTTP -T upload"):** the control sends `Authorization: AWS4-HMAC-SHA256 Credential=AKID/…` and never the secret; with `--digest` and no challenge the port sends no `Authorization` at all. The resumable upload must use the selected auth method, or refuse the combination with a clear error (e.g. exit 2 naming the option). It must never fall back to Basic.
- **Actual (.NET):** exit 0. OPTIONS, POST and PATCH all carry `Authorization: Basic QUtJRDpTRUNSRVRLRVk5OQ==` (`AKID:SECRETKEY99`) over plain HTTP. `--digest -u u:pw` sends `Authorization: Basic dTpwdw==` on all three. Same for every listed auth option, on Windows and Linux.
- **Likely location:** `Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadRequestHeaders.cs`, `AuthorizationOf()`: returns `"Basic " + base64(user:password)` whenever `context.Credentials` has a user name, ignoring the selected auth method.
- **Acceptance check:** after the first repro, no `Authorization: Basic` line reaches the server and the requests carry `AWS4-HMAC-SHA256` (or the command exits non-zero naming the unsupported combination); with `--digest`, no Basic line appears.

### EXT-116: `--dpop` with `--resumable-upload` sends the DPoP-bound token as `Authorization: Bearer` with no `DPoP` proof

- **Severity:** Medium (the requested sender-constraint is silently dropped; listed as a blocker because it weakens a security option) · **Confidence:** Confirmed (Windows twice, Linux once) · **Area:** `--dpop` with `--resumable-upload`. Neighbour of the EXT-104 fix.
- **Repro:** with `dpop.pem` an EC P-256 private key:
  - `curl -sS --dpop dpop.pem --oauth2-bearer DTOK --resumable-upload -T up.txt -o NUL http://127.0.0.1:27020/tus`, then check `Authorization` and `DPoP` headers on the server.
  - Control: `curl -sS --dpop dpop.pem --oauth2-bearer DTOK -o NUL http://127.0.0.1:27020/x`
- **Expected:** `--extended-help` (dpop): "signs a DPoP proof JWT for every HTTP request, sends --oauth2-bearer as Authorization: DPoP". The control and `--segments` do this. Every upload request should carry `Authorization: DPoP DTOK` and a `DPoP:` proof, or the combination should be refused.
- **Actual (.NET):** exit 0; OPTIONS, POST and PATCH carry `Authorization: Bearer DTOK` and no `DPoP:` header.
- **Likely location:** `ResumableUploadRequestHeaders.cs` `AuthorizationOf()` hard-codes `"Bearer "`; the resumable hook (`ExtensionTransferHookCatalogue.cs` line 29) runs before `DpopExtension.HookFor` (line 49), so DPoP never sees these requests.
- **Acceptance check:** each of OPTIONS, POST and PATCH carries `Authorization: DPoP DTOK` and one `DPoP:` header.

### EXT-117: az, abfs and abfss treat every all-digit or `0x…` account name as an emulator host and send the token to that bare host

- **Severity:** Medium (the token goes to whatever the bare name resolves to, e.g. via a DNS search suffix; a valid account never reaches Azure) · **Confidence:** Confirmed (2 runs) · **Area:** Azure Storage endpoint mapping. Regression from this round's EXT-105 fix.
- **Mock:** an HTTPS server on 127.0.0.1:27010 logging request heads.
- **Repro:**
  - `curl -sS -k --oauth2-bearer TOK --connect-to "::127.0.0.1:27010" "abfss://fs@0xstore/x"` → check the logged `Host`.
  - Same with `az://0xstore/ctr/b`, `az://12345678/ctr/b`, `abfss://fs@12345678/x`.
  - Without `--connect-to`: `curl -sS --oauth2-bearer TOK "az://0xstore/ctr/b"`.
  - Control: `az://acct1/ctr/b` → `Host: acct1.blob.core.windows.net`.
- **Expected:** `--extended-help` (azure-storage) uses emulator (path-style) addressing only "at an IP address or localhost". Azure account names are 3–24 lowercase letters and digits, so `0xstore`, `12345678` and `123` are valid account names (`0xstore` is not an IPv4 spelling at all). They should map to `0xstore.dfs.core.windows.net` / `12345678.blob.core.windows.net`.
- **Actual (.NET):** `Host: 0xstore` / `Host: 12345678` with `Authorization: Bearer TOK`. az URLs are re-read as account `ctr`, container `b` (`GET /ctr/b?restype=container&comp=list…`, exit 8). Without `--connect-to`: `curl: (6) Could not resolve host: 0xstore`.
- **Likely location:** `Curl.Extended.Protocol.AzureStorage.UnitLibrary/Requests/AzureStorageUrlMapping.cs`, `IsNumericIpv4Spelling()`: `StartsWith("0x")` or all-digits-and-dots is too broad. Use the port's own IPv4 host parser (at most 4 parts, valid hex/octal/decimal digits, values in range).
- **Acceptance check:** `abfss://fs@0xstore/x` logs `Host: 0xstore.dfs.core.windows.net`; `az://12345678/ctr/b` logs `Host: 12345678.blob.core.windows.net`; `abfss://fs@0x7f000001/x` still logs `Host: 0x7f000001`.

### EXT-118: socketio emit stops 1 s after any earlier event, so a later reply is silently lost (exit 0)

- **Severity:** Medium (silent data loss) · **Confidence:** Confirmed (2 runs) · **Area:** socketio emit ending. Neighbour of this round's EXT-107 fix (ADR-1338 amendment, BL-5835).
- **Mock:** a Socket.IO (Engine.IO v4 over WebSocket) server on 127.0.0.1:28918 that sends `42["hello","world"]` right after the namespace CONNECT, answers the client's emit 1.5 s later with `42["reply","ok"]`, then sends `41` (disconnect).
- **Repro:** `curl -sS -m 5 -d '["ping",1]' -w "[%{exitcode} t=%{time_total}]\n" socketio://127.0.0.1:28918/`
- **Expected:** `--extended-help`: "writes each event received as one JSON array per line until the server disconnects". So `["hello","world"]`, `["reply","ok"]`, exit 0. If a quiet window is intended, it must be documented and a missing reply should not exit 0 silently.
- **Actual (.NET):** only `["hello","world"]`, then `[0 t=1.008]`, exit 0. The server logs `ConnectionAbortedError`; the reply is never read. `--extended-help` does not mention a 1-second window.
- **Likely location:** `Curl.Extended.Protocol.SocketIo.UnitLibrary/SocketIoSession.cs`, `WriteEventAsync` (`quiet.CancelAfter(QuietAfterEcho)`): the window starts at any event, including an unsolicited welcome event.
- **Acceptance check:** the repro prints both lines, exit 0.

### EXT-119: `--resumable-upload` silently bypasses `--har`, `--record`, `-v` and `--trace-ascii`

- **Severity:** Low · **Confidence:** Confirmed (Windows twice, Linux once) · **Area:** `--resumable-upload` with diagnostic options.
- **Repro:**
  - `curl -sS --har ru.har --record rurec --resumable-upload -T up.txt -o NUL http://127.0.0.1:27020/tus; ls ru.har rurec`
  - `curl -sv --resumable-upload -T up.txt -o NUL http://127.0.0.1:27020/tus`
  - `curl -s --trace-ascii tr.txt --resumable-upload -T up.txt -o NUL http://127.0.0.1:27020/tus`
- **Expected:** `--extended-help`: har "Records each HTTP request and response"; record-replay "Records HTTP exchanges to a directory". A plain `-T`, `--segments` and oci all produce HAR entries and `-v` lines. The OPTIONS, POST and PATCH exchanges should appear (or a warning should say they cannot).
- **Actual (.NET):** exit 0; `ru.har` and `rurec` are never created; `-v` prints no `>`/`<`/`*` lines; `tr.txt` is 0 bytes; `--log-file` says `transfer 0 ended: exit 0, 0 bytes` although 6 bytes were uploaded.
- **Likely location:** the resumable hook (`ExtensionTransferHookCatalogue.cs` line 29) completes the transfer without calling `next`, so the HAR (line 39) and RecordReplay (line 46) hooks never run, and its client writes no trace.
- **Acceptance check:** the first command creates `ru.har` with 3 entries (OPTIONS, POST, PATCH) and a non-empty `rurec`; `-v` shows `> PATCH /files/1`.

### EXT-120: s3:// and gs:// rewrite an all-digit or hex bucket name into a dotted quad, so reads, writes and lists go to a different bucket

- **Severity:** Low (most real servers reject the rewritten name, but `-T` targets the wrong bucket) · **Confidence:** Confirmed (2 runs) · **Area:** s3 / gs bucket naming.
- **Mock:** an HTTPS server on 127.0.0.1:27010 logging request heads.
- **Repro:**
  - `AWS_REGION=us-east-1 curl -sS -k -u AK:SK --connect-to "::127.0.0.1:27010" -T up.txt "s3://12345678/k"`
  - `curl -sS -k --oauth2-bearer T --connect-to "::127.0.0.1:27010" "gs://0x10/k"`
- **Expected:** `--extended-help` documents `s3://bucket/key` and `gs://bucket/object`; `12345678` and `0x10` are valid bucket names. The request should target bucket `12345678` (`12345678.s3.us-east-1.amazonaws.com` or `/12345678/k`), or the port should refuse the URL.
- **Actual (.NET):** `PUT /0.188.97.78/k` with `host: s3.us-east-1.amazonaws.com`; gs sends `GET /0.0.0.16/k`; exit 0. Also `s3://[::1]/k` gives `host: [::1].s3.us-east-1.amazonaws.com`.
- **Likely location:** `Curl.Extended.Protocol.S3.UnitLibrary/Client/S3Endpoint.cs` and the gs endpoint mapping in `Curl.Extended.Protocol.GoogleCloudStorage.UnitLibrary` take the bucket from the normalised `Uri.Host`; take it from the original authority text.
- **Acceptance check:** the s3 repro logs `PUT /k` with `host: 12345678.s3.us-east-1.amazonaws.com` (or `PUT /12345678/k`), never `0.188.97.78`.

### EXT-109: `--checksum` with `-C -` hashes only the bytes received, so a correctly resumed download always fails (STILL OPEN; repro corrected)

- **Severity:** Low · **Confidence:** Confirmed (Windows twice, Linux once) · **Area:** `--checksum`. Last round's repro used a wrong expected digest; the bug is real.
- **Repro:** `head -c 1000 strong.ref > c.out` (where `strong.ref` is the full `/strong` body), then `curl -sS -C - --checksum sha256:ff36ffdcf67e8dcb0c2179256e3fafa102d05848fcdff169f7efbc81c70c545d http://127.0.0.1:27020/strong -o c.out; echo $?; cmp c.out strong.ref`
- **Expected:** `--extended-help`: "Verifies a download against an expected SHA-1 or SHA-2 digest". Without `-C` the command exits 0; the resumed file is byte-identical, so exit 0 (or refuse `--checksum` with `-C`, exit 2).
- **Actual (.NET):** `curl: (61) checksum mismatch: expected sha256:ff36…, got sha256:48a5d86ffc2ab862684ec8765ae736663c9fde5ed30fe5573125c4fc4766774b`, exit 61 (`48a5…` is the hash of bytes 1000 onward); `cmp` reports the files equal. Same with `-C 1000` and `--segments 4 -C -`.
- **Likely location:** `Curl.Extension.Checksum.UnitLibrary` transfer hook: seed the hash with the existing file prefix when the resume offset is above 0.
- **Acceptance check:** the repro exits 0; with digest `sha256:00…00` it still exits 61.

### EXT-111: `--cache-dir` naming an existing file, or a path under a file, silently caches nothing, exit 0 (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `--cache-dir`.
- **Repro:** `echo x > recfile`; run `curl -sS --cache-dir recfile http://127.0.0.1:27020/plain` twice; count GETs on the server (2). Also `--cache-dir recfile/sub`.
- **Expected:** consistent with `--cache-dir ""`, which gives `curl: (2) --cache-dir expects a non-empty path`: a message naming `--cache-dir` and the path. With a real directory the second request is served from cache (1 GET).
- **Actual (.NET):** exit 0, no message, 2 GETs.
- **Likely location:** `Curl.Extension.HttpCache.UnitLibrary/CacheDirectory.cs`.
- **Acceptance check:** the first command prints a message naming `--cache-dir` and `recfile` (exit 2 or 23, or a `Warning:` line).

### EXT-108: `mqtt5+ws://` ignores `http_proxy`, unlike `ws://` (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** proxy selection.
- **Mock:** a logging HTTP CONNECT proxy on 127.0.0.1:28051.
- **Repro:** `http_proxy=http://127.0.0.1:28051 curl -sS -m4 -d hi "mqtt5+ws://reg.test:28880/t"`; control `http_proxy=http://127.0.0.1:28051 curl -sS -m4 ws://reg.test:28880/t`
- **Expected:** like `ws`, `mcp`, `grpc`, `socketio` and `signalr`: the proxy logs `CONNECT reg.test:28880`.
- **Actual (.NET):** `curl: (6) Could not resolve host: reg.test`, exit 6, proxy log empty. The `ws` control is tunnelled; `ALL_PROXY` and `-x` work for mqtt5+ws.
- **Likely location:** `Curl.Core.UnitLibrary/ProxySelector.cs:242`: `HttpProxySchemes = ["ws","mcp","grpc","socketio","signalr"]` lacks `"mqtt5+ws"`.
- **Acceptance check:** the repro makes the proxy log `CONNECT reg.test:28880`.

### EXT-114: NATS and AMQP 0-9-1 error messages print raw control characters (STILL OPEN, unchanged)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** nats, amqp.
- **Repro:**
  - `curl -sS -m 3 -d x "nats://127.0.0.1:28222/a%0D%0Ab" 2>&1 | od -c` (no server needed)
  - RabbitMQ 4 on 127.0.0.1:28672 with user `rguest` / `rpass`: `curl -sS -m 3 -u rguest:rpass "amqp://127.0.0.1:28672/nosuchvhost%1B%5B31m/q" 2>&1 | od -c`
- **Expected:** escaped as the port's Kafka messages do, e.g. `a\x0D\x0Ab` and `\x1B`.
- **Actual (.NET):** `curl: (3) NATS subject "a<CR><LF>b" holds whitespace or an empty token` with raw CR LF; `curl: (8) AMQP server sent connection.close: reply code 530, NOT_ALLOWED - vhost nosuchvhost<ESC>[31m not found` with a raw ESC.
- **Likely location:** `Curl.Extended.Protocol.Nats.UnitLibrary/NatsSubject.cs`; `Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientMessages.cs`.
- **Acceptance check:** `od -c` shows `\x0D\x0A` and `\x1B` as text, with no raw 015/012/033 bytes inside the messages.

### EXT-097: `-m` timeouts on extension schemes report zero times; transfers ended by `-m` report `%{time_starttransfer}` 0 (STILL OPEN, wider)

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `-w` timing variables. Now also covers coaps, kafkas, amqp1s, mqtt5s, xmpps, socketio and webtransport.
- **Repro 1 (timeouts):** start a blackhole on 127.0.0.1:28950 that accepts TCP and UDP and never answers, then run `curl -sS -m 2 -o NUL -w "[%{exitcode} c=%{time_connect} t=%{time_total} ip=%{remote_ip}:%{remote_port} nc=%{num_connects}]\n" <URL>` for `coap://127.0.0.1:28950/r`, `coaps://127.0.0.1:28950/r`, `dns://127.0.0.1:28950/x.com`, `amqps://127.0.0.1:28950/%2F/q`, `rediss://127.0.0.1:28950/PING`, `stomps://127.0.0.1:28950/q`, `mqtt5s://127.0.0.1:28950/t`, `kafkas://127.0.0.1:28950/t`, `amqp1s://127.0.0.1:28950/q`, `xmpps://127.0.0.1:28950/a@b`.
- **Repro 2 (receive ended by `-m`):** NATS (`nats:2-alpine --auth s3cret`) on 127.0.0.1:28222: `(sleep 1; curl -sS -u s3cret: -d hello nats://127.0.0.1:28222/wo9) & curl -sS -m 3 -u s3cret: -o NUL -w "[pt=%{time_pretransfer} st=%{time_starttransfer} t=%{time_total} down=%{size_download}]\n" nats://127.0.0.1:28222/wo9`
- **Expected:** consistent with the port's own tftp and natss timeouts: `[28 … t=2.008 ip=127.0.0.1:28950 nc=1]`. When bytes were received, 0 < `time_starttransfer` ≤ `time_total`.
- **Actual (.NET):** coap, coaps, dns: `[28 c=0.000000 t=0.000000 ip=127.0.0.1:28950 nc=1]`. TLS schemes: `curl: (28) Connection timed out after 20xx milliseconds`, then `[28 c=0.000000 t=0.000000 ip=:-1 nc=0]`. nats: `[pt=3.012 st=0.000000 t=3.012 down=6]`; mqtt5 and socketio receive-only also `st=0`; a socketio emit reports `st = t`; webtransport against a stalled HTTP/3 server reports `t=0.000000`.
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` (`StampTimingsAndUploadSize`, `TransferTimings`).
- **Acceptance check:** coap gives `t` ≥ 2, `nc=1`, `ip=127.0.0.1:28950`; amqps gives `t` ≥ 2; the nats receive gives 0 < `st` ≤ `t`.
