# Curl Fitness Review — 2026-11-11T0646

Outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI: **every finding below is a
self-contained remediation task** (repro, expected, actual, likely location, acceptance check).

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-11-11 06:46 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `6ce7cfcfa7855c798cb67e5a28fc68ea86aa74a6` ("Merge pull request #318 … factory/merge-20261111-release") |
| Binary tested | Official `preview` release `curl-win-x64.zip` built from that commit (SHA256SUMS verified), reports `curl 8.22.0 (x86_64-w64-mingw32) libcurl/8.22.0 Schannel` |
| Primary reference (Part A) | Git for Windows `curl.exe` 8.22.0, Schannel (Debug build; its debug-only lines were ignored) |
| Secondary reference | WSL Ubuntu curl 8.18.0 (OpenSSL), tie-breaks only |
| Platform | Windows 11 x64 |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 2 | 10 | 14 | 26 |
| B — .NET extension protocols and options (`EXT-`) | 1 | 2 | 11 | 14 | 28 |

All 54 findings are **Confirmed** (reproduced at least twice and compared). The Critical finding (EXT-001) was additionally re-reproduced independently by the orchestrator.

### Release readiness verdict

**Not ready for a public release yet.** After the four blockers below are fixed it is fit for a
**public preview** (keeping the existing "keep system curl on PATH ahead of it" warning from
`DOWNLOAD.md`), but not yet for a "drop-in replacement" claim.

**Blockers — fix before any public release (security):**

| ID | Problem |
| --- | --- |
| EXT-001 | Command injection through `.cmd`/`.bat` plugin helpers on Windows (Critical) |
| STD-001 | LDAP `--ntlm`/`--digest`/`--negotiate` send the password in cleartext |
| EXT-002 | XMPP ignores `--ssl-reqd` and sends the password in cleartext |
| EXT-006 | OCI sends `-u` credentials to an `http://` token realm |

**Fix before claiming "drop-in replacement" (data loss or silent wrong operation):**

| ID | Problem |
| --- | --- |
| STD-006 | `file://` upload with `-C -` overwrites the destination |
| EXT-008 | `-T` on 7 messaging schemes receives instead of sends |
| EXT-004 | `-X DELETE` / `-I` on storage schemes silently GET and exit 0 |

**Strengths:** no TLS certificate-verification bypass found anywhere; about 750 everyday curl
cases (HTTP, FTP/SFTP/TFTP, mail protocols, CLI options, exit codes, error text) match curl 8.22.0
byte for byte; `--version` and `CURL_EXTENSIONS=0` behave exactly like curl. Part A has no Critical
findings.

**Limits of this verdict:** Windows x64 only (Linux/macOS builds untested); most extension
protocols tested against mocks, not real servers; no interactive-terminal tests; see "Not tested
this run" at the end.

**Bar for "drop-in replacement":** a review with 0 Critical, 0 High and no data-loss findings,
run on Windows and at least one Linux build.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (+ ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smb/smbs, smtp/smtps, scp/sftp, telnet, tftp, ws/wss.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>`), redis/rediss, s3, signalr/signalrs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps.
- **Extension options (Part B):** the ~71 options from the `Curl.Extension.*` libraries listed by `curl --extended-help`, plus port-only `--ai-help`, `--extended-help`, `--log-level`, `--log-file`.

### How to read a finding

Each finding has: ID, title, Severity, Confidence, Protocol/area, Repro (with any test server inline or described precisely), Expected (REF 8.22.0 output for Part A; the port's own docs/spec for Part B), Actual (port output), Likely location in the .NET source, and an Acceptance check that proves the fix.
"PORT" = the .NET curl.exe; "REF" = curl 8.22.0 Schannel.

---

# Part A — Original C curl protocols (judged against REF curl 8.22.0)

## What matched (no task needed)

- **CLI:** option parse errors and exit 2 text; bundled flags; `--no-*`; numeric argument validation; `--help` (all categories) and `--manual` byte-identical; `-V` Protocols/Features lines; exit codes 1, 3, 5, 6, 7, 22, 23, 26, 28, 37, 49 with identical stderr; `-o/-O/-J/--output-dir/--create-dirs/--remove-on-error/--no-clobber/--skip-existing`; globbing; `--next`; `-K` files and `.curlrc` discovery; all common `-w` variables incl. `%{json}`/`%{header_json}`/`%output{}`; `-i/-I/-D/--stderr`; `--trace*`, `--libcurl`; `-v` headlines; `-Z`; `--retry*`; `--url-query`; `--variable/--expand-*`; URL parsing/normalisation; stdin readers.
- **HTTP/1.x (~420 cases):** request bytes and header order; `-H` forms; all `-d`/`--data-*`/`--json`/`-G`; all `-F` forms; `-T` forms; Expect: 100-continue (except STD-005); ranges and resume; redirects and credential stripping; cookie jar output and matching (except STD-019); Digest (MD5 family), NTLM handshake layout, `--anyauth`→Basic; all content codings and their exit codes; chunked; framing errors; 1xx/204/304; `--fail*`; timeouts; etag/time-cond; `--max-filesize`; `--unix-socket`.
- **TLS / proxies:** no certificate-verification bypass found anywhere (TCP, proxies, HTTP/3). Exit-60 texts identical for self-signed/expired/wrong-host/untrusted/no-IP-SAN; `-k`; pinning; `--cacert/--capath/--ca-native/--crlfile`; PEM/DER client certs and cert-store mTLS; TLS version options; `--ciphers` name validation; ALPN; DoH; `--resolve/--connect-to/-4/-6/--interface`; HTTP and HTTPS proxies, CONNECT, proxy auth, env proxies, `--noproxy`; SOCKS4/4a/5/5h; `--preproxy`; HSTS and alt-svc file formats.
- **File transfer:** FILE (except STD-006/STD-020), FTP/FTPS command sequences, all `--ftp-method`s, active/passive, quote commands, uploads, reply→exit code mapping, explicit/implicit FTPS (except STD-007); TFTP options and error mapping; SFTP/SCP transfers, quote commands, key auth and known_hosts handling. SMB is disabled in both builds (identical message).
- **Mail and other protocols (~330 cases):** SMTP (envelope, dot-stuffing, all SASL mechanisms, STARTTLS, errors), POP3, IMAP (URL parts, quoting, APPEND, SASL), DICT, GOPHER, TELNET negotiation, MQTT 3.1.1 packets, RTSP OPTIONS/auth/CSeq, LDAP simple bind BER and output (except STD-001/STD-010), WS handshake/frames, IPFS/IPNS gateway rewriting.

## Findings

### STD-001: LDAP `--ntlm` / `--digest` / `--negotiate` send the password in cleartext as a simple bind
- Severity: High
- Confidence: Confirmed
- Protocol/area: LDAP / `-u` with `--ntlm`, `--digest`, `--negotiate`
- Repro: start this mock LDAP server (logs each bind's name and auth choice):
  ```python
  import socket, sys
  def L(n): return bytes([n]) if n < 128 else bytes([0x82]) + n.to_bytes(2, 'big')
  def tlv(t, v): return bytes([t]) + L(len(v)) + v
  def s(x): return tlv(4, x)
  ENTRY = ('cn=a', [(b'd1', b'a\nb'), (b'd2', b':colon'), (b'd3', b'<lt'), (b'd4', b'plain')])
  srv = socket.socket(); srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
  srv.bind(('127.0.0.1', 18500)); srv.listen(5)
  while True:
      c, _ = srv.accept(); c.settimeout(5); buf = b''
      try:
          while True:
              d = c.recv(65536)
              if not d: break
              buf += d
              while len(buf) >= 2:
                  n, p = buf[1], 2
                  if n & 0x80: k = n & 0x7f; n = int.from_bytes(buf[2:2 + k], 'big'); p = 2 + k
                  if len(buf) < p + n: break
                  m, buf = buf[p:p + n], buf[p + n:]
                  il = m[1]; mid = m[2:2 + il]; op = m[2 + il]
                  rep = lambda t, b: c.sendall(tlv(0x30, tlv(2, mid) + tlv(t, b)))
                  if op == 0x60:
                      b = m[2 + il:]
                      i = b.index(b'\x02\x01\x03') + 3; nl = b[i + 1]; name = b[i + 2:i + 2 + nl]; auth = b[i + 2 + nl:]
                      print('BIND name=%r auth-tag=0x%02x auth=%r' % (name, auth[0], auth[2:2 + auth[1]][:40]), flush=True)
                      rep(0x61, b'\x0a\x01\x00' + s(b'') + s(b''))
                  elif op == 0x63:
                      dn, attrs = ENTRY
                      rep(0x64, s(dn.encode()) + tlv(0x30, b''.join(tlv(0x30, s(a) + tlv(0x31, s(v))) for a, v in attrs)))
                      rep(0x65, b'\x0a\x01\x00' + s(b'') + s(b''))
      except Exception:
          pass
      c.close()
  ```
  `curl -sS "ldap://127.0.0.1:18500/dc=x" -u "cn=admin,dc=x:pw" --ntlm` (repeat with `--digest` and `--negotiate`)
- Expected (REF 8.22.0): curl's `ldap_win_bind` does a simple bind only when `CURLAUTH_BASIC` is in the auth mask. `--ntlm`/`--negotiate` log `BIND name=b'NTLM' auth-tag=0x8a auth=b'NTLMSSP\x00\x01...'`; `--digest` logs `auth-tag=0xa3 ... DIGEST-MD5` (SASL). Exit 38 against this mock (it cannot finish those handshakes). With `--basic`, a simple bind and exit 0.
- Actual (PORT): all three log `BIND name=b'cn=admin,dc=x' auth-tag=0x80 auth=b'pw'` and exit 0 — a cleartext simple bind over plain `ldap://` although a challenge/response mechanism was requested.
- Likely location: `Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs`, `ExecuteAsync` / `StartTlsAndBindAsync` (~line 278, `bindsAsLogonUser = dialect == LdapDialect.WinLdap && context.Credentials is null`). The auth-scheme mask is never consulted; credentials always go to `LdapBind.BindAsync`. `WinLdapLogonBind` / `NegotiateLogonTokenSource` exist and could take explicit credentials.
- Acceptance check: with the mock, `--ntlm` logs `auth-tag=0x8a` with an `NTLMSSP` payload and never `auth-tag=0x80 auth=b'pw'`; `--digest` logs `auth-tag=0xa3`; `--basic` or no auth option still logs `auth-tag=0x80 auth=b'pw'`.

### STD-002: PKCS#12 client certificate from a file always fails with exit 35, even when the server does not request one
- Severity: High
- Confidence: Confirmed
- Protocol/area: HTTPS / `--cert file.p12` (`--cert-type P12`)
- Repro:
  1. With openssl create a CA, a server cert (SAN `localhost,127.0.0.1`) and a clientAuth cert; `openssl pkcs12 -export -in client.pem -inkey client.key -out client.p12 -passout pass:secret`.
  2. Python `ssl` server on 127.0.0.1:18301, `load_cert_chain('srv.pem','srv.key')`, no client-cert request, replies `HTTP/1.1 200 OK` body `ok`.
  3. `curl -sS https://localhost:18301/ --cacert ca.pem --ssl-no-revoke --cert client.p12:secret --cert-type P12 -w "%{http_code}\n"`
- Expected (REF 8.22.0): exit 0, prints `ok` then `200`.
- Actual (PORT): exit 35, prints `000`, no ClientHello is sent. stderr `curl: (35) schannel: AcquireCredentialsHandle failed: SEC_E_UNKNOWN_CREDENTIALS (0x8009030d) - The credentials supplied to the package were not recognized`. Same without `--cert-type`, with a legacy 3DES P12, and with an EC key. The cert-store form (`CurrentUser\MY\<thumbprint>`) works.
- Likely location: `Curl.Networking.UnitLibrary/ClientCertificateLoader.cs`, Schannel P12 branch (~lines 167-183): after `LoadPkcs12` succeeds it unconditionally returns `ConnectResult.Failed(CurlExitCode.SslConnectError, TlsFailureMessages.SchannelClientCertificateCredentialsUnknown)` (ADR-0794 / ADR-1187). Revisit that ADR.
- Acceptance check: the command exits 0 and prints `ok` and `200`; a `CERT_REQUIRED` server trusting `ca.pem` sees peer `CN=client1`.

### STD-003: Bare `@file` positional argument is used as a literal URL instead of a URL-list file
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: CLI / positional URL argument, `@file` URL lists (curl 8.13+)
- Repro: `python -m http.server 18100`; in an empty directory:
  ```
  printf 'http://127.0.0.1:18100/u1.txt\nhttp://127.0.0.1:18100/u2.txt\n' > urls.txt
  curl -s @urls.txt ; echo "exit $?" ; ls
  ```
- Expected (REF 8.22.0): a non-option argument is handled exactly like `--url`: fetches /u1.txt and /u2.txt, saves `u1.txt` and `u2.txt` (implied `-O`), exit 0. Missing file: `curl: option @urls.txt: error encountered when reading a file` + `curl: try 'curl --help' or 'curl --manual' for more information`, exit 26.
- Actual (PORT): treated as a literal URL, no requests, no files. Relative path: `curl: (6) Could not resolve host: urls.txt`. Absolute Windows path: `curl: (3) URL rejected: Found a backslash where a forward slash was expected`. `--url @urls.txt` works.
- Likely location: `Curl.Cli.UnitLibrary/CommandLineParser.cs`, `AddPositionalUrl` (~line 404) calls `options.AddUrl(argument, argument)` directly; route it through `CommandLineOptionTable.AddUrl` (handles `@` via `AddUrlsFromFile`, applies `WithAuthorityAsWireText`).
- Acceptance check: `curl -s @urls.txt; echo $?` prints `0` and leaves `u1.txt u2.txt`; `curl -s @missing.txt` prints REF's two-line message and exits 26.

### STD-004: `--remote-name-all` with `-o -` saves the body to a file instead of stdout
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: CLI / `--remote-name-all`, `-o -`
- Repro: server where `GET /a` returns `hello /a\n`; in an empty directory:
  `curl -s --remote-name-all -o - http://127.0.0.1:18100/a ; ls`
  `curl -s --remote-name-all http://127.0.0.1:18100/a -o - ; ls`
- Expected (REF 8.22.0): stdout `hello /a`, no file `a`. With two URLs (`--remote-name-all -o - URL/a URL/b`): stdout `hello /a` plus file `b`.
- Actual (PORT): stdout empty, body saved to file `a`; with two URLs, files `a` and `b`.
- Likely location: `Curl.Cli.UnitLibrary/CommandLineOptions.cs`, `PairOutputFile` (~line 2368) sets `FileName` but leaves `UsesRemoteName = true` from the `RemoteNameAll` default in `AddUrlOutput`; `Curl.Console/CurlCommandRunner.cs` then treats `-` as "no file" and falls back to the remote name. `PairOutputFile` should clear `UsesRemoteName`.
- Acceptance check: `curl -s --remote-name-all -o - http://127.0.0.1:18100/a` prints `hello /a`; no file `a` exists afterwards.

### STD-005: A final 2xx that arrives before `100 Continue` is discarded; upload fails with exit 56 and prints nothing
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP / Expect: 100-continue (large `-T`, `-d`, `-F` uploads)
- Repro: server that answers the request head immediately with 200 and never reads the body:
  ```python
  import socket, threading, time
  s = socket.socket(); s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
  s.bind(("127.0.0.1", 18200)); s.listen(5)
  def h(c):
      buf = b""
      while b"\r\n\r\n" not in buf: buf += c.recv(65536)
      c.sendall(b"HTTP/1.1 200 OK\r\nContent-Length: 5\r\nConnection: close\r\n\r\nfast\n")
      time.sleep(0.5); c.close()
  while True:
      c, _ = s.accept(); threading.Thread(target=h, args=(c,), daemon=True).start()
  ```
  `python -c "open('big.bin','wb').write(b'B'*2000000)"`
  `curl -sS -T big.bin -w "%{http_code}\n" http://127.0.0.1:18200/a2xx` (same with `--data-binary @big.bin`)
- Expected (REF 8.22.0): stdout `fast\n200\n`, stderr empty, exit 0, returns at once. Without `Connection: close` REF still prints `fast\n200\n` then `curl: (55) Send failure: Connection was aborted`.
- Actual (PORT): waits the full 1 s, sends the body, prints `000`, stderr `curl: (56) Recv failure: Connection was reset`, exit 56. The response is lost in every variant. Early 3xx/4xx/5xx responses are handled correctly.
- Likely location: `Curl.Original.Protocol.Http.UnitLibrary/HttpContinueWaitConnection.cs`, `WhenWaitEndsAsync` / `StopsSending`. Continuing to send the body on an early 2xx is correct (CGR-067 / BL-3596); the bug is that the status line and body read during the wait are thrown away when the send then fails. Deliver them; exit code comes from the send (55) or 0 on a clean close.
- Acceptance check: with the server above, `curl -sS -T big.bin -w "%{http_code}\n" http://127.0.0.1:18200/x` prints `fast` then `200` and exits 0.

### STD-006: `file://` upload with `-C -` overwrites the destination instead of appending from its current size (data loss)
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: FILE / `-T` + `-C -`
- Repro (Git Bash): `printf 'UPLOAD\n' > src.txt; printf 'ZZ' > dst; curl -sS -C - -T src.txt file:///$(cygpath -m $PWD)/dst; od -c dst`. Repeat with `dst` = `ZZZZZZZZZZZ` (11 bytes).
- Expected (REF 8.22.0): exit 0; offset = destination's size, rest of the source appended. First case leaves `ZZLOAD\n`; second leaves `ZZZZZZZZZZZ` unchanged.
- Actual (PORT): exit 0, destination truncated and rewritten as `UPLOAD\n` in both cases. stderr is the same as REF (`** Resuming transfer from byte position -1`).
- Likely location: `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`, `UploadIntoDestinationAsync` / `UploadIntoAsync`. `-C -` arrives as `ResumeFrom = null` with `ResumeUploadFromUnknownOffset = true` (set in `Curl.Engine.UnitLibrary/TransferContextFactory.cs` `ResumesUploadFromUnknownOffset`; `ManagedEasyTransfer.SetUp.cs` maps -1 to null). The File handler never reads that flag (FTP, SFTP, HTTP do). Mirror curl's `file_upload`: stat destination, open for append, skip that many source bytes.
- Acceptance check: `dst`=`ZZ` → `ZZLOAD\n`, exit 0; `dst`=`ZZZZZZZZZZZ` → unchanged.

### STD-007: `--ftp-ssl-ccc` always fails with exit 81, though REF 8.22.0 Schannel clears the control channel and completes
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: FTPS / `--ftp-ssl-ccc`, `--ftp-ssl-ccc-mode passive|active`
- Repro: an explicit-FTPS test server (Python, self-signed cert from `openssl req -x509 -newkey rsa:2048 -nodes -keyout key.pem -out cert.pem -days 30 -subj /CN=localhost`) on 127.0.0.1:18403 that supports AUTH TLS/PBSZ/PROT and serves `f.txt` = `0123456789ABCDEF\n`; on `CCC` it replies `200 CCC ok`, calls `SSLSocket.unwrap()` (exchanging close_notify, as standard servers do) and continues the control connection in plain text.
  `curl -sS -k --ssl-reqd --ftp-ssl-ccc ftp://127.0.0.1:18403/f.txt` and the same with `--ftp-ssl-ccc-mode active`.
- Expected (REF 8.22.0): stdout `0123456789ABCDEF`, exit 0 in both modes. `-v` shows `> CCC`, `< 200 CCC ok`, `* schannel: shutting down SSL/TLS connection`, `* schannel: server close notification received (close_notify)`, `> PWD`…; the server sees PWD, EPSV, TYPE, SIZE, RETR, QUIT in plain text.
- Actual (PORT): no stdout, `curl: (81) Failed to clear the command channel (CCC)`, exit 81 in both modes; the connection is reset right after `200 CCC ok`, no QUIT.
- Likely location: `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `ClearControlTlsAsync` (doc comment claims 81 is correct "as it never can on curl's Schannel build"), and the Schannel emulation that hard-fails the clear (`clearsTls: false`) in `Curl.Networking.UnitLibrary/SslStreamConnection.cs` and `HandBuiltTlsConnection.cs` `ClearTlsAsync`. ADR-0280 was measured against curl 8.21.0; 8.22.0's Schannel completes the clear.
- Acceptance check: both commands print `0123456789ABCDEF`, exit 0, and the server log shows `PWD` after `200 CCC ok`.

### STD-008: `--ciphers` Schannel `CALG_*` algorithm list is accepted but not enforced
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTPS / `--ciphers` with `CALG_*` names
- Repro: Python `ssl` HTTPS server on 18301 (cert for localhost signed by `ca.pem`) whose body is `t.version()+' '+t.cipher()[0]` of the server socket. Run:
  `curl -sS https://localhost:18301/ --cacert ca.pem --ssl-no-revoke --ciphers CALG_AES_128`
  then with `CALG_AES_128:CALG_SHA_256`, then with `CALG_RSA_KEYX`.
- Expected (REF 8.22.0): the first two print `TLSv1.2 ECDHE-RSA-AES128-GCM-SHA256`; `CALG_RSA_KEYX` exits 35 with `schannel: next InitializeSecurityContext failed: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received ...`.
- Actual (PORT): all three exit 0 with `TLSv1.2 ECDHE-RSA-AES256-GCM-SHA384` — only the cap to TLS 1.2 is applied.
- Likely location: `Curl.Networking.UnitLibrary/SchannelAlgorithmList.cs` only validates and calls `WithLegacyCredentialRange`; the accepted ALG_IDs are never applied as an offered-suite filter in `SslStreamTlsProvider.cs` (~line 148) or `HandBuiltTlsProvider.cs` (~line 128).
- Acceptance check: `CALG_AES_128` yields `TLSv1.2 ECDHE-RSA-AES128-GCM-SHA256`; `CALG_RSA_KEYX` exits 35.

### STD-009: An `h3` alt-svc entry makes the port dial QUIC on Windows and fail with exit 56, with no fallback to the origin
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTPS / `--alt-svc`
- Repro: HTTPS server on TCP 18301 (body `ok`), nothing on UDP 18398.
  `printf 'h1 localhost 18301 h3 localhost 18398 "20301231 00:00:00" 0 0\n' > alt.txt`
  `curl -sS https://localhost:18301/ --alt-svc alt.txt --cacert ca.pem --ssl-no-revoke -w "%{http_version} %{remote_port}\n"`
- Expected (REF 8.22.0, no HTTP/3 — consistent with the port itself refusing `--http3` on this platform): exit 0, `ok`, `1.1 18301`.
- Actual (PORT): exit 56, `0 -1`, stderr `curl: (56) QUIC: recvfrom() unexpectedly returned -1 (errno=10054; Connection was reset)`; `-v` shows `Alt-svc connecting from [h1]localhost:18301 to [h3]localhost:18398` and no fallback. When an HTTP/3 server does answer, the port uses HTTP/3 and its TLS errors switch to OpenSSL wording (e.g. `(58) could not load PEM client certificate from client.p12, OpenSSL error error:0480006C:PEM routines::no start line, ...`, `(59) failed setting cipher list: BOGUS`).
- Likely location: alt-svc candidate selection feeding `Curl.Networking.UnitLibrary/QuicDialer.cs`; skip h3 entries on the Schannel/Windows profile (or fall back to the origin on failure).
- Acceptance check: the command exits 0 and prints `ok` and `1.1 18301`.

### STD-010: LDAP output writes values with CR/LF/TAB, or starting with `:` or `<`, as plain text instead of base64
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: LDAP search output (LDIF-style)
- Repro: run the mock from STD-001 (its entry has values `a\nb`, `:colon`, `<lt`, `plain`), then
  `curl -sS "ldap://127.0.0.1:18500/dc=x" -u "cn=admin,dc=x:pw" | od -c`
- Expected (REF 8.22.0): `DN: cn=a\n\td1:: YQpi\n\n\td2:: OmNvbG9u\n\n\td3:: PGx0\n\n\td4: plain\n\n`. Rule (`ldap_value_needs_base64`): leading `:`, `<` or blank, trailing blank, or any `!ISPRINT` byte (TAB, CR, LF included) → base64. `a\tb` → `:: YQli`, `a\rb` → `:: YQ1i`.
- Actual (PORT): `DN: cn=a\n\td1: a\nb\n\n\td2: :colon\n\n\td3: <lt\n\n\td4: plain\n\n`. Multi-line attribute values (e.g. AD `description`) break the output structure and can fake extra `DN:`/attribute lines.
- Likely location: `Curl.Original.Protocol.Ldap.UnitLibrary/LdapEntryFormatter.cs`: `IsPrintableOrSpace` accepts 0x09–0x0D (curl's `ISPRINT` does not); `IsPrintable` / `IsBinary` never check for a leading `:` or `<`.
- Acceptance check: the command prints exactly `DN: cn=a\n\td1:: YQpi\n\n\td2:: OmNvbG9u\n\n\td3:: PGx0\n\n\td4: plain\n\n`.

### STD-011: A pinned-key mismatch on the QUIC path gives exit 2 with a leaked KeyNotFoundException message
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP/3 (reached via alt-svc) / `--pinnedpubkey`
- Repro: aioquic HTTP/3 server on UDP 18350 using the same server cert, plus the TCP 18301 server.
  `printf 'h1 localhost 18301 h3 127.0.0.1 18350 "20301231 00:00:00" 0 0\n' > alt.txt`
  `curl -sS https://localhost:18301/ --alt-svc alt.txt --cacert ca.pem --ssl-no-revoke --pinnedpubkey "sha256//AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="`
- Expected (REF, and the port's own TCP path): exit 90, `curl: (90) SSL: public key does not match pinned public key`.
- Actual (PORT): exit 2, `curl: (2) The given key 'SslPinnedPubKeyNotMatch' was not present in the dictionary.` (no request is sent — not a bypass). The correct pin works.
- Likely location: `Curl.Networking.UnitLibrary/QuicDialer.cs`: the `ExitCodeWords` dictionary (~line 28) lacks `SslPinnedPubKeyNotMatch` (90), probably also 58/59/77; it is indexed directly at ~lines 374 and 490. Use a safe lookup.
- Acceptance check: the command exits 90 with REF's message. (If STD-009 is fixed by disabling h3 on Windows, keep this as a unit-test-level fix for platforms where QUIC is used.)

### STD-012: URL user name plus `-u ":password"` drops the password (all protocols)
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: credential merging (seen on HTTP, IMAP, POP3, SMTP, RTSP)
- Repro: any server that logs the request (e.g. `python -m http.server 18500` with request-header logging), then
  `curl -sS http://user@127.0.0.1:18500/ -u :secret`
- Expected (REF 8.22.0): user from the URL, password from `-u`: HTTP `Authorization: Basic dXNlcjpzZWNyZXQ=` (`user:secret`); IMAP `A002 LOGIN user secret`; POP3 `USER user` / `PASS secret`; SMTP `AUTH PLAIN` with `AHVzZXIAc2VjcmV0`; RTSP `Authorization: Basic dXNlcjpzZWNyZXQ=`.
- Actual (PORT): password empty everywhere: HTTP `Authorization: Basic dXNlcjo=`; IMAP `A002 LOGIN user ` ; POP3 `PASS `; SMTP `AHVzZXIA`; RTSP `dXNlcjo=`. (`http://user@host -u other:secret` and `http://:urlpw@host -u other:secret` already match REF; only an empty `-u` user loses the `-u` password.)
- Likely location: `Curl.Engine.UnitLibrary/TransferCredentialLookup.cs`, `CredentialsWrittenInUrl` / `CredentialsOfUrl` (URL user wins and `urlPassword ?? string.Empty` replaces the `-u` password); also `TransferContextFactory.CredentialsOf`. Merge per field: user from URL if present, password from URL if present else from `-u`.
- Acceptance check: `curl -sS http://user@127.0.0.1:18500/ -u :secret` sends `Authorization: Basic dXNlcjpzZWNyZXQ=`; `curl -sS "imap://user@127.0.0.1:18500/INBOX/;UID=1" -u :secret` makes an IMAP mock log `A002 LOGIN user secret`.

### STD-013: An `h2` alt-svc entry switches the port to HTTP/2 on another port on Windows
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTPS / `--alt-svc`
- Repro: node `http2.createSecureServer({key, cert, allowHTTP1: true})` on 18320 plus the HTTPS server on 18301.
  `printf 'h1 localhost 18301 h2 localhost 18320 "20301231 00:00:00" 0 0\n' > alt.txt`
  `curl -sS https://localhost:18301/ --alt-svc alt.txt --cacert ca.pem --ssl-no-revoke -w "%{http_version} %{remote_port}\n"`
- Expected (REF 8.22.0): `ok`, `1.1 18301` (entry ignored).
- Actual (PORT): served by the h2 server, prints `2 18320`, although h2 is not offered by default on Windows (ADR-0141) and `-V` lists no HTTP2 feature.
- Likely location: alt-svc selection (same code as STD-009) — apply the per-platform protocol availability.
- Acceptance check: the command prints `ok` and `1.1 18301`.

### STD-014: With trace output and body on the same stream, the body is written before its `<= Recv data` trace entry
- Severity: Low
- Confidence: Confirmed
- Protocol/area: CLI / `--trace-ascii -`, `--trace -`, `-v --stderr -` (HTTP)
- Repro: server where `GET /a` returns `hello /a\n`. `curl -s --trace-ascii - http://127.0.0.1:18100/a` or `curl -s -v --stderr - http://127.0.0.1:18100/a`.
- Expected (REF 8.22.0): `<= Recv data, 9 bytes (0x9)` / `0000: hello /a.` / `hello /a` / `* Connection #0 to host 127.0.0.1:18100 left intact`; with `-v --stderr -`: `{ [9 bytes data]` then `hello /a`.
- Actual (PORT): `hello /a` first, then the Recv data entry; with `-v`: `hello /a` then `{ [9 bytes data]`. Every URL of a multi-URL run; `file://` order is correct.
- Likely location: not exact. `HttpResponseBodyReader.cs` calls `ReportReceived` before `WriteAsync`, so the swap is downstream: likely the `-` trace target in `Curl.Console/TransferEventOutput.cs` line 163 (`TraceTransferEventWriter`) is buffered/flushed separately from the body's stdout stream.
- Acceptance check: `curl -s --trace-ascii - http://127.0.0.1:18100/a | tail -3` prints `0000: hello /a.`, `hello /a`, `* Connection #0 to host 127.0.0.1:18100 left intact`.

### STD-015: Progress meter never shows received bytes for a `--fail-with-body` error response
- Severity: Low
- Confidence: Confirmed
- Protocol/area: CLI / non-tty progress meter with `--fail-with-body`
- Repro: server where `GET /404` returns 404 with the 10-byte body `not found\n`. `curl --fail-with-body -o body.txt http://127.0.0.1:18100/404` (also without `-o`, also status 500).
- Expected (REF 8.22.0): the final meter row(s) `100     10 100     10   0      0   <speed> ...` then `curl: (22) The requested URL returned error: 404`.
- Actual (PORT): only the initial all-zero row, then the `(22)` line. Body written; `%{size_download}` is 10. Plain `-f`, 404 without `-f`, and `-#` match REF.
- Likely location: `Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.cs` ~line 1478: `ThrowIfFailing(fail, HttpFailMode.FailWithBody, ...)` after the body is read goes to the `OutcomeOfFailure` path, which skips the final progress update the success path does.
- Acceptance check: `curl --fail-with-body -o b.txt http://127.0.0.1:18100/404 2>&1 | tr '\r' '\n' | grep -c '^100     10 100     10'` prints 1 or more.

### STD-016: `%{url}` omits `--url-query` additions when the combined URL is then rejected
- Severity: Low
- Confidence: Confirmed
- Protocol/area: CLI / `-w %{url}` with `--url-query`
- Repro: `curl -s -w '%{url}|%{url_effective}|%{exitcode}\n' --url-query "+x=a b" http://127.0.0.1:18100/x` (no server needed).
- Expected (REF 8.22.0): `http://127.0.0.1:18100/x?x=a b|http://127.0.0.1:18100/x?x=a b|3`
- Actual (PORT): `http://127.0.0.1:18100/x|http://127.0.0.1:18100/x?x=a b|3`. With a valid query both agree.
- Likely location: `Curl.Output.UnitLibrary/TransferWriteOutVariables.cs` line 154 (`["url"] = variables.url`) receives the pre-`--url-query` URL on the URL-rejected path.
- Acceptance check: the command prints `http://127.0.0.1:18100/x?x=a b|http://127.0.0.1:18100/x?x=a b|3`.

### STD-017: `--anyauth` sends Digest `nc=00000002` on the first answer; REF sends `nc=00000001`
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTP / `--anyauth` with a Digest challenge
- Repro:
  ```python
  import http.server
  class H(http.server.BaseHTTPRequestHandler):
      protocol_version = "HTTP/1.1"
      def do_GET(self):
          a = self.headers.get("Authorization")
          b = (("got " + a) if a else "need").encode() + b"\n"
          self.send_response(200 if a else 401)
          if not a: self.send_header("WWW-Authenticate", 'Digest realm="r", nonce="n", qop="auth"')
          self.send_header("Content-Length", str(len(b))); self.end_headers(); self.wfile.write(b)
  http.server.ThreadingHTTPServer(("127.0.0.1", 18200), H).serve_forever()
  ```
  `curl -s --anyauth -u user:pass http://127.0.0.1:18200/multi`
- Expected (REF 8.22.0; WSL curl 8.18 agrees): output contains `nc=00000001`.
- Actual (PORT): `nc=00000002` (the response hash is consistent with nc=2), for every URL of a multi-URL `--anyauth` run. `--digest` alone correctly sends `nc=00000001`.
- Likely location: `Curl.Authentication.UnitLibrary/DigestAuthenticator.cs` line 124 (`AllowedSchemes: HttpAuthSchemes.Any ... ? AnyAuthNonceCount : FirstNonceCount`), `AnyAuthNonceCount = 2` at line 52 (BL-3897). `Curl.Original.Protocol.Http.UnitTests/AnyAuthDigestNonceCountTests.cs` locks in the wrong value and must change too.
- Acceptance check: the command's output contains `nc=00000001`.

### STD-018: `-T` appends a non-ASCII file name to the URL as UTF-8; REF (and the rest of the port) use the ANSI code page
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTP / `-T` upload URL building (Windows)
- Repro: create a file named `ünï.txt`; `curl -s -T ünï.txt -w "%{url_effective}\n" http://127.0.0.1:18200/up/` against a server that logs the request line (system code page 1252).
- Expected (REF 8.22.0): `PUT /up/%FCn%EF.txt HTTP/1.1`; url_effective ends `/up/%FCn%EF.txt`.
- Actual (PORT): `PUT /up/%C3%BCn%C3%AF.txt HTTP/1.1`. Inconsistent within the port: `-F f=@ünï.txt`, `-d ü` and URL path `/ü` all use ANSI bytes like REF.
- Likely location: `Curl.Cli.UnitLibrary/UploadUrl.cs` line 76: `Uri.EscapeDataString(BaseName(uploadFile))` always encodes UTF-8; percent-encode the bytes in the encoding the CLI uses for other arguments.
- Acceptance check: the request line is `PUT /up/%FCn%EF.txt HTTP/1.1` and the command prints `http://127.0.0.1:18200/up/%FCn%EF.txt`.

### STD-019: A domain-less `Set-Cookie:` line in a `-b` cookie file is sent to every host; REF sends it only to IP-address hosts
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTP / `-b` cookie file (header-style lines)
- Repro: Cookie-echo server:
  ```python
  import http.server
  class H(http.server.BaseHTTPRequestHandler):
      protocol_version = "HTTP/1.1"
      def do_GET(self):
          b = ((self.headers.get("Cookie") or "none") + "\n").encode()
          self.send_response(200); self.send_header("Content-Length", str(len(b))); self.end_headers(); self.wfile.write(b)
  http.server.ThreadingHTTPServer(("127.0.0.1", 18200), H).serve_forever()
  ```
  `printf 'Set-Cookie: hdrstyle=v11; path=/\n' > in3.txt`
  `curl -s -b in3.txt http://localhost:18200/show`
  `curl -s -b in3.txt --resolve www.example.test:18200:127.0.0.1 http://www.example.test:18200/show`
  `curl -s -b in3.txt http://127.0.0.1:18200/show`
- Expected (REF 8.22.0): `none`, `none`, `hdrstyle=v11` (a domain-less cookie shares the IP-address bucket). Same for lower-case `set-cookie:` and files mixing Netscape lines.
- Actual (PORT): `hdrstyle=v11` for all three; also appended to Cookie headers built from Netscape-line cookies.
- Likely location: `Curl.Cookies.UnitLibrary/Cookie.cs` (doc says a null Domain "is sent to every host") and matching in `CookieStore.cs`; a null-domain cookie should match only IP-literal request hosts.
- Acceptance check: the localhost command prints `none`; the 127.0.0.1 command prints `hdrstyle=v11`.

### STD-020: `-r` and `-C` are ignored for `file://` directory listings
- Severity: Low
- Confidence: Confirmed
- Protocol/area: FILE / directory URL
- Repro: `mkdir d2 && touch d2/alpha d2/beta; U=file:///$(cygpath -m $PWD)/d2/`; run `curl -sS -r 0-2 $U`, `curl -sS -C 3 $U`, `curl -sS -r 3-7 $U`, `curl -sS -r -3 $U`.
- Expected (REF 8.22.0): `-r 0-2` prints `alp`, exit 0; `-C 3` and `-r 3-7` print `curl: (36) failed to resume file:// transfer`, exit 36; `-r -3` prints `curl: (36) Could not resume download`, exit 36.
- Actual (PORT): all four print the full listing `alpha\nbeta\n`, exit 0.
- Likely location: `Curl.Original.Protocol.File.UnitLibrary/FileProtocolHandler.cs`, `DownloadAsync` / `ListDirectoryAsync` / `WriteEntryNamesAsync`: the listing bypasses the `TryResolveWindow` range check used for files; treat the directory size as 0 for resume checks.
- Acceptance check: the four commands produce exactly REF's outputs and exit codes above.

### STD-021: Corrupt deflate data in gzip/deflate responses gives a generic message instead of zlib's text
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTP / `--compressed` error text
- Repro:
  ```python
  import http.server, gzip
  g = gzip.compress(b"hello" * 100)
  BODIES = {"/a": (g[:10] + b"garbagegarbage", "gzip"), "/b": (b"\x1f\x8b\x08\x00garbagegarbage", "gzip"),
            "/c": (b"\x78\x9c\xff\xff\xffgarbage", "deflate")}
  class H(http.server.BaseHTTPRequestHandler):
      protocol_version = "HTTP/1.1"
      def do_GET(self):
          b, enc = BODIES[self.path]
          self.send_response(200); self.send_header("Content-Encoding", enc)
          self.send_header("Content-Length", str(len(b))); self.end_headers(); self.wfile.write(b)
  http.server.ThreadingHTTPServer(("127.0.0.1", 18200), H).serve_forever()
  ```
  `curl -sS --compressed http://127.0.0.1:18200/a` (then `/b`, `/c`)
- Expected (REF 8.22.0, exit 61): `/a` `curl: (61) Error while processing content unencoding: invalid block type`; `/b` `... invalid code lengths set`; `/c` `... invalid stored block lengths`.
- Actual (PORT): exit 61 but all three print `curl: (61) Unrecognized or bad HTTP Content or Transfer-Encoding`. (The port already matches `incorrect header check` and `incorrect data check`.)
- Likely location: `Curl.Original.Protocol.Http.UnitLibrary/HttpContentDecoder.cs` / `HttpContentCodingDecoder.cs` fall back to `HttpTransferMessages.BadContentEncoding`; add zlib's in-block error texts.
- Acceptance check: `/a` prints `curl: (61) Error while processing content unencoding: invalid block type` (and `/b`, `/c` their REF texts).

### STD-022: `-v` upload output shows one data line per upload, before `100 Continue`
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTP / `-v` output for uploads
- Repro: server that sends `HTTP/1.1 100 Continue` then reads the body and replies 200. `python -c "open('big.bin','wb').write(b'B'*2000000)"`; `curl -v -T big.bin -o NUL http://127.0.0.1:18200/a`; also `echo hello | curl -v -T - -o NUL http://127.0.0.1:18200/a`.
- Expected (REF 8.22.0, ignoring debug-only lines): `< HTTP/1.1 100 Continue`, `< `, then one `} [65536 bytes data]` line per send (31 lines for 2 MB; also 31 with `-H "Expect:"`; stdin: `} [10 bytes data]` then `} [5 bytes data]`), then `* upload completely sent off: N bytes`, then `< HTTP/1.1 200 OK`.
- Actual (PORT): a single `} [...]` line and `* upload completely sent off` appear before `< HTTP/1.1 100 Continue`. The bytes on the wire are correct (no body before 100).
- Likely location: `Curl.Original.Protocol.Http.UnitLibrary/HttpRequestBodyWriter.cs` / `HttpExchangeLog.cs` (one data line per body rather than per write) and its ordering against response-line logging in `HttpContinueWaitConnection`.
- Acceptance check: `curl -v -T big.bin -o NUL http://127.0.0.1:18200/a 2>&1 | findstr /b "}"` prints 31 lines, and `< HTTP/1.1 100 Continue` precedes the first.

### STD-023: SMTP `%{size_download}` is 0 for VRFY / EXPN / HELP / `-X` replies
- Severity: Low
- Confidence: Confirmed
- Protocol/area: SMTP / `-w %{size_download}` on command (non-upload) transfers
- Repro: SMTP mock on 18500 that answers EHLO, then `VRFY fred` with `250 Fred <fred@example.com>`, then QUIT. `curl -sS smtp://127.0.0.1:18500/ --mail-rcpt fred -w "%{size_download}\n"`
- Expected (REF 8.22.0): `250 Fred <fred@example.com>\r\n29\n`. HELP (`214-help line1\r\n214 end\r\n`) gives 25; `-X EXPN` gives 54.
- Actual (PORT): `250 Fred <fred@example.com>\r\n0\n`. POP3, IMAP, DICT and Gopher report correct counts.
- Likely location: `Curl.Original.Protocol.Smtp.UnitLibrary/SmtpCommandTransfer.cs`: `SendCommandsAsync` and `SendRecipientCommandsAsync` return `TransferResult.Success(0)` instead of the bytes written (contradicting the class remarks "Every result carries the bytes written").
- Acceptance check: the command prints `250 Fred <fred@example.com>\r\n29\n`; the HELP case ends with `25`.

### STD-024: RTSP `-w` counts the discarded reply body in `%{size_download}` and leaves `%{content_type}` empty
- Severity: Low
- Confidence: Confirmed
- Protocol/area: RTSP / `-w`
- Repro: RTSP mock on 18500 replying to OPTIONS with `RTSP/1.0 200 OK`, matching `CSeq`, `Content-Length: 10`, `Content-Type: text/plain`, body `0123456789`. `curl -sS rtsp://127.0.0.1:18500/media -w "%{response_code} %{size_download} [%{content_type}]\n"`
- Expected (REF 8.22.0): `200 0 [text/plain]`
- Actual (PORT): `200 10 []`. The body is correctly not written to stdout, but it is counted, and the content type is missing.
- Likely location: `Curl.Original.Protocol.Rtsp.UnitLibrary/RtspProtocolHandler.cs`, `ReadReplyAsync`: `report with { DownloadSize = bodyRead }` counts the body even when the plan discards it; the reply's `Content-Type` is never put into the `TransferReport`.
- Acceptance check: the command prints exactly `200 0 [text/plain]`.

### STD-025: IMAP `-I` on a message download skips the LOGOUT that REF sends
- Severity: Low
- Confidence: Confirmed
- Protocol/area: IMAP / `-I` on a `;UID=` fetch
- Repro: IMAP mock on 18500 (CAPABILITY, LOGIN, SELECT INBOX, UID FETCH) that sends the whole FETCH response (literal plus tagged OK) in one write and logs client lines. `curl -sS "imap://127.0.0.1:18500/INBOX/;UID=1" -u u:p -I`
- Expected (REF 8.22.0): exit 8, `curl: (8) Weird server reply`; server receives `A001 CAPABILITY`, `A002 LOGIN u p`, `A003 SELECT INBOX`, `A004 UID FETCH 1 BODY[]`, `A005 LOGOUT`.
- Actual (PORT): same exit code and stderr, but the connection closes after `A004 UID FETCH 1 BODY[]` with no `A005 LOGOUT`.
- Likely location: `Curl.Original.Protocol.Imap.UnitLibrary/ImapSession.cs`, `DownloadAsync`: the condition `failure.ExitCode == WeirdServerReply && !channel.HasUnreadBytes` skips `LogoutIfBodyRefusedAsync` when the response is already fully buffered; REF still sends LOGOUT.
- Acceptance check: same exit 8 and stderr, and the server log ends with `A005 LOGOUT`.

### STD-026: wss and mqtts print a generic error when the TLS peer closes without close_notify
- Severity: Low
- Confidence: Confirmed
- Protocol/area: WSS, MQTTS / error text
- Repro: Python `ssl` server (self-signed) that completes the WebSocket handshake (or sends MQTT CONNACK/SUBACK/PUBLISH) and then calls `sock.close()` without `unwrap()`.
  `curl -sS -k --ssl-no-revoke wss://127.0.0.1:18500/chat`
  `curl -sS -k --ssl-no-revoke mqtts://127.0.0.1:18500/a/b`
- Expected (REF 8.22.0): exit 56, `curl: (56) schannel: server closed abruptly (missing close_notify)`
- Actual (PORT): exit 56, `curl: (56) Failure when receiving data from the peer`. Gophers and HTTPS already print the schannel text.
- Likely location: `Curl.Original.Protocol.Ws.UnitLibrary/WsIoFailures.cs` and `Curl.Original.Protocol.Mqtt.UnitLibrary/MqttTransferMessages.cs`: neither maps `MissingCloseNotifyException` to `TlsFailureMessages` as `GopherProtocolHandler` does.
- Acceptance check: both commands print `curl: (56) schannel: server closed abruptly (missing close_notify)` and exit 56.

---

# Part B — .NET extension protocols and options (judged against the port's own docs/specs, never against C curl)

## What matched (no task needed)

- **Composition:** with `CURL_EXTENSIONS=0` all 18 extension schemes tried give `curl: (1) Protocol "<s>" not supported` and all 71 extension options give the unknown-option message (exit 2), byte-identical to REF, including inside `-K` files. `curl --version` Protocols line is byte-identical to REF with and without extensions. No extension option name collides with a curl 8.22.0 option. Default runs send identical request bytes to REF and write no extra files (no default telemetry/cache/HAR).
- **Messaging protocols:** redis, nats, stomp, mqtt5 (+TLS, +WS), kafka (valid CRC-32C batches), amqp 0-9-1, amqp1, xmpp (PLAIN/ANONYMOUS/SCRAM-SHA-256, STARTTLS when offered), socketio, signalr — documented commands, wire format, output formats, exit codes 7/22/28/67/8, `-s/-o/-w/-m`.
- **Cloud/RPC protocols:** s3 (SigV4 verified against AWS's published example for all 14 signed requests; multipart; listing), gs (HMAC verified), az/abfs/abfss (blocks, Data Lake), oci (token flow, cross-origin redirect drops Authorization, digest checks, push), grpc/grpcs (proto and JSON mapping, metadata, status mapping), coap (blockwise, `-i`), dns (dig-style output, TC→TCP retry, JSON for MX/NXDOMAIN), mcp+stdio and mcp/mcps (session, SSE, pagination), plugin helpers (discovery, exchange, `-m` kill, shadowing rules), `-L` into extension schemes refused.
- **Extension options:** `--har`, `--checksum`, `--cache-dir`, `--segments` (file content), `--sse`, `--graphql*`, `--jsonrpc`, `--content-digest`, `--structured-fields`, `--client-hints`, `--otel-endpoint`, `--ratelimit-pace`, `--oauth2-client-credentials`, `--dpop`, `--record/--replay`, `--resumable-upload`, `--http-file/--http-env`, `--openapi*`, `--npipe`, `--csharp/--powershell` (simple requests) work end to end; all others parse and match their help text.

## Findings

### EXT-001: A `.cmd`/`.bat` plugin helper allows command injection through the URL
- Severity: Critical
- Confidence: Confirmed (independently re-reproduced)
- Protocol/area: Plugin protocol (`curl-proto-<scheme>` helpers), Windows
- Repro: put `curl-proto-demo.cmd` in a directory first on PATH:
  ```
  @echo off
  set /p a=
  echo get
  echo.
  set /p b=
  echo ok
  echo body
  ```
  In an empty working directory run:
  `curl.exe -sS 'demo://host/a&echo.>pwn1.txt'`
  `curl.exe -sS 'demo://host/a"&echo.>pwn2.txt&"'`
  `curl.exe -sS 'demo://host/%PATH%'`
- Expected (`Documentation/Conformance/Extended/Plugin.md` Invocation-1: "The program runs with the URL as typed as its one argument"; Discovery-3 explicitly supports `.BAT;.CMD` via PATHEXT): the helper receives exactly one argument equal to the URL; no other command runs.
- Actual (PORT): `pwn1.txt` and `pwn2.txt` are created — cmd.exe runs `echo.>…` as a separate command. Case 1 exits 0 and the helper's argv is only `demo://host/a`; case 2 runs the injected command then reports `curl: (56) … exited with status 1`; case 3 passes the *expanded* PATH to the helper split into ~60 arguments. This is the "BatBadBut" class (CVE-2024-24576): anyone who can supply a URL can run arbitrary commands on a machine with a batch-file helper installed.
- Likely location: `Curl.Extended.Protocol.Plugin.UnitLibrary/SystemHelperProcessStarter.cs`, `Start()`: `new ProcessStartInfo(program)` + `ArgumentList.Add(url)`; .NET launches `.cmd`/`.bat` through `cmd.exe /c` without escaping cmd metacharacters (`& | < > ^ " %`). Options: refuse `.cmd`/`.bat` helpers, or launch them via an explicit `cmd.exe /d /s /c` with a fully cmd-escaped argument (and `%` neutralised), or refuse URLs containing cmd metacharacters for batch helpers. Update Plugin.md Discovery-3 accordingly.
- Acceptance check: none of the three commands creates a `pwn*.txt` file; the helper either logs exactly one argument byte-equal to the URL (with `%PATH%` literal) or the transfer is refused with a clear error and non-zero exit. Add a regression test.

### EXT-002: XMPP ignores `--ssl-reqd` and sends the PLAIN password in cleartext
- Severity: High
- Confidence: Confirmed
- Protocol/area: xmpp / `--ssl-reqd`, STARTTLS
- Repro: XMPP mock on 127.0.0.1:18663 that answers the stream open with `<stream:features>` offering only `<mechanisms><mechanism>PLAIN</mechanism></mechanisms>` and no `<starttls/>`, and logs everything received. `curl -sS --ssl-reqd -u alice:s3cret xmpp://127.0.0.1:18663/`
- Expected (curl's `--ssl-reqd` convention for STARTTLS protocols, which the port follows for smtp/imap/pop3/ftp; RFC 6120 §13.8): `curl: (64) Requested SSL level failed`, exit 64, no `<auth>` sent.
- Actual (PORT): the server receives `<auth mechanism="PLAIN" ...>AGFsaWNlAHMzY3JldA==</auth>` (= `\0alice\0s3cret`); curl exits 56, or 0 if the server answers `<success/>`. A network attacker stripping `<starttls/>` gets the password.
- Likely location: `Curl.Extended.Protocol.Xmpp.UnitLibrary/Client/XmppClientFlow.cs` ~line 43: upgrades only "when offered"; add a TLS-required branch honouring `--ssl-reqd`.
- Acceptance check: the command prints `curl: (64) ...`, exits 64, and the server log contains no `<auth`.

### EXT-003: `mcp://` / `mcps://` cannot send credentials; `-H`, `--oauth2-bearer`, `-u`, `-A` are ignored and a 401 exits 8
- Severity: High
- Confidence: Confirmed
- Protocol/area: MCP client over Streamable HTTP
- Repro: an MCP Streamable-HTTP mock on 18710 whose `/secure` endpoint answers 401 with `WWW-Authenticate: Bearer resource_metadata=…` unless `Authorization: Bearer tok1` is present, and otherwise serves `initialize`, `tools/list` (tools `a` "tool A", `b` "tool B"); it logs each request's Authorization header.
  `curl.exe -sS --oauth2-bearer tok1 mcp://127.0.0.1:18710/secure`
  `curl.exe -sS -H 'Authorization: Bearer tok1' mcp://127.0.0.1:18710/secure`
  `curl.exe -sS -u user:pw mcp://127.0.0.1:18710/mcp`; and with `-H 'X-Api-Key: k1' -A agent`
- Expected (MCP 2025-06-18 "Authorization": every HTTP request carries `Authorization: Bearer <token>`; consistent with the port's grpc sending `-H` as metadata and az/gs honouring `--oauth2-bearer`): credentials and custom headers are sent; a persistent 401 is reported as an authentication failure (67), not a protocol error.
- Actual (PORT): none of 15 logged requests carries Authorization, the custom header, or the custom User-Agent; the run fails `curl: (8) The server answered with status 401.`, exit 8. `Documentation/Conformance/Extended/McpClient.md` has no Authorization rows.
- Likely location: `Curl.Extended.Protocol.McpClient.UnitLibrary/StreamableHttp/McpStreamableHttpTransport.cs` ~line 187 (request head built from fixed headers only).
- Acceptance check: the `--oauth2-bearer` command prints `a<TAB>tool A` and `b<TAB>tool B`, exit 0, and every logged request shows `Bearer tok1`; same with `-H`; `-A agent` appears as User-Agent; without a token the exit code is 67 (not 8). Add Authorization rows to McpClient.md.

### EXT-004: Storage schemes ignore `-X` and `-I`; `-X DELETE` and `-I` silently GET, write the object, and exit 0
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: s3, gs, az/abfs/abfss, oci
- Repro: request-logging HTTP mock on 18701 that returns `hello-object` for `GET /mybucket/obj`.
  `AWS_ENDPOINT_URL=http://127.0.0.1:18701 AWS_ACCESS_KEY_ID=AK AWS_SECRET_ACCESS_KEY=x curl.exe -s -X DELETE s3://mybucket/obj; echo $?`
  Same with `-I`; likewise for `gs://` (via `STORAGE_EMULATOR_HOST`) and `oci://`.
- Expected: the requested method is sent (DELETE / HEAD), or the option is refused with a non-zero exit before any request. A destructive request must never report success without being sent.
- Actual (PORT): the server logs only `GET /mybucket/obj`; stdout is `hello-object`; exit 0. gs, az and oci behave the same.
- Likely location: `Curl.Extended.Protocol.S3.UnitLibrary/Client/S3ProtocolHandler.cs` ~line 55 (operation chosen only from upload presence and a trailing `/`); the Azure, GCS and OCI handlers do the same.
- Acceptance check: `-X DELETE` logs `DELETE /mybucket/obj` (or exits non-zero without sending a GET); `-I` sends HEAD (or exits non-zero) and does not write `hello-object`. Document the supported methods in each conformance file.

### EXT-005: HTTP-based extension schemes show no headers with `-v` and ignore `-i` and `-D`
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: s3, gs, az, oci / `-v`, `-i`, `-D -`
- Repro: with the mock on 18701, `curl.exe -sv s3://mybucket/obj 2>&1 >/dev/null`, then `curl.exe -s -i s3://mybucket/obj` and `-s -D - ...`. Compare `curl.exe -sv http://127.0.0.1:18701/mybucket/obj`.
- Expected (curl conventions the port follows elsewhere; the port's coap honours `-i`): `-v` shows `>` request lines (including Authorization) and `<` response lines; `-i` / `-D` include the status line and headers.
- Actual (PORT): `-v` shows only the "Trying…" / "Established connection…" lines and zero `>`/`<` lines; `-i` and `-D -` print only the body. Signature or token problems cannot be debugged from the command line.
- Likely location: `S3HttpClientConnection.cs`, `AzureStorageHttpClientConnection.cs` and the gs/oci equivalents never write to the verbose or header output.
- Acceptance check: `curl.exe -sv s3://mybucket/obj 2>&1 >/dev/null | grep -c '^> '` ≥ 4 and `grep -c '^< '` ≥ 3; `curl.exe -s -i s3://mybucket/obj | head -1` prints `HTTP/1.1 200 OK`.

### EXT-006: `oci://` sends `--user` credentials in cleartext to an `http://` token realm while the registry is HTTPS
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: OCI registry token authentication
- Repro: TLS OCI mock on 18704 that, for repository names containing `httprealm`, answers 401 with `WWW-Authenticate: Bearer realm="http://127.0.0.1:18701/token",service="reg",scope="repository:httprealm:pull"`; a plain HTTP logger on 18701. `curl.exe -sS -k -u user:pass oci://127.0.0.1:18704/httprealm:1.0`
- Expected: no credentials sent to a non-HTTPS realm when the registry is HTTPS (the same downgrade curl guards against for redirects, CVE-2022-27774): refuse with a clear error, or request the token without Authorization.
- Actual (PORT): the plain-HTTP logger receives `GET /token?service=reg&scope=repository%3Ahttprealm%3Apull` with `Authorization: Basic dXNlcjpwYXNz` (`user:pass`).
- Likely location: `Curl.Extended.Protocol.OciRegistry.UnitLibrary/Auth/OciTokenRequestBuilder.cs` accepts any absolute http/https realm.
- Acceptance check: no Authorization header reaches 18701 and the command exits non-zero naming the non-HTTPS realm; an `https://` realm still works.

### EXT-007: Connection reset gives exit 2 (raw .NET text) instead of 56 for NATS, Socket.IO and SignalR
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: nats, socketio, signalr / error mapping
- Repro: NATS mock on 18604 that sends `INFO {...}\r\n`, reads the client's CONNECT/SUB, sends `MSG greet 1 2\r\nok\r\n`, then closes with `SO_LINGER` 0 (RST). `curl -sS nats://127.0.0.1:18604/greet`. For socketio/signalr: put a TCP proxy that RSTs the client after 1.5 s in front of a working server.
- Expected (the port's other broker schemes, and its own `ws://`, which print `curl: (56) Recv failure: Connection was reset`): exit 56.
- Actual (PORT): `curl: (2) Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..` (raw .NET message, doubled period), exit 2. stomp, mqtt5, amqp1, redis, kafka, amqp and xmpp give 56 in the same setup.
- Likely location: `NatsProtocolHandler.cs` catches only `NatsException`; `SocketIoProtocolHandler.cs` only `SocketIoException`; `SignalRProtocolHandler.cs` only transport/wire-format exceptions — `IOException` escapes and maps to 2. Reuse the `catch (IOException)` → 56/55 pattern from `RedisClientFlow.cs`.
- Acceptance check: the nats repro prints `ok` then `curl: (56) ...` and exits 56; the socketio and signalr reset repros also exit 56.

### EXT-008: `-T file` is silently ignored, so the transfer performs the opposite operation
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: stomp, nats, redis, mqtt5, kafka, amqp, xmpp / `-T`
- Repro: NATS capture mock on 18602 (sends INFO, prints everything received); `up.txt` contains `filebody`. `curl -sS -m 3 -T up.txt nats://127.0.0.1:18602/foo`
- Expected (curl's `-T` means upload; the port's own amqp1 accepts "-d or -T"): the server receives `PUB foo 8` and `filebody`; if `-T` is unsupported for a scheme, an immediate usage error (exit 2) before connecting.
- Actual (PORT): the server receives `SUB foo 1` and curl waits until `-m`. Likewise stomp subscribes, mqtt5 subscribes, kafka fetches, amqp does `basic.get` (consuming a message the user meant to send), redis sends `SET kk` with no value, xmpp sends a disco query.
- Likely location: those handlers read only `context.PostData`; only `Curl.Extended.Protocol.Amqp1.UnitLibrary` also reads `context.Upload`.
- Acceptance check: the capture mock logs `PUB foo 8` and `filebody` (or curl exits 2 at once without SUB). Repeat for stomp, redis, mqtt5, kafka, amqp, xmpp.

### EXT-009: socketio and signalr drop `-H`, `-A`, `-b`, `-u`, `--oauth2-bearer` and send no User-Agent
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: socketio, signalr / handshake headers
- Repro: HTTP capture server on 18671 that prints each request.
  `curl -H "Authorization: Bearer abc" -A agentX -b c=1 -d '["e"]' socketio://127.0.0.1:18671/`
  `curl -H "Authorization: Bearer abc" -A agentX --oauth2-bearer TT -d '{"target":"A"}' signalr://127.0.0.1:18671/hub`
  Control: `curl -H "Authorization: Bearer abc" -A agentX ws://127.0.0.1:18671/x`
- Expected (the port's own `ws://` sends them; ADR-1038 notes the .NET SignalR client uses `Authorization: Bearer`): `User-Agent: agentX`, the Authorization header and the Cookie are sent.
- Actual (PORT): socketio's GET has only Host, Upgrade, Connection, Sec-WebSocket-Key, Sec-WebSocket-Version; signalr's negotiate POST has only Host and `Content-Length: 0`. Only a URL query (`?access_token=`) can authenticate; header- or cookie-protected hubs/namespaces are unreachable.
- Likely location: `Curl.Extended.Protocol.SignalR.UnitLibrary/Transport/HttpRequestWriter.cs`, `SignalRNegotiator.cs`; `Curl.Extended.Protocol.SocketIo.UnitLibrary/SocketIoUpgrade.cs`.
- Acceptance check: both captured requests contain `User-Agent: agentX` and `Authorization: Bearer abc` (signalr with `--oauth2-bearer TT` → `Bearer TT` if that is the documented precedence); socketio's also contains `Cookie: c=1`.

### EXT-010: `%{structured_field.<name>}` silently ends the whole `-w` output
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP / `--structured-fields`
- Repro: server route `/sf` returning headers `Cache-Status: ...`, `Priority: u=1, i`, `Content-Digest: ...`. `curl -sS --structured-fields http://127.0.0.1:18800/sf -o NUL -w "A[%{structured_field.priority}]B\n"` (same with `cache-status`, `Priority`).
- Expected (help text "-w %{structured_fields} and %{structured_field.<name>}"; ADR-1152): `A[Dictionary of 2: u=Integer 1; i=Boolean true]B`
- Actual (PORT): stdout is exactly `A[`; the rest of the `-w` text is dropped; exit 0, no error. The plural `%{structured_fields}` works.
- Likely location: `Curl.Output.UnitLibrary/TransferWriteOutVariables.cs` ~line 344 (ExtensionWriteOutValues lookup) and the `-w` parser's handling of a dotted variable name; values are set in `Curl.Extension.StructuredFields.UnitLibrary/StructuredFieldsTransferHook.cs`.
- Acceptance check: the command prints `A[Dictionary of 2: u=Integer 1; i=Boolean true]B`.

### EXT-011: `--segments` reports one segment's size in `%{size_download}`
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP / `--segments`
- Repro: server route `/big` serving 100000 bytes and honouring Range. `curl -sS --segments 4 http://127.0.0.1:18800/big -o w.bin -w "%{size_download} %{http_code}\n"`
- Expected (ADR-1087: "the transfer's response code is 206 and its size the complete length"): `100000 206`
- Actual (PORT): `25000 206`; with `--segments 3` it prints `33334`. The joined file is correct.
- Likely location: `Curl.Extension.SegmentedDownload.UnitLibrary/SegmentedDownloadTransferHook.cs`, `JoinAsync`: sets `BytesTransferred` but the report's size_download keeps the segment value.
- Acceptance check: `curl -s --segments 4 http://127.0.0.1:18800/big -o NUL -w "%{size_download}"` prints `100000`.

### EXT-012: `--csharp` / `--powershell` with `-L` generate the redirected request twice
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP / code generation
- Repro: `/redir` returns 302 to `/plain` (body `hello`). `curl -sS --csharp l.cs --powershell l.ps1 -L http://127.0.0.1:18800/redir`, then `dotnet run l.cs` or `pwsh -File l.ps1`.
- Expected (help "sends this command line's requests"; ADR-1138 sets AllowAutoRedirect under `-L`): the generated program causes exactly `GET /redir` then `GET /plain`; `hello` printed once.
- Actual (PORT): each file contains a redirect-following `/redir` request plus a separate `/plain` request; the server logs `GET /redir`, `GET /plain`, `GET /plain`; `hello` printed twice.
- Likely location: `Curl.Extension.CodeGeneration.UnitLibrary/CodeGenerationTransferHook.cs` records redirect follow-ups as new requests.
- Acceptance check: `l.ps1` contains one `Invoke-RestMethod`/request; running it logs exactly `GET /redir`, `GET /plain`.

### EXT-013: Code generation with text-only `-F` sends an empty multipart body
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP / code generation with `-F`
- Repro: `curl -sS --powershell f.ps1 --csharp f.cs -F n=v http://127.0.0.1:18800/echo -o NUL`, then `pwsh -File f.ps1` against an `/echo` route that returns the request body.
- Expected (ADR-1138 excludes only "-F with a file part" and `-T`): the generated code sends the form part `n=v`.
- Actual (PORT): `f.ps1` has `-ContentType 'multipart/form-data; boundary=…'` but no `-Body`; `f.cs` has `new ByteArrayContent([])`; the server receives `Content-Length: 0`; no warning.
- Likely location: `Curl.Extension.CodeGeneration.UnitLibrary/GeneratedRequest.cs` and `CodeGenerationTransferHook.cs`.
- Acceptance check: running `f.ps1` (and `f.cs`) makes `/echo` show `Content-Disposition: form-data; name="n"` and `v`.

### EXT-014: `--sse` swallows non-event-stream bodies and exits 0
- Severity: Medium
- Confidence: Confirmed
- Protocol/area: HTTP / `--sse`
- Repro: `/status500` returns 500 `text/plain` `err`; `/plain` returns 200 `text/plain` `hello`. `curl -sS --sse http://127.0.0.1:18800/status500` and `curl -sS --sse http://127.0.0.1:18800/plain`.
- Expected (ADR-1067: any other response "ends with curl's own result"; same as gRPC-Web passthrough): `err` and `hello` are printed.
- Actual (PORT): nothing printed, exit 0; `-w "%{http_code} %{size_download}"` shows `200 6` (downloaded and dropped).
- Likely location: `Curl.Extension.ServerSentEvents.UnitLibrary` transfer hook — the event-stream normaliser is applied before checking status and `Content-Type: text/event-stream`.
- Acceptance check: `curl -s --sse http://127.0.0.1:18800/status500` prints `err`; the `/plain` command prints `hello`.

### EXT-015: Port-only `--ai-help`, `--extended-help`, `--log-level`, `--log-file` stay active with `CURL_EXTENSIONS=0`
- Severity: Low
- Confidence: Confirmed
- Protocol/area: composition / option gating (affects plain-curl compatibility)
- Repro: `CURL_EXTENSIONS=0 curl -s --log-file x.log http://127.0.0.1:18800/plain; echo $?` (also `--log-level warning`, `--extended-help`, `--ai-help`); `CURL_EXTENSIONS=0 curl --help` diffed against REF `curl --help`.
- Expected (port docs: "Setting CURL_EXTENSIONS=0 turns every one off" — then it is plain curl, as already happens for all 71 extension options): `curl: option --log-file: is unknown` + try line, exit 2; `--help` byte-identical to REF.
- Actual (PORT): all four options exit 0; `--log-file` creates `x.log`; `--help` gains `Use "--ai-help" for Markdown help written for AI agents (Curl only)` and `--help all` lists `--ai-help`. `--log-level`/`--log-file` are not listed in `--help all` or `--extended-help`.
- Likely location: `Curl.Cli.UnitLibrary/CommandLineOptionTable.cs` lines 80–81 and 326 (registered in the core table, not the extension catalogue); `CommandLineOptions.cs`; `Curl.Console/CurlCommandRunner.cs` help text.
- Acceptance check: with `CURL_EXTENSIONS=0` each option prints REF's two-line unknown-option message and exits 2, no `x.log` is created, and `curl --help` is byte-identical to REF (ignoring REF's debug WARNING line). If any are meant to stay, document the exception in Protocols.md.

### EXT-016: `-w` reports 000 / 0 / empty for response code, HTTP version and content type on HTTP-based extension schemes
- Severity: Low
- Confidence: Confirmed
- Protocol/area: s3, gs, az, oci, grpc / `-w`
- Repro: `curl.exe -s -o out.bin -w '%{http_code} %{response_code} %{http_version} %{content_type} %{size_header}\n' s3://mybucket/obj` against the mock (returns 200, `Content-Type: application/octet-stream`); a grpc unary call with `-w '%{response_code} %{http_version}'`.
- Expected: `200 200 1.1 application/octet-stream <n>` for s3; `200 2` for grpc.
- Actual (PORT): `000 000 0  0` for s3/gs/az/oci; `000 0` for grpc. `%{size_download}` and `%{scheme}` are correct.
- Likely location: the extension handlers never report HTTP status, version or headers into the transfer result read by `-w`.
- Acceptance check: the s3 command prints `200 200 1.1 application/octet-stream` and a non-zero header size; the grpc command prints `200 2`.

### EXT-017: `dns --dns-json` double-escapes TXT (and CAA) strings
- Severity: Low
- Confidence: Confirmed
- Protocol/area: dns / `--dns-json`
- Repro: DNS mock on 18709 whose TXT record for example.com holds the strings `hello` and `world "q" \`. `curl.exe -sS --dns-json "dns://127.0.0.1:18709/example.com?type=TXT"`
- Expected (ADR-1124, "character-strings as an array"): `"txt":["hello","world \"q\" \\"]`
- Actual (PORT): `"world \\\"q\\\" \\\\"`, which a JSON parser decodes to `world \"q\" \\` (zone-file escaping applied, then JSON escaping). Text output is correct.
- Likely location: `Curl.Extended.Protocol.DnsQuery.UnitLibrary/Wire/DnsRecordDataDecoder.cs` lines 55, 83, 90 (`DnsPresentation.CharacterString`) as rendered by `Rendering/DnsJsonRenderer.cs` — keep raw strings for JSON.
- Acceptance check: `… | python -c "import json,sys;print(json.load(sys.stdin)['answer'][0]['data']['txt'][1])"` prints `world "q" \`.

### EXT-018: `--extended-help` for webtransport shows the URL as `https://host[:port]/path`, never `webtransport://`
- Severity: Low
- Confidence: Confirmed
- Protocol/area: webtransport / help text
- Repro: `curl.exe --extended-help | grep ^webtransport`
- Expected: like every other scheme entry (`s3://bucket/key`, `grpc://host:port/…`), the typed URL form `webtransport://host[:port]/path[?wt=…]`.
- Actual (PORT): says "…at https://host[:port]/path (UDP port 443)…" and never mentions `webtransport://`; a user typing `https://` gets a plain HTTP transfer.
- Likely location: `Curl.Extended.Protocol.WebTransport.UnitLibrary/WebTransportExtension.cs` line 12; the `Documentation/Protocols.md` row repeats it.
- Acceptance check: `curl.exe --extended-help | grep ^webtransport | grep -c 'webtransport://host'` prints 1.

### EXT-019: Refused login exits 8 for STOMP and MQTT 5 but 67 for every other scheme
- Severity: Low
- Confidence: Confirmed
- Protocol/area: stomp, mqtt5 / exit codes
- Repro: STOMP mock on 18610 answering CONNECT with `ERROR\nmessage:Bad CONNECT\c login refused\n\n\0`; `curl -u bad:x stomp://127.0.0.1:18610/queue/a`. MQTT 5 mock on 18623 answering CONNECT with bytes `20 03 00 86 00`; `curl -u a:b mqtt5://127.0.0.1:18623/t`.
- Expected (consistency with redis, nats, amqp, amqp1, kafka, xmpp and curl's own login-denied code): exit 67.
- Actual (PORT): `curl: (8) STOMP server sent ERROR: Bad CONNECT: login refused` and `curl: (8) MQTT 5 CONNACK reason code 0x86 BadUserNameOrPassword`. ADR-1059 / ADR-1049 choose 8 deliberately.
- Likely location: STOMP's ERROR-at-CONNECT mapping and MQTT 5's CONNACK reason-code mapping (0x86, 0x87 → 67), plus ADR-1059 and ADR-1049.
- Acceptance check: both repros exit 67 — or, if 8 is kept, the help text and conformance docs state it explicitly.

### EXT-020: NATS help says `-u` can carry "a token alone", but `-u tok` prompts for a password
- Severity: Low
- Confidence: Confirmed
- Protocol/area: nats / `--extended-help` text
- Repro: NATS mock requiring token auth on 18603; in a terminal `curl -u tok "nats://127.0.0.1:18603/greet?count=1"`.
- Expected (help text): the token is sent without a prompt.
- Actual (PORT): prompts `Enter host password for user 'tok':` and blocks. `-u tok:` and `nats://tok@host/...` work (`"auth_token":"tok"`).
- Likely location: description string in `Curl.Extended.Protocol.Nats.UnitLibrary/NatsExtension.cs`.
- Acceptance check: the help shows the `-u token:` form, or `-u tok` connects without prompting.

### EXT-021: SignalR negotiate timeout under `-m` says "Connection timed out"
- Severity: Low
- Confidence: Confirmed
- Protocol/area: signalr / `-m` error text
- Repro: TCP server on 18608 that accepts and never replies. `curl -sS -m 2 -d '{"target":"A"}' signalr://127.0.0.1:18608/hub`
- Expected (what the port prints for http, socketio, nats against the same server): `curl: (28) Operation timed out after 2000 milliseconds with 0 bytes received`
- Actual (PORT): `curl: (28) Connection timed out after 2010 milliseconds` (exit code correct).
- Likely location: `Curl.Extended.Protocol.SignalR.UnitLibrary/SignalRProtocolHandler.cs` — the negotiate step is timed as part of connecting.
- Acceptance check: the command prints the "Operation timed out after … with 0 bytes received" text.

### EXT-022: Empty path for `--cache-dir` / `--har` / `--record` / `--csharp` leaks a raw .NET exception
- Severity: Low
- Confidence: Confirmed
- Protocol/area: extension option validation
- Repro: `curl -sS --cache-dir "" http://127.0.0.1:18800/fresh`; same with `--har ""`, `--record ""`, `--csharp ""`.
- Expected (the port's convention, e.g. `--segments expects a whole number from 1 to 64`): exit 2 with a message naming the option before any request (or empty means "off").
- Actual (PORT): the transfer runs and the body prints, then `curl: (2) The value cannot be an empty string. (Parameter 'path')`; with `--csharp ""` nothing is transferred.
- Likely location: `Curl.Extension.HttpCache.UnitLibrary/CacheDirectory.cs`, the HAR writer, `Curl.Extension.RecordReplay.UnitLibrary/ExchangeDirectory.cs`, `Curl.Extension.CodeGeneration.UnitLibrary/CodeFile.cs` (ArgumentException escapes).
- Acceptance check: no .NET exception text; the option is refused before any request with a message naming it (or the run proceeds as if the option were absent).

### EXT-023: Extension warnings never reach stderr, even with `-v`
- Severity: Low
- Confidence: Confirmed
- Protocol/area: `--otel-endpoint`, `--csharp` / `--powershell` diagnostics
- Repro: `curl --csharp Z:/nonexistent_dir_q/x.cs http://127.0.0.1:18800/plain`; `curl -v --otel-endpoint http://127.0.0.1:18899/x http://127.0.0.1:18800/plain` (nothing on 18899); `curl -s --otel-endpoint notaurl http://127.0.0.1:18800/plain`.
- Expected (ADR-1138: warns "as --libcurl only warns" — curl prints `Warning: Failed to open … to write libcurl code`; ADR-1134: a failed export "is logged as a warning"): a visible `Warning:` line.
- Actual (PORT): nothing on stderr even with `-v` or `--trace-config all`; only visible with port-only `--log-level warning`; `notaurl` accepted silently.
- Likely location: `CodeGenerationTransferHook.cs:39` and `OpenTelemetryTransferHook.cs:39` write only to `DiagnosticLog`, which `Curl.Console/CurlCommandRunner.cs` `OpenDiagnosticLogAsync` enables only for `--log-level`.
- Acceptance check: both failures print a `Warning:` line on stderr (suppressed by `-s`); `--otel-endpoint notaurl` is rejected or warned about.

### EXT-024: `--replay` reports `%{size_download}` and `%{size_header}` as 0
- Severity: Low
- Confidence: Confirmed
- Protocol/area: HTTP / `--record`, `--replay`
- Repro: `curl -s --record rec2 "http://127.0.0.1:18800/rec?a=1" -o NUL -w "%{http_code} %{size_download}\n"` (prints `200 18`), then the same URL with `--replay rec2 -w "%{http_code} %{size_download} %{size_header}\n"`.
- Expected (ADR-1135 point 5; the record stores head and body lengths): `200 18 <head length>`
- Actual (PORT): `200 0 0` (twice). The body bytes written are correct.
- Likely location: `Curl.Extension.RecordReplay.UnitLibrary/RecordReplayTransferHook.cs`.
- Acceptance check: the replay prints the same sizes as the live run.

### EXT-025: `--dns-over-quic` with an unreachable resolver gives exit 7 instead of 6
- Severity: Low
- Confidence: Confirmed
- Protocol/area: encrypted DNS / `--dns-over-quic`
- Repro: `curl -sS -m 10 --dns-over-quic 127.0.0.1:18899 http://localhost:18800/plain` (nothing listening on 18899)
- Expected (same as the port's `--dns-over-tls` and DoH): `curl: (6) Could not resolve host: localhost`
- Actual (PORT): `curl: (7) Failed to connect to 127.0.0.1:18899 after 2 ms: Could not connect to server` — reads like a failure to reach the web server.
- Likely location: the DoQ resolver in `Curl.Extension.EncryptedDns.UnitLibrary`.
- Acceptance check: the command exits 6 with `Could not resolve host: localhost`.

### EXT-026: `--content-digest` one-line help says "with uploads", but `-T` gets no digest
- Severity: Low
- Confidence: Confirmed
- Protocol/area: `--content-digest` help text
- Repro: `curl -sS --content-digest -T somefile http://127.0.0.1:18800/upload` against a header-logging server.
- Expected (`--extended-help`: "Sends SHA-256 Content-Digest and Repr-Digest fields with uploads"): the PUT carries `Content-Digest` / `Repr-Digest`.
- Actual (PORT): only the `Want-*` headers are sent. ADR-1094 and the per-option help say `-d` data only, so the `--extended-help` one-liner is the inaccurate part.
- Likely location: the content-digest entry in `ExtensionDescriptionCatalogue`.
- Acceptance check: the `--extended-help` line says `-d` data, or `-T` sends `Content-Digest`.

### EXT-027: Boolean extension flags have no `--no-` form
- Severity: Low
- Confidence: Confirmed
- Protocol/area: extension options / CLI
- Repro: `curl --no-sse http://127.0.0.1:18800/plain`; also `--no-client-hints`, `--no-content-digest`, `--no-structured-fields`, `--no-ratelimit-pace`, `--no-resumable-upload`, `--no-graphql-introspect`, `--no-quic-migrate`.
- Expected (consistent with curl's boolean options, so a flag set in `.curlrc`/`-K` can be switched off per run): accepted, flag off.
- Actual (PORT): `curl: option --no-sse: is unknown`, exit 2.
- Likely location: extension flag registration in `ExtensionOptionCatalogue` and the CLI lookup.
- Acceptance check: with `sse` in a config file `cfg`, `curl -K cfg --no-sse http://127.0.0.1:18800/plain` prints `hello`.

### EXT-028: `--npipe` to a missing pipe says "The operation has timed out"
- Severity: Low
- Confidence: Confirmed
- Protocol/area: `--npipe` error text
- Repro (PowerShell): `curl -sS --npipe '\\.\pipe\nonexistent_extopt' http://localhost/x`
- Expected: exit 7 with a message saying the pipe does not exist / could not be found.
- Actual (PORT): `curl: (7) Failed to connect to the named pipe \\.\pipe\nonexistent_extopt: The operation has timed out.` after ~100 ms.
- Likely location: the connector in `Curl.Extension.NamedPipe.UnitLibrary` (NamedPipeClientStream connect timeout).
- Acceptance check: the message for a missing pipe does not say "timed out" and names the pipe as not found.

---

# Notes (no task required)

## Places where REF 8.22.0 itself misbehaves and the port differs (do NOT "fix" toward REF without a deliberate decision)
- IMAP `-X "FETCH 1:* (FLAGS)"` / `-X "UID FETCH 1:* ..."`: REF writes nothing to stdout (regression in `imap_state_listsearch_resp`); curl 8.18 and the port print the `* n FETCH` lines.
- MQTT with CONNACK/SUBACK/PUBLISH arriving one byte at a time: REF stops with "State not handled yet" (exit 0, no output); the port decodes correctly.
- RTSP `-H "Transport: ..."`: REF emits a malformed header line (`Transport: RTP/AVPUser-Agent: ...`); the port sends well-formed headers.
- `imap://host/;UID=1` (no mailbox): REF runs LIST then fails `(56) response reading failed`; the port exits 0.

## Documented deliberate deviations (not reported)
- `-V` / `%{curl_version}` omit the dependency list (`zlib/…`, `libssh2/…`, `WinLDAP`) — documented in `CurlVersionText.cs`. Scripts that parse library versions from `curl -V` will see a difference.
- `--http2` / `--http2-prior-knowledge` accepted by the port, refused by REF (no nghttp2) — ADR-0141 / ADR-0808 superset. `ws://… --http2` likewise.
- `--httpsig-*` options are real curl 8.22.0 options (ADR-0485). Extension behaviours documented as intended: GraphQL/JSON-RPC errors exit 0; gRPC-Web passes non-gRPC replies through; `--checksum` leaves the body written on mismatch.

## Claims checked and dropped
- "Port ends stderr lines with CRLF where REF uses LF": not reproduced — both binaries write identical CRLF for `curl: (7)` and identical progress-meter / `-v` line endings when stderr is redirected to a file.
- An RTSP Digest difference was a test-harness bug and was dropped.

## Not tested this run (candidates for the next review)
- **Part A:** SMB transfers (disabled in REF); SSH password/keyboard-interactive auth, ecdsa host keys, `--ssh-compression`, `--ssh-agent`; TFTP block wrap (>32 MB) and retransmission; FTP IPv6 EPRT/EPSV, `--krb`, PRET-accepting servers; LDAP NTLM/Negotiate/Digest binds against a real directory; NTLM Type 3 cryptographic validity; Digest SHA-256 success (REF fails via SSPI); Kerberos/GSSAPI SASL; TTY-only behaviour (progress bar width, password prompts, interactive telnet); RTSP DESCRIBE/SETUP/PLAY (no CLI options in 8.22.0); P12 mTLS with a CERT_REQUIRED server (REF fails on this machine); native HTTP/3 and `--http2` byte comparisons (REF lacks them).
- **Part B:** real brokers (RabbitMQ, Kafka, NATS, Redis, STOMP, XMPP, ASP.NET SignalR); Kafka compressed/transactional batches; MQTT 5 QoS 1/2 inbound, topic aliases, enhanced AUTH; coaps (DTLS) and `--coap-observe`; webtransport success path; gRPC reflection success; multi-page S3/Azure/GCS listings; `--ws-repl`, `--ws-subprotocol`, `--ws-extended-connect`; `--connect-rpc`, `--grpc-web`, WebDAV, zsync, compression dictionaries; `--require-sct`, `--dane`, `--mldsa-verify`, `--sigstore-*`, `--masque`, `--quic-migrate`, `--wireguard`, `--ssh-jump`, `--vm-socket`, ODoH, OHTTP, Privacy Pass success paths; OAuth2 device/PKCE flows; DPoP-Nonce; resumable upload after a broken connection.
