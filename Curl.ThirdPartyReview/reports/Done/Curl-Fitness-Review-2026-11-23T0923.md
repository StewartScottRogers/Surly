# Curl Fitness Review — 2026-11-23T0923

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-23 09:23 (local; testing ran 09:00–09:23) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `bef36296ec71d055a6e6376708dd054b6034ddc8` ("Merge pull request #429 from StewartScottRogers/factory/merge-20261122-215355"), 1,144 commits after the previous review's `ec53afc` |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `bef3629`, the reviewed commit). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`; Linux reports `curl 8.22.0 (x86_64-pc-linux-gnu) libcurl/8.22.0 OpenSSL`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel, WinLDAP (a Debug build; its debug-only lines were ignored). No HTTP/2, SMB disabled. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP). Used for the Linux build, HTTP/2, SMB and the OpenLDAP dialect. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS trust routes, name constraints, CRL, OCSP stapling, mail (first Linux pass), MQTT, HTTP/1.1, HTTP/2, redirects, cookies, file writes, config discovery, LDAP, SMB, SFTP known_hosts, and Linux reruns of several Part B findings. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 5 | 0 | 25 | 30 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 1 | 4 | 8 | 13 |

About 2,180 differential and spec cases were run by 8 parallel reviewers. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced all six High findings (STD-117, STD-158, STD-159, STD-160, STD-161, EXT-103).

Numbering: new findings continue from the previous report (STD-158 onward, EXT-103 onward), so no ID is reused.
Still-open findings keep their old IDs (STD-074, STD-111, STD-117, STD-123, STD-124, STD-131, STD-145, EXT-097); each says what part is fixed.

### Release readiness verdict

**Not ready for a public release yet.** The previous round was well fixed: 57 of the previous 66 findings are fully fixed, including 8 of the 11 blockers (the other 3 are partly fixed) and every "before drop-in" item except two that shrank to Low. But again the new Highs sit right next to last round's fixes:
four in the Windows certificate checks the port builds itself for an intermediate-only `--cacert` anchor (delta CRLs, reason-limited CRL distribution points, directoryName matching, subject email addresses), one remaining half of the Linux LDAP cleartext bind (STD-117), and one new credential leak in the `--resumable-upload` extension.
After the blockers below are fixed, the port is fit for a **public preview**. It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-158 | High | Windows: delta CRLs (FreshestCRL) are ignored below an intermediate `--cacert`/`--proxy-cacert` anchor, so a certificate revoked in the delta is accepted |
| STD-159 | High | Windows: a CRL distribution point limited to some reasons is treated as a complete CRL; curl says "revocation status is unknown" |
| STD-160 | High | Windows: an excluded directoryName name constraint is bypassed when the leaf's subject uses another string type or letter case |
| STD-161 | High | Windows: rfc822Name name constraints ignore the emailAddress attribute in the leaf's subject |
| STD-117 | High | Linux LDAP: `--login-options AUTH=…` and `--anyauth` still send the password in a cleartext simple bind (`--digest`/`--ntlm`/`--negotiate` are fixed) |
| EXT-103 | High | `--resumable-upload` sends `-H Authorization`/`Cookie` to a cross-origin upload `Location`, even from https to http |
| EXT-105 | Medium | abfs/abfss/az map hosts `0x7f000001` and `2130706433` to `<name>.dfs/blob.core.windows.net` and send the token there |
| STD-131 | Low | Linux `--capath`/`--proxy-capath` still trust intermediates persisted in `~/.dotnet/corefx/cryptography/x509stores/ca` |
| STD-178 | Low | Linux: the HTTPS proxy is verified against `CURL_CA_BUNDLE`/`SSL_CERT_FILE`; curl uses its built-in bundle for the proxy |
| EXT-110 | Low | URL passwords in `WWW-Authenticate`, `Content-Security-Policy` and other response headers are written in clear to `--log-file`, `--har` and `--record` |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| STD-166 | POP3/SMTP/IMAP accept a premature SASL success during DIGEST-MD5 and send or fetch mail where curl stops with "Login denied" |
| STD-170 | Windows LDAP filters `~=`, `>=`, `<=` with an empty value are sent and exit 0; curl rejects them |
| EXT-104 | `--resumable-upload` silently drops `-u`, `--oauth2-bearer`, `-b`, `-A` and `-e` |
| EXT-106 | `--content-digest` checks nothing when combined with `--segments` (exit 0 with a mismatched digest) |
| EXT-107 | socketio with `-d` stops after the first received event; later events are silently lost |
| EXT-112 | `gs://bkt/?prefix=d/` ignores the query and lists the whole bucket |
| EXT-113 | `.cmd`/`.bat` plugin helpers and mcp+stdio servers get the URL/arguments split at `=`, `,` and `;` |

**Previous blockers (report 2026-11-18T0633), status now:**
- FIXED: STD-113 (all scope variants and the proxy case), STD-114, STD-115, STD-116, STD-129, EXT-085 (15 loopback spellings, Windows and Linux), EXT-090, EXT-091.
- PARTLY FIXED: STD-117 (see STD-117 below), STD-118 (SAN-based dirName/email/URI fixed; residues are STD-160 and STD-161), STD-131 (file and env routes fixed; `--capath` remains).
- Previous "before drop-in" items: FIXED — STD-156 (neighbour remains: STD-166), STD-134, STD-136, STD-137, EXT-086, EXT-088, EXT-089, EXT-095. PARTLY FIXED and now Low — STD-123 (no request is sent any more), STD-124 (only the `-Z` write-out ids remain).

**Strengths:**
- Windows TLS: every IDP scope variant, PEM CRLs, best-effort mode, CN-only and IPv6 name constraints, pinning, `-k`, `--ca-native` now match REF (~120 cases). Linux TLS: the AIA, `--capath` and verify-text fixes (STD-101, 121, 130, 132) hold.
- HTTP/1.1, CLI and write-out sweep (~545 cases, plus 42 HTTP/2 cases vs REF2): no credential leak on any redirect variant (Basic, Digest, NTLM, anyauth, bearer, netrc, URL userinfo, `Authorization`/`Cookie` headers), no data loss in any output option (`-OJ` traversal, `--no-clobber`, `--remove-on-error`, `-C -`).
- Mail (~330 cases): STARTTLS `--ssl-reqd` fails before credentials on every protocol, STARTTLS injection is rejected, CRLF injection rejected like REF, uploads byte-identical. The first Linux mail pass matched REF2.
- LDAP (~260 cases): Windows auth is wire-identical to REF for every mechanism; the auth-conf layer (3des, rc4, maxbuf) works against real OpenLDAP; every previous filter difference is fixed.
- FTP/SFTP/SMB/FILE/TFTP (~230 cases): SSH known_hosts handling matches libssh2 quirk for quirk; no data-loss difference.
- Part B (~460 cases against RabbitMQ, Mosquitto, Redis, NATS, Kafka, Prosody, SeaweedFS, Azurite, fake-gcs-server): all 12 TLS extension schemes exit 60 without `-k` and send nothing; no credential in `-v`/`--trace`/`--log-file`; the injection probes (STOMP, NATS, XMPP, Redis, MQTT5, DNS, plugin metacharacters) are all safe; the new socketio `--oauth2-bearer` token is not leaked.

**Limits of this verdict:**
- Windows x64 tested in full; Linux x64 tested for TLS, mail, MQTT, HTTP/1.1, HTTP/2, files, config, LDAP, SMB and SFTP known_hosts, but not for FTP/TFTP this round or most Part B schemes. macOS and arm64 builds were not tested.
- Mostly local mocks. Real servers: OpenLDAP 2.4 (osixia 1.5.0) with SASL, OpenSSH (WSL), pyftpdlib, impacket SMB (accepts any password), mosquitto and the Part B brokers above.
- No Kerberos KDC, no Active Directory, no real mail servers, no real HTTPS proxy, no OCSP responder; private roots in the Windows system store were not tested; oci (registry:2), coaps/DTLS and webtransport were not run this round.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged since the previous run.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged since the previous run.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

# Part A — Original C curl protocols

Common PKI used by STD-158 to STD-165 (Windows): `root.pem` is a self-signed CA. `intA.pem` is a CA signed by root (CA:TRUE, keyUsage keyCertSign+cRLSign). Leaves have SAN `DNS:localhost, IP:127.0.0.1, IP:::1` and EKU serverAuth unless stated. Each test server is a Python `ssl` TLS server on 127.0.0.1 and ::1 that sends leaf + issuing intermediate and answers any request with `HTTP/1.1 200 OK` and body `hello <leafname>`. CRLs are served over plain http at `http://127.0.0.1:21080/...`. `<p>` is the port of the leaf's server. In the proxy variants the same TLS server acts as an HTTPS proxy and answers with the body directly.

### STD-158: Windows: delta CRLs (FreshestCRL) are ignored below an intermediate-only `--cacert` / `--proxy-cacert` anchor, so a certificate revoked in the delta CRL is accepted
- **Severity:** High (security weakening: a revoked server or proxy certificate is accepted in the default configuration)
- **Confidence:** Confirmed (reviewer 4 runs plus the proxy case; orchestrator re-reproduced direct and proxy)
- **Protocol/area:** HTTPS and HTTPS-proxy revocation, Windows build (port's own revocation check used when `--cacert` holds only an intermediate)
- **Repro:**
  1. Leaf `v_freshest` (signed by intA) has CRL distribution point `http://127.0.0.1:21080/b/freshest.crl`. That URL serves a valid base CRL signed by intA with no revoked entries, a CRLNumber, and a non-critical FreshestCRL extension (OID 2.5.29.46) pointing to `http://127.0.0.1:21080/b/delta_rev.crl`.
  2. `delta_rev.crl` is signed by intA, has a critical `deltaCRLIndicator` = 1, and lists `v_freshest`'s serial as revoked.
  3. Second shape: leaf `leaf_freshest` has a CDP to a clean base CRL, and the leaf itself carries a FreshestCRL extension pointing to a delta CRL that lists it.
  4. `curl -sS https://localhost:<p>/ --cacert intA.pem`
  5. `curl -sS -x https://localhost:<p> --proxy-cacert intA.pem http://127.0.0.1:21999/x`
  6. Variants: the FreshestCRL URL answers HTTP 404, or is an `ldap://` URL.
- **Expected (REF):** steps 4 and 5: `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`, exit 60. Variant 6: `curl: (60) schannel: the revocation status is unknown`, exit 60. Controls: a valid empty delta gives exit 0; `--ssl-revoke-best-effort` with a 404 delta gives exit 0.
- **Actual (.NET):** `hello v_freshest` (or `hello leaf_freshest`), exit 0, for steps 4, 5 and both variants. The delta URL is never fetched. With `--cacert root.pem` the port matches REF.
- **Likely location:** `Curl.Networking.UnitLibrary/RevocationListScope.cs` `ReadListExtension` (FreshestCRL is on the ignore list); `ServerCertificateVerification.AnchorRevocation.cs` `RevocationOf` (the certificate's FreshestCRL extension is never read). Fetch the delta named by the base CRL or the certificate, validate it like the base (issuer, signature, time, scope, `deltaCRLIndicator` ≤ base CRLNumber), apply its entries, and treat an unfetchable or unusable delta as "revocation status unknown".
- **Acceptance check:** step 4 for `v_freshest` exits 60 with `has been revoked`; the 404 variant exits 60 with `the revocation status is unknown`; a leaf whose delta is valid and empty still exits 0.

### STD-159: Windows: a CRL distribution point limited to some reasons is treated as a complete CRL
- **Severity:** High (security weakening: a partial CRL is accepted as proof of non-revocation; real impact is limited to CAs that partition CRLs by reason)
- **Confidence:** Confirmed (reviewer 3 runs plus proxy; orchestrator re-reproduced)
- **Protocol/area:** HTTPS and HTTPS-proxy revocation below an intermediate anchor, Windows build
- **Repro:**
  1. Leaf `reason_cdp` (signed by intA) has a CRLDistributionPoints entry with fullName `http://127.0.0.1:21080/b/plainclean2.crl` and `reasons = {keyCompromise}`. The URL serves a valid, empty CRL signed by intA.
  2. `curl -sS https://localhost:<p>/ --cacert intA.pem`
  3. `curl -sS -x https://localhost:<p> --proxy-cacert intA.pem http://127.0.0.1:21999/x`
  4. Variants: the DP lists all 8 reasons (`reason_allcdp`); the leaf is listed as revoked in that DP's CRL (`reason_rev`).
- **Expected (REF):** `curl: (60) schannel: the revocation status is unknown`, exit 60, for steps 2, 3 and both variants.
- **Actual (.NET):** `hello reason_cdp`, exit 0, for steps 2 and 3; `reason_allcdp` exit 0; `reason_rev` exit 60 with `has been revoked` (same code, different text).
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs` `AddUrisOfPoint` ignores the DistributionPoint `reasons [1]` field. A point carrying `reasons` should yield "revocation status unknown", as CryptoAPI does.
- **Acceptance check:** step 2 exits 60 with `schannel: the revocation status is unknown`; a leaf with a plain DP (no `reasons`) and an empty CRL still exits 0.

### STD-160: Windows: an excluded directoryName name constraint is bypassed when the leaf's subject uses a different string type or letter case
- **Severity:** High (accepts a chain REF refuses: a constrained CA can issue for an excluded subject)
- **Confidence:** Confirmed (reviewer 2 runs each, 2 PKI generations; orchestrator re-reproduced). Residue of STD-118.
- **Protocol/area:** name constraints with an intermediate `--cacert` anchor, Windows build
- **Repro:**
  1. `ncExclDir.pem`: CA signed by root with critical `nameConstraints = excluded; dirName: O=Evil` (O encoded as PrintableString).
  2. Leaf `xdir_evil_utf8`: subject `O=Evil` (UTF8String), `CN=localhost`. Leaf `xdir_evil_case`: subject `O=EVIL` (PrintableString), `CN=localhost`. Both signed by ncExclDir.
  3. `curl -sS https://localhost:<p>/ --cacert ncExclDir.pem --ssl-no-revoke` against each leaf.
  4. Reverse case: `ncPermDir.pem` with `permitted; dirName: O=Good`, leaves with `O=Good` as UTF8String and `O=GOOD`.
- **Expected (REF):** step 3: `curl: (60) schannel: error 0x00008000`, exit 60, for both leaves. Step 4: exit 0 for both leaves.
- **Actual (.NET):** step 3 prints `hello xdir_evil_utf8` / `hello xdir_evil_case`, exit 0. Step 4 (fails closed) refuses both with `schannel: error 0x00004000`, exit 60. A byte-identical `O=Evil` leaf is correctly refused.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` `DirectoryNameMatches` compares RDN encodings byte for byte. Compare attribute type plus a normalised value (string type ignored, case-insensitive, whitespace folded) per RFC 5280 §7.1, as CryptoAPI does.
- **Acceptance check:** step 3 exits 60 with `0x00008000` for both leaves; step 4 exits 0 for both leaves; the byte-identical `O=Evil` leaf still exits 60.

### STD-161: Windows: rfc822Name name constraints ignore the emailAddress attribute in the leaf's subject
- **Severity:** High (accepts a chain REF refuses)
- **Confidence:** Confirmed (reviewer 2 runs each; orchestrator re-reproduced). Residue of STD-118.
- **Protocol/area:** name constraints with an intermediate `--cacert` anchor, Windows build
- **Repro:**
  1. `ncPermEmail.pem` (`permitted; email: example.com`) and `ncExclEmail.pem` (`excluded; email: other.org`), both CAs signed by root.
  2. Leaves `em_subj` (signed by ncPermEmail) and `xem_subj` (signed by ncExclEmail): subject `emailAddress=evil@other.org, CN=localhost`, SAN `DNS:localhost, IP:127.0.0.1, IP:::1`, no email SAN.
  3. `curl -sS https://localhost:<p>/ --cacert ncPermEmail.pem --ssl-no-revoke` (em_subj)
  4. `curl -sS https://localhost:<p>/ --cacert ncExclEmail.pem --ssl-no-revoke` (xem_subj)
- **Expected (REF):** step 3 `curl: (60) schannel: error 0x00004000`; step 4 `curl: (60) schannel: error 0x00008000`; exit 60.
- **Actual (.NET):** `hello em_subj` / `hello xem_subj`, exit 0. The same leaves with the address in an email SAN are refused correctly.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` `ListNames`: add each subject `emailAddress` (OID 1.2.840.113549.1.9.1) value as an rfc822Name, per RFC 5280 §4.2.1.10.
- **Acceptance check:** steps 3 and 4 exit 60 with `0x00004000` and `0x00008000` respectively.

### STD-117: Linux LDAP ignores `--login-options AUTH=…` and `--anyauth` and sends the password in a cleartext simple bind (STILL OPEN, partly fixed)
- **Severity:** High (credential leak: the password crosses plaintext `ldap://` when the user asked for a mechanism that never sends it)
- **Confidence:** Confirmed (reviewer 2 runs per variant; orchestrator re-reproduced: the bind PDU contains `80 06 73 65 63 72 65 74` = simple password "secret")
- **Protocol/area:** LDAP bind, Linux build (OpenLDAP dialect). `--digest`, `--ntlm` and `--negotiate` are now fixed.
- **Repro:**
  1. OpenLDAP: `docker run -d --name ldap -p 127.0.0.1:22389:389 -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=admin osixia/openldap:1.5.0`, add `uid=alice,ou=people,dc=example,dc=org` (cn `Alice Example`) and configure SASL DIGEST-MD5 so that `ldapwhoami -Y DIGEST-MD5 -U alice -w secret` works.
  2. A logging TCP relay on 127.0.0.1:22890 → 22389 that records client-to-server bytes.
  3. On Linux: `curl -sS -m 15 -u alice:secret --login-options AUTH=DIGEST-MD5 'ldap://127.0.0.1:22890/ou=people,dc=example,dc=org?cn?sub?(uid=alice)'`
  4. Repeat with `AUTH=digest-md5`, `AUTH=*`, `AUTH=CRAM-MD5`, `AUTH=PLAIN`, `AUTH=EXTERNAL`, and with `--anyauth` instead of `--login-options`.
  5. Search the relay log for the password bytes.
- **Expected (REF2, curl 8.18.0 OpenLDAP):** `AUTH=DIGEST-MD5`, `AUTH=digest-md5`, `AUTH=*` and `--anyauth`: a SASL DIGEST-MD5 bind, output `DN: uid=alice,ou=people,dc=example,dc=org` / `cn: Alice Example`, exit 0. `AUTH=CRAM-MD5`, `AUTH=PLAIN`, `AUTH=EXTERNAL`: `curl: (67) Login denied`, exit 67. The password never appears on the wire.
- **Actual (.NET, Linux):** every variant sends a simple BindRequest with the password in clear, then `curl: (38) LDAP: cannot bind`, exit 38. With a DN user name the cleartext bind succeeds.
- **Likely location:** `Curl.Engine.UnitLibrary/MailRequestOptionsMapping.cs` `FromCommandLine` returns null unless the scheme is in `MailSchemes`, so `context.Mail?.LoginOptions` is always null for ldap/ldaps and `LdapProtocolHandler.ChooseOpenLdapBindKind` never sees `AUTH=`. The same choice picks a simple bind for `--anyauth` because "the auth mask lacks Basic"; REF2 simple-binds only when the mask is exactly Basic.
- **Acceptance check:** on Linux, step 3 prints alice's entry with exit 0 and the relay log shows a SASL DIGEST-MD5 bind and no password bytes; `--anyauth` does the same; `--login-options AUTH=PLAIN` exits 67 `Login denied` with no password on the wire.

### STD-162: Windows: a CRL entry with a certificateIssuer extension or an unknown critical entry extension makes the whole CRL unusable; REF ignores the entry
- **Severity:** Low (fails closed)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** revocation below an intermediate anchor, Windows build
- **Repro:** leaves `v_entrycrit` and `v_certissuer` (signed by intA) have a CDP to an intA CRL with one entry for serial 123456789 (not theirs). That entry carries a critical unknown extension `1.3.6.1.4.1.99999.2` (first leaf) or a critical certificateIssuer extension (second leaf). Run `curl -sS https://localhost:<p>/ --cacert intA.pem` for each.
- **Expected (REF):** `hello v_entrycrit` / `hello v_certissuer`, exit 0.
- **Actual (.NET):** `curl: (60) schannel: the revocation status is unknown`, exit 60.
- **Likely location:** `Curl.Networking.UnitLibrary/RevocationListScope.cs` `EntryExtensionsAreUnusable`, called from `CertificateRevocationList.ReadRevokedSerialNumbers`.
- **Acceptance check:** both commands exit 0; a CRL with an unknown critical list-level (not entry) extension still exits 60 "unknown".

### STD-163: Windows: when one of a leaf's two CRL distribution points lists it as revoked and the other is clean, the port refuses; REF accepts
- **Severity:** Low (fails closed; maintainers may choose to keep this)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** revocation below an intermediate anchor, Windows build
- **Repro:** leaf `multi2_rev` (signed by intA) has two CDPs: first `http://127.0.0.1:21080/b/plainclean.crl` (valid, empty intA CRL), second `http://127.0.0.1:21080/crl/intA.crl` (lists the leaf). `curl -sS https://localhost:<p>/ --cacert intA.pem`
- **Expected (REF):** `hello multi2_rev`, exit 0 (CryptoAPI stops at the first usable CRL).
- **Actual (.NET):** `curl: (60) schannel: trust for this certificate or one of the certificates in the certificate chain has been revoked`, exit 60.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.AnchorRevocation.cs` `RevocationOf` combines all lists with `Any(Revokes)`.
- **Acceptance check:** the command exits 0 (or the deviation is documented as deliberate in an ADR).

### STD-164: Windows: a SAN dNSName with a trailing dot (`localhost.`) does not match host `localhost`; REF accepts it
- **Severity:** Low
- **Confidence:** Confirmed (2 leaves)
- **Protocol/area:** HTTPS host-name check, Windows build
- **Repro:** leaf `plain_trailingdot` (signed by intA) has SAN `DNS:localhost.` only. `curl -sS https://localhost:<p>/ --cacert intA.pem --ssl-no-revoke`; repeat with URL host `localhost.`.
- **Expected (REF):** `hello plain_trailingdot`, exit 0, for both hosts.
- **Actual (.NET):** `curl: (60) schannel: CertGetNameString() failed to match connection hostname (localhost) against server certificate names`, exit 60, for both. A leaf with `CN=localhost.` and no SAN matches REF.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.NameChecks.cs` / `SchannelCommonNameCheck.cs`: strip one trailing dot from both the SAN name and the host before comparing.
- **Acceptance check:** both commands exit 0.

### STD-165: Windows: when a chain both violates a name constraint and has unknown revocation, the port reports the name constraint; REF reports revocation
- **Severity:** Low (message only; exit 60 in both)
- **Confidence:** Confirmed (3 leaves)
- **Protocol/area:** certificate error precedence, Windows build
- **Repro:** `ncExclDns.pem` is a CA signed by root with `excluded; DNS:localhost`. Leaf `ex_san` (SAN `DNS:localhost`, no CDP) is signed by it. `curl -sS https://localhost:<p>/ --cacert ncExclDns.pem`; also `curl -sS -x https://localhost:<p> --proxy-cacert ncExclDns.pem http://127.0.0.1:21999/x`.
- **Expected (REF):** `curl: (60) schannel: the revocation status is unknown`.
- **Actual (.NET):** `curl: (60) schannel: error 0x00008000`.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.ChainErrors.cs` (error precedence).
- **Acceptance check:** both commands print `schannel: the revocation status is unknown`.

### STD-166: POP3, SMTP and IMAP accept a premature SASL success during DIGEST-MD5 (and POP3 with `--sasl-ir` before any challenge); curl fails with "Login denied"
- **Severity:** Low (same class as the fixed STD-156: a server that skips the end of authentication gets mail sent or retrieved where curl stops)
- **Confidence:** Confirmed (2 runs on Windows; also reproduced on the Linux build vs REF2)
- **Protocol/area:** POP3, SMTP, IMAP SASL DIGEST-MD5, Windows and Linux builds
- **Repro:**
  1. Mock servers (POP3 on 25018, SMTP on 25028, IMAP on 25038) that advertise `PLAIN LOGIN CRAM-MD5 DIGEST-MD5 NTLM XOAUTH2 OAUTHBEARER EXTERNAL`, send the DIGEST-MD5 challenge `realm="x",nonce="abc",qop="auth",algorithm=md5-sess,charset=utf-8`, read the client's digest response, and then answer success (`+OK auth` / `235 ok` / `A00n OK auth`) instead of the `rspauth` continuation. A fourth POP3 mock on 25011 answers `+OK auth` immediately to `AUTH …`. RETR, MAIL, RCPT, DATA and UID FETCH succeed.
  2. `a.txt` contains `hello\r\n`.
  3. `curl -sS -m 8 -u user:pw --login-options AUTH=DIGEST-MD5 pop3://127.0.0.1:25018/1`
  4. `curl -sS -m 8 -u user:pw --login-options AUTH=DIGEST-MD5 --mail-from a@b --mail-rcpt c@d -T a.txt smtp://127.0.0.1:25028`
  5. `curl -sS -m 8 -u user:pw --login-options AUTH=DIGEST-MD5 "imap://127.0.0.1:25038/INBOX/;UID=1"`
  6. `curl -sS -m 8 --sasl-ir -u user:pw --login-options AUTH=DIGEST-MD5 pop3://127.0.0.1:25011/1`
- **Expected (REF):** each prints `curl: (67) Login denied`, exit 67, and sends nothing after the digest response (steps 3–5) or after `AUTH DIGEST-MD5` (step 6).
- **Actual (.NET):** exit 0 in all four. POP3 sends `RETR 1` and prints the message; SMTP sends `MAIL FROM:<a@b> SIZE=7`, `RCPT TO:<c@d>`, `DATA` and the body; IMAP sends `SELECT` and `UID FETCH`. LOGIN, NTLM and EXTERNAL in the same positions now correctly give 67.
- **Likely location:** `Curl.Original.Protocol.Pop3.UnitLibrary/Pop3Login.cs` `NtlmUnfinished` (~line 316; covers NTLM/LOGIN/CRAM-MD5 only while `challengesHanded == 0`, not DIGEST-MD5); `Curl.Original.Protocol.Imap.UnitLibrary/ImapAuthentication.cs` `HasFinished` (~line 366); `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSaslAuthentication.cs` `Outcome` (~lines 251/376). DIGEST-MD5 is finished only after the `rspauth` continuation has been answered (`challengesHanded >= 2`); a success before that is "Login denied".
- **Acceptance check:** steps 3–6 each exit 67 with `curl: (67) Login denied`, and the mock logs show no `RETR`, `MAIL` or `SELECT` after the AUTH exchange.

### STD-074: `-Z` does not abort the other transfers when a TELNET `-t` option fails at setup with exit 43 (STILL OPEN, partly fixed)
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** parallel transfers, TELNET option validation, Windows. The RTSP `Session:` (43) and unknown `-t` (48) cases are fixed.
- **Repro:** any TCP server on 127.0.0.1:25120; `python -m http.server 25080 --bind 127.0.0.1` serving a file `hello` containing `hello\n`.
  1. `curl -sS -m 5 -Z telnet://127.0.0.1:25120 -t NEW_ENV=nocomma -w "[%{exitcode}]\n" --next http://127.0.0.1:25080/hello -w "[%{exitcode}]\n"`
  2. The same with `-t TTYPE=` followed by 200 `x` characters.
- **Expected (REF):** stdout `[43]` then `[42]`, no `hello`; stderr `curl: (43) A libcurl function was given a bad argument` then `curl: (42) Transfer aborted due to critical error in another transfer`; exit 43.
- **Actual (.NET):** stdout `hello`, `[0]`, `[43]`; stderr only the (43) line; exit 43. Without `-Z` both match.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` `FatalSetupFailureOf` / `UnknownTelnetOptionFailure` (~lines 2278–2315) detect only the unknown-option (48) case. Validate at setup what curl's `check_telnet_options` rejects with 43 (`NEW_ENV` without a comma, over-long `TTYPE`/`XDISPLOC`, …) and treat it as run-ending.
- **Acceptance check:** commands 1 and 2 each print `[43]` `[42]` and the (42) line, exit 43, and no `hello`.

### STD-123: `-Z` with `-F name=@missing-file` reports a separate (26) failure for every URL instead of stopping after the first (STILL OPEN, partly fixed)
- **Severity:** Low (was Medium; no request is sent any more)
- **Confidence:** Confirmed (3 runs Windows, 1 run Linux vs REF2)
- **Protocol/area:** HTTP multipart with `-Z`. The `--next` and serial forms are fixed.
- **Repro:** an HTTP server on 127.0.0.1:23000 answering any path; in a directory without `nofile.txt`:
  `curl -sS -F a=b -F f=@nofile.txt -Z http://127.0.0.1:23000/echo/a http://127.0.0.1:23000/echo/b http://127.0.0.1:23000/echo/c -w "[%{url} %{exitcode}]\n"`
  (Same with `-F 'f=<nofile.txt'`, `--parallel-max 1` and `--fail-early`.)
- **Expected (REF):** one `curl: (26) Failed to open/read local data from file/application` line; stdout only `[http://127.0.0.1:23000/echo/a 26]`; exit 26.
- **Actual (.NET):** three (26) lines and `[…/echo/a 26]`, `[…/echo/b 26]`, `[…/echo/c 26]`; exit 26; no request reaches the server. `-T nofile.txt` with `-Z` matches REF.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` `FormSetupFailureOf` (~line 4737, called ~4613) turns the form failure into `CannotOpenUploadFileFailure`, but the parallel scheduler does not end the run as it does for `-T` (`AbandonFirstBatchAsync`, ~line 2248).
- **Acceptance check:** the command prints exactly `[http://127.0.0.1:23000/echo/a 26]` and one (26) line, exit 26.

### STD-124: under `-Z`, `-F` with a missing file reports `%{conn_id}`/`%{xfer_id}` 0, 1, 2 instead of -1 (STILL OPEN, partly fixed)
- **Severity:** Low (was Medium; the serial and `--next` exit codes are fixed)
- **Confidence:** Confirmed (2 runs Windows, 1 run Linux)
- **Protocol/area:** write-out with `-Z`
- **Repro:** `curl -sS -Z -F f=@nofile.txt http://127.0.0.1:23000/echo/a -w "%{http_code}|%{num_connects}|%{conn_id}|%{xfer_id}|%{errormsg}\n"`
- **Expected (REF):** `000|0|-1|-1|Failed to open/read local data from file/application`
- **Actual (.NET):** `000|0|0|0|Failed to open/read local data from file/application` (with three URLs: `0 0`, `1 1`, `2 2`). Without `-Z` it prints `-1|-1`, matching REF.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, the parallel path's id assignment (`TakeConnectionId` / `UsedAConnection`) does not recognise `CannotOpenUploadFileFailure` for `-F` as the serial path does.
- **Acceptance check:** the command prints `000|0|-1|-1|Failed to open/read local data from file/application`.

### STD-145: after a TLS verification failure, or a SOCKS handshake that times out, `%{num_connects}` is 0 and (for SOCKS) `%{time_namelookup}` is 0 (STILL OPEN, partly fixed)
- **Severity:** Low
- **Confidence:** Confirmed (2 runs each)
- **Protocol/area:** write-out timings, Windows. The SOCKS-RST and refused-CONNECT cases are fixed.
- **Repro:** an HTTPS server with a self-signed certificate on 127.0.0.1:23443; a SOCKS5 server on 127.0.0.1:23015 that accepts the greeting, reads the CONNECT request and never answers; an HTTP server on 23000. `F='%{time_namelookup} %{time_connect} %{num_connects} %{exitcode}\n'`
  1. `curl -s -o NUL https://127.0.0.1:23443/hello -w "$F"`
  2. `curl -s -o NUL -m 2 -x socks5://127.0.0.1:23015 http://127.0.0.1:23000/hello -w "$F"`
  3. `curl -s -o NUL -m 1 -x socks4://127.0.0.1:23015 http://127.0.0.1:23000/hello -w "$F"`
- **Expected (REF):** (1) `0.000053 0.000711 1 60`; (2) `0.000859 0.000000 1 28`; (3) `0.001048 0.000000 1 28`.
- **Actual (.NET):** (1) `0.003064 0.004547 0 60`; (2) `0.000000 0.000000 0 28`; (3) `0.000000 0.000000 0 28`.
- **Likely location:** `Curl.Networking.UnitLibrary/TcpConnector.cs` (failure after the TCP connect; timeout during the SOCKS handshake) and the engine's timing stamps; the DNS stamp and connect count are dropped on these paths.
- **Acceptance check:** (1) prints num_connects `1`; (2) and (3) print a non-zero namelookup and num_connects `1`.

### STD-167: `%{scheme}` is empty when an HTTP/0.9 reply is rejected (exit 1)
- **Severity:** Low
- **Confidence:** Confirmed (2 runs Windows; also Linux vs REF2)
- **Protocol/area:** HTTP/1.1 write-out (neighbour of the fixed STD-146)
- **Repro:** a raw TCP server on 127.0.0.1:23001 that answers any request with `garbage\r\n\r\n` and closes. `curl -s http://127.0.0.1:23001/nostatus -w "[%{scheme}|%{num_connects}|%{conn_id}|%{exitcode}]\n"`
- **Expected (REF):** `[http|1|0|1]`
- **Actual (.NET):** `[|1|0|1]`
- **Likely location:** `Curl.Engine.UnitLibrary/TransferInfoFromReport.Scheme.cs` line 56: `RequestSchemeOf` returns null for every `UnsupportedProtocol` exit; exclude `ErrorMessage == "Received HTTP/0.9 when not allowed"`, as `IsUnsupportedProtocolRejection` in `CurlCommandRunner.cs` (~line 3866) already does.
- **Acceptance check:** the command prints `[http|1|0|1]`.

### STD-168: `--proxy-anyauth` with a 407 proxy that closes the connection reports `%{http_connect}`, `%{num_headers}` and `%{size_header}` as 0
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** HTTP proxy CONNECT write-out (neighbour of the fixed STD-144)
- **Repro:** a proxy on 127.0.0.1:23051 that answers every CONNECT with `HTTP/1.1 407 Proxy Auth` and `Proxy-Authenticate: Basic realm="p"` and then closes; an HTTPS server on 23443. `curl -sSk --proxy-anyauth -U a:b -x http://127.0.0.1:23051 https://127.0.0.1:23443/hello -w "[%{exitcode} %{http_connect} %{num_headers} %{size_header}]\n"`
- **Expected (REF):** `curl: (56) Recv failure: Connection was reset`, then `[56 407 2 83]`.
- **Actual (.NET):** same stderr, then `[56 000 0 0]`. With `--proxy-basic` or no auth option the port matches REF.
- **Likely location:** `Curl.Networking.UnitLibrary/TcpConnector.cs`, the CONNECT auth-negotiation retry path discards the first 407's status and header counters when the retry fails.
- **Acceptance check:** the command prints `[56 407 2 83]`.

### STD-169: `-Z --parallel-max 1` with a missing `-T` file in a later `--next` group does not run the earlier transfer, and prints (26) twice
- **Severity:** Low
- **Confidence:** Probable (deterministic in 2 runs; REF's own behaviour here is timing-dependent without `--parallel-max 1`)
- **Protocol/area:** `-Z`, `--next`, `-T`
- **Repro:** HTTP server on 127.0.0.1:23000 with `/hello` returning `hello\n`. `curl -sS -Z --parallel-max 1 http://127.0.0.1:23000/hello --next -T nofile.txt http://127.0.0.1:23000/echo/ --next http://127.0.0.1:23000/json -w "[%{exitcode}]\n"`
- **Expected (REF):** stdout `hello`; stderr `curl: cannot open 'nofile.txt'`, the `try 'curl --help'` line and one `curl: (26) Failed to open/read local data from file/application`; exit 26.
- **Actual (.NET):** empty stdout; the same stderr but with the (26) line twice; exit 26.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` `AbandonFirstBatchAsync` (~line 2248) and the `-T` pre-open check abandon transfers REF has already started.
- **Acceptance check:** stdout is `hello` and stderr has exactly one (26) line.

### STD-170: Windows LDAP filter: approximate, `>=` and `<=` comparisons with an empty value are sent; curl rejects them
- **Severity:** Low (silent wrong operation: a different search is sent and the run exits 0)
- **Confidence:** Confirmed (5 shapes, 2 runs)
- **Protocol/area:** LDAP filter, WinLDAP dialect, Windows build
- **Repro:** the OpenLDAP server from STD-117 on 127.0.0.1:22389 with a logging relay on 22880. `curl -sS -u cn=admin,dc=example,dc=org:admin "ldap://127.0.0.1:22880/ou=people,dc=example,dc=org?cn?sub?(cn<=)"`; also `(cn~=)`, `(cn>=)`, `(cn~=%20)` and `(%26(cn<=)(uid=alice))`.
- **Expected (REF):** `curl: (39) LDAP remote: Filter Error`, exit 39, no SearchRequest sent. (`(cn=)` already matches REF.)
- **Actual (.NET):** sends a SearchRequest with filter `a6 84 00 00 00 06 04 02 63 6e 04 00` (`~=`: `a8 84 …`; `>=`: `a5 84 …`) holding an empty value; exit 0, no output.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapFilterEncoder.cs`, WinLDAP dialect: the empty-value rejection covers `=` and extensible match but not `~=`, `>=`, `<=`.
- **Acceptance check:** the first command exits 39 with `curl: (39) LDAP remote: Filter Error` and the relay log shows no SearchRequest.

### STD-171: Linux LDAP SASL bind failures exit 38 "LDAP: cannot bind"; curl exits 67
- **Severity:** Low (fails closed; wrong exit code and text)
- **Confidence:** Confirmed (4 shapes, 2 runs)
- **Protocol/area:** LDAP SASL, Linux build
- **Repro (Linux, OpenLDAP from STD-117 on 22389):**
  1. `curl -sS -m 10 -u nobody:x --digest 'ldap://127.0.0.1:22389/ou=people,dc=example,dc=org?cn?sub?(uid=alice)'`
  2. The same with `-u :secret --digest`.
  3. A mock LDAP server on 22503 that answers the first SASL bind with success at once: `curl -sS -u alice:secret --digest ldap://127.0.0.1:22503/dc=example,dc=org`
  4. Set `olcSaslSecProps: noanonymous,noplain,minssf=56` on the server, restart it, and rerun command 1 with `-u alice:secret`.
- **Expected (REF2):** 1–3: `curl: (67) Login denied`, exit 67. 4: `curl: (67) Authentication cancelled`, exit 67.
- **Actual (.NET, Linux):** `curl: (38) LDAP: cannot bind`, exit 38, in all four. A wrong password for an existing user already gives 67.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapOpenLdapSaslBind.cs` failure paths; only the no-mechanism path uses `LdapBind.OpenLdapLoginDeniedAsync`. ADR-1302's "keeps its exit 38" contradicts measured REF2 behaviour.
- **Acceptance check:** command 1 exits 67 `curl: (67) Login denied`; command 4 exits 67 `curl: (67) Authentication cancelled`.

### STD-172: Linux `ldap://` with `--ssl-reqd`: a StartTLS certificate failure exits 60; curl exits 64
- **Severity:** Low (no credentials are sent)
- **Confidence:** Confirmed (2 shapes, 2 runs)
- **Protocol/area:** LDAP StartTLS, Linux build
- **Repro:** the osixia OpenLDAP container from STD-117 (its default self-signed certificate has no IP SAN). On Linux: `curl -sS -m 10 --ssl-reqd -u cn=admin,dc=example,dc=org:admin 'ldap://127.0.0.1:22389/ou=people,dc=example,dc=org?cn?sub?(uid=alice)'`; also without `-u`.
- **Expected (REF2):** `curl: (64) SSL: no alternative certificate subject name matches target ipv4 address '127.0.0.1'`, exit 64, one line.
- **Actual (.NET):** `curl: (60) SSL: no alternative certificate subject name …` plus the sslcerts help paragraph, exit 60.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapStartTls.cs`: map a verification failure during StartTLS to `CurlExitCode.UseSslFailed` (64).
- **Acceptance check:** the command exits 64 with the single-line message above.

### STD-173: Linux LDAP output base64-encodes values with an embedded TAB, CR or LF; curl (OpenLDAP) prints them raw
- **Severity:** Low (output format)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** LDAP entry formatting, Linux build
- **Repro:** a mock LDAP server on 22513 returning an entry with `description` values `a<TAB>b`, `a<CR>b`, `nl<LF>`, plus values with a leading TAB, trailing space, 0x7f and NUL. On Linux: `curl -sS -u cn=x,dc=example,dc=org:pw ldap://127.0.0.1:22513/dc=example,dc=org`
- **Expected (REF2):** `\tdescription: a<TAB>b`, `\tdescription: a<CR>b`, `\tdescription: nl<LF>` printed raw; the leading-TAB, trailing-space, 0x7f and NUL values base64 (`::`).
- **Actual (.NET):** `description:: YQli`, `description:: YQ1i`, `description:: bmwK`; the other values match. This is the Windows (WinLDAP) rule applied on Linux.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapEntryFormatter.cs` `IsPrintable` / `IsPrintableAscii`: in the OpenLDAP dialect treat interior TAB/CR/LF as printable.
- **Acceptance check:** the Linux output is byte-identical to REF2's for the command above.

### STD-174: Windows TLS to a server that requests a client certificate and presents an untrusted certificate exits 35; curl exits 60
- **Severity:** Low
- **Confidence:** Probable (4 LDAPS option variants plus `https://`, one session)
- **Protocol/area:** Schannel TLS handshake (ldaps and https), Windows build
- **Repro:** `docker run -d --name x -p 127.0.0.1:22636:636 -e LDAP_DOMAIN=example.org -e LDAP_ADMIN_PASSWORD=admin osixia/openldap:1.5.0` (default `LDAP_TLS_VERIFY_CLIENT=demand`, self-signed certificate). `curl -sS -m 15 "ldaps://127.0.0.1:22636/dc=example,dc=org"` or `curl -sS https://127.0.0.1:22636/`.
- **Expected (REF):** `curl: (60) schannel: SEC_E_UNTRUSTED_ROOT (0x80090325) - …`, exit 60.
- **Actual (.NET):** `curl: (35) schannel: failed to receive handshake, SSL/TLS connection failed`, exit 35.
- **Likely location:** the Networking TLS handshake: the server certificate is not verified (or its failure not reported) before the client-certificate request ends the handshake.
- **Acceptance check:** both commands exit 60 with the `SEC_E_UNTRUSTED_ROOT` text.

### STD-175: FTPS `PROT P` in active mode (`-P`) starts the data-connection TLS handshake only after the `150` reply, so a server that completes the handshake before sending `150` hangs
- **Severity:** Low
- **Confidence:** Confirmed (4 runs: download and upload, implicit and explicit FTPS, EPRT and PORT)
- **Protocol/area:** FTPS active mode, Windows build (neighbour of the fixed STD-157, which covered passive mode)
- **Repro:** an FTPS mock with implicit TLS on 127.0.0.1:24060 (and a plain-control one accepting `AUTH TLS` on 24030), certificate for `localhost` signed by test CA `ca.pem`, supporting EPRT and PORT. For user `early` it connects to the client's active data port, completes the server side of the TLS handshake first, then sends `150`, then `0123456789` and `226`. For user `late` it sends `150` first.
  1. `curl -sS -m 6 --cacert ca.pem --ssl-no-revoke -P - -w " [%{response_code} %{size_download}]\n" ftps://early:p@localhost:24060/f.txt`
  2. `curl -sS -m 6 --cacert ca.pem --ssl-no-revoke -P 127.0.0.1:24800 --disable-eprt -w " [%{response_code} %{size_download}]\n" ftps://early:p@localhost:24060/f.txt`
  3. `curl -sS -m 6 --cacert ca.pem --ssl-no-revoke --ssl-reqd -P 127.0.0.1 -w " [%{response_code} %{size_download}]\n" ftp://early:p@localhost:24030/f.txt`
  4. `curl -sS -m 6 --cacert ca.pem --ssl-no-revoke -T loc.txt -P - -w " [%{response_code} %{size_upload}]\n" ftps://early:p@localhost:24060/u.txt` (loc.txt is 17 bytes)
- **Expected (REF):** 1–3: `0123456789 [226 10]`, exit 0. 4: `[226 17]`, exit 0.
- **Actual (.NET):** each prints `curl: (28) Operation timed out after 6004 milliseconds with 0 bytes received` and `[000 0]`, exit 28. User `late` with `-P`, and passive `early`, match REF.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`: the STD-157 fix (`StartDataHandshake`, ~line 2226) is only in `DialDataAsync` (passive). In the active path `ReadyDataConnectionAsync` (~line 1917) runs `AcceptDataConnectionAsync` and then `SecureDataConnectionAsync` only after the reply. Start the client handshake as soon as the data connection is accepted.
- **Acceptance check:** command 1 prints `0123456789 [226 10]`, exit 0; user `late` and passive mode still pass.

### STD-111: FTP `%{num_headers}` is 0 for uploads and for transfers that end in a data-connection timeout (STILL OPEN, partly fixed)
- **Severity:** Low
- **Confidence:** Confirmed (2 runs each, two servers)
- **Protocol/area:** FTP write-out, Windows. Downloads, `-I` and `-Q` now match.
- **Repro:**
  1. pyftpdlib on 127.0.0.1:24021, user `x`/`p` with write permission: `curl -sS -T loc.txt -w "%{num_headers}\n" ftp://x:p@127.0.0.1:24021/nh1.txt`
  2. An FTP mock on 24030 whose replies contain colons and which accepts STOR: `curl -sS -T loc.txt -w "%{num_headers}\n" ftp://colon:p@127.0.0.1:24030/u.txt`
  3. The same mock, user `badip`, answers PASV with 10.255.255.1 and refuses EPSV: `curl -sS -m 8 --no-ftp-skip-pasv-ip -w "[%{num_headers}]\n" ftp://badip:p@127.0.0.1:24030/f.txt`
- **Expected (REF):** `1`, `5`, `[4]` (exit 28).
- **Actual (.NET):** `0`, `0`, `[0]`. The `-D -` output is byte-identical to REF's.
- **Likely location:** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` `PseudoHeadersOf` (~line 1556): `uploaded ? [] : …` discards `control.ColonReplyLines` for uploads; the timeout path also builds the report without them.
- **Acceptance check:** the three commands print `1`, `5`, `[4]`.

### STD-176: TFTP `--max-filesize` abort reports `%{size_download}` 0 although 1000 bytes were written
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** TFTP write-out, Windows
- **Repro:** a TFTP server on UDP 127.0.0.1:24069 serving `big.bin` (300,000 bytes) with a blksize/tsize OACK. `curl -sS -m 5 -o mf.bin --max-filesize 1000 -w "%{size_download}\n" tftp://127.0.0.1:24069/big.bin`
- **Expected (REF):** `curl: (63) Exceeded the maximum allowed file size (1000) with 1000 bytes`, then `1000`, exit 63; mf.bin is 1000 bytes.
- **Actual (.NET):** same message, exit 63 and file, but prints `0`.
- **Likely location:** `Curl.Original.Protocol.Tftp.UnitLibrary`, the max-filesize failure path builds the report without the bytes written.
- **Acceptance check:** the command prints `1000`, exit 63.

### STD-177: file:// download: `%{time_pretransfer}` and `%{time_starttransfer}` are stamped at the start, and `%{time_posttransfer}` differs from `pretransfer`
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** FILE write-out, Windows
- **Repro:** a 300,000-byte local file. `curl -sS -o NUL -w "pre=%{time_pretransfer} post=%{time_posttransfer} st=%{time_starttransfer} tot=%{time_total}\n" file:///C:/<dir>/big.bin`
- **Expected (REF):** e.g. `pre=0.000690 post=0.000690 st=0.000488 tot=0.000720` (`pre` = `post` ≈ `tot`, `st` < `pre`).
- **Actual (.NET):** e.g. `pre=0.000001 post=0.001211 st=0.000001 tot=0.001211`.
- **Likely location:** `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs:213`, the download branch `new TransferTimings(started, …, resolved, completed, resolved, completed)` (BL-5387).
- **Acceptance check:** `pre` equals `post`, both ≈ `tot`, and `st` ≤ `pre`.

### STD-131: Linux `--capath` / `--proxy-capath` accept a chain completed from `~/.dotnet/corefx/cryptography/x509stores/ca` (STILL OPEN, partly fixed)
- **Severity:** Low (trust anchored in a hidden per-user store the user never configured)
- **Confidence:** Confirmed (3 runs `--capath`, 2 runs `--proxy-capath`)
- **Protocol/area:** HTTPS and HTTPS-proxy chain building, Linux build. `--cacert`, `SSL_CERT_FILE`, `CURL_CA_BUNDLE`, `--proxy-cacert` and `SSL_CERT_DIR` are fixed.
- **Repro (Linux):**
  1. PKI: `root.pem` → `int1.pem` (CA) → leaf `leaf1noaia` (SAN `localhost`, no AIA). A TLS server on 127.0.0.1:26103 sends the leaf alone (no int1) and answers `hello`.
  2. `pki/capath/` holds `root.pem` only (after `openssl rehash`).
  3. Plant int1 in the .NET store:
     ```
     export HOME=/tmp/a6home; CA=$HOME/.dotnet/corefx/cryptography/x509stores/ca; mkdir -p $CA
     SHA=$(openssl x509 -in pki/int1.pem -noout -fingerprint -sha1 | cut -d= -f2 | tr -d :)
     openssl pkcs12 -export -nokeys -in pki/int1.pem -out $CA/$SHA.pfx -passout pass:
     ```
  4. `curl -sS -w '%{ssl_verify_result}\n' --capath pki/capath https://localhost:26103/`
  5. `curl -sS --proxy-capath pki/capath -x https://localhost:26103 http://example.invalid/`
- **Expected (REF2):** `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`, exit 60, `%{ssl_verify_result}` 20.
- **Actual (.NET):** `hello` and `0`, exit 0, for both. With the store emptied, `--capath` exits 60.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` `RelyingOnAnIntermediateTheServerDidNotSend` inspects only the chain SslStream built; on the `--capath` route that chain does not end at an anchor, so the check sees nothing. The chain that actually accepts is rebuilt by `ServerCertificateVerification.CaCertificates.cs` (`RebuildAgainstAnchors`, `ChainLeadsToAnyOf`, `ReasonChainFromAnchors`); apply the "sent by the peer" test to it.
- **Acceptance check:** with the PFX planted, commands 4 and 5 exit 60 with `(20)` and `%{ssl_verify_result}` 20; `--capath pki/capath` against a server that sends leaf + int1 still exits 0.

### STD-178: Linux: the HTTPS proxy is verified against `CURL_CA_BUNDLE` / `SSL_CERT_FILE`; curl verifies the proxy against its built-in bundle
- **Severity:** Low (the port trusts a CA for the proxy that curl does not; the user did name that CA, but for the target)
- **Confidence:** Confirmed (2 runs, 6 variants)
- **Protocol/area:** HTTPS proxy trust, Linux build
- **Repro (Linux):** a TLS server on 127.0.0.1:26121 sends leaf + int1 (chain to private `root.pem`) and answers any request with 200 `hello`.
  ```
  CURL_CA_BUNDLE=pki/root.pem curl -sS -x https://localhost:26121 http://example.invalid/
  SSL_CERT_FILE=pki/root.pem  curl -sS -x https://localhost:26121 http://example.invalid/
  CURL_CA_BUNDLE=pki/root.pem curl -sS -k -x https://localhost:26121 http://example.invalid/
  SSL_CERT_FILE=pki/root.pem  curl -sS --cacert pki/int1.pem -x https://localhost:26121 http://example.invalid/
  ```
- **Expected (REF2):** all four exit 60 with `curl: (60) SSL certificate OpenSSL verify result: unable to get local issuer certificate (20)`. (`SSL_CERT_DIR=capath` does reach the proxy in REF2, exit 0, and the port matches that.)
- **Actual (.NET):** `hello`, exit 0, in all four.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` `FindDefaultCaBundleFile` / `NonEmptyCurlCaBundle` (ADR-1323) read `CURL_CA_BUNDLE` for any option set with no CA, including the proxy's; for `SSL_CERT_FILE`, `SystemStoreChainPolicy` uses .NET's OpenSSL store, which reads that variable itself. The proxy route should trust the default bundle (`DefaultCaBundleCandidates`), not the environment-named file.
- **Acceptance check:** each of the four commands exits 60 with `(20)`; `SSL_CERT_DIR=pki/capath curl -sS -x https://localhost:26121 http://example.invalid/` still exits 0.

### STD-179: Linux, intermediate anchor: name constraints are applied to a dotless subject CN (CryptoAPI rule); OpenSSL curl ignores it
- **Severity:** Low (fails closed, but the result depends on which certificate is the anchor)
- **Confidence:** Confirmed (2 runs, 3 routes)
- **Protocol/area:** HTTPS / HTTPS-proxy name constraints, Linux build
- **Repro (Linux):** `intexcl` is a CA signed by root with `nameConstraints=critical,excluded;DNS:localhost`; leaf `leafcnexcl` (`CN=localhost`, no SAN, EKU serverAuth) is served with intexcl on 26110. `intnc` has `permitted;DNS:example.com`; leaf `leafcnnc` (`CN=localhost`, no SAN) is served with intnc on 26111. `capath_excl/` holds intexcl (rehashed).
  ```
  curl -sS -w '%{ssl_verify_result}\n' --cacert pki/intexcl.pem https://localhost:26110/
  curl -sS -w '%{ssl_verify_result}\n' --capath pki/capath_excl https://localhost:26110/
  curl -sS --proxy-cacert pki/intexcl.pem -x https://localhost:26110 http://example.invalid/
  curl -sS -w '%{ssl_verify_result}\n' --cacert pki/intnc.pem https://localhost:26111/
  curl -sS -w '%{ssl_verify_result}\n' --cacert pki/root.pem https://localhost:26110/
  ```
- **Expected (REF2):** every command prints `hello` and `0`, exit 0 (OpenSSL checks a CN against DNS constraints only if it looks like a hostname with a dot). With a dotted CN (`www.example.com` under `excluded;DNS:example.com`) both builds exit 60.
- **Actual (.NET):** the first three exit 60 with `SSL certificate OpenSSL verify result: excluded subtree violation (48)`; the fourth exits 60 with `permitted subtree violation (47)`; the root-anchored fifth exits 0.
- **Likely location:** `Curl.Networking.UnitLibrary/CertificateNameConstraints.cs` `ListNames` → `DnsNamesOrCommonNames`: the BL-5432 CryptoAPI rule also runs in the OpenSSL build, where it should follow OpenSSL (only a CN with a dot and valid hostname characters).
- **Acceptance check:** the first four commands exit 0 with `hello` and `0`; a leaf with `CN=www.example.com` under `excluded;DNS:example.com` still exits 60 with `(48)`.

### STD-180: Linux `--crlfile` with an intermediate-only anchor reports "certificate revoked (23)" where OpenSSL reports "unable to get issuer certificate (2)"
- **Severity:** Low (exit 60 in both; wrong message and `%{ssl_verify_result}`)
- **Confidence:** Confirmed (2 runs, 2 routes)
- **Protocol/area:** HTTPS CRL check, Linux build
- **Repro (Linux):** `int1.crl.pem` is int1's CRL revoking leaf1; 26101 serves leaf1 + int1; `capath_int/` holds int1 (rehashed).
  ```
  curl -sS -w '%{ssl_verify_result}\n' --cacert pki/int1.pem --crlfile pki/int1.crl.pem https://localhost:26101/
  curl -sS -w '%{ssl_verify_result}\n' --capath pki/capath_int --crlfile pki/int1.crl.pem https://localhost:26101/
  curl -sS -w '%{ssl_verify_result}\n' --cacert pki/root.pem --crlfile pki/int1.crl.der https://localhost:26101/
  ```
- **Expected (REF2):** the first two: `curl: (60) SSL certificate OpenSSL verify result: unable to get issuer certificate (2)`, `%{ssl_verify_result}` 2. The third (DER CRL): exit 82, `%{ssl_verify_result}` 1.
- **Actual (.NET):** the first two: `… certificate revoked (23)`, `%{ssl_verify_result}` 23, exit 60. The third: exit 82, `%{ssl_verify_result}` 0.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs` `Refusal`, the CRL path used with `CaCertificateFileAnchorsChain` (partial chain): map to `OpenSslVerifyResult` 2 on the OpenSSL build; set the verify result to 1 before exit 82.
- **Acceptance check:** the first two print `(2)` and `2`, exit 60; the third prints `1`, exit 82.

### Previous Part A findings now FIXED (no task needed)
STD-101, STD-113, STD-114, STD-115, STD-116, STD-118 (SAN-based forms; residues are STD-160, STD-161), STD-119, STD-120, STD-121, STD-122, STD-125, STD-126, STD-127, STD-128, STD-129, STD-130, STD-132, STD-133, STD-134, STD-135, STD-136, STD-137, STD-138, STD-139, STD-140, STD-141, STD-142, STD-143, STD-144, STD-146, STD-147, STD-148, STD-149, STD-150, STD-151, STD-152, STD-153, STD-154, STD-155, STD-156, STD-157 (passive; active-mode residue is STD-175).

---

# Part B — .NET extension protocols and options

Part B is judged against the port's own documentation (`curl --extended-help`, `Documentation/Protocols.md`, `Documentation/Conformance/Extended/*.md`, ADRs) and against how the port treats original protocols. It is never compared with C curl.

Common mock used by EXT-103 to EXT-111: a Python HTTP server `srv.py PORT LOGFILE [tls]` that logs every request head (request line and all header fields) to LOGFILE; in `tls` mode it uses a certificate for 127.0.0.1/localhost signed by a test CA `ca.pem`. Paths: `POST /tus?loc=<url-encoded URL>` answers `201 Created` with `Location: <that URL>` and `Tus-Resumable: 1.0.0`; `PATCH /files/1` answers 204; `/go?to=<URL>` answers 302 to that URL; `/plain` answers 200 with `Cache-Control: max-age=60`.

### EXT-103: `--resumable-upload` sends the user's `-H` headers, including `Authorization` and `Cookie`, to a cross-origin upload `Location`, even from https to http
- **Severity:** High (credential sent to a party the server chose; in clear after a TLS downgrade)
- **Confidence:** Confirmed (reviewer 3 runs Windows, 1 run Linux; orchestrator re-reproduced on Windows)
- **Protocol/area:** `--resumable-upload` (tus 1.0), Windows and Linux builds
- **Repro:**
  1. Start `srv.py 27020 h1.log`, `srv.py 27022 h2.log` and `srv.py 27010 tls.log tls`. `up.txt` holds a few bytes.
  2. `curl -sS --resumable-upload -T up.txt -H "Authorization: Bearer TUSHDR" "http://127.0.0.1:27020/tus?loc=http%3A%2F%2Flocalhost%3A27022%2Ffiles%2F1"`
  3. `curl -sS --cacert ca.pem --ssl-no-revoke --resumable-upload -T up.txt -H "Authorization: Bearer TLSDOWNGRADE" "https://127.0.0.1:27010/tus?loc=http%3A%2F%2Flocalhost%3A27022%2Ffiles%2F1"`
  4. Control: `curl -sS -H "Authorization: Bearer REDIR" -L "http://127.0.0.1:27020/go?to=http://localhost:27022/plain"`
- **Expected:** the port drops `-H Authorization` and `-H Cookie` on a cross-origin `-L` (step 4 sends none to `localhost:27022`). ADR-1103 says the upload resource is the creation response's `Location` resolved against the URL; a `Location` on another origin, or an https→http change, must get the same treatment: no `Authorization`, `Cookie` or `Proxy-Authorization` from `-H` (or refuse the cross-origin upload with an error).
- **Actual (.NET):** exit 0. `h2.log` shows `PATCH /files/1` with `Authorization: Bearer TUSHDR`; step 3 sends `Authorization: Bearer TLSDOWNGRADE` over cleartext HTTP. `-H "Cookie: …"`, `-H "Proxy-Authorization: …"` and `-H "X-Api-Key: …"` are forwarded the same way. Step 4 sends no `Authorization`.
- **Likely location:** `Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadRequestHeaders.cs` `For()` adds every `-H` line for any URI; the cross-origin `Location` comes from `Transfer/ResumableUploadFlow.cs` (~line 27).
- **Acceptance check:** after step 2, `grep -ci "^Authorization" h2.log` prints 0 (or the command exits non-zero naming the cross-origin upload URL). With `?loc=/files/1` (same origin) the header is still sent on PATCH.

### EXT-104: `--resumable-upload` silently drops `-u`, `--oauth2-bearer`, `-b`, `-A` and `-e`, and sends no `User-Agent`
- **Severity:** Medium (an authenticated upload silently goes out with no credentials)
- **Confidence:** Confirmed (Windows 2 runs, Linux 1 run)
- **Protocol/area:** `--resumable-upload`
- **Repro:** `srv.py 27020 h1.log`, then `curl -sS --resumable-upload -T up.txt -u tu:TUSPASS http://127.0.0.1:27020/tus`. Repeat with `--oauth2-bearer T`, `-b c=v`, `-A X/1` and `-e http://r/`. Then `grep -iE "^(Authorization|Cookie|User-Agent|Referer)" h1.log`.
- **Expected:** ADR-1151 says the flag "takes over an HTTP -T upload". `-T -u tu:TUSPASS http://…` without the flag sends `Authorization: Basic dHU6VFVTUEFTUw==` and `User-Agent: curl/8.22.0`, so the OPTIONS, POST, HEAD and PATCH requests should carry the user's authentication, cookies, agent and referer.
- **Actual (.NET):** exit 0 and none of these fields appears on any request.
- **Likely location:** `Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadRequestHeaders.cs` (only `Host`, the flow's own fields and `-H` lines are sent).
- **Acceptance check:** the `-u` command logs `Authorization: Basic dHU6VFVTUEFTUw==` on every request to 127.0.0.1:27020, and `-A X/1` logs `User-Agent: X/1`.

### EXT-105: abfs, abfss and az send the token to the public cloud host `0x7f000001.…core.windows.net` / `2130706433.…`, although the port reads those hosts as 127.0.0.1 for HTTP
- **Severity:** Medium (bearer token sent to `<name>.dfs|blob.core.windows.net`; both names are valid, registrable storage-account names, though they do not resolve today)
- **Confidence:** Confirmed (Windows and Linux)
- **Protocol/area:** Azure Storage endpoint mapping (neighbour of the fixed EXT-085)
- **Repro:**
  1. `srv.py 27010 tls.log tls`
  2. `curl -sS -k -v --oauth2-bearer FAKETOK --connect-to "::127.0.0.1:27010" "abfss://fs@0x7f000001/x"`
  3. The same with `abfs://fs@2130706433/x` and `az://0x7f000001/acct/ctr/b`.
  4. Control: `curl -sS -v http://0x7f000001:27020/plain` shows `Trying 127.0.0.1:27020`.
- **Expected:** `--extended-help` (azure-storage) and ADR-1291: an emulator host given as an IP address or `localhost` is used as given. The port's URL parser treats `0x7f000001` and `2130706433` as 127.0.0.1 (step 4), so they must be used as given too (or refused with exit 3), never suffixed with `.core.windows.net`.
- **Actual (.NET):** `> Host: 0x7f000001.dfs.core.windows.net` with `Authorization: Bearer FAKETOK` delivered (via `--connect-to`); likewise `2130706433.dfs.core.windows.net` and `0x7f000001.blob.core.windows.net`. Linux without `--connect-to`: `Failed to connect to 0x7f000001.dfs.core.windows.net:443`.
- **Likely location:** `Curl.Extended.Protocol.AzureStorage.UnitLibrary/Requests/AzureStorageUrlMapping.cs` `IsPathStyleHost` relies on `Uri.HostNameType`, which does not recognise hex or decimal IPv4. Use the port's own host normaliser, or refuse all-digit and `0x` hosts.
- **Acceptance check:** step 2 logs `Host: 0x7f000001` or `Host: 127.0.0.1` (or exits 3) and never `.dfs.core.windows.net`; `abfss://fs@acct/x` still maps to `acct.dfs.core.windows.net`.

### EXT-106: `--content-digest` checks nothing when combined with `--segments`
- **Severity:** Medium (silent loss of a requested integrity check; exit 0 with a mismatched digest)
- **Confidence:** Confirmed (Windows 3 runs, Linux 1 run)
- **Protocol/area:** `--content-digest` with `--segments`
- **Repro:** a server on 127.0.0.1:27020 whose `/cd_bigbad` serves 300,000 bytes with `ETag: "s"`, `Accept-Ranges: bytes`, a wrong `Repr-Digest: sha-256=:<base64 sha-256 of "other">:`, and answers Range requests correctly.
  1. `curl -sS --content-digest http://127.0.0.1:27020/cd_bigbad -o a.out` → `curl: (56) Repr-Digest sha-256 does not match the response body`, exit 56.
  2. `curl -sS --content-digest --segments 4 http://127.0.0.1:27020/cd_bigbad -o b.out`
- **Expected:** ADR-1087 says split transfers keep the single-transfer behaviour; `--extended-help` says content-digest "checks the server's digest fields against the response body". The joined body is the whole representation, so step 2 must exit 56 (or not split when `--content-digest` is set).
- **Actual (.NET):** step 2 exits 0 after 5 GETs and writes `b.out`. (`--checksum` with `--segments` correctly exits 61.)
- **Likely location:** `Curl.Extension.SegmentedDownload.UnitLibrary/SegmentableRequest.cs` (add `--content-digest` to the do-not-split list) or `SegmentedDownloadTransferHook.cs` (check `Repr-Digest` on the joined body); the content-digest hook (ADR-1094).
- **Acceptance check:** step 2 exits 56 with the same message as step 1.

### EXT-107: socketio with `-d` stops after the first event received, so the reply to the emitted event (or every later event) is lost
- **Severity:** Medium (silent data loss against documented behaviour)
- **Confidence:** Confirmed (2 runs, two mock modes)
- **Protocol/area:** socketio, socketios
- **Repro:**
  1. A Socket.IO (EIO4) mock on 127.0.0.1:28913 that accepts the namespace CONNECT without sending an event, and on receiving the client's event sends `42["reply","ok"]`, then `42["reply2","ok2"]`, then `41` (disconnect).
  2. `curl -sS -m 5 -d '["ping",1]' socketio://127.0.0.1:28913/`
  3. Variant: a mock that pushes `42["hello","world"]` right after CONNECT and replies `42["reply","ok"]` to the client's event: curl writes only `["hello","world"]` and closes before the reply.
- **Expected:** `--extended-help` says socketio "emits the -d JSON array … and writes each event received as one JSON array per line until the server disconnects"; ADR-1035: "The transfer ends with exit 0 on DISCONNECT". Step 2 output: `["reply","ok"]` and `["reply2","ok2"]`, exit 0.
- **Actual (.NET):** one line `["reply","ok"]`, exit 0; the second event is silently dropped.
- **Likely location:** `Curl.Extended.Protocol.SocketIo.UnitLibrary/SocketIoSession.cs` `WriteEventAsync`: `isEnded = emit is not null;` ends the session on the first event whenever `-d` was given.
- **Acceptance check:** step 2 prints both `["reply","ok"]` and `["reply2","ok2"]`, exit 0.

### EXT-108: `mqtt5+ws://` ignores `http_proxy`, unlike `ws://`
- **Severity:** Low (proxy rules are documented per scheme; `ALL_PROXY` and `-x` work)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** proxy selection (neighbour of the fixed EXT-093)
- **Repro:** a logging CONNECT proxy on 127.0.0.1:27051. `http_proxy=http://127.0.0.1:27051 curl -sS -m4 "mqtt5+ws://reg.test/t"`. Control: `http_proxy=http://127.0.0.1:27051 curl -sS -m4 ws://reg.test/t`.
- **Expected:** consistent with `ws` and the cleartext WebSocket-carried schemes fixed under EXT-093 (`mcp`, `grpc`, `socketio`, `signalr`): the proxy logs `CONNECT reg.test:80`.
- **Actual (.NET):** `curl: (6) Could not resolve host: reg.test`; the proxy log stays empty. The `ws` control is tunnelled.
- **Likely location:** `Curl.Core.UnitLibrary/ProxySelector.cs` line 242: `HttpProxySchemes = ["ws","mcp","grpc","socketio","signalr"]` lacks `"mqtt5+ws"` (and `ProxySelector`'s HTTPS list should be checked for `mqtt5s` over wss, if supported).
- **Acceptance check:** the command makes the proxy log `CONNECT reg.test:80`.

### EXT-109: `--checksum` with `-C -` always fails on a correctly resumed download
- **Severity:** Low (wrong exit code; the file is correct)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** `--checksum`
- **Repro:** a server on 127.0.0.1:27020 whose `/strong` serves 300,000 bytes with `byte[i] = (i*13+5) % 256`, supporting ranges; `strong.ref` is the full body.
  1. `head -c 1000 strong.ref > c.out`
  2. `curl -sS -C - --checksum sha256:73cb3858a687a8494ca3323053016282f3dad39d42cf62ca4e79dda2aac7d9ac http://127.0.0.1:27020/strong -o c.out`
- **Expected:** `--extended-help`: "Verifies a download against an expected … digest". The digest is of the whole file and the resumed file is correct, so exit 0 (alternatively refuse `--checksum` with `-C`, exit 2, or document that only received bytes are hashed).
- **Actual (.NET):** `curl: (61) checksum mismatch: expected sha256:73cb…, got sha256:ff36…`, exit 61, while `cmp c.out strong.ref` reports the files equal.
- **Likely location:** `Curl.Extension.Checksum.UnitLibrary` transfer hook: seed the hash with the existing file prefix when the resume offset is above 0.
- **Acceptance check:** step 2 exits 0; the same command with a wrong digest still exits 61.

### EXT-110: URL passwords inside other response headers are written in clear to `--log-file`, `--har` and `--record`
- **Severity:** Low (credential written to logs the ADRs say never hold one)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** diagnostic log, HAR, record/replay (neighbour of the fixed EXT-091)
- **Repro:** a server on 127.0.0.1:27020 whose `/neigh` answers 200 with:
  - `WWW-Authenticate: Bearer realm="http://wu:WWWSECRET@127.0.0.1/r"`
  - `Content-Security-Policy: report-uri http://cs:CSPSECRET@127.0.0.1/r`
  - `X-Upstream: https://xu:XHDRSECRET@127.0.0.1/q`

  `curl -sS -o NUL --log-level verbose --log-file l.txt --har h.har --record rec http://127.0.0.1:27020/neigh`, then `grep -ac "WWWSECRET\|CSPSECRET\|XHDRSECRET" l.txt h.har rec/*`.
- **Expected:** ADR-0222 rule 7 ("Never logged: … URL user-info passwords"); ADR-1135 (the recording holds no password). `Location`, `Content-Location`, `Link` and `Refresh` are already shown as `REDACTED:REDACTED`. Every count is 0.
- **Actual (.NET):** each file contains all three secrets in clear; redaction is a fixed list of header names.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpExchangeLog.cs`, `Curl.Extension.Har.UnitLibrary/HarDocument.cs`, and the `Curl.Extension.RecordReplay.UnitLibrary` writer: redact any `scheme://user:pass@` inside any response header value.
- **Acceptance check:** the grep prints 0 for every file.

### EXT-111: `--cache-dir` naming an existing file silently caches nothing, exit 0
- **Severity:** Low
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** `--cache-dir` (neighbour of the fixed EXT-094 and EXT-095)
- **Repro:** `srv.py 27020 h.log`. `echo x > recfile`, then run `curl -sS --cache-dir recfile http://127.0.0.1:27020/plain` twice, then `grep -c ^GET h.log`.
- **Expected:** consistent with `--cache-dir "<>bad"` (`curl: --cache-dir cannot use '<>bad'` plus the try-help line, exit 2) and `--record recfile` (exit 23): an error or warning naming `--cache-dir`. With a real directory, the second request is served from cache (1 GET).
- **Actual (.NET):** exit 0, no message, 2 GETs.
- **Likely location:** `Curl.Extension.HttpCache.UnitLibrary/CacheDirectory.cs`.
- **Acceptance check:** the first command prints a message naming `--cache-dir` and `recfile` (exit 2 or 23, or a `Warning:` line).

### EXT-112: `gs://` drops the URL query, so `gs://bkt/?prefix=d/` lists the whole bucket
- **Severity:** Low (silent wrong listing)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** gs (Google Cloud Storage XML API)
- **Repro:**
  1. `docker run -d -p 127.0.0.1:27021:4443 -v <certs>:/certs fsouza/fake-gcs-server -scheme https -cert-location /certs/srv.pem -private-key-location /certs/srv.key -port 4443 -public-host 127.0.0.1:27021`
  2. Create bucket `gbkt` with objects `a.txt` and `d/b.txt` (JSON API `/storage/v1/b` and `/upload/storage/v1/b/gbkt/o?uploadType=media&name=…`).
  3. `STORAGE_EMULATOR_HOST=https://127.0.0.1:27021 curl -sS -v --cacert ca.pem --ssl-no-revoke "gs://gbkt/?prefix=d/"`
- **Expected:** s3 ("a ?query goes to S3 too, ?prefix=logs/ narrows a list") and az ("a ?prefix= … in the URL narrows the list") honour the query, and `Documentation/Conformance/Extended/GoogleCloudStorage.md` lists `prefix` for list. gs should send `prefix=d%2F` and print only `d/b.txt` (or refuse the query).
- **Actual (.NET):** sends `GET /gbkt?list-type=2&delimiter=%2F&prefix=` and prints `d/` and `a.txt`, exit 0.
- **Likely location:** the gs list request builder in `Curl.Extended.Protocol.GoogleCloudStorage.UnitLibrary` (endpoint mapping / `GcsEndpoint.For`).
- **Acceptance check:** step 3 shows `prefix=d%2F` on the request line and prints only `d/b.txt`.

### EXT-113: a `.cmd`/`.bat` plugin helper or mcp+stdio server gets the URL or its arguments split at `=`, `,` and `;`
- **Severity:** Low (the helper silently gets a truncated argument; the `get <url>` line on stdin is still correct; no command injection)
- **Confidence:** Confirmed (2 runs per scheme family)
- **Protocol/area:** plugin (`curl-proto-<scheme>`), mcp+stdio, Windows
- **Repro:**
  1. A directory `plug` on PATH holding `curl-proto-zzq.cmd`, which logs `1=[%1] 2=[%2] 3=[%3]` to `args.log` and answers `ok` then `arg1=%1`, and `mcpsrv.cmd`, which logs its arguments the same way to `mcpargs.log`.
  2. `curl -sS -m 5 "zzq://h/x?a=b"` and `curl -sS -m 5 "zzq://h/a,b;c"`
  3. From PowerShell: `curl -sS -m 5 'mcp+stdio://localhost/mcpsrv.cmd?a=b'` and `curl -sS -m 5 'mcp+stdio://localhost/mcpsrv.cmd?a,b;c'`
- **Expected:** `Documentation/Conformance/Extended/Plugin.md` ADR1142-Invocation-1 (MUST): "The program runs with the URL as typed as its one argument"; Discovery-3: a `.cmd` helper gets the URL as its one argument. For mcp+stdio, each `&`-separated query item is one argument.
- **Actual (.NET):** plugin log `1=[zzq://h/x?a] 2=[b]` and `1=[zzq://h/a] 2=[b] 3=[c]`, stdout `arg1=zzq://h/x?a`, exit 0. mcp log `1=[a] 2=[b]` and `1=[a] 2=[b] 3=[c]`. (`& | < > ^ " %` are correctly refused with exit 7; the old Critical injection stays fixed.)
- **Likely location:** `Curl.Extended.Protocol.Plugin.UnitLibrary/SystemHelperProcessStarter.cs` and `Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpServerProcessStarter.cs`: `ProcessStartInfo.ArgumentList` quotes only arguments containing spaces or quotes, but cmd.exe also splits on `,` `;` `=`. For a batch target, always wrap each argument in double quotes.
- **Acceptance check:** `curl -sS -m 5 "zzq://h/x?a=b"` makes args.log show `1=["zzq://h/x?a=b"]` (or the URL unsplit) and `2=[]`.

### EXT-114: NATS and AMQP 0-9-1 error messages print raw control characters (CR/LF, ESC) from the URL or the server's text
- **Severity:** Low (terminal escape injection into stderr)
- **Confidence:** Confirmed (2 runs)
- **Protocol/area:** nats, amqp (same class as the fixed EXT-101 for Kafka)
- **Repro:**
  1. `curl -sS -m 3 -d x "nats://127.0.0.1:28222/a%0D%0Ab" 2>&1 | od -c` (refused before connecting; no server needed)
  2. rabbitmq:4-alpine on 127.0.0.1:28672 with `default_user=rguest`, `default_pass=rpass`: `curl -sS -m 3 -u rguest:rpass "amqp://127.0.0.1:28672/nosuchvhost%1B%5B31m/q" 2>&1 | od -c`
- **Expected:** control characters escaped, as Kafka now does (`a\x0D\x0Ab`).
- **Actual (.NET):** (1) `curl: (3) NATS subject "a\r\nb" holds whitespace or an empty token` with raw CR LF; (2) `curl: (8) AMQP server sent connection.close: reply code 530, NOT_ALLOWED - vhost nosuchvhost\033[31m…` with a raw ESC (the terminal turns red).
- **Likely location:** `Curl.Extended.Protocol.Nats.UnitLibrary/NatsSubject.cs`; `Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientMessages.cs` (connection.close reply text).
- **Acceptance check:** `od -c` of both commands shows `\x0D\x0A` and `\x1B` text instead of raw bytes.

### EXT-097: `-m` timeouts on coap, dns and TLS extension schemes report zero times; a receive ended by `-m` reports `%{time_starttransfer}` 0 (STILL OPEN, partly fixed)
- **Severity:** Low
- **Confidence:** Confirmed (each case 2 runs)
- **Protocol/area:** write-out for coap, dns, amqps, rediss, stomps, nats, mqtt5, stomp. Plain TCP messaging transfers ended by `-m` now report correct connect/total times.
- **Repro:**
  1. A black-hole server on 127.0.0.1:28950 that accepts TCP and UDP and never answers.
  2. `curl -sS -m 2 -o NUL -w "[%{exitcode} c=%{time_connect} t=%{time_total} ip=%{remote_ip}:%{remote_port} nc=%{num_connects}]\n" coap://127.0.0.1:28950/r`; the same with `dns://127.0.0.1:28950/x.com`, `amqps://127.0.0.1:28950/%2F/q`, `rediss://127.0.0.1:28950/PING`, `stomps://127.0.0.1:28950/q`.
  3. Receive case: `docker run -d -p 127.0.0.1:28222:4222 nats:2-alpine --auth s3cret`, then `(sleep 1; curl -sS -u s3cret: -d hello nats://127.0.0.1:28222/wo9) & curl -sS -m 3 -u s3cret: -o NUL -w "[pt=%{time_pretransfer} st=%{time_starttransfer} t=%{time_total} down=%{size_download}]\n" nats://127.0.0.1:28222/wo9`
- **Expected:** consistent with the port's own TCP schemes and tftp after a timeout (tftp: `[28 … t=2.008482 ip=127.0.0.1:28950 nc=1]`; https: t=2.01). A transfer that received bytes has 0 < st ≤ t.
- **Actual (.NET):** coap/dns: `curl: (28) Operation timed out after 2009 milliseconds…` then `[28 c=0.000000 t=0.000000 ip=127.0.0.1:28950 nc=1]`. amqps/rediss/stomps: `curl: (28) Connection timed out after 2007 milliseconds` then `[28 c=0.000000 t=0.000000 ip=:-1 nc=0]`. nats: `[pt=3.001193 st=0.000000 t=3.001193 down=6]` (mqtt5 and stomp the same shape).
- **Likely location:** `Curl.Engine.UnitLibrary/EndPointReportingProtocolHandler.cs` (`StampTimingsAndUploadSize` / `TransferTimings`): the UDP and TLS-handshake timeout paths do not stamp `time_total`, and `time_starttransfer` is not stamped when a receive is cancelled.
- **Acceptance check:** the coap command prints `t` ≥ 2 with `ip=127.0.0.1:28950 nc=1`; the amqps command prints `t` ≥ 2; the nats command prints 0 < st ≤ t.

### Previous Part B findings now FIXED (no task needed)
EXT-085, EXT-086, EXT-087, EXT-088, EXT-089, EXT-090, EXT-091, EXT-092, EXT-093, EXT-094, EXT-095, EXT-096, EXT-098, EXT-099, EXT-100, EXT-101, EXT-102.

---

## Not tested this run
- Windows: private roots in the system store (certutil prompts); the `--ciphers` hand-built TLS path for the new STD-158–161 cases; proxy-side directoryName/email name constraints; RSA-PSS CRLs; OCSP responders.
- Linux: FTP/TFTP, SCP/SFTP transfers beyond known_hosts, most Part B schemes; `mqtts` (REF2 8.18 lacks it).
- Real Active Directory, Kerberos/GSSAPI, NTLM/Negotiate success paths, real mail servers, real Samba (impacket accepts any password), real HTTPS proxies, SOCKS GSSAPI.
- Part B: oci on registry:2, coaps/DTLS, webtransport, natss handshake_first, real gRPC/SignalR/MCP servers, Kafka SASL/SCRAM, `--sigstore` with `--segments`, `--zsync`, OAuth2 device/PKCE flows, the IETF-draft path of `--resumable-upload`.
- Observed but not reported: `--compression-dictionary` and `--otel-endpoint` with bad paths exit 0 silently (not analysed); a 3 MB MQTT 3.1.1 publish rejected by mosquitto gives REF exit 0 and the port exit 55 (neither delivers; the port is arguably more correct).
