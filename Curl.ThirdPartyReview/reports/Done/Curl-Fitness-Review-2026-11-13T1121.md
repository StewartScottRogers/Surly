# Curl Fitness Review — 2026-11-13T1121

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-13 11:21 (local; testing ran 10:10–11:20) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `56cb97edeeb36ccc693e09ebff3f6c7c9e7dd6cb` ("Merge pull request #330 from StewartScottRogers/audit"), 255 commits after the previous review's `2d2ad7f` |
| Binaries tested | Official `preview` release built from that commit: `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release target commit equals the cloned HEAD). Windows reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel`; Linux reports `curl 8.22.0 (x86_64-pc-linux-gnu) libcurl/8.22.0 OpenSSL`. |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel. It is a Debug build, so its debug-only lines were ignored. |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL). The Linux reference for the Linux build. Where a difference could be an 8.18→8.22 change, the Windows REF 8.22.0 was checked first. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: a broad Part A pass for the first time (CLI, output files, HTTP, HTTPS, proxies, FILE, FTP, TFTP, SFTP/SCP, mail, sockets, config files, signals, locale) plus TLS verification. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 2 | 6 | 18 | 26 |
| B — .NET extension protocols and options (`EXT-`) | 0 | 2 | 7 | 10 | 19 |

All findings are **Confirmed** (reproduced at least twice), except STD-062, which is Probable.
The orchestrator independently re-reproduced STD-048, STD-050, EXT-044, EXT-045 and EXT-046, and confirmed STD-049 by reading the source.

Numbering note: new findings continue from the previous report's numbers (STD-048 onward, EXT-044 onward), so no ID is reused.
Three still-open findings keep their old IDs (STD-030, STD-034, EXT-036).

### Release readiness verdict

**Not ready for a public release yet.** Six of the previous report's seven blockers are fixed. The seventh (EXT-029, `mcp+stdio` command injection)
is fixed for the reported input but can be bypassed (EXT-044). This run's first broad Linux pass and deeper LDAP and UDP testing found new
security blockers. After the blockers below are fixed, the port is fit for a **public preview** (keeping the existing "keep system curl on PATH
ahead of it" warning). It is not yet fit for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-044 | High | `mcp+stdio://` command-injection refusal is bypassed by a trailing tab, vertical tab, form feed or NBSP after the `.cmd`/`.bat` name |
| STD-048 | High | Linux build leaves `-u`, `-U`, `--oauth2-bearer`, `--pass`, `-E` secrets readable in `ps` / `/proc/<pid>/cmdline` |
| STD-049 | High | LDAP `-u user:pw --ntlm`/`--negotiate` binds without NTLM sign/seal, so searches and results cross in clear |
| STD-050 | Medium | Windows `--ssl-no-revoke` route accepts a partial wildcard (`f*.a.test`) and a dNSName SAN holding an IP string |
| STD-051 | Medium | SMTP `-X` passes CR/LF, so one `-X` value sends several SMTP commands (command injection) |
| STD-052 | Medium | Linux `--create-dirs` creates directories with mode 0777&~umask (world-writable under umask 000); curl uses 0750 |
| EXT-046 | Medium | `dns://` (UDP) and `coap://` accept a reply from a different source address than the server queried (response spoofing) |
| EXT-060 | Low | `--ohttp-keys` without `--ohttp-relay` silently sends the request directly instead of refusing |

**Before claiming drop-in — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-045 | `--resumable-upload` to an ordinary server never sends the file, exits 0, and reports the full `%{size_upload}` (High) |
| EXT-047 | gRPC server streaming holds every reply until the call ends; a `-m` timeout discards all messages already received |
| EXT-050 | `--replay` ignores `-f` / `--fail-with-body`: a recorded 404 prints the body and exits 0 |
| EXT-051 | `-T` and `-I` combine silently with `--graphql`, `--jsonrpc`, `--grpc-web`, `--connect-rpc`; the call is not sent |
| EXT-052 | `--csharp` / `--powershell` with `-G` generate a POST with a body instead of the GET curl sent |
| EXT-055 | `--http-file` / `--openapi` in a `-K` config file are accepted and silently do nothing |
| STD-057 | `--tlsv1.3 --ciphers …` is not refused; the cipher list is silently ignored |

**Previous blockers (report 2026-11-12T0812), status now:**
- FIXED: STD-027 (serverAuth EKU, on every route incl. HTTPS proxy, DoH and Linux), EXT-030 (OAuth2 token after `-L`), STD-028 (`*.test`), STD-029 (Linux keyUsage), STD-035 (early NTLM success), STD-036 (LDAP `--digest`).
- BYPASSED: EXT-029. The documented repro is refused, but EXT-044 defeats the fix.
- Previous "before drop-in" items: STD-032, STD-038, EXT-031, EXT-034 and EXT-043 are fixed. EXT-043's remaining gap with `-T`/`-I` is now EXT-051.

Of the previous report's 38 findings, 34 are fixed. STD-030, STD-034 and EXT-036 are partly fixed and re-reported; EXT-029 is bypassed (EXT-044). See "Status of previous findings" at the end.

**Strengths:**
- About 4,300 differential and spec cases were run (plus about 1,070 option-sweep runs). CLI parsing, `-w`, request bytes, response framing, encodings, redirects, cookies, FTP/FTPS/TFTP/SFTP/SCP, mail protocols, SOCKS and proxy auth all match curl 8.22.0 apart from the findings listed.
- No credential leak on redirect in about 55 HTTP cases, including https→http downgrades and HSTS upgrades.
- About 1,250 TLS cases: certificate verification matches REF/REF2 in exit code on every route except STD-050. The EKU, single-label wildcard and keyUsage blockers are fixed on every route, Windows and Linux.
- All 13 extension TLS schemes exit 60 without `-k`; `--log-level`/`--log-file` redact every secret tested.
- The Linux build matched REF2 in about 550 cases on its first broad pass.

**Limits of this verdict:**
- Windows x64 tested in full. Linux x64 had a broad Part A pass and TLS, but not mail-auth depth, LDAP, or Part B (except coaps).
- Servers were mostly local mocks. Real servers: OpenSSH 10.2 (SFTP/SCP), pyftpdlib 2.2.0 (FTP), nats-server 2.15.3, Redis 8.10.3, grpcio 1.85, aiocoap 0.4.17, a qpid-proton AMQP 1.0 broker, aioquic 1.8 (WebTransport), `openssl s_server -dtls1_2` (coaps).
- The Windows system-store trust route with a trusted test root was not testable (the `certutil -user -addstore Root` GUI prompt timed out), so STD-050 on that route is unknown.
- No real HTTP/2 server, no Kerberos KDC, no Active Directory, no real mail servers.
- See "Not tested this run" at the end.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings, run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs (documented as disabled in every build, as in curl 8.22.0), smtp/smtps, scp/sftp, telnet, tftp, ws/wss.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. This set is unchanged since the previous run.
- **Extension options (Part B):** the 87 options from 63 extensions listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

### How to read a finding

"PORT" means the .NET `curl`. "REF" means curl 8.22.0 Schannel. "REF2" means curl 8.18.0 OpenSSL in WSL.
Mock servers are Python 3, bound to 127.0.0.1. When a finding says "a server that …", any server with exactly that behavior reproduces it.
Port numbers in repros are examples; any free port works.

---

# Part A — Original C curl protocols (judged against REF curl 8.22.0)

## What matched (no task needed)

- **CLI and output (~700 cases plus ~1,070 sweep runs):** all 269 `--help all` options with no argument, `zzz`, `-1` and `""`; abbreviations, ambiguous options, `--no-` forms, clustered short options; `-K` and `.curlrc` discovery (CURL_HOME, XDG_CONFIG_HOME, HOME, USERPROFILE, APPDATA, `-q`); `--next`/`-Z` exit-code rules; `-o`/`-O`/`-OJ` (23 Content-Disposition variants), `--create-dirs`, `--no-clobber`, `--remove-on-error`; globbing; every non-time `-w` variable in 18 scenarios, `%{json}`, `%{header_json}`, `%header{}`, `%output{}`; `--trace*` byte-identical; `--libcurl`; `--variable`/`--expand-*`; `--etag-*`.
- **HTTP (~495 cases):** request bytes for `-d`/`-F`/`-T`/`-G`/`--json`/`--url-query`/`-H` (incl. CR/LF injection); chunked and Content-Length framing errors; 1xx/204/304; ~70 content-/transfer-encoding cases; ~100 redirect cases; Digest (SSPI), a full NTLM handshake, `--anyauth`, sigv4; 72 cookie cases incl. PSL; retry, ranges, resume, Expect 100, `-z`, `--max-filesize`, HSTS, alt-svc. No credential leak on redirect (~55 cases).
- **TLS and proxies (~1,250 cases):** 50 certificate shapes × 8 Windows routes, × 3 Linux routes plus the Linux system store; HTTPS proxy and DoH (~250); `-k`/`--proxy-insecure`/`--doh-insecure` isolation; pinning (17); CRL and CA-file options; TLS versions, ALPN; client-certificate errors; Basic/Digest/NTLM proxy auth (wire-identical); SOCKS4/4a/5/5h (~45, wire-identical); environment proxies (31); `--resolve`/`--connect-to` (~25).
- **File transfer (~520 cases):** FTP (~230, incl. ~75 reply-code mappings and every `--ftp-ssl-ccc` mode), FTPS (~30), TFTP (59), SFTP/SCP against OpenSSH 10.2 (~160, incl. 15 known_hosts files), FILE (~110).
- **Mail and other protocols (~300 cases, compared on the wire):** SMTP (~52: dot-stuffing, 300 KB SHA-identical bodies, every SASL mechanism, CRLF injection in `--mail-from`/`--mail-rcpt`/password), POP3 (~30), IMAP (~35), STARTTLS (~18), LDAP (~28; anonymous SSPI NTLM bind incl. sealing is byte-identical), DICT, GOPHER, TELNET, MQTT, RTSP (~25), WS (24), IPFS/IPNS (12). SMB is disabled with exit 1 as documented.
- **Linux build (~550 cases vs REF2):** HTTP/1.1, output files and file modes under several umasks, `-w`, HTTPS via `/etc/ssl/certs`, `--capath` and the CA env vars, SOCKS and env proxies, FILE (symlinks, FIFOs, `/dev/stdin`, `/proc`), FTP, TFTP, SFTP/SCP with default `~/.ssh` paths, mail, unix and abstract sockets, `.curlrc`/`.netrc` lookup, SIGTERM/SIGHUP/SIGPIPE, locales.

## Findings

### STD-048: The Linux build leaves passwords and tokens readable in the process list (`ps`, `/proc/<pid>/cmdline`)
- **Severity:** High (credential leak to other local users)
- **Confidence:** Confirmed (reproduced for 7 options; re-reproduced by the orchestrator)
- **Protocol/area:** CLI, all protocols, Linux build
- **Repro (Linux):**
  1. Start a server that accepts and never answers:
     `python3 -c "import socket;s=socket.socket();s.setsockopt(1,2,1);s.bind(('127.0.0.1',25081));s.listen(50);k=[]` then a second line `while 1:k.append(s.accept())"`.
  2. `curl -sS -m 4 -u alice:Secret1 http://127.0.0.1:25081/ & sleep 1; tr '\0' ' ' < /proc/$!/cmdline; echo`
  3. Repeat step 2 replacing `-u alice:Secret1` with each of: `-U bob:Secret3 -x 127.0.0.1:25081`, `--proxy-user bob:S4 -x 127.0.0.1:25081`, `--oauth2-bearer S6`, `--pass S7`, `-E c.pem:S8`, `--proxy-pass S9`.
- **Expected (REF2):** the secret is overwritten with asterisks, e.g. `curl -sS -m 4 -u ************* http://127.0.0.1:25081/`, `--oauth2-bearer **`, `-E ********`, `--proxy-pass **`.
- **Actual (PORT):** clear text, e.g. `.../curl -sS -m 4 -u alice:Secret1 http://127.0.0.1:25081/`, `--oauth2-bearer S6`, `-E c.pem:S8`. Any local user can read them with `ps -ef`.
- **Likely location:** `Curl.Console/Program.cs` and the argument intake (`RawCommandLineArguments.ForCurrentPlatform`). Nothing equivalent to curl's `cleanarg()` (`tool_getparam.c`) exists. Off Windows, blank the original argv strings in place after parsing for `-u`, `-U`, `--proxy-user`, `--oauth2-bearer`, `--pass`, `--proxy-pass`, `-E`/`--cert`, `--proxy-cert`.
- **Acceptance check:** on Linux, `curl -sS -m 4 -u alice:Secret1 http://127.0.0.1:25081/ & sleep 1; grep -c Secret1 /proc/$!/cmdline` prints `0`, and the same holds for each option in step 3.

### STD-049: LDAP `-u user:pw --ntlm` / `--negotiate` binds with NTLM but does not sign or seal the session, so search requests and results cross in clear
- **Severity:** High (no integrity or confidentiality after the bind, where REF protects the session)
- **Confidence:** Confirmed (3 runs; the orchestrator confirmed the flag value and the missing security layer in the source)
- **Protocol/area:** LDAP Sicily NTLM bind with explicit credentials, Windows
- **Repro:**
  1. Run an LDAP BER mock on 127.0.0.1:24900 that: answers RootDSE searches (base `""`) with `supportedLDAPVersion: 3`; answers a sicilyNegotiate bind (tag 0x8a) with resultCode 0 and an NTLM Type-2 challenge in matchedDN (flags `0xe2898235`, target info `MOCK`); answers a sicilyResponse bind (tag 0x8b) with resultCode 0; answers a search with the entry `cn=a,dc=x`. Log every PDU in hex.
  2. `curl -sS -m 15 "ldap://127.0.0.1:24900/dc=x" -u admin:pw --ntlm` (and the same with `--negotiate`).
- **Expected (REF, WinLDAP):** the Type-1 flags are `b7 82 08 e2` (NEGOTIATE_SIGN and NEGOTIATE_SEAL set). After the Type-3 bind every later LDAP PDU is SASL-wrapped: a 4-byte length then a sealed body, never a plain `0x30` LDAPMessage. Against this mock (which cannot unseal) REF ends with `curl: (39) LDAP remote: Unavailable`. PORT's own current-user path (no `-u`) also seals and matches REF byte for byte.
- **Actual (PORT):** Type-1 flags `07 b2 08 a2` (no SIGN, no SEAL). After Type-3 PORT sends a plain `SearchRequest` (`dc=x … ObjectClass`) and a plain UnbindRequest, prints `DN: cn=a,dc=x`, and exits 0. Against a domain controller that requires LDAP signing, PORT's unsigned search would also be refused while REF works (inferred, not tested against a real DC).
- **Likely location:** `Curl.Original.Protocol.Ldap.UnitLibrary/LdapAuthenticatedBind.cs`: `NegotiateFlags = unchecked((int)0xa208b207)` (line 24) lacks 0x10 and 0x20, and `NtlmAsync` never installs `LdapSaslSecurityLayer` (only the current-user path does, `LdapExchange.cs:35`).
- **Acceptance check:** with the mock, PORT's Type-1 flags include 0x10 (SIGN) and 0x20 (SEAL); after the 0x8b bind the next bytes on the wire are a 4-byte length plus a sealed blob, not `0x30 0x84`; the command exits 39 like REF. A test server that unseals NTLM receives the SearchRequest.

### STD-050: Windows `--ssl-no-revoke` route accepts a partial-label wildcard (`f*.a.test`) and a dNSName SAN holding an IP string, which curl refuses
- **Severity:** Medium (weakens security: host-name verification is looser than curl's; needs a certificate of this shape from a trusted CA, so the realistic risk is a private or misissued CA)
- **Confidence:** Confirmed (3+ runs; re-reproduced by the orchestrator)
- **Protocol/area:** host-name verification on the Windows SslStream route (`--cacert` + `--ssl-no-revoke`, also with `--cert-status`, `--http1.1`, `--ssl-allow-beast`, `--false-start`); DoH under `--ssl-no-revoke`; HTTPS origins through http and https proxies; ftps, imaps, pop3s, smtps, ldaps, wss, mqtts, gophers. Not affected: the default revocation route, the `--no-sessionid`/`--curves` hand-built routes, the HTTPS-proxy certificate itself, the Linux build.
- **Repro:**
  1. Make a test CA `ca.pem`. Issue two leaves, each with serverAuth EKU, keyUsage `digitalSignature,keyEncipherment` and a CRL distribution point: leaf A with `subjectAltName=DNS:f*.a.test`; leaf B with `subjectAltName=DNS:127.0.0.1` (a dNSName entry, not iPAddress).
  2. Serve each with Python `ssl.SSLContext(PROTOCOL_TLS_SERVER).load_cert_chain(...)` on 127.0.0.1 (A on 22106, B on 22115), answering any request with `HTTP/1.1 200 OK` and body `SECRET`.
  3. `curl -sS https://foo.a.test:22106/ --resolve foo.a.test:22106:127.0.0.1 --cacert ca.pem --ssl-no-revoke`
  4. `curl -sS https://127.0.0.1:22115/ --cacert ca.pem --ssl-no-revoke`
  5. DoH: run the same certificates on a DoH server at 22304, then `curl -sS http://foo.test:22098/ --doh-url https://foo.a.test:22304/dns-query --resolve foo.a.test:22304:127.0.0.1 --cacert ca.pem --ssl-no-revoke`
- **Expected (REF):** step 3: `curl: (60) schannel: CertGetNameString() failed to match connection hostname (foo.a.test) against server certificate names`, exit 60 (also for `f.a.test`, `fx.a.test`, `FOO.a.test`). Step 4: `curl: (60) SSL peer certificate or SSH remote key was not OK`, exit 60 (also for `https://127.1:22115/`). Step 5: `curl: (6) Could not resolve host: foo.test`. Other protocols exit 60. REF2 and the Linux PORT also exit 60.
- **Actual (PORT):** steps 3 and 4 print `SECRET` with exit 0, and the server logs the GET. Step 5 resolves and fetches (exit 0). wss sends its upgrade request; ldaps reaches the bind (exit 38); ftps, imaps, pop3s, smtps, mqtts and gophers pass TLS. Without `--ssl-no-revoke`, PORT exits 60 with REF's message.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `WithTheNameCheckCurlRuns` → `WithoutNameMismatchSchannelAccepts` (about line 576). On the SslStream route the name result comes from Windows (CERT_CHAIN_POLICY_SSL), which allows partial wildcards and matches an IP host against a DNS SAN string; the Schannel branch only clears a mismatch, never adds one. The hand-built route already applies curl's rules (`HandBuiltCertificateVerifier.MatchesAsCurlDoes` → `SchannelCommonNameCheck.PatternMatchesHost`). Apply the same matching on the SslStream route and for DoH: mismatch when the target is an IP literal and no iPAddress SAN matches, or when no SAN DNS name matches under `PatternMatchesHost`.
- **Acceptance check:** steps 3 and 4 exit 60 with REF's messages and the server logs no request; step 5 exits 6; `https://x.a.test` against a `*.a.test` certificate with `--ssl-no-revoke` still exits 0.

### STD-051: SMTP `-X` custom command is not percent-decoded and passes CR/LF/TAB, so one `-X` value sends several SMTP commands
- **Severity:** Medium (weakens security: protocol command injection through the custom-request string; POP3 and IMAP in the same port reject the same input)
- **Confidence:** Confirmed (4 runs, 8 variants)
- **Protocol/area:** SMTP `-X` / `--request`
- **Repro:**
  1. Run an SMTP mock on 127.0.0.1:24990: sends `220 mock` on accept, `250 mock` to EHLO, `221 bye` to QUIT, `250 ok` to anything else, and logs every received line.
  2. `curl -sS -m 10 smtp://127.0.0.1:24990/ -X $'NOOP\r\nRSET'; echo $?`
  3. `curl -sS -m 10 smtp://127.0.0.1:24990/ -X $'VRFY\r\nRSET' --mail-rcpt c@d`
  4. `curl -sS -m 10 smtp://127.0.0.1:24990/ -X 'NOOP%20x'`
  5. `curl -sS -m 10 smtp://127.0.0.1:24990/ -X $'NOOP\tx'`
- **Expected (REF):** steps 2, 3 and 5 (and `%0d%0a`, LF alone): `curl: (3) URL using bad/illegal format or missing URL`, exit 3; the server sees only EHLO and QUIT. Step 4: REF sends `NOOP x` (curl percent-decodes the SMTP custom request and rejects control characters).
- **Actual (PORT):** step 2 exits 0 with `250 ok`; the server receives `NOOP` then `RSET` as two commands. Step 3 sends `VRFY` then `RSET c@d`. Step 4 sends `NOOP%20x` literally. Step 5 passes the TAB.
- **Likely location:** `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpCommandTransfer.cs`, `SendCommandsAsync` (about line 109): `commandLineText.ToWire(mail.CustomCommand)` with no decoding or validation. Compare `ImapSession.TryDecodeCustomCommand` (`ImapSession.cs` about line 595) and `Pop3MessageId.Decode` (`Pop3Command.cs:88`).
- **Acceptance check:** step 2 prints `curl: (3) URL using bad/illegal format or missing URL`, exits 3, and the mock logs only EHLO and QUIT; step 4 puts `NOOP x` on the wire.

### STD-052: Linux `--create-dirs` creates directories with mode 0777 minus umask; curl uses 0750 minus umask
- **Severity:** Medium (weaker permissions: directories are world-writable under umask 000 and world-readable under 022)
- **Confidence:** Confirmed (twice, at 3 umasks)
- **Protocol/area:** output files (`-o`, `--output-dir`, `-D` with `--create-dirs`), Linux build
- **Repro (Linux):** with any HTTP server on 127.0.0.1:25080:
  `umask 022; curl -sS --create-dirs -o cd_t/a/b/f http://127.0.0.1:25080/; stat -c '%n=%a' cd_t cd_t/a cd_t/a/b`
  Repeat with `umask 000`, and with `--output-dir cd_t/od -O` and `-D cd_t/hd/h`.
- **Expected (REF2):** `750` for every directory at umask 022, 000 and 027.
- **Actual (PORT):** `755` at umask 022, `777` at umask 000, `750` at umask 027.
- **Likely location:** `Curl.Console/PhysicalOutputPaths.cs`, `TryCreateDirectory` calls `Directory.CreateDirectory(path)` (mode 0777). Off Windows pass `UnixFileMode` 0750; the raw-byte path `TryMakeDirectoryUnderRawBytes` needs the same fix.
- **Acceptance check:** `umask 000; curl -sS --create-dirs -o d1/d2/f http://127.0.0.1:25080/; stat -c %a d1 d1/d2` prints `750` twice.

### STD-053: A `-T` or `-F @file` upload on a reused connection that the server has closed fails with exit 52; curl resends it on a new connection
- **Severity:** Medium (the transfer fails where curl succeeds; with `-L` and 307/308 the upload never completes)
- **Confidence:** Confirmed (3 runs each; REF and REF2 both succeed)
- **Protocol/area:** HTTP/1.1 connection reuse with file-backed bodies (`-T file`, `-F name=@file`), including `-L` on 307/308
- **Repro:**
  1. Run a server on 127.0.0.1:20000 that reads one request (head plus Content-Length body), answers with a Content-Length response that has **no** `Connection: close` header, then does `shutdown(SHUT_WR)` and closes. It answers `/status/307` with `307` and `Location: /redir-target`, everything else with `200`.
  2. `echo a>u1.txt; echo b>u2.txt`
  3. `curl -sS -T u1.txt http://127.0.0.1:20000/echo/a -T u2.txt http://127.0.0.1:20000/echo/b -o NUL -o NUL -w "%{url} %{http_code} %{num_connects}\n"; echo rc=$?`
  4. `curl -sS -F f=@u1.txt http://127.0.0.1:20000/echo/a -F f=@u2.txt http://127.0.0.1:20000/echo/b -o NUL -o NUL; echo rc=$?`
  5. `curl -sS -L -T u1.txt http://127.0.0.1:20000/status/307 -w "%{num_redirects} %{http_code}\n"; echo rc=$?`
- **Expected (REF and REF2):** every transfer succeeds (`200 1` each) and every command exits 0. REF `-v` shows `* Connection died, retrying a fresh connect (retry count: 1)` and sends the PUT again on a new connection.
- **Actual (PORT):** the second request fails with `curl: (52) Empty reply from server`, `-w` shows `000 0`, exit 52. `-d` bodies and GETs in the same position are resent correctly.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs`, `CanSendAgainOnFreshConnection`: `plan.Framing.Body is not StreamBody { Length: not 0 }` refuses to resend any non-empty stream body. curl rewinds seekable bodies (files, MIME parts from files); allow the resend when the stream can be rewound.
- **Acceptance check:** step 3 prints `http://127.0.0.1:20000/echo/a 200 1` and `http://127.0.0.1:20000/echo/b 200 1`, then `rc=0`; step 5 prints `1 200` and `rc=0`.

### STD-054: The Linux build uses h3 alt-svc entries although its `-V` lists no HTTP3 and it refuses `--http3`; an unreachable alternative ends in exit 28 instead of a TCP transfer
- **Severity:** Medium
- **Confidence:** Confirmed (twice; local server and www.cloudflare.com)
- **Protocol/area:** HTTPS with `--alt-svc`, Linux build
- **Repro (Linux):**
  1. Start a TLS server on 127.0.0.1:25443 with a certificate for localhost signed by `ca.pem`.
  2. `printf 'h1 localhost 25443 h3 localhost 25998 "20271231 00:00:00" 0 0\n' > as.txt`
  3. `curl -sS -m 8 --alt-svc as.txt --cacert ca.pem https://localhost:25443/`
  4. Optional, run twice: `curl -sS -o /dev/null --alt-svc f -w '%{http_version}\n' https://www.cloudflare.com/`
- **Expected (REF2, an OpenSSL build without QUIC, the port's own Linux reference per ADR-0505/ADR-0540):** the h3 entry is ignored, the body arrives over TCP, exit 0. Step 4 prints `2` on both runs.
- **Actual (PORT):** `curl: (28) Connection timed out after 7997 milliseconds`, exit 28 (also with alternative host `10.255.255.1`). Step 4's second run prints `3`, while `-V` shows no HTTP3 and `--http3` reports "the installed libcurl version does not support this". The port's ADR-0226 describes a fast exit 56 for an unreachable alternative, not a wait until `-m`. An h3 entry for the same origin falls back correctly.
- **Likely location:** `Curl.Engine.UnitLibrary/AltSvcTransferCache.cs`, `NoVersionOptionDestinations(isWindows)` returns `EveryAlpn` (h1, h2, h3) off Windows. Leave out h3 unless the build acts as a QUIC build (`CommandLineOptions.ActsAsQuicBuild`), as `--http3` is gated.
- **Acceptance check:** on Linux, step 3 exits 0 and prints the body, and `-v` shows no `Alt-svc connecting … to [h3]` line.

### STD-055: Windows `--cacert` / `--proxy-cacert` holding a non-self-signed certificate (an intermediate CA, or the leaf itself) is not accepted as a trust anchor
- **Severity:** Medium (compatibility break that fails closed; corporate bundles that hold only an issuing intermediate stop working)
- **Confidence:** Confirmed (twice per route)
- **Protocol/area:** Windows HTTPS trust anchors: default route, `--ssl-no-revoke`, `--no-sessionid`, HTTPS proxy. The Linux PORT matches REF2.
- **Repro:**
  1. Make a CA `ca`, an intermediate `int` (CA:TRUE, keyCertSign) signed by `ca`, and a leaf for localhost signed by `int`. Serve the leaf plus `int` as the chain on 127.0.0.1:22128. Separately serve a leaf `good.crt` signed directly by `ca` on 22100, and an HTTPS proxy using `good.crt` on 22200.
  2. `curl -sS https://localhost:22128/ --cacert int.crt`
  3. `curl -sS https://localhost:22128/ --cacert int.crt --ssl-no-revoke`
  4. `curl -sS https://localhost:22100/ --cacert good.crt` (the leaf itself as anchor)
  5. `curl -sS http://localhost:22098/ -x https://localhost:22200 --proxy-cacert good.crt`
- **Expected (REF):** exit 0 and the body in all cases. curl's Schannel backend builds the chain with `CERT_CHAIN_EXCLUSIVE_ENABLE_CA_FLAG`, so any certificate in the CA file is an anchor. REF2 and the Linux PORT also accept the intermediate case (partial chain).
- **Actual (PORT):** `curl: (60) schannel: the certificate chain is incomplete`, exit 60, in every case except leaf-as-anchor with `--ssl-no-revoke`.
- **Likely location:** `Curl.Networking.UnitLibrary/ServerCertificateVerification.cs`, `ReadChainAnchors` (about line 202) uses `X509ChainTrustMode.CustomRootTrust`, which reports `PartialChain` when the anchor is not self-signed; the proxy policy has the same issue. When the only chain errors are PartialChain/UntrustedRoot and a chain element equals a certificate from the CA file, treat it as the anchor.
- **Acceptance check:** step 2 prints the body and exits 0; a leaf signed by an unrelated CA still exits 60.

### STD-030: FILE transfers and TFTP report every `%{time_*}` and `%{speed_*}` as 0 (CHANGED: sizes now fixed)
- **Severity:** Low
- **Confidence:** Confirmed (Windows and Linux builds)
- **Protocol/area:** `file://` and `tftp://` downloads and uploads, `-w` timing and speed variables
- **Repro:**
  1. `head -c 300000 /dev/urandom > big.bin`
  2. `F='spu=%{speed_upload} spd=%{speed_download} tt=%{time_total} tst=%{time_starttransfer} tpt=%{time_pretransfer} tn=%{time_namelookup}\n'`
  3. `curl -sS -w "$F" -o NUL "file:///$(cygpath -m $PWD)/big.bin"`
  4. `curl -sS -w "$F" -T big.bin "file:///$(cygpath -m $PWD)/w.out"`
  5. With an RFC 1350 TFTP server on 127.0.0.1:23069 that serves `big.bin` and accepts write requests: `curl -sS -w "$F" -o NUL tftp://127.0.0.1:23069/big.bin` and `curl -sS -w "$F" -T big.bin tftp://127.0.0.1:23069/w2.bin`
- **Expected (REF):** non-zero values in every line, e.g. FILE download `spd=527240773 tt=0.000578 tst=0.000441 tpt=0.000555 tn=0.000096`; TFTP upload `spu=5690008 tt=0.052804 tpt=0.052721`.
- **Actual (PORT):** every line prints `spu=0 spd=0 tt=0.000000 tst=0.000000 tpt=0.000000 tn=0.000000`, exit 0. Sizes (`%{size_upload}`, `%{size_download}`) are now correct. FTP, SFTP and SCP report real timings.
- **Likely location:** `TransferReport.Timings` (`Curl.Protocol.Abstractions.UnitLibrary/TransferReport.cs:181`) is set only by FtpSession, HttpProtocolHandler and SshProtocolHandler. `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs` (about line 832) and `Curl.Original.Protocol.Tftp.UnitLibrary/TftpUpload.cs:382` / `TftpDownload.cs` build `TransferReport` without `Timings`; `Curl.Output.UnitLibrary/WriteOutTransferInfo.cs` `WithTimesAndSpeeds` then returns 0. DICT, Gopher, Telnet, mail, LDAP and MQTT handlers may share the gap (not tested).
- **Acceptance check:** all four commands print non-zero `tt`, `tpt` and `tn`; the downloads print non-zero `spd` and the uploads non-zero `spu`.

### STD-034: Two certificate-chain error messages still differ from curl (CHANGED: mostly fixed)
- **Severity:** Low (exit codes match; message text only)
- **Confidence:** Confirmed (Windows V1 and V4 routes; all three Linux routes)
- **Protocol/area:** exit-60 message text
- **Repro (Windows):** `curl -sS https://localhost:<port>/ --cacert ca.pem` (no `--ssl-no-revoke`) against: (a) a leaf with one corrupted signature byte; (b) a leaf signed by a CA:FALSE certificate whose CRL distribution point serves a CRL signed by that non-CA; (c) a leaf under an intermediate whose keyUsage is only `digitalSignature`.
- **Expected (REF):** `curl: (60) schannel: the revocation status is unknown` for all three (curl checks CERT_TRUST_REVOCATION_STATUS_UNKNOWN before falling back to `error 0x%08x`).
- **Actual (PORT):** `schannel: error 0x00000008`, `error 0x00000400`, `error 0x00000010`.
- **Repro (Linux, PORT vs REF2):** `curl -sS https://localhost:<port>/ --cacert ca.pem` against: a pathlen:0 violation (REF2 `path length constraint exceeded (25)`); a name-constrained intermediate permitting only `allowed.test` (REF2 `permitted subtree violation (47)`); a leaf signed by a CA:FALSE certificate or under an intermediate without keyCertSign (REF2 `invalid CA certificate (79)`); a corrupted signature (REF2 `certificate signature failure (7)`). PORT prints `self-signed certificate in certificate chain (19)` for all of them.
- **Likely location:** Windows: `Curl.Networking.UnitLibrary/TlsFailureMessages.cs`, `SchannelChainErrorOfUntrustedOrUnknownStatus` (about line 909) returns the raw mask before checking RevocationStatusUnknown/OfflineRevocation; check those after Revoked, PartialChain, UntrustedRoot and NotTimeValid. Linux: `OpenSslVerifyResult.cs` (about line 115): map NotSignatureValid→7, InvalidBasicConstraints→79 (25 for a path length), HasNotPermittedNameConstraint→47.
- **Acceptance check:** on Windows the corrupted-signature case prints `the revocation status is unknown` and the pathlen case still prints `error 0x00000400`; on Linux the pathlen case prints `path length constraint exceeded (25)`.

### STD-056: HTTPS proxy that drops the TLS connection during CONNECT gives exit 2 instead of 56
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** HTTPS proxy, CONNECT tunnel, Windows
- **Repro:** run an HTTPS proxy on 127.0.0.1:22200 with a valid localhost certificate from `ca.pem`; on `CONNECT nonexist.invalid:443` it closes the TCP socket with no reply and no TLS close_notify. Then `curl -sS https://nonexist.invalid:443/ -x https://localhost:22200 --proxy-cacert ca.pem`
- **Expected (REF):** `curl: (56) schannel: server closed abruptly (missing close_notify)`, exit 56. (With a plain `-x http://` proxy both print `(56) Proxy CONNECT aborted`.)
- **Actual (PORT):** `curl: (2) schannel: server closed abruptly (missing close_notify)`, exit 2.
- **Likely location:** `Curl.Networking.UnitLibrary/HttpProxyTunnel.cs`, `ReadReplyAsync` (about lines 182–206) catches only `IOException` with a socket error, so `MissingCloseNotifyException` reaches a generic handler that gives exit 2.
- **Acceptance check:** the command exits 56 with the same stderr line.

### STD-057: `--tlsv1.3` with a `--ciphers` list is not refused; PORT connects with TLS 1.3 and ignores the list
- **Severity:** Low (a cipher restriction the user asked for is silently not applied)
- **Confidence:** Confirmed (twice)
- **Protocol/area:** TLS options, Windows
- **Repro:** with any TLS 1.3-capable HTTPS server on 127.0.0.1:22100 using a valid localhost certificate: `curl -sS https://localhost:22100/ --cacert ca.pem --ssl-no-revoke --tlsv1.3 --ciphers CALG_AES_256` (same without `--ssl-no-revoke`, and with `-k`).
- **Expected (REF):** `curl: (35) schannel: TLS 1.3 is not supported with a cipher list; remove the cipher list or allow a lower TLS version`, exit 35, no request sent. Without `--tlsv1.3`, `--ciphers CALG_AES_256` succeeds in both.
- **Actual (PORT):** exit 0, body delivered, server logs TLSv1.3.
- **Likely location:** `Curl.Networking.UnitLibrary/SchannelAlgorithmList.cs` and the TLS option setup fed by `Curl.Console/EasyOptionsFromCommandLine.cs:342` (`CipherList`). When the minimum version is 1.3 and a cipher list is set, refuse with exit 35 and REF's message.
- **Acceptance check:** the command exits 35 with REF's message and the server logs no handshake.

### STD-058: Linux hand-built TLS route refuses a CN-only wildcard certificate (`CN=*.a.test`, no SAN) that OpenSSL curl accepts
- **Severity:** Low (fails closed)
- **Confidence:** Confirmed (twice)
- **Protocol/area:** Linux build, host-name check on the hand-built route (`-v`, `--trace`, `--curves`)
- **Repro (Linux):** issue a leaf from `ca.pem` with subject `CN=*.a.test` and no subjectAltName; serve it on 127.0.0.1:22511. Run `curl -sS https://x.a.test:22511/ --resolve x.a.test:22511:127.0.0.1 --cacert ca.pem --curves P-256`, and the same with `-v` instead of `--curves`.
- **Expected (REF2):** exit 0, body delivered. The Linux PORT without `-v`/`--curves` also exits 0, as does Windows.
- **Actual (PORT):** `curl: (60) SSL: certificate subject name '*.a.test' does not match target hostname 'x.a.test'`, exit 60.
- **Likely location:** `Curl.Networking.UnitLibrary/HandBuiltCertificateVerifier.cs`, `MatchesAsCurlDoes` (about line 153) returns false when .NET's `MatchesHostname` does. For a certificate with no DNS SAN, fall back to `SchannelCommonNameCheck.PatternMatchesHost(CN, host)`.
- **Acceptance check:** both commands exit 0 with the body; `CN=*.test` against `a.test` still exits 60.

### STD-059: `--hostpubsha256` still narrows the host-key type from known_hosts, so a valid ed25519 fingerprint is rejected
- **Severity:** Low
- **Confidence:** Confirmed against REF2 8.18 (twice); Windows REF 8.22 cannot negotiate with this sshd, so 8.22 was not checked
- **Protocol/area:** SFTP/SCP, Linux build
- **Repro (Linux):**
  1. Run OpenSSH sshd on 127.0.0.1:25022 with both an RSA and an ed25519 host key.
  2. `ssh-keyscan -p 25022 127.0.0.1 > $HOME/.ssh/known_hosts` (the ssh-rsa line comes first).
  3. `ED=$(ssh-keygen -lf hostkey_ed.pub -E sha256 | cut -d' ' -f2 | sed s/SHA256://)`
  4. `curl -sS --hostpubsha256 $ED sftp://$USER@127.0.0.1:25022/etc/hostname`
- **Expected (REF2):** exit 0, file downloaded; with `-v`, no host-key-type line when `--hostpubsha256` or `--hostpubmd5` is given.
- **Actual (PORT):** `* SSH: set 'rsa-sha2-256,rsa-sha2-512,ssh-rsa' as hostkey type`, then `curl: (60) Denied establishing ssh session: mismatch SHA256 fingerprint. Remote …(RSA)= is not equal to …(ed25519)`. `--hostpubmd5` with the ed25519 MD5 works.
- **Likely location:** `Curl.Ssh.UnitLibrary/HostKeys/SshHostKeyChecker.cs`, `NarrowHostKeys` skips narrowing only when `options.HostPublicKeyMd5 is not null`; also skip it when a SHA256 fingerprint is set.
- **Acceptance check:** step 4 exits 0 and prints the file.

### STD-060: Closed stdin with `-d @-`, `-T -`, `-K -`, `-F f=@-` or `file:///dev/stdin` crashes the Linux build with an unhandled .NET exception
- **Severity:** Low
- **Confidence:** Confirmed (5 variants)
- **Protocol/area:** CLI stdin handling, Linux build
- **Repro (Linux):** `curl -sS -d @- http://127.0.0.1:25080/ <&-; echo $?`
- **Expected:** the port's ADR-0949: exit 26 with `curl: option -d: error encountered when reading a file`; the Windows PORT does exactly that. (REF2 blocks, because `main_checkfds` puts a pipe on fd 0; it does not crash.)
- **Actual (PORT, Linux):** exit 134 (SIGABRT); stderr `Unhandled exception. System.UnauthorizedAccessException: Access to the path is denied. ---> System.IO.IOException: Bad file descriptor` with a stack trace.
- **Likely location:** `Curl.Core.UnitLibrary/ClosedStandardInputStream.cs`, `InPlaceOfNull` (called from `Curl.Console/Program.cs`). On Linux `Console.OpenStandardInput()` returns a stream on the closed fd 0 that throws EBADF, not `Stream.Null`. Probe fd 0 (`fcntl(F_GETFD)`) or catch EBADF and use the closed-stdin path.
- **Acceptance check:** on Linux the command exits 26 with the curl message and stderr has no `Unhandled exception`; the same for `-T -`, `-K -`, `-F f=@-` and `file:///dev/stdin`.

### STD-061: `--trace-ascii -` into a closed pipe exits 2 instead of 23
- **Severity:** Low
- **Confidence:** Confirmed (3 runs Linux, 1 Windows)
- **Protocol/area:** output / broken pipe, Windows and Linux
- **Repro:** with a server whose `/big` returns 2 MB: `curl -sS --trace-ascii - http://127.0.0.1:25080/big 2>e | head -c1 >/dev/null; echo ${PIPESTATUS[0]}; cat e` (on Windows a 2 MB `file://` source works too).
- **Expected (REF2, and REF 8.22 on Windows):** `23` and `curl: (23) Failure writing output to destination, passed 16384 returned …`
- **Actual (PORT):** `2` and `curl: (2) Standard output is closed or its reader has gone.` A plain body piped to `head` without tracing exits 23 like REF.
- **Likely location:** `Curl.Console/StandardOutputFailureDeferringStream.cs` throws `OutputWriteFailedException`; when the trace stream is stdout this is mapped to exit 2 instead of `CURLE_WRITE_ERROR` (23).
- **Acceptance check:** the command prints `23` and a `curl: (23) Failure writing output to destination` line.

### STD-062: The password prompt leaves the terminal in keypad-transmit mode (Linux)
- **Severity:** Low
- **Confidence:** Probable (the escape sequence is Confirmed twice; that the terminal stays changed is inferred)
- **Protocol/area:** CLI, `-u user` / `-U user` prompt on a TTY, Linux build
- **Repro (Linux):** run `curl -sS -u alice http://127.0.0.1:25080/` under a pty (e.g. Python `pty.spawn`) and type a password; record the bytes written to the pty.
- **Expected (REF2):** the pty receives `Enter host password for user 'alice':` and, after input, `\r\n`; nothing else.
- **Actual (PORT):** the pty receives `\x1b[?1h\x1b=Enter host password for user 'alice':\r\n`, and no `\x1b[?1l\x1b>` reset follows before exit. The password and Authorization header are correct.
- **Likely location:** `Curl.Cli.UnitLibrary/PosixTerminalPasswordInput.cs`; .NET `System.Console` terminfo setup writes `keypad_xmit`. Read the password through `/dev/tty` with termios directly, or emit `keypad_local` afterwards.
- **Acceptance check:** under a pty, the bytes PORT writes before the password are exactly `Enter host password for user 'alice':`.

### STD-063: Plain-FTP passive uploads do not close the data connection; they finish only after a 2-second internal timeout, so `-m 1` uploads fail with exit 28
- **Severity:** Low (functional: a `-m 1` upload fails although the server has stored the file)
- **Confidence:** Confirmed (twice on Windows, twice on Linux)
- **Protocol/area:** FTP passive (EPSV/PASV) with `-T`. Active mode (`-P -`) and FTPS passive are not affected.
- **Repro:**
  1. Run pyftpdlib 2.2.0 on 127.0.0.1:23021 with a writable anonymous user (perm `elradfmwMT`) and passive ports 23100–23119.
  2. `printf 'HELLOWORLD\n' > u.txt`
  3. `curl -sS -m 1 -T u.txt ftp://127.0.0.1:23021/up/m1.txt ; echo $?`
  4. `curl -v --trace-time -m 20 -T u.txt ftp://127.0.0.1:23021/up/x.txt` and look at the gap after `} [11 bytes data]`.
- **Expected (REF and REF2):** step 3 exits 0; the server sees EOF on the data connection right after the 11 bytes.
- **Actual (PORT):** step 3 exits 28 with `curl: (28) FTP response timeout` although the server stored the whole file; step 4 shows `upload completely sent off: 11 bytes` exactly 2 s after the data was written. Same on the Linux build.
- **Likely location (probable, from code reading):** `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `CloseUploadDataConnectionAsync` (about line 1335) and `ShutDownSendingQuietlyAsync` (about line 2616) call `data.ShutDownSendingAsync` and wait up to `DataShutdownTimeout` (2 s). On the plain passive data connection no FIN is sent: `IConnection.ShutDownSendingAsync` has a no-op default (`Curl.Protocol.Abstractions.UnitLibrary/IConnection.cs:145`) and wrappers such as `Curl.Networking.UnitLibrary/PooledConnection.cs` and `Curl.Engine.UnitLibrary/SocketCallbackConnection.cs` do not forward it.
- **Acceptance check:** step 3 prints `0`, and the server log shows the STOR completing with no 2-second wait.

### STD-064: An error for a drive-relative `file:///C:name` path names `C:name` where curl names `/C:name`
- **Severity:** Low (message only; exit code matches)
- **Confidence:** Confirmed (twice)
- **Protocol/area:** FILE, Windows
- **Repro:** `curl -sS file:///C:nofile.txt`
- **Expected (REF):** `curl: (37) Could not open file /C:nofile.txt`, exit 37.
- **Actual (PORT):** `curl: (37) Could not open file C:nofile.txt`, exit 37.
- **Likely location:** `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`, where the open-failure message is built.
- **Acceptance check:** the command prints `curl: (37) Could not open file /C:nofile.txt`.

### STD-065: With `-f`, `%{redirect_url}` is filled from the Location header of a 4xx response; curl leaves it empty
- **Severity:** Low
- **Confidence:** Confirmed (twice; REF2 agrees with REF)
- **Protocol/area:** `-w %{redirect_url}` and `%{json}` with `--fail`
- **Repro:** with a server answering `/status/404` with `404`, `Location: /redir-target` and a short body: `curl -s -o NUL -f -w "[%{redirect_url}]\n" http://127.0.0.1:20000/status/404; echo $?`
- **Expected (REF):** `[]`, exit 22. (Without `-f` both print `[http://127.0.0.1:20000/redir-target]`.)
- **Actual (PORT):** `[http://127.0.0.1:20000/redir-target]`, exit 22; `%{json}` has the URL where REF has `null`.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs`: `exchange.RedirectUrl` is set (about line 1454) and reported (about line 3675) even when the `--fail` path ends the transfer.
- **Acceptance check:** the command prints `[]` and exits 22.

### STD-066: `%{filename_effective}` is empty when the URL scheme is unsupported; curl still reports the `-o` name
- **Severity:** Low
- **Confidence:** Confirmed (twice; REF2 agrees with REF)
- **Protocol/area:** `-w %{filename_effective}` / `%{json}`
- **Repro:** `curl -s -o x.out -w "[%{filename_effective}]\n" nosuch://x; echo $?` and `curl -s -o NUL -w "%{json}" nosuch://x`
- **Expected (REF):** `[x.out]`, exit 1; JSON `"filename_effective":"NUL"`.
- **Actual (PORT):** `[]`, exit 1; JSON `"filename_effective":null`. Exit 7 and exit 3 cases already match.
- **Likely location:** `Curl.Console/CurlCommandRunner.cs`: `Running.OutputFileName` is assigned (about lines 3127 and 3202) only after the protocol check passes.
- **Acceptance check:** the first command prints `[x.out]` and exits 1.

### STD-067: In parallel mode (`-Z`), a `-T` file that cannot be opened leaves `%{url}`/`%{url_effective}` without the appended file name
- **Severity:** Low
- **Confidence:** Confirmed (twice; REF2 agrees with REF)
- **Protocol/area:** `-Z` with `-T` and `-w`
- **Repro:** in a directory without `nofile.txt`: `curl -sS -Z -T nofile.txt http://127.0.0.1:20000/echo/ -o NUL -w "%{url_effective}|%{url}|%{exitcode}\n"`
- **Expected (REF):** `http://127.0.0.1:20000/echo/nofile.txt|http://127.0.0.1:20000/echo/nofile.txt|26` and `curl: (26) …` on stderr.
- **Actual (PORT):** `http://127.0.0.1:20000/echo/|http://127.0.0.1:20000/echo/|26`. Without `-Z`, PORT matches REF.
- **Likely location:** the parallel-transfer setup in `Curl.Console/CurlCommandRunner.cs` returns the open error before appending the `-T` file name to the URL; the serial path already appends it.
- **Acceptance check:** the command prints `…/echo/nofile.txt|…/echo/nofile.txt|26`.

### STD-068: `%{http_code}`/`%{response_code}` print 000 and `%{num_headers}` 0 when Digest or NTLM auth fails with exit 94
- **Severity:** Low
- **Confidence:** Confirmed (6+ runs, Digest and NTLM)
- **Protocol/area:** HTTP `--digest` / `--ntlm`, `-w`
- **Repro:**
  1. Run a server on 127.0.0.1:21004 that always answers `401 Unauthorized` with `WWW-Authenticate: Digest realm="r@x", nonce="dcd98b7102dd2f0e8b11d0f600bfb0c093", algorithm=SHA-256, qop="auth"` and `Content-Length: 5` (SHA-256 is unsupported by SSPI Digest in both builds).
  2. `curl -sS -i --digest -u user:pass http://127.0.0.1:21004/d/x -w "[%{http_code} %{response_code} %{num_headers}]"`
  3. NTLM variant: a server answering `401` with `WWW-Authenticate: NTLM AAAA` (invalid Type-2), and `curl -sS --ntlm -u user:pass http://127.0.0.1:21004/ -w "[%{http_code}]"`.
- **Expected (REF):** `curl: (94) An authentication function returned an error`, the 401 headers printed, `[401 401 4]`, exit 94.
- **Actual (PORT):** same stderr and headers, but `[000 000 0]`, exit 94. `%{size_header}` is correct.
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs`, `AnswerChallengesAsync` (about line 3265) rethrows `HttpAuthenticationFailedException` as `new HttpTransferException(failure.ExitCode, failure.Message)` without the 401 response already received.
- **Acceptance check:** step 2 prints `[401 401 4]` and exits 94; step 3 prints `[401]`.

### STD-069: `-w` output is not written when `-C <offset>` is combined with `-d`/`-F`/`--json` (exit 2)
- **Severity:** Low
- **Confidence:** Confirmed (REF, REF2 and PORT, repeated)
- **Protocol/area:** HTTP, `-w` on the "cannot mix --continue-at" refusal
- **Repro:** `curl -sS -C 100 -d x -w "[W %{http_code} %{exitcode}]" http://127.0.0.1:1/` (also with `-F a=b`, `-X POST --json '{}'`, and `%{onerror}`).
- **Expected (REF and REF2):** stderr `curl: cannot mix --continue-at with --data` and `curl: (2) Failed initialization`, stdout `[W 000 2]`, exit 2.
- **Actual (PORT):** same stderr and exit 2, nothing on stdout. Other setup failures already write `-w` (e.g. `-T nofile` gives `[W 000 26]`).
- **Likely location:** `Curl.Cli.UnitLibrary/CommandLineRefusal.cs`, `ContinueAtWithBody` (`foundAtTransferSetup: true`), handled in `Curl.Console/CurlCommandRunner.cs` around lines 1056 and 6167; that path skips the write-out.
- **Acceptance check:** the command prints `[W 000 2]` on stdout and exits 2.

### STD-070: With `--tr-encoding`, a body that fails to decode partway reports `%{size_download}` 0; curl counts the bytes decoded before the error
- **Severity:** Low
- **Confidence:** Confirmed (twice each)
- **Protocol/area:** HTTP `--tr-encoding`, `-w %{size_download}`
- **Repro:**
  1. Run a raw server on 127.0.0.1:21001. For `/raw/te_gztrail` it sends `HTTP/1.1 200 OK\r\nTransfer-Encoding: gzip, chunked\r\n\r\n`, one chunk holding `gzip.compress(b"hello world "*50) + b"TRAILINGJUNK"`, then `0\r\n\r\n`. For `/raw/te_gz2members` the chunk holds `gzip.compress(B[:100]) + gzip.compress(B[100:])` with `B = b"hello world "*50`.
  2. `curl -sS --tr-encoding -o out -w "%{http_code} %{size_download}\n" http://127.0.0.1:21001/raw/te_gztrail`, then the same for `/raw/te_gz2members`.
- **Expected (REF):** `200 600` with `curl: (23) Failed reading the chunked-encoded stream`; `200 100` with `curl: (23) Multi-member gzip response not supported`.
- **Actual (PORT):** same stderr, exit codes and `out` contents, but `200 0` in both. (Related wording difference: a corrupt `Transfer-Encoding: zstd, chunked` body gives exit 61 in both, but PORT says `Unrecognized or bad HTTP Content or Transfer-Encoding` where REF says `Failed reading the chunked-encoded stream`.)
- **Likely location:** `Curl.Original.Protocol.Http.UnitLibrary/HttpResponseBodyReader.cs`, `CopyAsync`/`DecoderFor` (lines 310–395): when the transfer-coding decoder throws, the decoded byte count is not kept in `BytesWritten`.
- **Acceptance check:** the two commands print `200 600` and `200 100`.

### STD-071: NTLM over `--http1.0` when the server closes without `Connection: close`: PORT resends the old Type-3 on a new connection; curl restarts the handshake
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** HTTP `--ntlm`, connection-bound auth
- **Repro:**
  1. Run an NTLM mock on 127.0.0.1:21010 that answers a Type-1 with a 401 carrying a valid Type-2 (flags `0xe2898215`, target info with domain DOM) and a Type-3 with 200. The Type-2 reply is HTTP/1.1 with no `Connection` header, and the server then closes the HTTP/1.0 connection.
  2. `curl -s -v --ntlm -u user:pass --http1.0 http://127.0.0.1:21010/x -w "[%{http_code} %{num_connects}]"`
- **Expected (REF):** after Type-3 fails on the closed socket, REF reconnects and starts again from Type-1; against this mock it loops and ends `curl: (56) Recv failure: Connection was aborted [401 6]`.
- **Actual (PORT):** opens a new connection and immediately sends the stale Type-3 (NTLM is connection-bound, so a real server rejects it); against the mock it ends `[200 2]`.
- **Likely location:** the "pooled connection that dies before its response begins is sent again once on a fresh one" retry in `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs`. When the request carries a connection-bound NTLM or Negotiate answer, restart the auth state from Type-1.
- **Acceptance check:** on the fresh connection the command sends `Authorization: NTLM TlRMTVNTUAABAAAA…` (Type-1), not the old Type-3.

---

# Part B — .NET extension protocols and options (judged against the port's own docs and specs)

## What matched (no task needed)

- **Security-sensitive extensions:** the plugin protocol refuses literal and percent-encoded cmd metacharacters; `--oauth2-client-credentials` strips its token on a cross-host or cross-port redirect and keeps it with `--location-trusted`; `--dpop` drops Authorization cross-host; `--httpsig-*` emits RFC 9421 headers; `--log-level`/`--log-file` redact `-u`, URL passwords, Authorization, Bearer and cookies; s3 does not follow a cross-host 302; gs/az/s3 refuse `-X DELETE`/`-I` with exit 4; `oci://` enforces HTTPS; xmpp `--ssl-reqd` exits 64; `--require-sct`/`--mldsa-verify` exit 60 even with `-k`; `--dane` with an unreachable resolver now exits 60.
- **TLS sweep:** https, mcps, xmpps, rediss, natss, stomps, amqps, amqp1s, kafkas, mqtt5s, grpcs, signalrs, socketios exit 60 without `-k`; coaps (DTLS, Linux build) exits 60 without trust and with a wrong host name.
- **Messaging (~230 cases):** real nats-server (publish, subscribe, auth 67, natss), real Redis (all RESP3 types, auth, DB select, errors), grpcio (reflection v1 and `--grpc-proto`, metadata, status codes), SignalR, Socket.IO, MQTT 5 (shared subscriptions, QoS 1), STOMP, Kafka (gzip and zstd batches), AMQP 1.0 (qpid-proton), CoAP (aiocoap: blockwise, observe), DNS (text/JSON, TC→TCP retry), WebTransport (aioquic). Reset gives 56 and `-m` gives 28 on all 13 TCP schemes; URL validation exits 3; `CURL_EXTENSIONS=0` refuses all 25 schemes and their options.
- **Extension options (~240 cases):** `--extended-help` lists 63 extensions / 87 options / 36 schemes; `CURL_EXTENSIONS=0` gating is exact; `--segments`, `--checksum` (7 algorithms), `--content-digest`, `--cache-dir`, record/replay without `-f`, codegen without `-G`, `--sse`, `--ratelimit-pace`, `--client-hints`, `--otel-endpoint` basics, `--http-file`/`--http-env` on the command line, `--openapi`, `--zsync`, `--compression-dictionary`, `--structured-fields`, gRPC-Web/Connect/JSON-RPC/GraphQL reply handling, and input validation of the networking options.

## Findings

### EXT-044: `mcp+stdio://` command-injection refusal is bypassed by a trailing whitespace character on the `.cmd`/`.bat` program name
- **Severity:** High (arbitrary command execution from a URL; bypass of the EXT-029 fix)
- **Confidence:** Confirmed (4 bypass characters; re-reproduced by the orchestrator)
- **Protocol/area:** `mcp+stdio` stdio transport, Windows
- **Repro (PowerShell; the PATH lookup does not reproduce from Git Bash):**
  1. Create a folder `srvdir` containing `srv.cmd` (CRLF line endings):
     ```
     @echo off
     >>"%~dp0mcpargs.log" echo [%*]
     exit /b 0
     ```
  2. `$env:PATH = "<full path of srvdir>;$env:PATH"`; then `cd` into an empty folder `run`.
  3. Control (refused): `curl.exe -sS 'mcp+stdio://localhost/srv.cmd?a%26echo.%3ENOWS.txt'` → exit 7, no file.
  4. Bypass: `curl.exe -sS 'mcp+stdio://localhost/srv.cmd%09?a%26echo.%3EINJECTED.txt'`. Also with `%0B` (vertical tab), `%0C` (form feed) and `%C2%A0` (NBSP) in place of `%09`.
- **Expected:** `Documentation/Conformance/Extended/McpClient-Stdio.md` row `McpClient:Stdio-BatchArguments-1` (MUST), ADR-1248: when the server program is a `.cmd`/`.bat` file, an argument holding `& | < > ^ " %` or a control character is refused before the server starts, with exit 7.
- **Actual (PORT):** `INJECTED.txt` is created in `run` (cmd.exe ran `echo.>INJECTED.txt`); `mcpargs.log` shows only `[a]`; curl prints `curl: (8) The MCP server exited before it answered request 1.` and exits 8.
- **Likely location:** `Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpBatchArgumentRefusal.cs`, `RefuseUnsafeArguments`: `var name = program.TrimEnd('.', ' ');` (line 14) then `name.EndsWith(".cmd"/".bat")`. A trailing tab, VT, FF or NBSP makes `EndsWith` false, so the whole check is skipped, yet Windows still runs the `.cmd` through cmd.exe. The program name comes straight from the URL (`McpStdioCommand.From` → `Uri.UnescapeDataString(url.AbsolutePath)`). Fix: strip all trailing whitespace and control characters (`char.IsWhiteSpace`, `char.IsControl`) before classifying, or classify the OS-resolved executable; or refuse any program name containing whitespace or control characters.
- **Not bypasses (checked):** `::$DATA` suffix (exit 7), `.CmD` (caught), `srv.cmd.` and dot/space mixes (caught), extension-less `srv` (not resolved, exit 7). 8.3 short names were not testable.
- **Acceptance check:** each of the four step-4 URLs exits 7 with `Failed to start the MCP server …`, creates no file, and writes nothing to `mcpargs.log`; `mcp+stdio://localhost/srv.cmd?plain&args` still starts and logs `[plain args]`.

### EXT-045: `--resumable-upload` to a server without resumable-upload support never sends the file, exits 0, and reports the full `%{size_upload}`
- **Severity:** High (data loss: the user is told the upload succeeded)
- **Confidence:** Confirmed (re-reproduced by the orchestrator)
- **Protocol/area:** `--resumable-upload` (IETF draft path)
- **Repro:**
  1. Run a plain HTTP server on 127.0.0.1:28000 that answers 200 (with a small body) to every method, including OPTIONS with no `Tus-*` headers, and logs each request's method, path and body length.
  2. `printf 'IMPORTANT-DATA-1234567890\n' > data.txt`
  3. `curl -sS -m 5 --resumable-upload -T data.txt http://127.0.0.1:28000/upload -o resp.txt -w "%{http_code} %{size_upload}\n"`
- **Expected:** `--extended-help` says "Uploads an HTTP -T body resumably". Without the option the same server receives the 26 bytes. With a server that does not take part in the protocol, either the body is delivered or the transfer fails; `%{size_upload}` never counts bytes that were not sent.
- **Actual (PORT):** the server receives `OPTIONS /upload`, then `PUT /upload` with `Upload-Draft-Interop-Version: 6`, `Upload-Complete: ?0`, `Upload-Length: 26` and `Content-Length: 0`. The file bytes are never sent. stdout `200 26`, exit 0, nothing on stderr.
- **Likely location:** `Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadFlow.cs` line 22 (`creation.FindHeader("Location") is not { } location` ends the flow successfully), and `IetfUploadProtocol.cs`. ADR-1103's "a creation answered without Location is the transfer's" turns into a silent no-op. Either send the body in the creation request (the draft's optimistic upload) or fail (e.g. exit 22) when a 2xx creation has no `Location`.
- **Acceptance check:** the command either delivers `IMPORTANT-DATA-1234567890` to the server, or exits non-zero with a message that the server did not create an upload resource; in both cases `%{size_upload}` equals the bytes actually sent.

### EXT-046: `dns://` over UDP and `coap://` accept a reply sent from a different address or port than the server queried
- **Severity:** Medium (weakens security: off-path response spoofing)
- **Confidence:** Confirmed (twice per scheme; DNS re-reproduced by the orchestrator)
- **Protocol/area:** `dns://` (UDP transport) and `coap://`; both use the shared unconnected `UdpDatagramChannel`
- **Repro (DNS):** run this Python script, then `curl -sS -m 5 dns://127.0.0.1:29061/example.com`:
  ```python
  import socket,struct,time
  g=socket.socket(socket.AF_INET,socket.SOCK_DGRAM); g.bind(("127.0.0.1",29061))
  s=socket.socket(socket.AF_INET,socket.SOCK_DGRAM); s.bind(("127.0.0.2",29062))
  def ans(q,ip):
      qd=q[12:]; qsec=qd[:qd.index(b"\0")+5]
      return q[:2]+b"\x81\x80"+struct.pack(">HHHH",1,1,0,0)+qsec+b"\xc0\x0c"+struct.pack(">HHIH",1,1,300,4)+bytes(ip)
  q,a=g.recvfrom(512)
  s.sendto(ans(q,[6,6,6,6]),a); time.sleep(0.3); g.sendto(ans(q,[1,2,3,4]),a)
  ```
- **Repro (CoAP):** a UDP server on 127.0.0.1:27062; for each CON request a socket bound to 127.0.0.2:27063 first sends an ACK 2.05 with the request's Message ID and token and payload `SPOOFED`; 0.3 s later 127.0.0.1:27062 sends the same ACK with payload `genuine`. Run `curl -sS -m 4 coap://127.0.0.1:27062/x`.
- **Expected:** RFC 7252 §5.3.2 ("The source endpoint of the response MUST be the same as the destination endpoint of the original request"); `Documentation/Conformance/Extended/Coap.md` row `Coap:RFC7252-5.3.2-3` is marked n/a on the claim that the datagram channel is connected, which is not true. RFC 5452 §9.1 requires matching the response's source address; `DnsQuery.md` applies §9.1 only to the ID and question. Output should be `example.com. 300 IN A 1.2.3.4` and `genuine`.
- **Actual (PORT):** `example.com.	300	IN	A	6.6.6.6`, exit 0; `SPOOFED`, exit 0. A reply from another port on the same IP is also accepted.
- **Likely location:** `Curl.Networking.UnitLibrary/UdpDatagramChannel.cs` (unconnected on purpose for TFTP's RFC 1350 TIDs); `Curl.Extended.Protocol.DnsQuery.UnitLibrary/Transport/Udp/DnsUdpTransport.cs` (about line 108: `ReceiveAsync` then `IsAnswerTo`, no source check); `Curl.Extended.Protocol.Coap.UnitLibrary/Client/CoapExchange.cs` (lines 72 and 102). Drop datagrams whose source is not the server endpoint, or use a connected socket for DNS and CoAP. Correct the Coap.md row.
- **Acceptance check:** the DNS command prints `1.2.3.4` and the CoAP command prints `genuine`, both exit 0.

### EXT-047: gRPC holds back server-streaming replies until the call ends, so a `-m` timeout discards every message already received
- **Severity:** Medium (data loss / silent wrong output)
- **Confidence:** Confirmed (4 runs, with and without `--grpc-proto`)
- **Protocol/area:** grpc and grpcs server-streaming methods
- **Repro:**
  1. Run a grpcio server on 127.0.0.1:27010 serving `t.proto`: `syntax="proto3"; package t; message Req{string name=1; int32 n=2;} message Rep{string msg=1;} service S{ rpc Stream(Req) returns (stream Rep); }`. `Stream` yields `Rep(msg=name+str(i))` for `i` in `range(n)`, sleeping 1 s after each when `name` is `"slow"`. Enable server reflection v1.
  2. `curl -sS -m 2.5 -w 'size=%{size_download}\n' -d '{"name":"slow","n":5}' grpc://127.0.0.1:27010/t.S/Stream`
  3. Timing check: `curl -sS -m 8 -d '{"name":"slow","n":4}' grpc://127.0.0.1:27010/t.S/Stream` with each stdout read timestamped.
- **Expected:** `Grpc-Responses.md` row `Grpc:Http2-Response-2`: a server-streaming reply "prints every message, in order"; ADR-1147: messages that came before the status are still written; the port's other streaming schemes (nats, signalr, mqtt5, stomp) write each message as it arrives and keep it on a timeout. Step 2 should print `slow0`, `slow1`, `slow2`, then `curl: (28) …`, with `size=` greater than 0.
- **Actual (PORT):** step 2 prints nothing on stdout, then `curl: (28) Operation timed out after 2510 milliseconds with 0 bytes received`, `size=0`, exit 28. In step 3 all messages reach stdout together at 4.07 s, when the call ends.
- **Likely location:** `Curl.Extended.Protocol.Grpc.UnitLibrary/Client/GrpcHttp2Call.cs` collects messages in `Messages` (`List<GrpcMessage>`, lines 78 and 128) and returns them in `GrpcCallResult` only after the trailers (line 61); `GrpcProtocolHandler.WriteAsync` (lines 178–189) writes them afterwards. Write each message to the output as it is decoded and report the downloaded bytes.
- **Acceptance check:** step 2 prints the JSON objects for `slow0`, `slow1` and `slow2` before `curl: (28)`, and `size=` equals the stdout byte count.

### EXT-048: webtransport drops `-H` and `-A` from the extended CONNECT
- **Severity:** Medium
- **Confidence:** Confirmed (server log and code)
- **Protocol/area:** webtransport session request headers
- **Repro:**
  1. Run an aioquic 1.8 HTTP/3 server on UDP 127.0.0.1:27081 with WebTransport enabled (`_get_local_settings` patched to add `0x2c7cf000: 1`), accepting `:protocol webtransport-h3`, echoing `echo:`+data on the bidirectional stream, and logging the request headers.
  2. `curl -sS -m 5 -k -H 'Authorization: Bearer t' -A agW -d x webtransport://127.0.0.1:27081/wt`
- **Expected:** consistency with the port's other upgrade-based schemes: since the EXT-033 fix, mqtt5+ws, signalr and socketio all send `-H`, `-A` and `-b` on the upgrade (needed behind an authenticating gateway). The CONNECT should carry `authorization: Bearer t` and `user-agent: agW`.
- **Actual (PORT):** the CONNECT carries only `:method CONNECT`, `:protocol webtransport-h3`, `:scheme https`, `:authority 127.0.0.1:27081`, `:path /wt`. stdout `echo:x`, exit 0.
- **Likely location:** `Curl.Extended.Protocol.WebTransport.UnitLibrary/Session/WebTransportSession.cs` lines 66–73, `ConnectFields` (a fixed list). Append the `-H` fields, `user-agent` and cookies.
- **Acceptance check:** the logged CONNECT headers include `authorization: Bearer t` and `user-agent: agW`.

### EXT-049: `--checksum` with `-L` checks each redirect hop's body, so a correct download behind any redirect fails with exit 61
- **Severity:** Medium (no checksum can succeed through a redirect, e.g. GitHub release downloads; integrity is not bypassed)
- **Confidence:** Confirmed
- **Protocol/area:** `--checksum` with `-L`
- **Repro:** with a server where `/redir` answers `302 Location: /plain` with an empty body and `/plain` answers `hello\n`:
  1. `curl -sS -m 5 --checksum sha256:5891b5b522d5df086d0ff0b110fbd9d21bb4fc7163af34d08286a2e846f6be03 -L http://127.0.0.1:28000/redir -o o.txt` (SHA-256 of `hello\n`)
  2. Control: the same with `--checksum sha256:e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` (SHA-256 of the empty string).
- **Expected:** ADR-1096 "What is hashed: the response body as curl writes it to its output". With `-L` only the final body is written, so step 1 exits 0 with `hello` in `o.txt`.
- **Actual (PORT):** step 1 prints `curl: (61) checksum mismatch: expected sha256:5891…, got sha256:e3b0c442…` (the empty 302 body's hash), exits 61, and `o.txt` is not created. Step 2 passes the first hop, then fails the second with 61.
- **Likely location:** `Curl.Extension.Checksum.UnitLibrary/ChecksumTransferHook.cs` runs once per redirect hop (the per-hop invocation of ADR-1135 point 5) and judges the 3xx body. Skip hops that curl follows, or hash only the final response.
- **Acceptance check:** step 1 exits 0 and `o.txt` contains `hello`; step 2 exits 61 with `got sha256:5891b5…`.

### EXT-050: `--replay` ignores `-f` and `--fail-with-body`; a recorded 404 prints the body and exits 0
- **Severity:** Medium (silent wrong operation)
- **Confidence:** Confirmed
- **Protocol/area:** `--replay` with `-f` / `--fail-with-body`
- **Repro:** with a server answering `/404` with `404` and body `notfound\n`:
  1. `curl -sS -m 5 --record rp4 http://127.0.0.1:28000/404 -o NUL`
  2. `curl -sS -m 5 --replay rp4 -f http://127.0.0.1:28000/404 -w "[%{http_code}]\n"`
  3. `curl -sS -m 5 --replay rp4 --fail-with-body http://127.0.0.1:28000/404 -w "[%{http_code}]\n"`
- **Expected:** ADR-1135 point 5, "the transfer reports the recorded status", and replay reproduces the live run. Live `curl -f …/404` prints `curl: (22) The requested URL returned error: 404` with no body and exits 22. The port's OHTTP and resumable-upload hooks already apply `HttpFailMode`.
- **Actual (PORT):** steps 2 and 3 both print `notfound` and `[404]`, exit 0, nothing on stderr.
- **Likely location:** `Curl.Extension.RecordReplay.UnitLibrary/RecordReplayTransferHook.cs` never consults `context.Http.Fail`. Mirror `Curl.Extension.ObliviousHttp.UnitLibrary/Relay/InnerResponseOutput.cs` lines 19 and 37.
- **Acceptance check:** step 2 prints `curl: (22) The requested URL returned error: 404` and `[404]` with no body, exit 22; step 3 prints `notfound`, the same error line and `[404]`, exit 22.

### EXT-051: `-T` and `-I` combine silently with `--graphql`, `--jsonrpc`, `--grpc-web` and `--connect-rpc`; the call is never sent, or is sent under the wrong method
- **Severity:** Medium (silent wrong operation)
- **Confidence:** Confirmed
- **Protocol/area:** body-replacing extension options with `-T` / `-I`
- **Repro:** with a server whose `/echo` logs the request; `q.graphql` contains `{ hello }`; `up.txt` contains `upl`:
  1. `curl -sS -m 5 --connect-rpc unary -T up.txt http://127.0.0.1:28000/echo`
  2. `curl -sS -m 5 --graphql q.graphql -T up.txt http://127.0.0.1:28000/echo`
  3. `curl -sS -m 5 --jsonrpc a -T up.txt http://127.0.0.1:28000/echo`
  4. `curl -sS -m 5 --grpc-web -T up.txt http://127.0.0.1:28000/echo`
  5. `curl -sS -m 5 --jsonrpc a -I http://127.0.0.1:28000/echo -o NUL -w "%{http_code} %{method}\n"` (also with `--graphql q.graphql`, `--grpc-web`, `--connect-rpc unary`)
- **Expected:** ADR-1139: for `--connect-rpc`, "a body curl reads from a stream (`-T`, `@-` streamed) fails with exit 2". ADR-1026: GraphQL is "always a POST whose body is the JSON object". ADR-1028: JSON-RPC replaces the body. ADR-1132: gRPC-Web sends one frame and `-F` fails with exit 2. The port's own `-d x -I` exits 2. Each command should exit 2 before sending.
- **Actual (PORT):** steps 1–4 send `PUT /echo` with the raw `upl` body (the call is dropped; step 1 adds `Connect-Protocol-Version: 1` with no Content-Type; step 4 adds `X-Grpc-Web: 1` with an unframed body) and exit 0 (`--connect-rpc stream -T` exits 8). Step 5 sends `POST` with the call body, prints only headers, shows `%{method}` POST, exit 0.
- **Likely location:** `Curl.Extension.ConnectRpc.UnitLibrary/ConnectTransferHook.cs` (`MessageOf(http.Body)` sees null for `-T` and falls back to `{}`, then curl's handler sends `context.Upload`), and the same gap in `Curl.Extension.GraphQl.UnitLibrary`, `Curl.Extension.JsonRpc.UnitLibrary` and `Curl.Extension.GrpcWeb.UnitLibrary`. Add a refusal for `context.Upload is not null` and for `-I` (`context.NoBody`), e.g. in `BodyReplacingHookExclusivity` (ADR-1262).
- **Acceptance check:** each of steps 1–5 exits 2 with a message naming the extension option and `-T` (or `-I`), and the server logs no request.

### EXT-052: `--csharp` / `--powershell` with `-G` generate a POST with a body instead of the GET curl sends
- **Severity:** Medium (the generated program performs a different operation)
- **Confidence:** Confirmed
- **Protocol/area:** code generation
- **Repro:**
  1. `curl -sS -m 5 --csharp g4.cs -G -d a=1 http://127.0.0.1:28000/echo -o NUL`, then `grep -A3 HttpMethod g4.cs`
  2. `curl -sS -m 5 --powershell g4.ps1 -G -d a=1 http://127.0.0.1:28000/echo -o NUL`, then `grep Invoke g4.ps1`
  3. Also with `-G --data-urlencode "q=a b"` and with `-I -G -d a=1`.
- **Expected:** ADR-1138 "What is sent": the generated code uses "the method curl sends … the URL as sent". The server log shows curl sent `GET /echo?a=1` with no body (HEAD with `-I -G`).
- **Actual (PORT):** `g4.cs` contains `new HttpMethod("POST"), "http://127.0.0.1:28000/echo?a=1"` plus `request.Content = … GetBytes("a=1")` and a form Content-Type; `g4.ps1` contains `-Method Post … -Body ([System.Text.Encoding]::UTF8.GetBytes('a=1'))`. Both exit 0 with no warning.
- **Likely location:** `Curl.Extension.CodeGeneration.UnitLibrary/GeneratedRequest.cs`: `DefaultMethod` (about line 100) returns POST when `context.PostData` is set, and `BodyOf` (line 75) reads `http.Body`; neither accounts for `-G`.
- **Acceptance check:** step 1 generates `new HttpMethod("GET"), "http://127.0.0.1:28000/echo?a=1"` with no `request.Content`; step 2 generates `-Method Get` with no `-Body`; `-I -G -d a=1` generates HEAD.

### EXT-036: A `-m` timeout on a Socket.IO or CoAP observe stream reports "0 bytes received" and `%{size_download}` 0 after data was written (CHANGED: fixed for nats and signalr)
- **Severity:** Low
- **Confidence:** Confirmed (3 runs each)
- **Protocol/area:** socketio/socketios listening; coap/coaps with `--coap-observe`
- **Repro (socketio):** run an Engine.IO v4 mock over WebSocket on 127.0.0.1:27035. On upgrade it sends `0{"sid":"s1","upgrades":[],"pingInterval":25000,"pingTimeout":20000,"maxPayload":1000000}`; on `40/stay,` it answers `40/stay,{"sid":"x1"}` and `42/stay,["news",{"a":1}]`, then stays silent. Run `curl -sS -m 1.6 socketio://127.0.0.1:27035/stay -w '|size=%{size_download}\n'`.
- **Repro (coap):** run an aiocoap 0.4.17 server on 127.0.0.1:27050 with an observable resource `/obs` notifying `v<n>` every 0.5 s. Run `curl -sS -m 1.6 --coap-observe coap://127.0.0.1:27050/obs -w '|size=%{size_download}\n'`.
- **Expected:** `CurlSurface-Transfer-Realtime.md` and `CurlSurface-Transfer-MessagingStreams-Coap.md`: `%{size_download}` is the bytes written; nats now prints `(28) … with 3 bytes received` and `size=3`, signalr `with 16 bytes received` and `size=16`. socketio should report 17 bytes; coap the notification bytes.
- **Actual (PORT):** socketio prints `["news",{"a":1}]`, then `curl: (28) Operation timed out after 1614 milliseconds with 0 bytes received` and `|size=0`, exit 28 (with `-o`, the file holds 17 bytes). coap prints the `v<n>` lines, then `(28) … with 0 bytes received` and `|size=0`.
- **Likely location:** `Curl.Extended.Protocol.SocketIo.UnitLibrary/SocketIoSession.cs` (event-writing loop) and `Curl.Extended.Protocol.Coap.UnitLibrary/Observe/CoapObservation.cs` (notification loop) never call `progress.ReportDownloaded`; do what `SignalRHubSession.cs:136-137` does.
- **Acceptance check:** the socketio command prints `… with 17 bytes received` and `|size=17`; the coap command prints `|size=N` where N equals the bytes on stdout.

### EXT-053: `-v` on webtransport writes nothing to stderr
- **Severity:** Low
- **Confidence:** Confirmed (twice)
- **Protocol/area:** webtransport `-v`
- **Repro:** with the aioquic WebTransport server described in EXT-048 (UDP 127.0.0.1:27083): `curl -sS -m 5 -k -v -d v webtransport://127.0.0.1:27083/wt 2>err.txt`
- **Expected:** `CurlSurface-Transfer-Realtime.md` row `CurlSurface:verbose-webtransport-1` (MUST): `-v` writes `* Established connection to … (127.0.0.1 port N) from …` and the TLS backend lines; every other extension scheme does (e.g. signalrs prints `*   Trying`, `* schannel:` lines and `* Established connection`).
- **Actual (PORT):** stdout `echo:v`, exit 0, `err.txt` empty.
- **Likely location:** `Curl.Extended.Protocol.WebTransport.UnitLibrary/Session/WebTransportSession.cs` never feeds the QUIC connect or TLS events to `context.Events` or the verbose sink.
- **Acceptance check:** `curl -sS -k -v -d v webtransport://127.0.0.1:27083/wt 2>&1 >/dev/null | grep -c "Established connection"` prints 1.

### EXT-054: `--otel-endpoint` with `-L` exports one span per redirect hop, each in a new trace
- **Severity:** Low
- **Confidence:** Confirmed
- **Protocol/area:** `--otel-endpoint` with `-L`
- **Repro:** with a server that logs requests, where `/redir` answers `302` to `/plain` and `/otel` accepts POSTs: `curl -sS -m 5 --otel-endpoint http://127.0.0.1:28000/otel -L http://127.0.0.1:28000/redir -o NUL`
- **Expected:** ADR-1134: one trace-id and span-id per HTTP transfer, the span "timed … around the whole transfer (redirects and retries the handler follows included)". Both hops carry the same trace-id in `traceparent`; one span with status 200 is exported.
- **Actual (PORT):** two `traceparent` headers with different trace-ids; two `POST /otel` exports (one span for `/redir` with 302, one for `/plain` with 200); exit 0.
- **Likely location:** the `Curl.Extension.OpenTelemetry.UnitLibrary` transfer hook, invoked once per redirect hop.
- **Acceptance check:** exactly one `POST /otel` whose single span has `http.response.status_code` 200, and both hops carry the same trace-id.

### EXT-055: `--http-file` and `--openapi` in a `-K` config file are accepted and silently do nothing
- **Severity:** Low (silent wrong operation)
- **Confidence:** Confirmed
- **Protocol/area:** `--http-file`, `--http-env`, `--openapi`, `--operation` with `-K`
- **Repro:**
  1. `printf -- '--http-file hf/a.http\n--http-env dev\n' > k3.cfg`, where `hf/a.http` holds three requests (GET, POST, DELETE) to the server.
  2. `curl -sS -m 5 -K k3.cfg http://127.0.0.1:28000/plain -o NUL -w "%{method} %{url_effective}\n"`
  3. `printf 'openapi = "oa.json"\noperation = "delPet"\n' > k5.cfg; curl -sS -m 5 -K k5.cfg http://127.0.0.1:28000/plain -o NUL -w "%{method} %{url_effective}\n"`
- **Expected:** ADR-1040 says the expanders run only on top-level arguments, "not lines of a -K config file". Other extension options are honoured from `-K` (`checksum = …`, `--structured-fields`). An option that cannot work from `-K` must be refused there (exit 2 naming it), not accepted silently.
- **Actual (PORT):** steps 2 and 3 print `GET http://127.0.0.1:28000/plain`, exit 0; the server receives one request and none of the file's requests run. Without a URL, `curl -sS -K k3.cfg` prints `curl: (2) no URL specified`.
- **Likely location:** the `-K` path in `Curl.Cli.UnitLibrary/CommandLineParser.cs` accepts the `ExtensionOptionCatalogue` entries for the argument-expander options; `Curl.Console` `CurlCommandRunner.RunAsync` expands only top-level arguments.
- **Acceptance check:** step 2 either runs the three requests from `a.http` or exits 2 with a message that `--http-file` cannot be used in a config file; step 3 behaves the same for `--openapi`.

### EXT-056: `--npipe` and `--vm-socket` silently override `--unix-socket`
- **Severity:** Low
- **Confidence:** Confirmed
- **Protocol/area:** `--npipe`, `--vm-socket` with `--unix-socket`
- **Repro (PowerShell):**
  1. Run a byte-mode named-pipe server on `\\.\pipe\b3pipe28` that answers `HTTP/1.1 200 OK` with body `via-pipe`.
  2. `curl -sS -m 5 --npipe '\\.\pipe\b3pipe28' --unix-socket 'C:\nosuch.sock' http://example.invalid/plain`
  3. `curl -sS -m 5 --vm-socket 3:1234 --unix-socket 'C:\nosuch.sock' http://127.0.0.1:28000/plain`
- **Expected:** ADR-1021 and ADR-1109 present `--npipe` and `--vm-socket` as counterparts of `--unix-socket`, each supplying the transport. The port already refuses two extension connection options with exit 2 (ADR-1014: "the options --npipe and --vm-socket each supply the connection … give only one of them").
- **Actual (PORT):** step 2 prints `via-pipe`, exit 0 (`--unix-socket` ignored); step 3 tries the vsock and exits 7 with no mention of the unix socket.
- **Likely location:** the ADR-1014 conflict check in `Curl.Extension.Composition.UnitLibrary` (`ExtensionConnectionHookCatalogue`); include curl's `--unix-socket` and `--abstract-unix-socket`.
- **Acceptance check:** steps 2 and 3 exit 2 with a message naming `--npipe` (or `--vm-socket`) and `--unix-socket`, and nothing is connected.

### EXT-057: `--ws-repl` silently drops `--ws-subprotocol` and `--ws-extended-connect`
- **Severity:** Low
- **Confidence:** Confirmed
- **Protocol/area:** `--ws-repl` combinations
- **Repro:** with any HTTP server on 127.0.0.1:28000 that logs requests:
  1. `curl -sS -m 3 --ws-repl --ws-subprotocol "v12.stomp" ws://127.0.0.1:28000/ws`
  2. `curl -sS -m 3 --ws-repl --ws-extended-connect h2 ws://127.0.0.1:28000/ws`
- **Expected:** ADR-1081 says the REPL leaves out subprotocols because "no option asks for them", but `--ws-subprotocol` does. The port refuses other contradictory extension pairs with exit 2 (ADR-1262, ADR-1014). Each combination should exit 2 naming both options.
- **Actual (PORT):** both send a plain HTTP/1.1 `GET /ws` with `Upgrade: websocket`, no `Sec-WebSocket-Protocol`, and no HTTP/2 extended CONNECT; both end with `curl: (8) Refused WebSocket upgrade: …` against this server, with no warning.
- **Likely location:** `Curl.Extension.WebSocketRepl.UnitLibrary` (`WebSocketReplTransferHook` takes over without calling next); add an exclusivity check in `Curl.Extension.Composition.UnitLibrary`.
- **Acceptance check:** both commands exit 2 with `--ws-repl and --ws-subprotocol cannot be used together` (or the same for `--ws-extended-connect`), and the server sees no request.

### EXT-058: `--ws-extended-connect h2` against an HTTP/1.1 server exits 2 with a raw .NET frame error
- **Severity:** Low
- **Confidence:** Confirmed
- **Protocol/area:** `--ws-extended-connect`
- **Repro:** with an HTTP/1.1-only server on 127.0.0.1:28000: `curl -sS -m 3 --ws-extended-connect h2 ws://127.0.0.1:28000/ws`
- **Expected:** ADR-1111: a refused or failed extended CONNECT over HTTP/2 fails with exit 16. The port's own `--http2-prior-knowledge http://127.0.0.1:28000/plain` against the same server prints `curl: (16) Remote peer returned unexpected data while we expected SETTINGS frame.  Perhaps, peer does not support HTTP/2 properly.`
- **Actual (PORT):** `curl: (2) HTTP/2 FrameSizeError: a frame of 3940676 bytes exceeds the maximum frame size of 16384.`, exit 2.
- **Likely location:** `Curl.Extension.WebSocketExtendedConnect.UnitLibrary` does not map the HTTP/2 framing exception to 16 as the HTTP handler does.
- **Acceptance check:** the command exits 16 with the same SETTINGS-frame text as `--http2-prior-knowledge`.

### EXT-059: `--replay` reports `%{method}` as POST for a `-G -d` request that was sent as GET
- **Severity:** Low
- **Confidence:** Confirmed
- **Protocol/area:** `--record` / `--replay` with `-G`
- **Repro:**
  1. `curl -sS -m 5 --record rg2 -G -d a=1 http://127.0.0.1:28000/echo -o NUL -w "live %{method}\n"` prints `live GET`.
  2. `curl -sS -m 5 --replay rg2 -G -d a=1 http://127.0.0.1:28000/echo -o NUL -w "replay %{method}\n"`
  3. `sed -n 2p rg2/*.exchange`
- **Expected:** ADR-1135: replay reports the recorded method and gives the live run's output; the live run sent `GET /echo?a=1`.
- **Actual (PORT):** step 2 prints `replay POST`; the exchange file's line 2 is `POST http://127.0.0.1:28000/echo?a=1`, and the key hashes the `-d` bytes that were never sent as a body.
- **Likely location:** `Curl.Extension.RecordReplay.UnitLibrary/ExchangeKey.cs`: the method rule ("POST for a -d or -F body") ignores `-G`.
- **Acceptance check:** step 2 prints `replay GET` and the exchange file records `GET http://127.0.0.1:28000/echo?a=1`.

### EXT-060: `--ohttp-keys` without `--ohttp-relay` silently sends the request directly to the origin
- **Severity:** Low (silent privacy downgrade on user error; listed with the security blockers)
- **Confidence:** Confirmed
- **Protocol/area:** OHTTP companion options
- **Repro:**
  1. `curl -sS -m 5 --ohttp-keys keys.bin http://127.0.0.1:28000/plain` (whether or not `keys.bin` exists)
  2. Control: `curl -sS -m 5 --odoh-target http://127.0.0.1:28000/t http://127.0.0.1:28000/plain`
- **Expected:** consistency with the port's other companion options: `--odoh-target` alone gives `curl: --odoh-target needs --odoh-proxy`, exit 2; `--sigstore-bundle` alone gives `--sigstore-bundle needs --sigstore-identity and --sigstore-root`, exit 2. A user who gives `--ohttp-keys` intends an oblivious request, so it should be refused alone rather than sent directly from the user's address.
- **Actual (PORT):** step 1 sends `GET /plain` directly to the origin, prints `hello`, exits 0, no warning (even when `keys.bin` does not exist).
- **Likely location:** `Curl.Extension.ObliviousHttp.UnitLibrary`: hook activation is keyed only on `--ohttp-relay`.
- **Acceptance check:** step 1 exits 2 with `curl: --ohttp-keys needs --ohttp-relay`, and the server sees no request.

### EXT-061: `--require-sct` takes a value, but `--extended-help` shows it with no value placeholder
- **Severity:** Low (help text)
- **Confidence:** Confirmed
- **Protocol/area:** `--require-sct` help
- **Repro:** `curl --extended-help | grep -n -A3 -i "require-sct"`, then `curl -sS --require-sct https://example.com/`
- **Expected:** the help shows the argument the option consumes (a v3 JSON log-list file path), as it does for other value-taking extension options, e.g. `--require-sct <log-list>`.
- **Actual (PORT):** the extension's options line reads `Options: --require-sct` with no placeholder; the second command treats the URL as the log-list path and prints `curl: (2) no URL specified`.
- **Likely location:** the `ExtensionDescription` registered in the `Curl.Extension.CertificateTransparency.UnitLibrary` `*Extension.cs` file.
- **Acceptance check:** `curl --extended-help` shows `--require-sct <file>` (or similar), and `curl --help all` agrees.

---

## Status of previous findings (report 2026-11-12T0812, commit 2d2ad7f)

- **Part A:**
  - FIXED: STD-007, 027, 028, 029, 031, 032, 033, 035, 036, 037, 038, 039, 040, 041, 042, 043, 044, 045, 046, 047.
  - CHANGED (re-reported above): STD-030 (sizes fixed; timings and speeds still 0), STD-034 (most chain messages fixed; two gaps remain).
- **Part B:**
  - FIXED: EXT-010, 030, 031, 032, 033, 034, 035, 037, 038, 039, 040, 041, 042, 043.
  - FIX BYPASSED: EXT-029 (the reported repro is refused; EXT-044 bypasses it).
  - CHANGED: EXT-036 (fixed for nats and signalr; still open for socketio and coap observe, re-reported above).
  - EXT-043's fix leaves the `-T`/`-I` combinations open; that remainder is EXT-051.

## Places where REF 8.22.0 itself misbehaves and the port differs (do NOT "fix" toward REF without a deliberate decision)

- `-OJ` with `filename=""` or `" "`: REF 8.22 (debug build) hits `Assertion failed: fname && *fname, tool_cb_wrt.c:45`, exit 23; REF2 writes a file named " ".
- `-Z --parallel-max 1 -f <404> <refused> <500>`: REF 8.22 exits 7, but 22 with only the first two URLs; REF2 and PORT exit 22.
- `--digest` with `--request-target`: REF and REF2 put the URL path in `uri=` but the request target on the request line, so strict servers refuse; PORT uses the request target in both.
- LDAP extensible filter `(cn:caseExactMatch:=ab)`: REF (WinLDAP) drops the matching rule; PORT encodes it per RFC 4515.
- RTSP `-H "Transport: …"`: REF merges it with the User-Agent line (known from the last run).
- FILE directory listing with non-ASCII names: REF writes ANSI code-page bytes (`ж.txt` becomes `?.txt`); PORT writes UTF-8.
- `-T .` to `file://` from a stdin pipe that pauses: REF exits 26 `Read callback asked for PAUSE when not supported` with a partial file; PORT writes everything.
- P12 mTLS against a Python/OpenSSL server: REF fails (`SEC_E_INTERNAL_ERROR` / `SEC_E_ALGORITHM_MISMATCH`); PORT presents the certificate.
- Linux: when `-c`, `--hsts` or `--alt-svc` points at a symlink, REF2 replaces the link with a regular file; PORT writes through the link.

## Documented deliberate deviations (not reported)

- `-V` lists fewer libraries (ADR-0021); `--http2`, `--http2-prior-knowledge`, `--proxy-http2` accepted (ADR-0141).
- `--checksum` leaves the body written on a mismatch (ADR-1096); `--cache-dir` key ignores the user (ADR-1069, ADR-1020).
- `--ws-repl` sends no `-H`, `-A` or `-u` (ADR-1081); code generation leaves out `-b` cookies and `-T` bodies (ADR-1138); HAR and codegen embed credentials by design (ADR-1146, ADR-1138).
- The plugin protocol passes the URL as typed; amqp logs in as guest/guest by default.
- NATS servers with a default (non-`handshake_first`) TLS listener are not supported (ADR-1065). Note: `Documentation/Conformance/Extended/Nats.md` row `NATS-INFO-3` (MUST upgrade before CONNECT) is listed as covered, which contradicts the ADR; documentation only.
- gRPC reflection v1alpha is not supported (ADR-1149).

## Observations to check next run (not confirmed enough to report)

- `--ssl-reqd` on nats://, stomp:// and redis:// is ignored and the transfer runs in cleartext with exit 0. Consistent with curl's rule for protocols without STARTTLS; the docs say nothing.
- `%{size_upload}` is 0 after `redis … -d up`, and `%{response_code}` is `000` for coap (undocumented either way).
- The DPoP proof JWT header encodes `typ` as `"dpop\u002Bjwt"` (valid JSON for `dpop+jwt`; only a byte-comparing validator would reject it).
- Telnet with stdin left open on Linux: REF2 ignores `-m` and exits 28 after stdin EOF; PORT exits 0 after the same wait. Inconclusive.
- ADR-1006 still says extension options are not read from `-K` and take no `--no-` form; both now work (outdated document).
- `--sigstore` with `-L` probably has the same per-hop problem as EXT-049 (not tested).

## Claims checked and dropped

- The 8.18→8.22 wording differences on the Linux build (connect-failure text, glob column, `-K -`, `%{scheme}` case, `size_delivered`, SFTP without known_hosts, and others) all match Windows REF 8.22.0.
- FTPS `--tls-max 1.2` against pyftpdlib: REF exits 56 after a server reset during TLS shutdown; PORT exits 0. REF is the one that fails.
- `-T -` / `-T .` exit-code differences, an AMQP 1.0 "reject gives exit 0", WebTransport early timeouts, DNS `-v` exit 7 and `--segments 64` exit 7 were all mock artifacts.
- The SignalR negotiate redirect sending the `-b` cookie to the new origin matches curl's `-b`/`-L` semantics.
- `-F` with an `encoder=` part uses different chunk boundaries only; decoded bodies are identical.
- Debug-build-only lines, timing values and multipart boundaries are not functional.

## Not tested this run (candidates for the next review)

- **Platform:**
  - Linux build: LDAP, mail auth beyond command streams, Part B (except coaps), IPv6 servers, HTTPS proxy over TLS.
  - macOS and Windows arm64.
- **Part A:**
  - Windows system-store trust route with a trusted test root (needs a non-interactive way to trust a test root); STD-050 on that route.
  - A real HTTP/2 exchange (no h2 server on this machine); Digest SHA-256/SHA-512-256/userhash/auth-int success (REF on SSPI refuses them; needs Linux vs REF2).
  - Kerberos/Negotiate with a real KDC; NTLMv2 against a real server; LDAP against AD/OpenLDAP (incl. a DC requiring signing, for STD-049); ldaps with DIGEST-MD5.
  - SSH password/keyboard-interactive auth; ed25519 keys on Windows; FTP via proxy; real vsftpd/IIS.
  - RTSP SETUP/PLAY/RECEIVE and interleaved data; WSS and gophers success paths; TELNET binary mode.
  - `--proxy-cert` mTLS, `--socks5-gssapi`, `--haproxy-protocol`, Negotiate proxy auth, HTTP/3 certificate checks, SHA-1/RSA-1024 leaves.
  - Progress bar and `--styled-output` on a terminal; `--xattr` contents on Windows.
- **Part B:**
  - OCI http-realm refusal and blob redirect end to end; gs/az cross-host redirects; 8.3 short names for EXT-044.
  - AMQP 0-9-1 publish/get; Kafka SASL and snappy/lz4; MQTT 5 publish QoS > 0; a successful mqtt5+ws exchange; AMQP 1.0 SASL PLAIN success; full coaps exchange; gRPC compression and `-bin` metadata; real Socket.IO and SignalR servers.
  - Success paths for Sigstore, Privacy Pass, OHTTP relay, ODoH, DoT/DoQ; `--masque`, `--wireguard`, `--quic-migrate` beyond validation; `--ssh-jump` against real SSH; `--vm-socket` to a real VM; tus servers; WebDAV 207; interactive `--ws-repl`; OAuth2 device and PKCE flows; `--user-from-keychain`.
