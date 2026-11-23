# Curl Fitness Review — 2026-11-12T0812

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-12 08:12 (local; testing ran in the hours before) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `2d2ad7f8b175e0cf38cd26560713ef6f6e8dd07a` ("Merge pull request #323 from StewartScottRogers/audit"), 337 commits after the previous review's `6ce7cfc` |
| Binary tested | Official `preview` release `curl-win-x64.zip` built from that commit (SHA256SUMS verified, release target commit matches HEAD). It reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`. The TLS area also ran the `curl-linux-x64` release asset of the same commit under WSL Ubuntu (SHA256 verified). |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel. It is a Debug build, so its debug-only lines were ignored. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL). Used for tie-breaks and as the Linux reference for the Linux build. |
| Platform | Windows 11 x64 (all areas). Linux x64 under WSL for TLS verification and HTTP/3 only. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 1 | 6 | 15 | 22 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 2 | 5 | 9 | 16 |

All findings are **Confirmed** (reproduced at least twice), except STD-039, which is Probable.
The orchestrator independently re-reproduced all three High findings (STD-027, EXT-029, EXT-030).

Numbering note: new findings continue from the previous report's numbers (STD-027 onward, EXT-029 onward), so no ID is reused.
The two carried-over findings keep their old IDs (STD-007, EXT-010).

### Release readiness verdict

**Not ready for a public release yet.** The four blockers from the previous review are all fixed. Three new High
security findings now block release instead. After the blockers below are fixed, the port is fit for a **public preview**
(keeping the existing "keep system curl on PATH ahead of it" warning). It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| STD-027 | High | Hand-built TLS client accepts a server certificate without the serverAuth EKU (default Windows `--cacert` route, HTTPS proxy, DoH; Linux under `-v`) |
| EXT-029 | High | `mcp+stdio://` with a `.cmd`/`.bat` server allows command injection through the URL query |
| EXT-030 | High | `--oauth2-client-credentials` sends its Bearer token to another host after a `-L` redirect |
| STD-028 | Medium | Hand-built TLS client accepts a single-label wildcard certificate (`*.test`) |
| STD-029 | Medium | Linux build accepts a server certificate whose keyUsage forbids TLS server use |
| STD-035 | Low | SMTP/POP3/IMAP treat a success reply as login before the NTLM exchange has finished |
| STD-036 | Low | LDAP `--digest` treats a plain bind success as login without running DIGEST-MD5 |

**Fix before claiming "drop-in replacement" (data loss or silent wrong operation):**

| ID | Problem |
| --- | --- |
| STD-032 | `-O` with a URL that yields no file name keeps going and exits 0; REF stops with exit 3 |
| STD-038 | `file://` upload onto its own source file empties it and exits 0 (REF exits 26) |
| EXT-031 | `-T` is silently ignored by grpc, signalr, socketio and webtransport, so a different operation runs |
| EXT-034 | `--replay -L` does not follow the recorded redirect: empty output, exit 0 |
| EXT-043 | `--graphql` and `--jsonrpc` together silently drop one body |
| EXT-010 | `%{structured_field.<Name>}` with a capitalised name silently truncates `-w` output |

**Previous blockers (report 2026-11-11T0646), now FIXED:** EXT-001 (plugin `.cmd`/`.bat` injection),
STD-001 (LDAP cleartext password), EXT-002 (XMPP ignored `--ssl-reqd`), EXT-006 (OCI credentials to an `http://` realm).
Previous "before drop-in" items: STD-006 and EXT-004 are fixed. EXT-008 is fixed for the seven broker schemes, but the same
defect remains on four other schemes; that remainder is now EXT-031.

Of the previous report's 54 findings, 52 are fixed. STD-007 is still open, and EXT-010 is only partly fixed. See "Status of previous findings" at the end.

**Strengths:**
- About 2,900 differential cases were run across the eight areas. CLI parsing, every non-time `-w` variable, request bytes, response framing, FTP/SFTP/TFTP, mail protocols, cookies, credentials on redirect and proxies all match curl 8.22.0 apart from the findings listed.
- No credential leak on redirect was found in about 70 cases.
- STARTTLS and `--ssl-reqd` never send credentials before TLS.
- No certificate-verification bypass was found on the SslStream route or in the 12 extension TLS schemes.
- `CURL_EXTENSIONS=0` gating is now exact.

**Limits of this verdict:**
- Windows x64 was tested in full. The Linux x64 build was tested only for TLS verification and HTTP/3, so the Linux half of the drop-in bar is not met by this run.
- All servers were local mocks, except OpenSSH 10.2 for SFTP/SCP and aioquic for HTTP/3.
- No interactive-terminal tests were run.
- The system-store trust route (no `--cacert`) was not tested for STD-027, STD-028 or STD-033.
- See "Not tested this run" at the end.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs (documented but disabled in every build; see STD-039), smtp/smtps, scp/sftp, telnet, tftp, ws/wss.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. This set is unchanged since the previous run.
- **Extension options (Part B):** the 87 options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

### How to read a finding

"PORT" means the .NET `curl.exe`. "REF" means curl 8.22.0 Schannel. "REF2" means curl 8.18.0 OpenSSL.
Mock servers are Python 3, bound to 127.0.0.1. When a finding says "a server that …", any server with exactly that behavior reproduces it.

---

# Part A — Original C curl protocols (judged against REF curl 8.22.0)

## What matched (no task needed)

- **CLI (~640 cases):** two sweeps over all 271 `--help all` options (no argument; bad argument plus URL); unknown, abbreviated and ambiguous options; `--no-` forms; numbers and sizes; `--proto`; `-K`, `.curlrc` and `_curlrc` (quoting, BOM, CRLF, nesting); `--next` exit-code rules. Also output files, `-J` sanitising and globbing (~150), every non-time `-w` variable across 28 scenarios (~120), `-i/-I/-D`, `--trace*`, `-v`, `--stderr`, and `--unix-socket` against a real AF_UNIX server.
- **HTTP/1.x (~600 cases):**
  - request bytes for `-d`/`-F`/`-T`/`-G`/`--json`/`--url-query`/`--variable`, and CRLF injection attempts
  - chunked framing and framing errors, ranges and resume, redirects with every 30x, `--retry*`, `--max-filesize`
  - Basic, Digest (MD5 family, 24 no-qop variants), `--aws-sigv4` (byte-identical)
  - credentials on redirect: about 70 cases, no leaks
  - cookies (~70), content encodings (~90), Expect/1xx/204/304, HSTS, alt-svc, `-z`, etag, and `.netrc`
- **TLS and proxies (~300 cases):**
  - about 110 certificate-verification cases match in exit code and message
  - pinning, and the isolation of `-k` from `--proxy-insecure` and `--doh-insecure`
  - HTTP and HTTPS proxies with byte-identical requests
  - SOCKS4/4a/5/5h, environment proxies and `no_proxy`, `--resolve`, `--connect-to`, DoH
  - TLS versions, ALPN and client-certificate errors
  - P12 mTLS (the server sees the client certificate)
  - HTTP/3 on the Linux build: every bad certificate exits 60, and a pin mismatch exits 90
- **File transfer (~330 cases):**
  - FILE (~70), FTP (~115, including 35 reply-to-exit-code mappings) and FTPS (except STD-007)
  - TFTP (49, including the block-number wrap at 33.5 MB and 40 MB, and retransmits)
  - SFTP/SCP against OpenSSH 10.2 (~95, including every known_hosts variant)
- **Mail and other protocols (~215 cases):**
  - STARTTLS and `--ssl-reqd` on SMTP, POP3 and IMAP (~25): nothing is sent before TLS
  - SMTP (~45), POP3 (~25), IMAP (~40)
  - LDAP/LDAPS (~25)
  - DICT, GOPHER and TELNET (~15)
  - MQTT, RTSP and WS/WSS (~20)
  - IPFS/IPNS gateway rewriting (17)

## Findings

### STD-027: Hand-built TLS client does not require the serverAuth EKU, so a clientAuth-only certificate is accepted (origin, HTTPS proxy, DoH)
- **Severity:** High
- **Confidence:** Confirmed (re-reproduced by the orchestrator)
- **Area:** HTTPS certificate verification
  - Windows: the default route whenever `--cacert` is given without `--ssl-no-revoke`.
  - Linux build: whenever `-v` or `--trace` is given.
- **Leaks credentials / weakens security:** yes
- **Repro:**
  1. With openssl, create a CA `ca.pem`. Issue a leaf `ekuclient2.pem` signed by it, with these extensions:
     - `subjectAltName=DNS:localhost,IP:127.0.0.1`
     - `extendedKeyUsage=clientAuth` (no serverAuth)
     - `crlDistributionPoints=URI:http://127.0.0.1:43099/ca.crl`
  2. Serve a valid DER CRL from the CA at that URL. Any static HTTP server works. The CRL is only needed so that the revocation check passes.
  3. Run a Python HTTPS server on 127.0.0.1:43401. Load the leaf with `ssl.SSLContext(PROTOCOL_TLS_SERVER).load_cert_chain('ekuclient2.pem','ekuclient2.key')`, and answer `HTTP/1.1 200 OK` with the body `SECRET`.
  4. Run `curl -sS https://localhost:43401/ --cacert ca.pem`
  5. HTTPS proxy variant: put the same certificate on a CONNECT proxy at 43405, then run `curl -sS http://localhost:43020/x -x https://localhost:43405 --proxy-cacert ca.pem`
  6. DoH variant: put the same certificate on a DoH server at 43406, then run `curl -sS http://foo.test:43020/d --doh-url https://localhost:43406/dns-query --cacert ca.pem`
  7. Linux release build: run `curl -sS -v https://localhost:43401/ --cacert ca.pem`
- **Expected:**
  - REF exits 60 on steps 4 and 5 with `curl: (60) schannel: error 0x00000010` (CERT_TRUST_IS_NOT_VALID_FOR_USAGE).
  - On step 6, REF prints `curl: (6) Could not resolve host: foo.test`.
  - REF2 exits 60 on step 7 with `curl: (60) SSL certificate OpenSSL verify result: unsuitable certificate purpose (26)`.
- **Actual:** PORT prints `SECRET` and exits 0 on every step, reproduced twice each.
  - PORT rejects the certificate (exit 60) only when it takes the SslStream route: on Windows with `--ssl-no-revoke`, and on Linux without `-v`.
  - The hand-built route is also selected by `--curves`, `--sigalgs`, `--no-sessionid`, `--ciphers`, `--tlsv1.0`, `--tlsv1.1`, `--tls-max` below 1.2, `--tls-earlydata`, `--ech` and `--cert-status`, and on Linux by `SSLKEYLOGFILE`. The orchestrator confirmed `--ssl-no-revoke --no-sessionid`, `--ssl-no-revoke --tlsv1.0` and `--ssl-no-revoke --ciphers CALG_AES_256`: all exit 0.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `ReadChainAnchors` (about line 210).
  - The `X509ChainPolicy` built for `--cacert` (CustomRootTrust) never calls `ApplicationPolicy.Add(<serverAuth 1.3.6.1.5.5.7.3.1>)`. Only `SystemStoreChainPolicy` does.
  - `HandBuiltCertificateVerifier.BuildChain` clones that policy as it is. SslStream adds the serverAuth check itself, so only the hand-built route is affected.
  - Fix: add the serverAuth OID to the `--cacert` policy, or add it in `BuildChain` after `Clone()`. Apply the same fix to `--proxy-cacert` and the DoH policy.
- **Acceptance check:**
  - On Windows, `curl -sS https://localhost:43401/ --cacert ca.pem` exits 60, and the test server logs no HTTP request.
  - On Linux, `curl -sS -v https://localhost:43401/ --cacert ca.pem` exits 60 in the same way.
  - The proxy command exits 60, and the DoH command exits 6.

### STD-028: Hand-built TLS client accepts a single-label wildcard certificate (`*.test`) that curl refuses
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** HTTPS host-name verification
  - Windows: the default `--cacert` route.
  - Linux build: under `-v`.
- **Leaks credentials / weakens security:** yes. An attacker needs a trusted CA to issue a TLD-level wildcard.
- **Repro:**
  1. Issue a leaf signed by a test CA `ca.pem`, with `subjectAltName=DNS:*.test` and a reachable CRL distribution point.
  2. Serve it with a Python `ssl` HTTPS server on 127.0.0.1:43402.
  3. Run `curl -sS https://a.test:43402/ --resolve a.test:43402:127.0.0.1 --cacert ca.pem`
  4. Also run it with `--ssl-no-revoke --curves P-256`, through `-x http://<any CONNECT proxy>`, and on Linux with `-v`.
- **Expected:**
  - REF exits 60 with `curl: (60) schannel: CertGetNameString() failed to match connection hostname (a.test) against server certificate names`.
  - REF2 exits 60 with `SSL: no alternative certificate subject name matches target hostname 'a.test'`. curl requires at least two dots in a wildcard pattern.
  - PORT's own SslStream route (`--ssl-no-revoke` alone) also exits 60.
- **Actual:** exit 0, and the body is delivered, on every variant listed in the repro. These patterns behave like REF: `*.a.test` vs `x.a.test`, `*.test` vs `b.a.test`, `f*.test`, and `*`.
- **Likely location:** `Curl.Networking.UnitLibrary/HandBuiltCertificateVerifier.cs`, `BuildChain`.
  - It calls `sent[0].MatchesHostname(...)`, which applies .NET's wildcard rules.
  - `ServerCertificateVerification.WithTheNameCheckCurlRuns` can only clear a mismatch, never add one.
  - Fix: match the SAN DNS names with curl's rules. `SchannelCommonNameCheck.PatternMatchesHost` already implements the two-dot rule.
- **Acceptance check:**
  - The repro command exits 60 with REF's message.
  - `https://x.a.test` against a `*.a.test` certificate still succeeds.

### STD-029: Linux build accepts a server certificate whose keyUsage forbids TLS server use
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** HTTPS certificate verification, Linux build (OpenSSL profile)
- **Leaks credentials / weakens security:** yes (minor)
- **Repro:**
  1. Use the `curl-linux-x64` release of commit 2d2ad7f under WSL Ubuntu.
  2. Issue a leaf signed by a test CA `ca.pem`, with `subjectAltName=DNS:localhost,IP:127.0.0.1` and `keyUsage=critical,keyCertSign`. It has no digitalSignature and no keyEncipherment.
  3. Serve it on 127.0.0.1:43404.
  4. Run `curl -sS https://localhost:43404/ --cacert ca.pem`
- **Expected (REF2, OpenSSL):** exit 60, `curl: (60) SSL certificate OpenSSL verify result: unsuitable certificate purpose (26)`. Windows REF (Schannel) accepts this certificate, and so does the Windows PORT, so Windows behavior already matches.
- **Actual (Linux PORT):** exit 0, and the body is delivered, with and without `-v`. Reproduced twice.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, the OpenSSL-build branch of `Judge`. On Linux, .NET's chain build does not enforce the leaf's KeyUsage for TLS. When `!matchesSchannelBuild` and the leaf has a keyUsage extension, require digitalSignature (or keyEncipherment for RSA key exchange).
- **Acceptance check:** on the Linux build, the repro command exits 60 with `unsuitable certificate purpose (26)`.

### STD-007: `--ftp-ssl-ccc` always fails with exit 81, though REF 8.22.0 Schannel clears the control channel and completes
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** FTPS: `--ftp-ssl-ccc` and `--ftp-ssl-ccc-mode`, with explicit and implicit TLS
- **Carried over from:** STD-007 in report 2026-11-11T0646. It is still open.
- **Repro:**
  1. Make a self-signed certificate: `openssl req -x509 -newkey rsa:2048 -nodes -keyout key.pem -out cert.pem -days 30 -subj /CN=localhost`
  2. Run a Python FTP server on 127.0.0.1:44031 with this behavior:
     - It supports USER, PASS, PWD, EPSV, TYPE, SIZE, RETR, STOR and QUIT.
     - On `AUTH`, it replies `234`, then calls `ssl.SSLContext(PROTOCOL_TLS_SERVER).wrap_socket(sock, server_side=True)`.
     - It answers `PBSZ` and `PROT` with `200`.
     - On `CCC`, it replies `200 CCC ok`, calls `sock = sock.unwrap()` (which exchanges close_notify), and continues in plain text.
     - It serves `f.txt` with the content `0123456789ABCDEF\n`.
  3. Run a second instance on 44032 that wraps TLS immediately on accept (implicit FTPS).
  4. Run these commands:
     1. `curl -sS -k --ssl-reqd --ftp-ssl-ccc ftp://127.0.0.1:44031/f.txt`
     2. `curl -sS -k --ssl-reqd --ftp-ssl-ccc --ftp-ssl-ccc-mode active ftp://127.0.0.1:44031/f.txt`
     3. `curl -sS -k --ssl-reqd --ftp-ssl-ccc -T u.txt ftp://127.0.0.1:44031/ccc.txt`, where `u.txt` contains `HELLOWORLD\n`
     4. `curl -sS -k --ftp-ssl-ccc ftps://127.0.0.1:44032/f.txt`
- **Expected (REF):** exit 0 for all four.
  - Commands 1, 2 and 4 print `0123456789ABCDEF`.
  - Command 3 stores `ccc.txt`.
  - The server sees `AUTH SSL; USER; PASS; PBSZ 0; PROT P; CCC; PWD; EPSV; TYPE I; SIZE f.txt; RETR f.txt; QUIT`.
- **Actual (PORT):**
  - No stdout. stderr is `curl: (81) Failed to clear the command channel (CCC)`, and the exit code is 81 for all four.
  - The connection drops right after `CCC`. PWD and QUIT are never sent, and no file is stored.
- **Likely location:**
  - `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, the CCC exchange (about lines 771–790). Its doc says "exit 81 … as curl 8.21.0".
  - `Curl.Networking.UnitLibrary/SslStreamTlsProvider.cs:477` creates `SslStreamConnection(..., clearsTls: !_matchesSchannelBuild)`.
  - `HandBuiltTlsConnection.cs` `ClearTlsAsync` (about line 92) returns null when `clearsTls` is false.
  - ADR-0280 was measured against 8.21.0, but 8.22.0 Schannel completes the clear.
- **Acceptance check:**
  - Commands 1, 2 and 4 print `0123456789ABCDEF` and exit 0.
  - Command 3 stores `HELLOWORLD\n` and exits 0.
  - The server log shows `PWD` after `200 CCC ok`.

### STD-030: FILE and TFTP uploads are reported as downloads in `-w` (`%{size_upload}` 0, `%{size_download}` = bytes uploaded)
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** `file://` with `-T`, `tftp://` with `-T`, `--write-out`
- **Repro:** use Git Bash. For the TFTP commands, run any TFTP server on 127.0.0.1:44069 that accepts write requests (WRQ), for example a Python RFC 1350 server.
  ```
  printf 'HELLO\n' > s6.txt
  curl -sS -w "up=%{size_upload} down=%{size_download} speed_up=%{speed_upload}\n" -T s6.txt file:///$(cygpath -m $PWD)/w.out
  curl -sS -w "up=%{size_upload} down=%{size_download}\n" -T s6.txt tftp://127.0.0.1:44069/w1.txt
  head -c 300000 /dev/urandom > big.src
  curl -sS -w "up=%{size_upload} down=%{size_download} spu=%{speed_upload}\n" -T big.src tftp://127.0.0.1:44069/w2.bin
  ```
- **Expected (REF):** `up=6 down=0 speed_up=<non-zero>`, then `up=6 down=0`, then `up=300000 down=0 spu=<non-zero>`. PORT's FTP, SFTP and SCP uploads already report this correctly.
- **Actual (PORT):** `up=0 down=6 speed_up=0`, then `up=0 down=6`, then `up=0 down=300000 spu=0`. Exit 0. The uploaded file contents are correct.
- **Likely location:**
  - `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`: `UploadIntoAsync` and `UploadIntoDestinationAsync` return `TransferResult.Success(transferred)` without `Report = new TransferReport { UploadSize = ... }`.
  - `Curl.Original.Protocol.Tftp.UnitLibrary/TftpUpload.cs` and `TftpProtocolHandler.cs` have the same gap.
  - Compare `SmbFileTransfer.Uploaded(...)` and `Ssh/Sftp/SftpFileUpload.cs`, which set `UploadSize`.
- **Acceptance check:** the three commands print `up=6 down=0 speed_up=<n>0>`, `up=6 down=0` and `up=300000 down=0 spu=<n>0>`.

### STD-031: `-J` together with `-C -` is not refused; PORT downloads instead of exiting 2
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** CLI: `-J` (`--remote-header-name`) with `-C -` (`--continue-at -`)
- **Repro:**
  1. Run this server on 127.0.0.1:41000. It answers every GET with `Content-Disposition: attachment; filename="fromcd.txt"` and the body `cd body\n`:
     ```python
     import http.server
     class H(http.server.BaseHTTPRequestHandler):
         protocol_version = "HTTP/1.1"
         def do_GET(self):
             b = b"cd body\n"; self.send_response(200)
             self.send_header("Content-Disposition", 'attachment; filename="fromcd.txt"')
             self.send_header("Content-Length", str(len(b))); self.end_headers(); self.wfile.write(b)
     http.server.ThreadingHTTPServer(("127.0.0.1", 41000), H).serve_forever()
     ```
  2. In an empty directory, run these commands:
     - `curl -s -OJ -C - http://127.0.0.1:41000/cd; echo rc=$?; ls`
     - `curl -sS -J -C - -o o.txt http://127.0.0.1:41000/cd; echo rc=$?`
     - `printf 'remote-header-name\nremote-name\ncontinue-at = -\n' > cfg; curl -sS -K cfg http://127.0.0.1:41000/cd`
- **Expected (REF):**
  - stderr is `curl: --continue-at and --remote-header-name cannot be combined`, followed by `curl: try 'curl --help' or 'curl --manual' for more information`. These lines are printed even with `-s`.
  - Exit 2. No request is made and no file is written.
  - The check applies within one option group only. `-OJ URL --next -C - -o y URL` is accepted.
- **Actual (PORT):**
  - All three commands make the request and exit 0, writing `fromcd.txt`, `o.txt` and `fromcd.txt`.
  - If a file named `cd` (5 bytes) already exists, PORT sends `Range: bytes=5-` and fails with `curl: (23) client returned ERROR on write of 56 bytes`.
- **Likely location:** `Curl.Cli.UnitLibrary/CommandLineRefusal.cs`, next to `ContinueAtExclusiveWith` and `ContinueAtExclusiveWithNoClobber`. Add a per-group rule: `-C -` together with `-J` exits 2 with REF's two lines.
- **Acceptance check:** `curl -s -OJ -C - http://127.0.0.1:41000/cd; echo $?` prints REF's two lines and `2`, and the directory stays empty.

### STD-032: `-O` with a URL that yields no file name continues to later URLs and exits 0; REF stops the run with exit 3
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** CLI: `-O`, `--remote-name-all`, and the file name taken from `-OJ`
- **Data loss / silent wrong operation:** yes. The failure is hidden by exit 0, and later URLs run where REF would stop.
- **Repro:**
  1. `mkdir -p w/f && echo good > w/f/good.txt && python -m http.server 41000 --bind 127.0.0.1 -d w`
  2. In an empty directory, run these commands:
     1. `curl -sS -O "http://127.0.0.1:41000/f/a b" -O http://127.0.0.1:41000/f/good.txt; echo rc=$?; ls`
     2. `curl -sS --remote-name-all "http://127.0.0.1:41000/f/a b" http://127.0.0.1:41000/f/good.txt; echo rc=$?; ls`
     3. `curl -sS -O "foo://x/z" -O http://127.0.0.1:41000/f/good.txt; echo rc=$?`
     4. `curl -sS -O "http://127.0.0.1:41000/f/a b"; echo rc=$?`
- **Expected (REF):**
  - Commands 1, 2 and 4 print `curl: Failed to extract a filename from the URL to use for storage`, then `curl: (3) URL using bad/illegal format or missing URL`. Exit 3. The second URL is not fetched and no file is written.
  - Command 3 prints the same first line, then `curl: (1) Unsupported protocol`. Exit 1.
  - A `-OJ` response with `Content-Disposition: attachment; filename=" "` also gives the "Failed to extract" line and the `(3)` line.
- **Actual (PORT):**
  - Commands 1 and 2 print `curl: (3) URL rejected: Malformed input to a URL function`, then fetch and save `good.txt`, and exit 0.
  - Command 3 prints `curl: (1) Protocol "foo" not supported` and exits 0.
  - Command 4 exits 3, but with a different single line.
  - The `filename=" "` case prints `curl: (3) URL rejected: Malformed input to a URL function`.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`, `ResolveOutputFile` and `RemoteNameUrlPath` (about lines 4548–4610). These handle a failed name extraction as a per-URL error.
  - REF's wording already exists as `IpfsRemoteNameMessage` (line 594).
  - A failed remote-name extraction should print that message and the `(3)` line, then end the whole run with exit 3, or with the URL's own error code for a bad scheme.
- **Acceptance check:** command 1 prints REF's two lines and `rc=3`, and the directory stays empty.

### STD-033: IP-address URL accepted against a certificate with only `CN=<IP>` and no subjectAltName (Schannel build)
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTPS host-name verification, Windows
- **Repro:**
  1. Issue a leaf signed by a test CA `ca.pem`, with subject `/CN=127.0.0.1` and no subjectAltName.
  2. Serve it on 127.0.0.1:43403 (with a CRL distribution point) and on 43114 (without one).
  3. Run `curl -sS https://127.0.0.1:43403/ --cacert ca.pem`
  4. Run `curl -sS https://127.0.0.1:43114/ --cacert ca.pem --ssl-no-revoke`
- **Expected (REF):** exit 60, `curl: (60) schannel: CertFindExtension() returned no extension.` REF2 (OpenSSL) accepts, so this matters only for the Schannel-profile build.
- **Actual (PORT):** exit 0, and the body is delivered, on both the SslStream and hand-built routes. PORT already prints REF's message for a `CN=localhost` certificate reached by IP.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `WithoutNameMismatchSchannelAccepts`, and `TlsFailureMessages` (`SchannelIpAddressWithoutAlternativeNames`). In the Schannel build with `--cacert`, an IP-literal target against a certificate with no SAN extension must be a mismatch.
- **Acceptance check:** both commands exit 60 with `schannel: CertFindExtension() returned no extension.`

### STD-034: Certificate-chain failures always say "untrusted root" instead of the specific Schannel error
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTPS verification error text (exit 60)
- **Repro:** sign test leaves from a test CA `ca.pem`, serve them with Python `ssl` servers, and run each with `curl -sS https://localhost:<port>/ --cacert ca.pem --ssl-no-revoke`:
  - 43101: leaf signed by a different key that has the same issuer DN
  - 43102: leaf signed by a CA:FALSE leaf
  - 43103: leaf with only the clientAuth EKU
  - 43110: leaf under a name-constrained intermediate (permitted `allowed.test`)
  - 43111: chain that violates pathlen:0
  - 43113: leaf with a corrupted signature
- **Expected (REF):** exit 60 in every case, with these messages:
  - 43101 and 43113: `curl: (60) schannel: error 0x00000008`
  - 43102 and 43111: `curl: (60) schannel: error 0x00000400`
  - 43103: `curl: (60) schannel: error 0x00000010`
  - 43110: `curl: (60) schannel: error 0x00004000`
- **Actual (PORT):** exit 60 in every case, always with `curl: (60) schannel: the certificate or certificate chain is based on an untrusted root`. On the Linux build, the clientAuth case says `self-signed certificate in certificate chain (19)` where REF2 says `unsuitable certificate purpose (26)`.
- **Likely location:** `Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, the mapping from Schannel chain status to message. Any unmapped `X509ChainStatusFlags` value should print `schannel: error 0x%08x` with the CERT_TRUST_* value.
- **Acceptance check:** `curl -sS https://localhost:43113/ --cacert ca.pem --ssl-no-revoke` prints `curl: (60) schannel: error 0x00000008`.

### STD-035: SMTP/POP3/IMAP accept a final success reply before the NTLM SASL exchange has finished
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** SMTP, POP3 and IMAP SASL (`AUTH NTLM`, `AUTHENTICATE NTLM`)
- **Leaks credentials / weakens security:** yes (minor). It breaks the RFC 4422 §3.6 rule that the mechanism must finish. No password is sent.
- **Repro:**
  1. Run a Python line-based mock that advertises only NTLM:
     - SMTP: `250-AUTH NTLM` in the EHLO reply.
     - POP3: `SASL NTLM` in the CAPA reply.
     - IMAP: `AUTH=NTLM` in the CAPABILITY reply.
  2. Have it answer the client's NTLM Type-1 message at once with a final success, and never send a Type-2 challenge:
     - SMTP: `235 ok`
     - POP3: `+OK`
     - IMAP: `<tag> OK auth`
  3. Run these commands:
     - `curl -sS smtp://127.0.0.1:45019/x -u user:secret --mail-from a@b --mail-rcpt c@d -T m.txt`
     - `curl -sS pop3://127.0.0.1:45026/1 -u user:secret`
     - `curl -sS "imap://127.0.0.1:45039/INBOX/;UID=1" -u user:secret`
- **Expected (REF):** exit 67, `curl: (67) Login denied`. No further command is sent.
- **Actual (PORT):** exit 0, and the session continues:
  - SMTP sends MAIL FROM, RCPT TO and DATA, and delivers the mail.
  - POP3 sends RETR 1 and prints the message.
  - IMAP sends SELECT and FETCH and prints the message.
- **Likely location:** each of these accepts success once any SASL message has been sent, without asking the `ISaslExchange` (`SecurityContextSaslExchange`) whether the mechanism has finished:
  - `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSaslAuthentication.cs`, about line 372: `reply.Code == Authenticated && messageSent ? ExchangeOutcome.Accepted`
  - `Curl.Original.Protocol.Imap.UnitLibrary/ImapAuthentication.cs`, about line 348
  - `Curl.Original.Protocol.Pop3.UnitLibrary/Pop3Login.cs`, about lines 290–292
- **Acceptance check:**
  - With the mock, all three commands exit 67 with `curl: (67) Login denied`, and the server log shows no command after the Type-1 line.
  - With a PLAIN-only mock, success after the PLAIN response still exits 0.

### STD-036: LDAP `--digest` treats a plain bind success as a completed login without running DIGEST-MD5
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** LDAP with `-u` and `--digest`
- **Leaks credentials / weakens security:** yes (minor). The login succeeds without the mechanism running. No password is sent.
- **Repro:**
  1. Run an LDAP mock on 127.0.0.1:45001. It answers every BindRequest with a BindResponse of resultCode 0 and no serverSaslCreds, and answers every SearchRequest with one entry, `cn=a`.
  2. Run `curl -sS "ldap://127.0.0.1:45001/dc=x" -u "cn=admin,dc=x:pw" --digest`
- **Expected (REF):** exit 38, `curl: (38) LDAP local: bind via ldap_win_bind Protocol Error`. No search output.
- **Actual (PORT):** exit 0. It prints `DN: cn=a …` and never answers a DIGEST-MD5 challenge. Reproduced twice.
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapAuthenticatedBind.cs`, `DigestAsync`. It returns `initial` when the first reply is not `SaslBindInProgress`, and `BindAsync` then treats `reply.IsSuccess` as bound.
- **Acceptance check:**
  - The command exits 38 with REF's message, prints nothing to stdout, and sends no SearchRequest.
  - `--basic` against the same mock still exits 0.

### STD-037: SMTP SASL aborts with exit 94 on an unreadable DIGEST-MD5 challenge instead of cancelling and trying the next mechanism
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** SMTP SASL mechanism fallback
- **Repro:**
  1. Run an SMTP mock on 127.0.0.1:45018. It advertises `250-AUTH DIGEST-MD5 NTLM` in the EHLO reply and answers `AUTH DIGEST-MD5` with `334 ` (an empty challenge).
  2. Run `curl -sS smtp://127.0.0.1:45018/x -u user:secret --mail-from a@b --mail-rcpt c@d -T m.txt`
- **Expected (REF):** REF sends `*` to cancel, then `AUTH NTLM` with a Type-1 message. Against this mock it ends with exit 67 (`Login denied`).
- **Actual (PORT):** exit 94, `curl: (94) An authentication function returned an error`. It closes after `AUTH DIGEST-MD5`, with no `*` cancel, no fallback and no QUIT.
- **Likely location:** `Curl.Authentication.UnitLibrary/SaslAuthenticator.cs` (`DigestMd5Answer`, `DigestMd5Failed`), together with the cancel path in `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSaslAuthentication.cs`.
- **Acceptance check:**
  - The server log shows `AUTH DIGEST-MD5`, then `*`, then `AUTH NTLM` with an NTLMSSP Type-1 message.
  - curl exits 67 with `Login denied`.

### STD-038: `file://` upload onto its own source file empties the file and exits 0; REF reports exit 26
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `file://` with `-T`
- **Data loss / silent wrong operation:** yes. The source is destroyed and success is reported. REF destroys it too, but fails loudly.
- **Repro:** use Git Bash.
  ```
  mkdir src; printf 'HELLO\n' > src/s.txt; cd src
  curl -sS -T s.txt file:///$(cygpath -m $PWD)/s.txt ; echo "exit $?"; od -c s.txt
  printf 'HELLO\n' > s.txt
  curl -sS -T s.txt file:///$(cygpath -m $PWD)/ ; echo "exit $?"; od -c s.txt
  ```
  The second command's URL ends in `/`, so curl appends the file name and the target is the same file.
- **Expected (REF):** `curl: (26) client read function EOF fail, only 0/6 of needed bytes read` and exit 26, in both cases.
- **Actual (PORT):** no stderr and exit 0 in both cases. The file is left empty (0 bytes). Reproduced three times.
- **Likely location:** `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`, `UploadIntoAsync`. It computes `needed = RemainingLength(upload)` after `UploadIntoDestinationAsync` (about line 857) has opened the destination with `FileWriteMode.Truncate`. Capture the source length before truncating, or refuse when the source and destination are the same file.
- **Acceptance check:** both commands print `curl: (26) client read function EOF fail, only 0/6 of needed bytes read` and exit 26.

### STD-039: SMB is documented as a served Original protocol, but every build disables it
- **Severity:** Low
- **Confidence:** Probable. The mismatch between docs and behavior is confirmed on Windows; the Linux build was not run.
- **Area:** SMB documentation
- **Repro:**
  - `curl -sS smb://127.0.0.1:44445/share/x; echo $?`
  - `curl -sS smbs://127.0.0.1:44445/share/x; echo $?`
  - `curl -V`
- **Expected:** README.md (Protocols list, lines 20–23) and the SMB row of `Documentation/Protocols.md` both describe smb and smbs as served ("Downloads a file from a share, or uploads one with `-T`…"). The Linux reference family (REF2, curl 8.18 OpenSSL) lists `smb smbs` in `-V` and tries to connect.
- **Actual:**
  - PORT prints `curl: (1) Protocol "smb" is disabled` and exits 1, and `-V` lists no smb or smbs. This matches Windows REF exactly.
  - `Curl.Engine.UnitLibrary/EngineComposition.cs:196` registers `DisabledProtocolHandler(["smb","smbs"])` unconditionally, on every OS, so `SmbProtocolHandler` is never reached.
- **Likely location:** README.md, `Documentation/Protocols.md` (SMB row), and `EngineComposition.cs:196`.
- **Acceptance check:** either README and Protocols.md say SMB is disabled in all builds, matching `curl -V`, or, on a build whose reference curl has SMB, `curl -V` lists `smb smbs` and `curl -sS smb://127.0.0.1:1/s/x` exits 7.

### STD-040: With `-u`, a netrc option and `-L`, PORT does not look up netrc credentials for the redirect target host
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTP `.netrc` (`--netrc-file`, `--netrc-optional`) with `-u` and `-L`
- **Repro:**
  1. Run this echo server on 127.0.0.1:42001 and on 127.0.0.1:42002. The path `/r?status=302&h=Location:<url>` returns a 302 with that Location header:
     ```python
     import http.server, urllib.parse, sys
     class H(http.server.BaseHTTPRequestHandler):
         protocol_version = "HTTP/1.1"
         def do_GET(self):
             u = urllib.parse.urlsplit(self.path); q = urllib.parse.parse_qs(u.query)
             body = ("\n".join([self.requestline] + [f"{k}: {v}" for k, v in self.headers.items()]) + "\n").encode()
             self.send_response(int(q.get("status", ["200"])[0]))
             for h in q.get("h", []): k, v = h.split(":", 1); self.send_header(k, v)
             self.send_header("Content-Length", str(len(body))); self.end_headers(); self.wfile.write(body)
     http.server.ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), H).serve_forever()
     ```
  2. `printf 'machine a.test login nuser password npass\nmachine b.test login buser password bpass\n' > netrc`
  3. `curl -s --resolve a.test:42001:127.0.0.1 --resolve b.test:42002:127.0.0.1 -L -u user:pass --netrc-optional --netrc-file netrc "http://a.test:42001/r?status=302&h=Location:http://b.test:42002/echo"`
- **Expected (REF):**
  - The first hop sends `Authorization: Basic dXNlcjpwYXNz`.
  - The hop to b.test sends `Authorization: Basic YnVzZXI6YnBhc3M=`, which is b.test's own netrc entry.
- **Actual (PORT):**
  - The first hop is the same as REF.
  - The b.test hop sends no Authorization header.
  - Without `-u`, PORT does look up netrc for each hop, as REF does.
  - This is not a leak: PORT is stricter than REF.
- **Likely location:** `Curl.Engine.UnitLibrary/TransferCredentialLookup.cs`, `ForRedirectHops`. It returns null when `UserOptionWins(authentication)`.
- **Acceptance check:** the echoed headers from the command include `Authorization: Basic YnVzZXI6YnBhc3M=`.

### STD-041: With `--tr-encoding`, `%{size_download}` counts the gzip-encoded bytes; REF counts the decoded bytes
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTP `--tr-encoding` with `-w %{size_download}`
- **Repro:**
  1. Run a raw server on 127.0.0.1:42002. For `GET /enc/te`, it sends this response: `g = gzip.compress(b"hello world " * 50)` (600 bytes in, 39 bytes out), then `sock.sendall(b"HTTP/1.1 200 OK\r\nTransfer-Encoding: gzip, chunked\r\n\r\n" + b"%x\r\n" % len(g) + g + b"\r\n0\r\n\r\n")`.
  2. Run `curl -s --tr-encoding http://127.0.0.1:42002/enc/te -o NUL -w "%{size_download} %{size_header}\n"`
- **Expected (REF):** `600 126`
- **Actual (PORT):** `39 126`. The decoded body is identical. With Content-Encoding and `--compressed`, both REF and PORT count 39.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpResponseBodyReader.cs`, `CopyAsync`. Its `decodeTransfer` doc says `BytesWritten` "still counts the encoded bytes". Transfer-Encoding codings should be counted after decoding.
- **Acceptance check:** the command prints `600 126`.

### STD-042: A Digest `algorithm=MD5-sess` challenge without `qop` fails at once with exit 94; REF sends an answer
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTP `--digest`
- **Repro:**
  1. Run a server on 127.0.0.1:42001 that always answers 401 with `WWW-Authenticate: Digest realm="r", nonce="n1", algorithm=MD5-sess` (no qop) and echoes the request headers as its body.
  2. Run `curl -sS --digest -u user:pass http://127.0.0.1:42001/x -w "%{http_code}\n"`
- **Expected (REF):** REF sends a second request with `Authorization: Digest username="user",realm="r",nonce="n1",uri="/x",algorithm=MD5-sess,response="…"`, prints the server's 401 body and `401`, and exits 0.
- **Actual (PORT):** no Authorization request is sent. stdout is `000`, stderr is `curl: (94) An authentication function returned an error`, and the exit code is 94.
- **Likely location:** `Curl.Authentication.UnitLibrary/DigestSspiChallenge.cs`, `IsQopRefused`. It returns refused for `qopList is null && algorithm.IsSession`. MD5-sess with `qop=auth` already matches REF.
- **Acceptance check:** the command sends one request whose Authorization header carries `algorithm=MD5-sess`, prints `401`, and exits 0.

### STD-043: `-H @file` splits a header line on a lone CR; C curl sends it as one line
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTP `-H @file` request bytes
- **Repro:**
  1. Run a server on 127.0.0.1:41000 that echoes the raw request head as its body.
  2. Run `printf 'X-A: a\rX-B: b\n' > hf; curl -s -H @hf http://127.0.0.1:41000/echo | od -c`
- **Expected (REF and REF2):** the request contains `X-A: a\rX-B: b\r\n`. curl splits a header file on LF only, and strips one trailing CR per line.
- **Actual (PORT):** the request contains `X-A: a\r\nX-B: b\r\n`, which is two headers.
- **Likely location:** `Curl.Cli.UnitLibrary/CommandLineOptionTable.cs` line 1100, `.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)`. Split on `'\n'` only and trim one trailing `'\r'`. Check `FormPartParameterReader.AddHeaderFileLines` (`-F …;headers=@file`) the same way.
- **Acceptance check:** the `od -c` output contains `X - A :   a \r X - B :   b \r \n`.

### STD-044: `%{num_headers}` counts response headers instead of trailers for HTTP/1.1 chunked responses that have trailers
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `-w %{num_headers}`
- **Repro:**
  1. Run a raw server on 127.0.0.1:41000 that answers any request with `HTTP/1.1 200 OK\r\nX-A: 1\r\nX-B: 2\r\nTransfer-Encoding: chunked\r\n\r\n2\r\nhi\r\n0\r\nX-T: 1\r\n\r\n` and then closes.
  2. Run `curl -s -o NUL -w "%{num_headers}\n" http://127.0.0.1:41000/`
- **Expected (REF and REF2):** `1`. When trailers are present, curl reports the trailer count.
- **Actual (PORT):** `3`. Without trailers, PORT and REF agree.
- **Likely location:** the HTTP/1.1 chunked path never sets `TransferReport.TrailerCount`. `HttpChunkedDecoder.TrailerCount` only feeds `HttpResponseBodyReader.HeadersStored`, and `HttpProtocolHandler.cs` (about line 3699) sets `TrailerCount` for HTTP/2 only. `Curl.Output.UnitLibrary/TransferWriteOutVariables.cs:147` already prefers `TrailerCount` when it is above 0.
- **Acceptance check:** the command prints `1`.

### STD-045: `-v --stderr -` writes header lines ending in `\r\r\n` when the body also goes to stdout (Windows)
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `-v` with `--stderr -` on Windows
- **Repro:** `curl -s -v --stderr - http://127.0.0.1:41000/a > o.bin`, against any HTTP server. Then inspect the bytes after `> GET /a HTTP/1.1` in `o.bin`.
- **Expected (REF):** `> GET /a HTTP/1.1\r\n`, because stdout is in binary mode when the body goes there. With `-o x.out` added, REF writes `\r\r\n` (text mode).
- **Actual (PORT):** `\r\r\n` in both cases. `--trace-ascii -` already switches mode correctly, so only the `-v` writer is affected.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` and `TransferEventOutput.cs`. The verbose writer's stdout target does not get the binary-mode switch that the `--trace-ascii -` target gets.
- **Acceptance check:** `python -c "d=open('o.bin','rb').read(); i=d.find(b'GET /a'); print(d[i:i+20])"` shows `GET /a HTTP/1.1\r\n> H`.

### STD-046: `-v` leaves out the "Cannot resume" info line when the server ignores a Range request
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** HTTP `-C` with `-v`
- **Repro:**
  1. Run a server on 127.0.0.1:41000 that answers `GET /norange` with `200` and `Content-Length: 1000`, ignoring Range.
  2. Run `curl -sS -v -C 10 http://127.0.0.1:41000/norange -o NUL`
- **Expected (REF and REF2):** after `< Content-Length: 1000`, the output shows these lines in order:
  - `* HTTP server does not seem to support byte ranges. Cannot resume.`
  - `< `
  - `* closing connection #0`
  - `curl: (33) HTTP server does not seem to support byte ranges. Cannot resume.`
- **Actual (PORT):** the same output without the `* HTTP server does not seem …` info line. The exit code (33) and the final error line match.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpDownloadConditions.cs` line 184. It throws `HttpTransferException(RangeError, ResumeNotSupported)` without first reporting the info line. The `-f` and `--max-filesize` paths do report theirs.
- **Acceptance check:** `curl -sS -v -C 10 http://127.0.0.1:41000/norange -o NUL 2>&1 | grep -c "^\* HTTP server does not seem"` prints `1`.

### STD-047: `--manual` into a pipe that closes early prints an error and exits 2
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** CLI `-M` (`--manual`)
- **Repro:** `curl --manual | head -1; echo "rc=${PIPESTATUS[0]}"`
- **Expected (REF and REF2):** the first manual line, no stderr, and `rc=0`.
- **Actual (PORT):** the first manual line, then `curl: (2) The pipe has been ended.`, and `rc=2`.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs` lines 1189–1193. The `IOException` from `WriteStandardOutputLinesAsync(informationLines)` reaches the top-level handler. Catch it there and return `CurlExitCode.Ok` without a message.
- **Acceptance check:** `curl --manual | head -1 >/dev/null; echo ${PIPESTATUS[0]}` prints `0`, and stderr is empty.

---

# Part B — .NET extension protocols and options (judged against the port's own docs and specs, never against C curl)

## What matched (no task needed)

- **Plugin protocol (~14 cases):** `.cmd` and `.bat` helpers refuse URLs that contain cmd metacharacters, with exit 7 (ADR-1248). Safe URLs reach the helper as a single argument. Redirects to plugin schemes are refused.
- **MCP over HTTP (~12 cases):** bearer tokens, `-H`, `-u` and `-A` are sent with every request. A 401 gives exit 67. A 307 is not followed. Certificates are verified.
- **XMPP (~9 cases):** `--ssl-reqd` gives exit 64. A STARTTLS upgrade verifies the certificate. PLAIN credentials are sent only after TLS.
- **Storage (s3, gs, az, abfs, abfss; ~30 cases):** `-X` and `-I` are refused with exit 4 and no request. Requests are signed with SigV4, GOOG4-HMAC, Bearer or SAS as appropriate. Redirects are not followed. HTTPS endpoints verify certificates.
- **OCI (~10 cases):** an `http://` token realm is refused. A blob redirect never carries Authorization. Redirect targets are verified.
- **TLS sweep:** all 12 extension TLS schemes exit 60 without `-k`. No bypass was found.
- **Messaging (~70 cases):**
  - Publish and receive with `-d` and `-T` work on nats, stomp, mqtt5, redis, kafka, amqp and coap.
  - A refused login exits 67 on all brokers.
  - A connection reset exits 56 on 10 of 11 schemes.
  - `-m` gives exit 28 on 11 schemes.
  - The output formats of dns (text and JSON), grpc, signalr and socketio match their docs.
  - URL validation exits 3.
- **Extension options (~120 cases):**
  - All 87 options are recognised. `CURL_EXTENSIONS=0` gating is exact.
  - GraphQL, JSON-RPC, Connect, gRPC-Web, OpenAPI and `.http` files work.
  - `--segments`, `--checksum`, `--content-digest`, record/replay without `-L`, codegen and WebDAV (including traversal refusal) work.
  - `--dpop` drops Authorization on a cross-host redirect.
  - `--log-level` redacts secrets.
  - `--require-sct` and `--mldsa-verify` exit 60 even with `-k`.

## Findings

### EXT-029: `mcp+stdio://` passes URL query arguments through cmd.exe unescaped when the server program is a `.cmd`/`.bat` file (command injection)
- **Severity:** High
- **Confidence:** Confirmed (re-reproduced by the orchestrator)
- **Area:** `mcp+stdio` (the MCP client's stdio transport), Windows
- **Leaks credentials / weakens security:** yes
- **Repro:**
  1. Create `C:\t\mcpsrv\srv.cmd` with these three lines:
     ```
     @echo off
     >>"%~dp0mcpargs.log" echo [%*]
     exit /b 0
     ```
  2. Put the folder on PATH and switch to a work directory: `$env:PATH="C:\t\mcpsrv;$env:PATH"; mkdir C:\t\run; cd C:\t\run`
  3. Run each of these commands:
     - `curl.exe -sS 'mcp+stdio://localhost/srv.cmd?a%26echo.%3Epwn_mcp1.txt'`
     - `curl.exe -sS 'mcp+stdio://localhost/srv.cmd?a%22%26echo.%3Epwn_mcp2.txt%26%22'`
     - `curl.exe -sS 'mcp+stdio://localhost/srv.cmd?%25PATH%25'`
     - `curl.exe -sS 'mcp+stdio://localhost/C:/t/mcpsrv/srv.cmd?a%26echo.%3Epwn_mcp3.txt'`
- **Expected:**
  - `Documentation/Conformance/Extended/McpClient-Stdio.md` and the mcp text of `--extended-help` say that each `&`-separated, percent-decoded query part is one argument to the program.
  - The port's own rule for batch files is ADR-1248, in `Documentation/Conformance/Extended/Plugin.md` Discovery-3. It refuses any argument holding `& | < > ^ " %` or a control character with exit 7, before the program starts.
  - So each argument must arrive verbatim, or the start must be refused with exit 7.
- **Actual:**
  - `pwn_mcp1.txt`, `pwn_mcp2.txt` and `pwn_mcp3.txt` are created in the working directory, so cmd.exe ran the injected command.
  - curl then prints `curl: (8) The MCP server exited before it answered request 1.` and exits 8.
  - The `%PATH%` case passes the expanded PATH value instead of the literal `%PATH%`.
  - `npx.cmd`, which is commonly used to launch MCP servers, is such a batch file. Any script that puts untrusted text into an `mcp+stdio` query can therefore be made to run commands.
  - This is not reachable through `-L`, because redirects to `mcp+stdio` are refused.
- **Likely location:**
  - `Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpServerProcessStarter.cs`, `Start()`, uses `new ProcessStartInfo(command)` with `ArgumentList.Add(argument)` and no batch-file check. In production, `services.ProcessStarter` is null, so this starter is used (`Client/McpClientExtension.cs:24`).
  - `Client/McpStdioCommand.cs` percent-decodes the query parts, so `%26` becomes `&`.
  - Fix: apply `SystemHelperProcessStarter.RefuseUnsafeBatchArgument` (from `Curl.Extended.Protocol.Plugin.UnitLibrary`) to every argument when the program ends in `.cmd` or `.bat`, or route both through one shared starter. Then add the matching rows to McpClient-Stdio.md.
- **Acceptance check:**
  - None of the three injection commands creates a `pwn_mcp*.txt` file.
  - Each of them exits 7 with `curl: (7) Failed to start the MCP server srv.cmd: …`, and `mcpargs.log` is not written.
  - `mcp+stdio://localhost/srv.cmd?plain&args` still starts the server, and its log shows `[plain args]`.

### EXT-030: `--oauth2-client-credentials` sends its Bearer token to a different host after a `-L` redirect
- **Severity:** High
- **Confidence:** Confirmed (re-reproduced by the orchestrator)
- **Area:** `--oauth2-client-credentials`. `--oauth2-device` and `--oauth2-pkce` use the same transfer hook.
- **Leaks credentials / weakens security:** yes
- **Repro:**
  1. Run a token server on 127.0.0.1:48000:
     - `POST /token` answers `{"access_token":"TOK123","token_type":"Bearer","expires_in":3600}`.
     - `GET /echo` echoes the `Host` and `Authorization` request headers.
  2. Run a redirector on 127.0.0.1:48002 that answers every request with `302 Location: http://localhost:48000/echo`. The target host name differs from the first one.
  3. Run `curl -sS --oauth2-client-credentials http://127.0.0.1:48000/token --oauth2-client-id cid --oauth2-client-secret csec --oauth2-token-cache "" -L http://127.0.0.1:48002/x`
- **Expected:**
  - ADR-1075 says the extension "never changes what curl's own options do".
  - With the same redirector, PORT strips Authorization on the cross-host hop for both `-H "Authorization: Bearer HDR"` and `--oauth2-bearer XYZ`; both were checked.
  - So the token must not reach `localhost:48000` unless `--location-trusted` is given.
- **Actual:**
  - `localhost:48000` receives `Authorization: Bearer TOK123`, and curl exits 0.
  - The token endpoint is also called once per redirect hop.
  - Reproduced with a fresh cache, with the default cache, and independently by the orchestrator.
- **Likely location:** `Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2TransferHook.cs` line 55. `next(context.WithRequestHeaders([$"Authorization: Bearer {token.AccessToken}"]))` re-adds the header on every hop, without the host-change check that curl applies to Authorization.
- **Acceptance check:**
  - The request to `localhost:48000` arrives with no Authorization header.
  - With `--location-trusted` added, the request carries `Bearer TOK123`.

### EXT-010: `%{structured_field.<Name>}` with a mixed- or upper-case field name silently ends the whole `-w` output
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** `--structured-fields` with `-w`
- **Data loss / silent wrong operation:** yes (the output is silently truncated)
- **Carried over from:** EXT-010 in report 2026-11-11T0646. Lower-case names are now fixed; other cases are still open.
- **Repro:**
  1. Run an HTTP server on 127.0.0.1:48000 whose `/sf` route answers 200 with these headers: `Cache-Status: ExampleCache; hit; ttl=30` and `Priority: u=1, i`.
  2. Run `curl -s --structured-fields http://127.0.0.1:48000/sf -o NUL -w "A[%{structured_field.Priority}]B\n"`
  3. Repeat with `Cache-Status`, and with `PRIORITY`.
- **Expected:** field names are case-insensitive (RFC 9110 §5.1), and the `--structured-fields` help names `%{structured_field.<name>}`. The output should be `A[Dictionary of 2: u=Integer 1; i=Boolean true]B`, which is what `structured_field.priority` prints.
- **Actual:**
  - stdout is exactly `A[`, with no stderr and exit 0.
  - Without `--structured-fields`, even the lower-case name truncates the output.
  - An unknown short variable such as `%{nosuchvar}` warns and continues.
- **Likely location:** `Curl.Output.UnitLibrary/WriteOutTemplateRenderer.cs`, `RenderVariableAsync` (about line 337).
  - A name of `VariableNameBufferBytes` or more that `variables.TryGetVariableText` does not know jumps to the end of the template.
  - The lookup is case-sensitive.
  - The values are set in `Curl.Extension.StructuredFields.UnitLibrary`.
- **Acceptance check:** `curl -s --structured-fields http://127.0.0.1:48000/sf -o NUL -w "A[%{structured_field.Priority}]B[%{structured_field.Cache-Status}]C\n"` prints `A[Dictionary of 2: u=Integer 1; i=Boolean true]B[List of 1: Token ExampleCache [hit=Boolean true, ttl=Integer 30]]C`.

### EXT-031: `-T file` is silently ignored by grpc, signalr, socketio and webtransport, so a different operation runs
- **Severity:** Medium
- **Confidence:** Confirmed for grpc, signalr and socketio. Probable for webtransport (found from the source only).
- **Area:** `-T` on grpc/grpcs, signalr/signalrs, socketio/socketios and webtransport
- **Data loss / silent wrong operation:** yes
- **Repro:**
  - **grpc:**
    1. Run an HTTP/2 mock on 127.0.0.1:47163. It answers SETTINGS, replies with HEADERS `:status 200` and `content-type: application/grpc`, then DATA `00 00000004 0a026869`, then trailers `grpc-status: 0`, and logs every frame.
    2. Create `t.proto` containing `syntax="proto3"; package t; message Req{string name=1;} message Rep{string msg=1;} service S{rpc M(Req) returns (Rep);}`, and `req.json` containing `{"name":"zed"}`.
    3. Run `curl -sS -m 4 --grpc-proto t.proto -T req.json grpc://127.0.0.1:47163/t.S/M`
  - **signalr:**
    1. Run a mock on 127.0.0.1:47164 that answers `POST /hub/negotiate` with a WebSockets transport, completes the handshake, and answers type-1 invocations.
    2. Create `inv.json` containing `{"type":1,"target":"A","arguments":[]}`.
    3. Run `curl -sS -m 3 -T inv.json signalr://127.0.0.1:47164/hub`
  - **socketio:**
    1. Run an Engine.IO v4 mock on 127.0.0.1:47165 that logs every frame.
    2. Create `ev.json` containing `["e",1]`.
    3. Run `curl -sS -m 4 -T ev.json socketio://127.0.0.1:47165/ns`
- **Expected:**
  - The port's own convention, now applied to nats, stomp, mqtt5, redis, kafka, amqp and amqp1, is that `-T file` sends the file exactly as `-d` would. See `Documentation/Conformance/Extended/Nats.md` ("What `-T` does"), `Mqtt5.md` ("`-T` (upload)") and `Stomp.md` STOMP12-Send-3.
  - A scheme that cannot use `-T` must fail with exit 2 before connecting.
- **Actual:**
  - grpc sends an empty message (DATA `00 00000000`), prints the reply, and exits 0.
  - signalr never invokes anything. It goes into listen mode and ends with `curl: (28) Operation timed out after 3003 milliseconds with 0 bytes received`.
  - socketio joins `/ns`, sends no `42` event, prints the received events, and exits 0. With a URL ending in `/`, the file name is appended and the namespace becomes `/ev.json`.
  - webtransport builds its request from `context.PostData` only (`WebTransportProtocolHandler.cs:59`).
- **Likely location:** read `context.Upload` when `PostData` is null, as `Mqtt5ProtocolHandler.cs:93` does, in each of these:
  - `Curl.Extended.Protocol.Grpc.UnitLibrary/Client/GrpcProtocolHandler.cs` lines 116 and 128 (`GrpcMessageJson.Encode(method.Input, context.PostData)`)
  - `Curl.Extended.Protocol.SignalR.UnitLibrary/Client/SignalRProtocolHandler.cs` line 68
  - `Curl.Extended.Protocol.SocketIo.UnitLibrary/SocketIoProtocolHandler.cs` line 54
  - `Curl.Extended.Protocol.WebTransport.UnitLibrary/WebTransportProtocolHandler.cs` line 59
- **Acceptance check:** either each of the three commands exits 2 at once with a usage message and never connects, or:
  - the grpc mock logs DATA `00 00000005 0a037a6564`;
  - the signalr mock logs an invocation with `"target":"A"`;
  - the socketio mock logs `42/ns,["e",1]`.

### EXT-032: grpc, grpcs and mcps report a connection reset as exit 2 with the raw .NET message
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** grpc, grpcs and mcps error mapping
- **Repro:**
  - **grpc:**
    1. Run a TCP server on 127.0.0.1:47171 that accepts, reads for 0.5 s, then closes with `SO_LINGER {1,0}`, which sends an RST.
    2. Use `t.proto` with the content `syntax="proto3"; package t; message Req{string name=1;} message Rep{string msg=1;} service S{rpc M(Req) returns (Rep);}`.
    3. Run `curl -sS -m 4 --grpc-proto t.proto -d '{"name":"x"}' grpc://127.0.0.1:47171/t.S/M`. The result is the same without `--grpc-proto`.
  - **mcps and grpcs:**
    1. Run a TLS server on 127.0.0.1:46040 with a self-signed certificate. It completes the handshake, reads once with a 2 s timeout, and closes.
    2. Run `curl -sS -k -m 6 mcps://127.0.0.1:46040/m`
    3. Run `curl -sS -k -m 6 grpcs://127.0.0.1:46040/a.B/C`
- **Expected:**
  - Every other extension scheme against the same servers exits 56. nats, socketio and signalr print `curl: (56) Recv failure: Connection was reset`.
  - stomp, redis, amqp, amqp1, mqtt5, mqtt5+ws and kafka exit 56. xmpps, stomps, natss, kafkas, rediss, amqp1s, amqps, mqtt5s, socketios and signalrs exit 56.
- **Actual:** `curl: (2) Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..`. This is raw .NET text with a doubled period. Exit 2, on all three commands.
- **Likely location:**
  - `Curl.Extended.Protocol.Grpc.UnitLibrary/Client/GrpcProtocolHandler.cs` lines 40–56 catch the gRPC and HTTP/2 exceptions and `EndOfStreamException`, but not `IOException` or `SocketException`.
  - `Curl.Extended.Protocol.McpClient.UnitLibrary/StreamableHttp/McpStreamableHttpTransport.cs` has the same gap.
  - Map these exceptions to 56, or to 55 when sending.
- **Acceptance check:** all three commands print `curl: (56) Recv failure: Connection was reset` (or a similar `(56)` line) and exit 56.

### EXT-033: mqtt5+ws drops `-H`, `-A` and `-b` and sends no User-Agent on the WebSocket upgrade
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** mqtt5+ws handshake headers
- **Repro:**
  1. Run an HTTP capture server on 127.0.0.1:47160 that logs each request and answers `HTTP/1.1 403 X`.
  2. Run `curl -sS -m 3 -H "Authorization: Bearer abc" -A agentX -b c=1 mqtt5+ws://127.0.0.1:47160/t`
- **Expected:** the port's own `ws://`, `socketio://` and `signalr://` all send `User-Agent: agentX`, `Cookie: c=1` and `Authorization: Bearer abc` on the upgrade GET. Brokers behind an authenticating gateway need these headers.
- **Actual:**
  - The GET carries only `Host`, `Upgrade`, `Connection`, `Sec-WebSocket-Key`, `Sec-WebSocket-Version` and `Sec-WebSocket-Protocol: mqtt`.
  - curl prints `curl: (22) Refused WebSocket upgrade: 403`.
- **Likely location:** `Curl.Extended.Protocol.Mqtt5.UnitLibrary/WebSocket/Mqtt5WebSocketUpgrade.cs` lines 55–61, where the request is a fixed string.
- **Acceptance check:** the captured GET contains `User-Agent: agentX`, `Authorization: Bearer abc` and `Cookie: c=1`.

### EXT-034: `--replay` with `-L` does not follow a recorded redirect: empty output, code 302, exit 0
- **Severity:** Medium
- **Confidence:** Confirmed
- **Area:** `--record` and `--replay`
- **Data loss / silent wrong operation:** yes
- **Repro:**
  1. Run a server on 127.0.0.1:48000 where `/redir` answers `302 Location: /plain` and `/plain` answers `hello`.
  2. Run `curl -sS --record rr2 -L http://127.0.0.1:48000/redir -w "live: %{http_code} %{num_redirects}\n"`. It prints `hello` and `live: 200 1`, and records two exchanges.
  3. Run `curl -sS --replay rr2 -L http://127.0.0.1:48000/redir -w "[%{http_code} %{num_redirects}]\n"`
- **Expected:** ADR-1135, point 5, says a request whose key has a recording is answered from it, and replay gives curl's output back unchanged. The replay should print `hello` and `[200 1]`.
- **Actual:** only `[302 0]` is printed, with no body, exit 0 and no warning. Reproduced three times with two recording directories.
- **Likely location:** `Curl.Extension.RecordReplay.UnitLibrary/RecordReplayTransferHook.cs`. The replayed 302 is returned as the final result, so curl's redirect-following never runs through the replay lookup.
- **Acceptance check:** after the record step, the replay command prints `hello` and `[200 1]` with the server stopped.

### EXT-035: SignalR negotiate refused with HTTP 401/403 exits 8; Socket.IO and MQTT-over-WebSocket refusals exit 22
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** signalr and signalrs exit codes
- **Repro:**
  1. Run an HTTP server on 127.0.0.1:47176 that answers every request with `HTTP/1.1 401 X` and `Content-Length: 0`.
  2. Run `curl -sS -m 3 -d '{"type":1,"target":"A","arguments":[]}' signalr://127.0.0.1:47176/hub`
  3. Control: `curl -sS -m 3 socketio://127.0.0.1:47176/`
- **Expected:** consistency with the port's other WebSocket-based schemes. socketio prints `curl: (22) Refused WebSocket upgrade: 401`. `SignalR.md` documents exit 8 only for a negotiate body that carries `error` or offers no WebSockets (TP-Negotiate-6/7), not for an HTTP status.
- **Actual:** `curl: (8) SignalR: The negotiate request failed with HTTP status 401.` and exit 8. A 403 behaves the same.
- **Likely location:** the negotiate step in `Curl.Extended.Protocol.SignalR.UnitLibrary` (`SignalRNegotiator.cs`).
- **Acceptance check:** the command exits 22 (or 67 for 401, as the brokers do for a refused login), and `SignalR.md` states the mapping.

### EXT-036: A `-m` timeout after streamed messages reports "0 bytes received" and `%{size_download}` 0
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `-m` and `-w` on nats and signalr (subscribe and listen modes)
- **Repro:**
  1. Run a NATS mock on 127.0.0.1:47182. It sends INFO, answers SUB with `MSG x 1 2\r\nok\r\n`, then stays silent.
  2. Run `curl -sS -m 1.5 -w '\nsize_download=%{size_download}\n' nats://127.0.0.1:47182/x`
- **Expected:**
  - `Documentation/Conformance/Extended/CurlSurface-Transfer-Brokers-Nats.md` NatsWriteOut-1 says `%{size_download}` is the bytes written.
  - The port's HTTP path says `… with 5 out of 100 bytes received` in the same situation.
  - So the timeout text should say `with 3 bytes received`, and `size_download` should be 3.
- **Actual:** stdout holds `ok`, then `curl: (28) Operation timed out after 1506 milliseconds with 0 bytes received`, then `size_download=0`. SignalR behaves the same after one hub call. When the transfer ends normally (`?count=1`), the count is right.
- **Likely location:** the shared extended-protocol transfer path that builds the exit-28 message and the `-w` values on cancellation. It drops the written-byte counter.
- **Acceptance check:** the NATS command prints `… with 3 bytes received` and `size_download=3`.

### EXT-037: gRPC timeout during server reflection says "Connection timed out" for an established connection
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** grpc `-m` error text
- **Repro:**
  1. Run a TCP server on 127.0.0.1:47181 that accepts connections and never replies.
  2. Run `curl -sS -m 2 -d '{"name":"bob"}' grpc://127.0.0.1:47181/t.S/M`. There is no `--grpc-proto`, so server reflection runs first.
- **Expected:** `curl: (28) Operation timed out after 2000 milliseconds with 0 bytes received`. This is what PORT prints with `--grpc-proto` against the same server, and for http, nats, stomp and signalr.
- **Actual:** `curl: (28) Connection timed out after 2008 milliseconds`. The exit code is correct.
- **Likely location:** `Curl.Extended.Protocol.Grpc.UnitLibrary/Reflection/ServerReflectionClient.cs`. The reflection call is timed as part of connecting.
- **Acceptance check:** the command prints the "Operation timed out after … with 0 bytes received" text.

### EXT-038: `--cache-dir` reports `%{size_download}` and `%{size_header}` as 0 when the response is served from the cache
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `--cache-dir` with `-w`
- **Repro:**
  1. Run a server on 127.0.0.1:48000 with two routes:
     - `/fresh` answers 200 with `Cache-Control: max-age=600` and a 25-byte body.
     - `/stale` answers 200 with `Cache-Control: no-cache`, `ETag: "s1"` and an 11-byte body, and answers 304 to `If-None-Match: "s1"`.
  2. Run `curl -s --cache-dir cd9 http://127.0.0.1:48000/fresh -o NUL -w "%{http_code} %{size_download} %{size_header}\n"` three times.
  3. Run `curl -s --cache-dir cd8 http://127.0.0.1:48000/stale -o NUL -w "%{http_code} %{size_download} %{size_header}\n"` twice.
- **Expected:** ADR-1069 says a cache hit writes the stored response, and `-w` sees its status and header fields. The sizes of the bytes actually written should be reported, as `--replay` already does:
  - `/fresh`: `200 25 178` on every run.
  - `/stale`: `200 11 175` on the revalidated run.
- **Actual:**
  - `/fresh` prints `200 25 178`, then `200 0 0` twice.
  - The revalidated `/stale` run prints `200 0 133`, which is the 304's header size.
  - The bodies are written correctly.
- **Likely location:** `Curl.Extension.HttpCache.UnitLibrary/HttpCacheTransferHook.cs`. The fresh-hit path and the 304 path (about line 99) do not set the download and header sizes that `-w` reads.
- **Acceptance check:** the second and third `/fresh` runs print `200 25 178`, and the second `/stale` run prints `200 11 175`.

### EXT-039: `--webdav-list` and `--webdav-sync` on a non-HTTP URL contact the server instead of exiting 1 first
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `--webdav-list` and `--webdav-sync`
- **Repro:** with nothing listening on 48001, run:
  - `curl -sS --webdav-list ftp://127.0.0.1:48001/`
  - `curl -sS --webdav-sync wdx ftp://127.0.0.1:48001/`
  - `curl -sS --webdav-list file:///C:/Windows/win.ini`
- **Expected:** ADR-1164 says "A transfer that is not HTTP fails with exit 1 without contacting the server". The code's own message is `--webdav-list and --webdav-sync need an HTTP or HTTPS URL`.
- **Actual:**
  - For ftp: `curl: (7) Failed to connect to 127.0.0.1:48001 after 1 ms: Could not connect to server`, exit 7. A connection is attempted.
  - For file: `curl: (22) The server answered PROPFIND with 0, not 207 Multistatus`, exit 22.
- **Likely location:** `Curl.Extension.WebDavTools.UnitLibrary/Transfer/WebDavCollectionListing.cs`, `ListAsync`. The `context.Http is null` test does not catch ftp or file transfers. Check the URL scheme instead.
- **Acceptance check:** all three commands print `curl: (1) --webdav-list and --webdav-sync need an HTTP or HTTPS URL`, exit 1, and make no connection.

### EXT-040: `--dane` with an unreachable resolver exits 7 with a message that names the resolver, not the documented 60
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `--dane`
- **Repro:**
  1. Run an HTTPS server on 127.0.0.1:48443 with a self-signed certificate for `localhost` (`tls.crt`). Make sure nothing is listening on 48999.
  2. Run `curl -sS --cacert tls.crt -m 10 --dane 127.0.0.1:48999 https://localhost:48443/`
  3. Repeat it with `-k` instead of `--cacert tls.crt`.
- **Expected:** ADR-1156 says "no usable answer (timeout, unreachable resolver, error RCODE): exit 60, failing closed".
- **Actual:** `curl: (7) Failed to connect to 127.0.0.1:48999 after 0 ms: Could not connect to server`, exit 7. This reads like a failure to reach the web server. It still fails closed, so this is not a bypass.
- **Likely location:** `Curl.Extension.Dane.UnitLibrary/DaneCheckHook.cs` and `Lookup/`. A resolver connect failure takes the connector's exit 7 instead of becoming the hook's exit-60 refusal.
- **Acceptance check:** both commands exit 60, with a message saying the TLSA lookup through 127.0.0.1:48999 got no answer.

### EXT-041: `--har` request entries leave out the `Cookie` header from `-b` and the default `User-Agent`
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `--har`
- **Repro:**
  1. Run `curl -sS --har h3.har -b "sid=abc" http://127.0.0.1:48000/plain -o NUL` against any HTTP server.
  2. Inspect `log.entries[0].request.headers` and `.cookies` in `h3.har`.
- **Expected:** ADR-1146 lists `User-Agent` "from curl's options". It leaves the `cookies` arrays empty because "the cookies are already in the `Cookie` and `Set-Cookie` headers". So the entry should list `Cookie: sid=abc` and `User-Agent: curl/8.22.0`.
- **Actual:** `headers` is `[]` and `cookies` is `[]`, so `sid=abc` appears nowhere. The default `User-Agent` is listed only when `-A` is given.
- **Likely location:** `Curl.Extension.Har.UnitLibrary/HarExchange.cs` and `HarTransferHook.cs`, where the request header list is built.
- **Acceptance check:** the entry has the request headers `Cookie: sid=abc` and `User-Agent: curl/8.22.0`.

### EXT-042: `--csharp -` and `--powershell -` silently write a file named `-`
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** code generation
- **Repro:** `curl -sS --csharp - http://127.0.0.1:48000/plain; ls -- -`
- **Expected:**
  - The help says code is written "the way --libcurl writes C", and `--libcurl -` writes to stdout.
  - ADR-1138 leaves out `-` on purpose, because the code would mix with the body.
  - Either way the user must be told: refuse with exit 2, or write to stdout.
- **Actual:** curl prints the body and exits 0, and creates a 560-byte file literally named `-` with no warning.
- **Likely location:** `Curl.Extension.CodeGeneration.UnitLibrary/CodeFile.cs` and `EmptyPathTransferHook.cs`. An empty path is refused there, but `-` is not.
- **Acceptance check:** `curl --csharp - http://127.0.0.1:48000/plain` either exits 2 with a message naming `--csharp`, or writes the C# to stdout. No file named `-` is created. `--powershell -` behaves the same way.

### EXT-043: Body-replacing extension options combine silently; one body wins, sent with the other option's headers
- **Severity:** Low
- **Confidence:** Confirmed
- **Area:** `--graphql` with `--jsonrpc`. `--connect-rpc` and `--grpc-web` likely behave the same.
- **Data loss / silent wrong operation:** yes (one requested operation is dropped without notice)
- **Repro:** create `q.graphql` containing `{ hello }`, then run `curl -s --graphql q.graphql --jsonrpc 'a [1]' http://127.0.0.1:48000/echo` against a server that echoes the request.
- **Expected:**
  - The port refuses other conflicting extension options with exit 2 before any request: `--webdav-list and --webdav-sync cannot be used together`, and ADR-1075 says giving two OAuth2 flows is an error.
  - ADR-1026 and ADR-1028 each say their body replaces the request body, which cannot both be true.
- **Actual:**
  - One POST is sent, with the body `{"jsonrpc":"2.0","method":"a","params":[1],"id":1}`.
  - It carries GraphQL's header `Accept: application/graphql-response+json, application/json;q=0.9`.
  - curl exits 0 with no warning.
- **Likely location:** `Curl.Extension.Composition.UnitLibrary` (`ExtensionTransferHookCatalogue`). It has no exclusivity check between hooks that each replace the body.
- **Acceptance check:** the command exits 2 with a message naming both options, and nothing is sent.

---

# Notes (no task required)

## Status of previous findings (report 2026-11-11T0646, commit 6ce7cfc)

- **Part A:**
  - FIXED: STD-001, 002, 003, 004, 005, 006, 008, 009, 010, 011, 012, 013, 014, 015, 016, 017, 018, 019, 020, 021, 022, 023, 024, 025, 026.
  - STILL OPEN: STD-007 (re-reported above).
- **Part B:**
  - FIXED: EXT-001, 002, 003, 004, 005, 006, 011, 012, 013, 014, 015, 016, 017, 018, 019, 020, 022, 023, 024, 025, 026, 027, 028.
  - FIXED for the schemes named in the old finding, but the same defect remains elsewhere and is reported as a new ID:
    - EXT-007 (reset exit code) → EXT-032 (grpc, grpcs, mcps)
    - EXT-008 (`-T` ignored) → EXT-031 (grpc, signalr, socketio, webtransport)
    - EXT-009 (headers dropped) → EXT-033 (mqtt5+ws)
    - EXT-021 (timeout wording) → EXT-037 (grpc reflection)
  - CHANGED: EXT-010 is fixed for lower-case names only (re-reported above).
- STD-022's remaining difference came from REF's debug build. REF2, a release build, matches PORT exactly.

## Places where REF 8.22.0 itself misbehaves and the port differs (do NOT "fix" toward REF without a deliberate decision)

- IMAP `-X "FETCH 1:* (FLAGS)"` with a literal in the reply: REF writes nothing to stdout. REF2 and PORT print the FETCH lines.
- RTSP `-H "Transport: …"`: REF and REF2 both drop a CRLF and merge it with the User-Agent header. PORT sends well-formed headers.
- REF (WinLDAP) ignores `--cacert` on ldaps:// and exits 38. PORT honours it and still rejects a host-name mismatch with exit 60.
- FTP with EPRT rejected and a single fixed `-P` port: REF exits 30 with `bind() failed, ran out of ports`. REF2 and PORT fall back to PORT and succeed.
- `-v -C 99990` resumed download: REF leaves out the `{ [10 bytes data]` line. REF2 and PORT print it.
- Non-ASCII Digest user name: REF writes UTF-8 in the header but hashes Latin-1 bytes. PORT uses Latin-1 for both, and its hash matches REF's.
- P12 mTLS against a server that requests a client certificate: REF fails on this machine (`SEC_E_INTERNAL_ERROR` or `SEC_E_ALGORITHM_MISMATCH`). PORT succeeds, and the server sees the client certificate.

## Documented deliberate deviations (not reported)

- `-V` lists fewer libraries (ADR-0021).
- `--http2`, `--http2-prior-knowledge` and `--proxy-http2` are accepted (ADR-0141).
- `--checksum` leaves the body written on a mismatch (ADR-1096).
- The `--cache-dir` key ignores the user, because it is a private cache (ADR-1069, ADR-1020).
- `--ws-repl` sends no `-H`, `-A` or `-u` (ADR-1081).
- Code generation leaves out `-b` cookies (ADR-1138).
- The plugin protocol passes the URL as typed, including userinfo, and ignores `-u`.
- amqp logs in as guest/guest when no credentials are given (the RabbitMQ convention).

## Observations to check next run (not confirmed enough to report)

- Linux build: an `h3` alt-svc entry whose host resolves to an address where nobody listens ends in `(28) Connection timed out`, with no fallback to the h1 origin. The Linux `-V` lists no HTTP3, and the build refuses `--http3`, yet it dials QUIC from alt-svc.
- PORT and REF both accept a WebSocket 101 reply with a wrong `Sec-WebSocket-Accept`. This was not assessed further.
- `--httpsig-*` options appear in `--help all` even with `CURL_EXTENSIONS=0`. They are curl 8.22 options (ADR-0485), so this is probably correct.

## Claims checked and dropped

- A Socket.IO and SignalR "Sec-WebSocket-Accept mismatch" was a bug in the test mock.
- Apparent multi-minute hangs were the test harness waiting on background jobs. `-m` is honoured.
- A one-off `--grpc-web` hang did not reproduce in 6 runs.
- LDAP `--ntlm` against a mock that sends no Type-2: only the error wording differs, and it depends on the mock. Both exit 38.
- QUIT after a final 552: REF itself was inconsistent across runs.
- Differences in stdout/stderr interleaving, timings in messages and multipart boundaries are not functional.

## Not tested this run (candidates for the next review)

- **Platform:**
  - The Linux build beyond TLS verification and HTTP/3. A full Part A pass on Linux is needed for the drop-in bar.
  - macOS and Windows arm64.
- **Part A:**
  - The system-store trust route (no `--cacert`) for the STD-027, STD-028 and STD-033 checks.
  - `--cert` store paths, `--ssl-auto-client-cert`, `--ech`, `--cert-status`.
  - NTLM, Digest and Negotiate proxy auth; `--socks5-gssapi`; `--haproxy-protocol`.
  - A full NTLM handshake (PORT and REF both reject the mock Type-2) and Kerberos.
  - Full DIGEST-MD5 SASL, and the IMAP/POP3 DIGEST-MD5 fallback.
  - SSH password and keyboard-interactive auth (no PAM without root).
  - Real FTP, mail and LDAP servers.
  - TELNET binary mode, MQTT QoS > 0, RTSP RECEIVE, WebSocket fragmentation and ping.
  - Behavior that needs a terminal, `--xattr` contents, abstract unix sockets.
- **Part B:**
  - Real brokers.
  - webtransport end to end (no QUIC mock was available), and coaps (DTLS) certificate verification.
  - The amqp1 full link, Kafka compression, MQTT 5 shared subscriptions, CoAP observe and blockwise transfers.
  - `--ssl-reqd` on nats, stomp and redis (not documented either way).
  - `--zsync`, `--sigstore-*`, `--privacy-pass`, ODoH and OHTTP success paths.
  - `--masque`, `--wireguard`, `--ssh-jump`, `--vm-socket` and `--quic-migrate` (input validation only).
  - DoT and DoQ against real resolvers, `--compression-dictionary`, `--ws-extended-connect` over real HTTP/2 and HTTP/3.
  - The interactive OAuth2 device and PKCE flows, `--user-from-keychain`.
  - Cross-host OCI push (code-read only).
