# Curl Fitness Review — 2026-12-27T1135

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-27T1135 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `0de3079344e95b763752aff6a5bda2bd79d4eb2c` (the last review was of `23b14fc`) |
| Binaries tested | Official `preview` release (published 2026-12-27 06:22 UTC), `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified; release `targetCommitish` equals the cloned HEAD |
| Target version | curl 8.24.0 (ADR-1641, `Gap/Baselines/target.json`), unchanged |
| Primary reference (Part A) | Official curl 8.24.0 for Windows from curl.se (`curl-8.24.0_1-win64-mingw`, LibreSSL 4.4.1; no NTLM) |
| Linux references | curl 8.24.0 in `curlimages/curl:8.24.0` and `i81b4u/byo-curl:8.24.0-2026121601` (LDAP, HTTP/3) |
| Secondary references | Windows' own `curl.exe` 8.23.0 for Schannel text; Git for Windows 8.22 for NTLM; Ubuntu's 8.18 only as a cross-check |
| Platforms | Windows 11 x64; Linux x64 (a temporary Ubuntu 26.04 WSL distro) |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 5 | 5 | 35 | 45 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 6 | 13 | 21 | 40 |

The counts include what is left of earlier findings, which keep their old ID and are marked PARTLY FIXED or NOT FIXED. Findings are sorted by severity within each part.

Nine parallel reviewers did the testing and re-checked the findings of report 2026-12-23T0615. The orchestrator then reproduced **every High finding** itself with its own servers.

### Protocols

- **Original (C curl) protocols, Part A:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`, `ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss` (`ipfs`/`ipns` are rewritten into HTTP gateway requests).
- **Extended (.NET-only) protocols, Part B:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`, `grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`, `natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`, `stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and the plugin protocol (`curl-proto-<scheme>` helpers). `syslog` and `syslogs` are new since the last report.
- **Part B also covers** the extension options listed by `curl --extended-help`.

## Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: 6 High findings in Part B.** Three weaken security and three lose data or report success for a failure. There is no Critical finding. All 8 High findings of the last report are fixed, and so are its 11 security blockers.

**Blockers: fix before any release (security and privacy):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-304 | High | a CR LF in an OAuth2 `access_token` injects headers, or a whole second request |
| EXT-303 | High | `--sigstore-bundle` with `-C` accepts a file that does not match the bundle |
| EXT-307 | High | a `--cache-dir` hit skips `--checksum` and `--sigstore-bundle` |
| EXT-313 | Medium | `--dane` asks its resolver directly, around the `-x` proxy |
| EXT-314 | Medium | the OAuth2 device flow prints server text with raw terminal control characters |
| EXT-320 | Medium | `--cache-dir` serves one local daemon's answer for another, and for the TCP URL |

**Before claiming ready for release: data loss or silent wrong operation:**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-302 | High | `syslogs` exits 0 when the collector rejected the client, and the messages are lost |
| EXT-305 | High | a second `-L --cache-dir` of a cached redirect writes an empty file, exit 0 |
| EXT-306 | High | `--record` with `--segments` keeps one part; `--replay` writes a quarter of the file, exit 0 |
| EXT-319 | Medium | `--http-file` cuts a URL at a space and expands globs, so a request hits other resources |
| EXT-316 | Medium | `--cache-dir` serves one resource as another with `--request-target` or `--path-as-is` |
| EXT-310 | Medium | a storage upload of a shrinking file stores a truncated object, exit 0 |
| EXT-312 | Medium | several extended schemes ignore `-F` and `-X`; upload data is never sent, exit 0 |
| EXT-315 | Medium | `--ohttp-relay` ignores `-L` and saves the redirect page as the download |
| EXT-341 | Low | `--webdav-sync` exits 0 after refusing members |
| EXT-337 | Low | `--replay` writes raw gzip bytes with `--compressed` |
| EXT-338 | Low | generated C# and PowerShell drop `-r` |
| EXT-332 | Low | `--ohttp-relay` drops `Set-Cookie`, so the jar is empty |
| EXT-328 | Low | an s3 multipart upload reports success on a bad completion answer |
| EXT-331 | Low | `grpc -d` silently drops one member of a `oneof` |
| EXT-321 | Low | syslog `--retry` with `-T -` loses lines and sends a partial one, exit 0 |
| EXT-324 | Low | `-I` on a queue receive removes the message |

**Strengths:**
- **The fixes hold.** Every Part B blocker and every High finding of the last report is fixed, and so is almost every other open finding.
- **Tunnels and proxies:** SOCKS and CONNECT with `--ssh-jump` or `--wireguard`, refusing `--masque` proxies, and OAuth2 and telemetry through a jump host now fail closed or take the tunnel.
- **Storage and RPC:** all 25 earlier findings re-checked there are fixed on the cases tried.
- **syslog:** rsyslog and syslog-ng accepted its messages over UDP, TCP and TLS.

**Limits of this verdict:**
- **Platforms:** Windows x64 and Linux x64 only. No macOS and no Linux arm64. Many findings were run on one platform only; each says which.
- **Mocks, not products:** many findings rest on scripted servers. No real AWS, Azure or Google Cloud.
- **Not tested in Part B:** smbs, Sigstore keyless bundles, a valid SCT, real Privacy Pass issuance, a successful `--dane` match, vsock, client hints, `--ssh-jump` and `--wireguard` on Windows. EXT-266 (`--dane`) was re-checked in source only, and the Privacy Pass part of EXT-268 not at all.
- **Not tested in Part A:** real Kerberos or a complete NTLM exchange, real mail and RTSP servers, `ldaps`, `mqtts` and `wss` over TLS, ECH against a real server, behaviour that needs a terminal.

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, **6 High**, and data-loss findings on both platforms.

---

## Part A — Original C curl protocols

### STD-618 [High] (PARTLY FIXED): Windows: parallel HTTP/2 uploads over TLS still hang, forever without -m

- Confidence: Confirmed (many runs)
- Protocol/area: HTTP/2, -Z, uploads, Windows
- Repro: nginx 1.30.8 in Docker: `events{} http { client_max_body_size 0; server { listen 443 ssl; http2 on; ssl_certificate /pki/leaf.pem; ssl_certificate_key /pki/leaf.key; root /usr/share/nginx/html; } }` on 127.0.0.1:P; f3m is 3,000,000 bytes. POST/PUT to a static file answers 405 before reading the body. Repeat 100 times: `curl -sSk -m 10 -Z --no-progress-meter --http2 --data-binary @f3m -o "o#1" "https://127.0.0.1:P/index.html?[1-5]"` (also -T and -F), and without -m.
- Expected: five answers, exit 0 (curl 8.24.0 official Windows build: 100 of 100, and 60 of 60 with -T).
- Actual: 30 of 100 runs have one or more transfers end with `curl: (28) Operation timed out after 10005 milliseconds with 0 out of 157 bytes received` (status 405 seen, body never delivered); -T 11 of 60; without -m, 14 of 40 runs were still running after 25 s and had to be killed. The same command single (150 runs), serial over one connection (60) and with --http1.1 -Z (60) never fails. Linux build: 0 of 100.
- Likely location: Curl.Http2 Http2Session/Http2StreamConnection: with several streams on one connection, DATA of a stream that finished early is not read/dispatched while other uploads are blocked writing.
- Acceptance check: 500 runs of the repro on Windows all exit 0 and none needs -m.

### STD-625 [High] (new): Windows: an HTTP/2 upload that the server answers early and then closes loses the response and fails with exit 55/56

- Confidence: Confirmed (real nginx 1.30.8 and 1.28.3, many runs)
- Protocol/area: HTTP/2 over TLS, uploads (-d, -T, -F), Windows
- Repro: nginx in Docker with `events{} http { client_max_body_size 0; server { listen 443 ssl; http2 on; keepalive_timeout 0; lingering_close off; ssl_certificate /pki/leaf.pem; ssl_certificate_key /pki/leaf.key; root /usr/share/nginx/html; } }` published on 127.0.0.1:P; `f3m` is a 3,000,000-byte file. POST to a static file is answered 405 before the body is read. Run 60 times: `curl -sSk -m 20 --http2 --data-binary @f3m -o out -w "%{http_code}/%{exitcode}" https://127.0.0.1:P/index.html` (also `-T f3m`). A second set-up (nginx 1.28.3 in WSL with `keepalive_timeout 0`, lingering_close default, reached from Windows through WSL's localhost forwarding) fails 100% of the time (60 of 60 with -d, -T, -F).
- Expected: `405/0` every time, the 157-byte error page written (curl 8.24.0 official Windows build: 180/180 against Docker nginx, 60/60 through WSL forwarding).
- Actual: Docker nginx: port `-d` 42 of 60 `405/0`, 16 `000/56`, 1 `000/55`, 1 `405/56`; `-T` 14 of 60 `000/56`. stderr `curl: (56) Recv failure: Connection was aborted` / `curl: (55) Send failure: Connection was aborted`. Through WSL forwarding: every run `000/55` or `000/56`, no response at all. `--http1.1` with the same server: 60/60 `405/0`, so only the HTTP/2 path is affected. Linux build: not reproduced on localhost.
- Likely location: Curl.Http2 (Http2Session / Http2StreamConnection): a failed write of request DATA ends the transfer without first draining and processing the frames already received (response HEADERS, GOAWAY).
- Acceptance check: 100 runs of the repro all print `405/0`.

### STD-626 [High] (new): Active-mode FTPS (`-P` with `--ssl`, `--ssl-reqd` or `ftps://`) always crashes with "Object reference not set to an instance of an object"

- Confidence: Confirmed
- Protocol/area: ftp/ftps, active mode with a protected data channel
- Repro: any FTP server that accepts `AUTH SSL`/`AUTH TLS`, `PBSZ 0`, `PROT P` and `EPRT`/`PORT` (tested with a short Python `ssl` mock: on RETR/LIST/STOR it connects back to the EPRT address and does a server-side TLS handshake). `curl -sS -m 5 -k --ssl-reqd -P - ftp://127.0.0.1:P/f`; also `.../` (listing), `-T file`, `-P 127.0.0.1 --disable-eprt`, `--ssl`, `--ftp-ssl-control`.
- Expected: curl 8.24.0 (Windows) and 8.18 (Linux) transfer the file, exit 0.
- Actual: `curl: (2) Object reference not set to an instance of an object.`, exit 2, nothing downloaded, upload never stored. The server sees the data-channel TLS handshake end with EOF. Every run, Windows and Linux. Plain active FTP and passive FTPS work.
- Likely location: `Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `StartDataHandshake` dereferences `dataConnectLimit!.Token`, which is only set when the client dials (passive mode).
- Acceptance check: the repro prints the file and exits 0; upload and listing likewise.

### STD-627 [High] (new): FTP data connections ignore `--resolve` and `--connect-to`: the host name is looked up again and data goes to (or fails at) a different address

- Confidence: Confirmed
- Protocol/area: ftp/ftps passive mode, `--resolve`, `--connect-to`
- Repro: FTP server on 127.0.0.1:P, then `curl -sS -m 5 --resolve x.invalid:P:127.0.0.1 ftp://x.invalid:P/f`; also `--resolve '*:P:127.0.0.1'`, `--connect-to x.invalid:P:127.0.0.1:P`, `--disable-epsv`. To see the wrong target on Linux: put `127.0.0.3 r.test` in /etc/hosts and run `curl -sv --resolve r.test:P:127.0.0.1 ftp://r.test:P/f`.
- Expected: curl 8.24.0 (and 8.18) opens the data connection to the same address as the control connection; file downloaded, exit 0.
- Actual: `curl: (6) Could not resolve host: x.invalid`, exit 6. With a name DNS does know, `-v` shows `Connecting to 127.0.0.1 port N`, then `IPv4: 127.0.0.3`, `Trying 127.0.0.3:N...`: the data connection goes to the DNS address, not the override. So a test against a staging override sends the data connection (and with `-T`, the upload) to the public host of that name, if it listens. Also applies to any name with several addresses. Only a port-independent `--connect-to ::127.0.0.1:P` works.
- Likely location: `FtpSession.cs`, `ConnectToPassiveAddressAsync` / EPSV dial: passes the URL host name and data port to the connector; curl reuses the control connection's peer address.
- Acceptance check: all repros exit 0; `-v` shows `Trying 127.0.0.1:N` for the data connection.

### STD-628 [High] (new): --digest, --ntlm and --negotiate do not restrict SASL on mail protocols; the port sends the password with AUTH PLAIN where curl refuses

- Confidence: Confirmed
- Protocol/area: pop3, smtp, imap; SASL mechanism choice (Windows and Linux)
- Repro: a POP3 server that offers only `SASL PLAIN LOGIN` (CAPA reply `+OK`, `SASL PLAIN LOGIN`, `.`), answers `AUTH PLAIN` with `+ `, accepts any response with `+OK` and serves RETR. Then `curl -sS --digest -u u:p pop3://127.0.0.1:P/1`; also `--negotiate`, `--ntlm`; also `smtp://127.0.0.1:P/h --mail-from a@b --mail-rcpt c@d -T mail.txt` and `imap://127.0.0.1:P/INBOX/;UID=1` against servers offering `AUTH PLAIN LOGIN`.
- Expected (curl 8.24.0; Git curl 8.22 for --ntlm): no AUTH command is sent, `curl: (67) Login denied` (`-v`: `SASL: no auth mechanism offered could be selected`), exit 67. These options limit SASL to DIGEST-MD5, GSSAPI and NTLM. With more mechanisms offered and `--negotiate`, curl tries only GSSAPI; the port picks DIGEST-MD5.
- Actual: the port sends `AUTH PLAIN` then `AHUAcA==` (the password, base64 only), transfers the data and exits 0, no message.
- Impact: a user who asks for a non-cleartext method sends the password in the clear to any server that advertises PLAIN.
- Likely location: the SASL mechanism selection in the Pop3/Smtp/Imap handlers; the HTTP auth options are not passed to it.
- Acceptance check: each repro exits 67 and the server log shows no AUTH command.

### STD-629 [Medium] (new): Linux: with stderr closed (`2>&-`) curl does nothing and exits 2; with stdout closed it exits 23

- Confidence: Confirmed (several runs, Linux)
- Protocol/area: command-line host, standard streams (every protocol)
- Repro: any HTTP server on port P. `curl -sS http://127.0.0.1:P/a 2>&- ; echo $?` ; `curl -sS -o out http://127.0.0.1:P/a 2>&- ; echo $?; ls out` ; `curl -sS http://127.0.0.1:P/a >&- ; echo $?`
- Expected (curl 8.24.0, which opens /dev/null on any missing fd 0-2): body on stdout (or in `out`), exit 0; for `>&-` exit 0 with no message.
- Actual: with `2>&-`: no request is sent to the server, no output, no `out` file, exit 2. The same with `-s`, without `-s`, and with `</dev/null`. (With both `<&-` and `2>&-` it works.) With `>&-`: `curl: Failed writing body` / `curl: (23) Failure writing output to destination, passed N returned 0`, exit 23; `-i >&-` and `-w ... >&-` likewise.
- Likely location: Hosts/Curl/Curl.Console start-up (no equivalent of curl's main_checkfds; fd 2 is then taken by another descriptor or the stderr stream fails to open).
- Acceptance check: the three commands exit 0; the first prints the body and the second writes `out`.

### STD-630 [Medium] (new): --proxy-header is ignored on an HTTP/2 proxy CONNECT

- Confidence: Confirmed
- Protocol/area: HTTPS proxy with --proxy-http2, Windows and Linux
- Repro: a TLS proxy offering ALPN h2 that logs the CONNECT header fields and tunnels (python3-h2, about 30 lines). `curl -sS -p -x https://127.0.0.1:PP --proxy-insecure --proxy-http2 --proxy-header "X-A: 1" --proxy-header "Proxy-Authorization: Bearer tok" --proxy-header "User-Agent: zz" http://127.0.0.1:P/`
- Expected (curl 8.24.0 log): {':method':'CONNECT', ':authority':'127.0.0.1:P', 'x-a':'1', 'proxy-authorization':'Bearer tok', 'user-agent':'zz'}
- Actual: {':method':'CONNECT', ':authority':'127.0.0.1:P', 'user-agent':'curl/8.24.0'}: every --proxy-header is dropped, so a proxy that needs a token header rejects the tunnel. Exit 0 against a proxy that does not check. HTTP/1.1 CONNECT sends them.
- Likely location: the HTTP/2 CONNECT request builder (Curl.Networking, Http2ProxyTunnelConnection or its caller).
- Acceptance check: the logged CONNECT holds all three fields.

### STD-631 [Medium] (new): Linux: command-line bytes that are not UTF-8 are replaced by U+FFFD (or the file is not found) in many options

- Confidence: Confirmed
- Protocol/area: command line, Linux (argv handling)
- Repro: `N="$(printf 'a\351b')"; printf data > "$N"; curl -sS -d "@$N" U/x` ; `curl -sS -T "$N" U/up/` ; `curl -sS -G -d "q=$N" U/x` ; `curl -sS -F "n=$N" U/x` ; `curl -sS --hsts "$N" U/x; ls | od -c` ; `V="$N" curl -sS --variable %V --expand-data '{{V}}' U/x`
- Expected (refcurl): the byte E9 is used unchanged: the file is read, `PUT /up/a%E9b`, `GET /x?q=a\xE9b`, the part body is `a\xE9b`, the file is written as `a\351b`.
- Actual:
  - "Failed to open a<U+FFFD>b", exit 26, nothing sent: `-d @`, `--data-ascii @`, `--json @`, `--data-urlencode n@`, `--url-query @`, `--variable x@`, `-H @`, `--proxy-header @`, `-w @`, `-K`.
  - "The file ... does not exist", exit 2: `--netrc-file`, `--cacert`.
  - Silently wrong, exit 0: `-T` requests `PUT /up/a%EF%BF%BDb`; `-G -d`, `-F n=value`, `--form-string`, and `--variable %V` send EF BF BD; `-r` sends `?`.
  - Written under another name (EF BF BD), exit 0: `-c`, `--hsts`, `--alt-svc`, `--etag-save`, `--trace-ascii`, `--stderr`, `--libcurl`.
  - `-d value`, `-H value`, `-u`, `-o`, `-D`, `-F n=@file` are correct.
- Likely location: Hosts/Curl/Curl.Console/RawCommandLineArguments.cs keeps the bytes as lone surrogates (ADR-0697, ADR-0909), but the file-opening and several body/query paths then encode them with plain UTF-8.
- Acceptance check: all the repros give the same request bytes, file names and exit codes as refcurl.

### STD-632 [Medium] (new): Linux: with stderr closed (`2>&-`) every transfer fails with exit 2 and nothing is downloaded; with stdout closed it exits 23

- Confidence: Confirmed (repeated)
- Protocol/area: command line, standard descriptors, Linux
- Repro: `curl -s -o f U/x 2>&-; echo $?; ls f` ; `curl -s U/x 2>&-; echo $?` ; `curl -sS U/x >&-; echo $?`
- Expected (refcurl): exit 0, `f` holds the body (curl opens /dev/null on any closed standard descriptor).
- Actual: `2>&-`: exit 2, no body, no file `f` (also with `-sS` and with no options). `>&-` without `-o`: `curl: Failed writing body`, exit 23 (refcurl 0).
- Likely location: program start-up (Hosts/Curl/Curl.Console/Program.cs); closed descriptors 0-2 are not replaced with /dev/null, so a later open or console set-up gets them or fails.
- Acceptance check: the first repro exits 0 and `f` holds the body; the third exits 0.

### STD-633 [Medium] (new): Linux: `..` after a symlinked directory is resolved by text, so output goes to (and overwrites) a different file than curl's

- Confidence: Confirmed (repeated)
- Protocol/area: output files, Linux
- Repro: `mkdir -p real/sub here; ln -s ../real/sub here/link; echo keep > here/t; echo other > real/t; curl -sS -o here/link/../t U/x; cat here/t real/t`
- Expected (refcurl): `real/t` (where the kernel resolves the path) holds the body; `here/t` still says `keep`.
- Actual: exit 0, `here/t` is overwritten with the body; `real/t` still says `other`. The same with `-D`, `-c`, `--etag-save`, `--trace-ascii`, `--stderr`, `--libcurl`, `--output-dir here/link/..` (`-o`, `-O`), and for reading `-K` and `-w @`, which read `here/t`. (`-T`, `-d @` and `file://` follow the kernel, like curl.)
- Also: `curl -sS -o d/../e U/x` where `d` does not exist: refcurl exits 23 and writes nothing; the port exits 0 and writes `./e`.
- Likely location: paths are normalised with Path.GetFullPath (or equivalent) before opening, in Transfer/Core/.../FileSystem/PhysicalFileSystem.cs or its callers (not traced).
- Acceptance check: `here/t` still says `keep` and `real/t` holds the body; `-o d/../e` exits 23.

### STD-495 [Low] (PARTLY FIXED): Schannel WARNING line missing with --ciphers

- Confidence: Confirmed
- Protocol/area: TLS verbose text, Windows
- Repro: any HTTPS server on P: `curl -v -k --ciphers bogus https://127.0.0.1:P/`
- Expected (C:\Windows\System32\curl.exe 8.23.0): `* schannel: WARNING: This version of Schannel negotiates a less-secure TLS version than TLS 1.3 because the user set an algorithm cipher list.` before `* schannel: Failed setting algorithm cipher list`; exit 59.
- Actual: only the second line; exit 59.
- Likely location: Schannel-style verbose writer.
- Acceptance check: both lines appear.

### STD-497 [Low] (PARTLY FIXED): Two TLS alert error texts still differ

- Confidence: Confirmed
- Protocol/area: TLS errors, Linux
- Repro: TCP listener that reads the ClientHello then sends raw bytes and half-closes: (a) `15 03 03 00 03 02 28 00` (b) `15 03 03 00 02 01 5a` repeated 20 times. `curl -sS -m 5 -k https://127.0.0.1:P/`
- Expected (8.24.0): exit 35, (a) `error:0A0000CD:SSL routines::invalid alert` (b) `error:0A000199:SSL routines::too many warn alerts`
- Actual: exit 35, (a) `error:0A00009F:SSL routines::length mismatch` (b) `error:0A000442:SSL routines::tlsv1 alert user cancelled`
- Likely location: OpenSSL error mapping in the port's TLS client.
- Acceptance check: texts equal.

### STD-550 [Low] (NOT FIXED): --http1.0 over TLS offers only http/1.1 in ALPN

- Confidence: Confirmed
- Protocol/area: TLS ALPN, Windows and Linux
- Repro: `curl -v -sS -k --http1.0 https://127.0.0.1:P/`
- Expected: `* ALPN: curl offers http/1.0,http/1.1` (8.24.0; Windows 8.23.0 too)
- Actual: `* ALPN: curl offers http/1.1`
- Likely location: ALPN list passed to the TLS providers.
- Acceptance check: the expected line appears.

### STD-551 [Low] (PARTLY FIXED): Path length exceeded with a partial chain gives verify result 20

- Confidence: Confirmed
- Protocol/area: certificate verification, Linux
- Repro: root -> intermediate "A" (pathlen:0) -> intermediate "B" -> leaf for localhost; server sends leaf, B, A. `curl -sS --cacert A.crt -w "[%{exitcode} %{ssl_verify_result}]" https://localhost:P/`
- Expected: `[60 25]`, `path length constraint exceeded`
- Actual: `[60 20]`, `unable to get local issuer certificate`. Separately, an origin refused through an HTTPS-proxy tunnel (--proxy-cacert only) still gives the port `[60 20]` where 8.24.0 gives exit 35 (the port's answer is the more useful one).
- Likely location: certificate verifier check order.
- Acceptance check: `[60 25]`.

### STD-552 [Low] (NOT FIXED): Negotiate error text for unusable credential caches

- Confidence: Confirmed
- Protocol/area: Negotiate, Linux
- Repro: server answering 401 `WWW-Authenticate: Negotiate`; `KRB5CCNAME=/etc/hostname curl -v --negotiate -u : http://localhost:P/`; also `KRB5CCNAME=MEMORY:` and `KCM:`
- Expected (8.24.0): `gss_acquire_cred() failed: ... No Kerberos credentials available: Bad format in credentials cache (filename: /etc/hostname)`; `(default cache: MEMORY:)`; `No KCM server found`
- Actual: `gss_init_sec_context() failed: ... SPNEGO cannot find mechanisms to negotiate.` in all three.
- Likely location: Kerberos credential-cache code in Security/Authentication.
- Acceptance check: texts equal.

### STD-564 [Low] (PARTLY FIXED): `-v`/trace and `--libcurl` differences

- Confidence: Confirmed
- Protocol/area: -vv, --trace-config, --libcurl; Windows and Linux
- Repro: `curl -vv -s -o o U/x 2>&1 | grep SETUP` ; `curl -s -o o -z 2020-01-01 --libcurl - U/x` ; `curl -s -o o --hsts h -L -u a:b -k --libcurl - U/x` ; `curl -s -o o --trace-config dns -v U/x`
- Expected (refcurl): `[SETUP] happy eyeballing`, `query ALPN`, `using HTTP/1.x`, `removing connected setup filter`, `destroy`; CURLOPT_TIMEVALUE_LARGE and CURLOPT_SSH_KNOWNHOSTS lines; CURLOPT_HSTS earlier; DNS lines carry `[A+AAAA]`, `cache lookup ...`.
- Actual: an extra `[SETUP] added`, no `query ALPN` / `using HTTP/1.x`; both libcurl lines missing; HSTS later; `--trace-config dns/network/multi/read,write` and `-vvv` component lines differ.
- Fixed since last report: gzip-ended line and num_connects, CONNECT NUL head, "Ignore 4 bytes", "Carriage return found", netrc line, Linux refused "from" address.
- Likely location: info-line classes in Transfer/Engine; the --libcurl builder.
- Acceptance check: the listed lines equal refcurl.

### STD-567 [Low] (NOT FIXED): --http3 through an HTTP/2 proxy uses HTTP/1.1 CONNECT-UDP

- Confidence: Confirmed
- Protocol/area: HTTP/3 through a proxy
- Repro: TLS proxy offering h2 and http/1.1 that logs requests, refuses UDP, tunnels CONNECT; `curl -sS -k -x https://127.0.0.1:PP --proxy-insecure --proxy-http2 --http3 -D head.txt https://127.0.0.1:P/`
- Expected: an h2 extended CONNECT with `:protocol connect-udp`, then fallback to a TCP CONNECT.
- Actual: the proxy first gets `GET https://127.0.0.1:PP/.well-known/masque/udp/127.0.0.1/P/ HTTP/1.1` on a separate HTTP/1.1 connection, then the h2 CONNECT. Body and exit 0 correct.
- Likely location: TcpConnector.UdpTunnel.cs; ADR-0250 point 6.
- Acceptance check: the proxy sees the extended CONNECT.

### STD-568 [Low] (NOT FIXED): HTTP/3 stream ending before response headers exits 95, not 56

- Confidence: Confirmed (port on Windows and Linux; reference official 8.24.0 Windows)
- Protocol/area: HTTP/3
- Repro: HTTP/3 server (aioquic, raw frames) that ends the request stream with FIN and no HEADERS, or after only a 103. `curl -sS -m 3 -k --http3-only -w "[%{http_code} %{exitcode}]" https://IP:P/`
- Expected: exit 56, `ngtcp2_conn_writev_stream returned error: ERR_CALLBACK_FAILURE`
- Actual: exit 95, `HTTP/3 stream 0 was closed cleanly, but before getting all response header fields, treated as error`. For DATA-before-HEADERS and bad QPACK both exit 56 but the port's text is `nghttp3_conn_read_stream returned error: ...`.
- Likely location: Http3StreamConnection.
- Acceptance check: both FIN cases exit 56.

### STD-573 [Low] (NOT FIXED): WebSocket folded header lines and the ws trace text differ

- Confidence: Confirmed
- Protocol/area: ws (Windows)
- Repro: a server whose 101 reply (valid Sec-WebSocket-Accept) holds `X: a\r\n b\r\n`, followed by the frame bytes `81 01 78 88 00`. `curl -sS -m 4 -D head.txt --trace-config ws -v ws://127.0.0.1:P/`
- Expected (curl 8.24.0): one header line `X: a b` in head.txt; trace lines `* [WS] decoded head [TEXT payload=0/1]`, and after the CLOSE `* [WS] seen CLOSE from server, stop receiving`.
- Actual: head.txt holds two lines, `X: a` and ` b`; trace says `* [WS] decoded decoded [TEXT payload=0/1]`; the `seen CLOSE` line is missing. Exit 0 in both.
- Likely location: WsFrameTrace.cs, WsUpgradeResponseReader.
- Acceptance check: header file and trace match.

### STD-574 [Low] (PARTLY FIXED): FTP `%{response_code}` after a silent or unreadable reply keeps the previous code

- Confidence: Confirmed
- Protocol/area: ftp write-out
- Repro: server silent at PASS: `curl -sS -m 2 -w "[%{response_code}]" ftp://127.0.0.1:P/f`. Also a server that answers USER, PASS, PWD, TYPE, SIZE, EPSV or RETR with a line `junk` and then waits (`-m 4`).
- Expected (8.24.0): `[000]`, exit 28.
- Actual: the previous reply's code (331 at PASS, 220, 230, 229, 200, 257, 213), exit 28. The `server response timeout` text now matches.
- Likely location: `FtpSession.cs` / `FtpConnectPhaseLimit.cs`.
- Acceptance check: `[000]`.

### STD-577 [Low] (PARTLY FIXED): Linux: a CRLF `known_hosts` file is accepted where curl exits 60

- Confidence: Confirmed
- Protocol/area: sftp, scp on Linux
- Repro: write the server's `known_hosts` entries with CRLF line ends, then `curl -sS --knownhosts kh.crlf -u test:test sftp://127.0.0.1:P/config/f`
- Expected (curlimages/curl 8.24.0, libssh2 1.11.1): exit 60; the same file with LF ends exits 0.
- Actual: exit 0. The other four items of STD-577 (scp `-B` upload, `-B` sftp/file bytes, `%{size_request}`, `--pubkey` `-v` line) and the BOM case now match.
- Likely location: `KnownHostsFile` in `Curl.Original.Protocol.Ssh.UnitLibrary`.
- Acceptance check: exit 60 on Linux, or a recorded decision to stay lenient.

### STD-580 [Low] (PARTLY FIXED): IMAP FETCH that stalls after the literal has a different timeout text

- Confidence: Confirmed
- Protocol/area: imap (Windows)
- Repro: an IMAP server that answers CAPABILITY, LOGIN and SELECT, and answers FETCH with `* 1 FETCH (BODY[] {3}\r\nabc` then stays silent. `curl -sS -m 2 "imap://u:p@127.0.0.1:P/INBOX/;MAILINDEX=1"`
- Expected (curl 8.24.0): `abc`, `curl: (28) Timeout was reached`, exit 28.
- Actual: `abc`, `curl: (28) Operation timed out after 2000 milliseconds with 3 out of 3 bytes received`, exit 28.
- Likely location: ImapSession.cs.
- Acceptance check: the stderr text matches.

### STD-599 [Low] (NOT FIXED): Host names .NET calls invalid fail on TLS

- Confidence: Confirmed
- Protocol/area: TLS name check, Linux
- Repro: certificate with SAN `*.ex.test`; `curl -sS --cacert root.pem --resolve _x.ex.test:P:127.0.0.1 https://_x.ex.test:P/`; also a 64-character first label.
- Expected: 200.
- Actual: exit 35, `TLS connect error: The provided value is not a valid DNS hostname or IP Address. (Parameter 'hostname')`
- Likely location: HandBuiltCertificateVerifier.MatchesAsCurlDoes (calls .NET MatchesHostname).
- Acceptance check: 200 for both names.

### STD-609 [Low] (PARTLY FIXED): Windows: `-LOJ` with non-UTF-8 bytes in Location saves a name holding unpaired UTF-16 surrogates

- Confidence: Confirmed
- Protocol/area: -J, -L, Windows
- Repro: a server answering `302` with `Location: /t/a<byte 80><byte 9F>.txt` (then 200); `curl -sS -LOJ U/u`; list the directory.
- Expected: official refcurl saves `a€Ÿ.txt` (Windows' own curl 8.23 exits 23).
- Actual: exit 0, a file named `a` + U+DC80 + U+DC9F + `.txt`, an invalid UTF-16 name that many tools cannot open. `/b<E9>.txt` gives `b<U+DCE9>.txt`. Linux is now correct.
- Likely location: ADR-0697 byte escape reaching the Windows file name (RedirectLocationFileName / RemoteHeaderNameStream).
- Acceptance check: no surrogate code units in the saved name.

### STD-616 [Low] (PARTLY FIXED): Small command-line differences

- Confidence: Confirmed
- Protocol/area: command line
- Repro and results (U/x as above, `f` a small file):
  - `--ignore-content-length --max-filesize 6` on an 11-byte body: refcurl prints 6 bytes, `(63) Exceeded the maximum allowed file size (6) with 6 bytes`; port prints nothing, `(63) Maximum file size exceeded`.
  - `-sS -iOJ` on a chunked reply with trailer `X-T: 1`: refcurl file has no trailer; port appends `X-T: 1`.
  - `--trace-config -ids --trace-ids -v`: refcurl shows `[0-0]`; port does not.
  - `--httpsig-keyid k` alone (also the other --httpsig-* error cases): port lacks `curl: (2) Failed initialization`.
  - `--socks5-gssapi-service ""`: refcurl exit 2 blank argument; port exit 0.
  - `-T f http://`: refcurl exit 3; port `(6) Could not resolve host: f`, exit 6.
  - Linux `--libcurl /dev/full`: refcurl 0 silent; port `curl: (2) No space left on device : '/dev/full'`, exit 2.
  - Linux `--etag-compare /proc/self/mem`: refcurl sends, exit 0; port exit 2 `Input/output error`.
  - Linux `-C - -o x`, `x` a directory: refcurl `curl: cannot open 'x'`, no request, 23; port sends the request, then `(23) client returned ERROR on write`.
  - Linux `-m 5 -T f -C 2 file://$PWD/f` with f=abcdef: refcurl leaves `abcdefcdef`, exit 0; port appends to itself until the timeout (7 MB, exit 28).
- Likely location: various.
- Acceptance check: each equals refcurl.

### STD-622 [Low] (NOT FIXED): HTTPSIG set-up errors lack curl's final error line

- Confidence: Confirmed (Windows)
- Protocol/area: HTTP, --httpsig-*
- Repro: `curl -sS --httpsig-algo ed25519 --httpsig-keyid k --httpsig-key @nofile http://127.0.0.1:P/` ; also `--httpsig-algo bogus --httpsig-keyid k --httpsig-key abcd`, and leaving out --httpsig-key or --httpsig-keyid.
- Expected: after the specific message, a last line `curl: (26) Failed to open/read local data from file/application` (unreadable key, exit 26) or `curl: (2) Failed initialization` (others, exit 2).
- Actual: the specific message and exit code only; the last line is missing.
- Likely location: HTTPSIG set-up error reporting in the console host (not located).
- Acceptance check: stderr equals curl's in all four cases.

### STD-623 [Low] (NOT FIXED): `%{method}` is wrong after `-C 5 -d x`

- Confidence: Confirmed
- Protocol/area: HTTP, -w
- Repro: any HTTP server on port P; `curl -sS -C 5 -d x -w "%{method} %{exitcode}" http://127.0.0.1:P/a`
- Expected: `curl: (43) HTTP upload cannot be resumed`, stdout `GET 43`, exit 43.
- Actual: same stderr and exit, stdout `POST 43`.
- Likely location: the write-out method value for a transfer refused before the request is built (not located).
- Acceptance check: the repro prints `GET 43`.

### STD-634 [Low] (new): A reused connection that dies after part of the status line is not retried

- Confidence: Confirmed (twice, Windows)
- Protocol/area: HTTP/1.x connection reuse
- Repro: mock on port P: keep-alive server; answers the first request on each connection with `HTTP/1.1 200 OK\r\nContent-Length: 2\r\n\r\nok`; on the second request on the same connection it sends only the bytes `HTTP/1.1 2` and closes. Then `curl -sS -m 5 http://127.0.0.1:P/a http://127.0.0.1:P/b -w '[%{http_code} %{num_connects} %{exitcode}]'`. The same happens with `--next` followed by -d, -T, -F or -I.
- Expected (curl 8.24.0): no complete header line arrived, so the request is retried on a new connection: `ok[200 1 0]ok[200 1 0]`, exit 0, no stderr.
- Actual: `ok[200 1 0][000 0 52]`, `curl: (52) Empty reply from server`, exit 52. (A server that sends nothing, or resets, before closing is retried by both, and so is nothing different after a complete header line.)
- Likely location: the dead-reused-connection retry test in the HTTP/1 handler; it should count bytes of complete header lines, not any byte received.
- Acceptance check: the repro prints `ok[200 1 0]ok[200 1 0]`, exit 0.

### STD-635 [Low] (new): `-T .` (and on Linux `-T -` from a pipe) on a dead reused connection reports 52/56 instead of 65

- Confidence: Confirmed (Windows -T ., Linux -T - from a pipe)
- Protocol/area: HTTP/1.x upload, connection reuse
- Repro: same keep-alive mock, but on the second request of a connection it reads the request and closes without answering (or resets). Linux: `echo -n hi | curl -sS -m 5 -o /dev/null http://127.0.0.1:P/a --next -sS -T - -w '[%{exitcode}]' http://127.0.0.1:P/b`. Windows: `curl -sS -m 5 http://127.0.0.1:P/a --next -sS -T . http://127.0.0.1:P/b < f`.
- Expected (curl 8.24.0): `curl: (65) seek callback returned error 2`, exit 65 (the retry cannot rewind stdin).
- Actual: `curl: (52) Empty reply from server`, exit 52 (with a reset: `curl: (56) Recv failure: Connection was reset`, exit 56).
- Likely location: Curl.Core rewind-on-retry path (IRewindableUpload) for the dead-connection retry.
- Acceptance check: the repro exits 65 with the seek message.

### STD-636 [Low] (new): `%{redirect_url}` is not normalised for a Location with a scheme curl does not support

- Confidence: Confirmed (twice, Windows)
- Protocol/area: redirects, -w
- Repro: server answers `HTTP/1.1 302 x`, `Location: X://Y/Z`, `Content-Length: 0`. `curl -sS -w "%{redirect_url}" http://127.0.0.1:P/`. Also `Location: x://y`, `a:/b`, `foo:/a/b`.
- Expected (curl 8.24.0): `x://Y/Z` (scheme lowercased), `x://y/`, `a://b/`, `foo://a/b`.
- Actual: the header text unchanged: `X://Y/Z`, `x://y`, `a:/b`, `foo:/a/b`.
- Likely location: redirect_url resolution in RedirectFollower / URL normalisation for non-supported schemes.
- Acceptance check: the four values print as curl's.

### STD-637 [Low] (new): Two `-F` parts reading stdin from a file succeed with an empty second part where curl fails with 26

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: HTTP, -F
- Repro: any HTTP server on port P. `echo -n aaa >a; curl -sS -F a=@- -F b=@- http://127.0.0.1:P/ <a; echo $?` (also `-F 'a=<-' -F 'b=<-'`).
- Expected (curl 8.24.0, stdin a regular file): `curl: (26) read error getting mime data`, exit 26, request not completed. (From a pipe curl sends the empty second part, exit 0; the port matches there.)
- Actual: exit 0; the request is sent with `aaa` in part `a` and an empty part `b`.
- Likely location: multipart body builder's stdin part (seekable stdin size is taken per part in curl).
- Acceptance check: the repro exits 26.

### STD-638 [Low] (new): Linux: -4/-6 refuse a numeric address of the other family (URL, proxy or --connect-to)

- Confidence: Confirmed (2+ runs)
- Protocol/area: connect options, Linux (Windows build behaves like curl)
- Repro: HTTP server on 127.0.0.1:P, proxy on 127.0.0.1:Q, server on [::1]:P6. `curl -sS -6 http://127.0.0.1:P/`; `curl -sS -4 http://[::1]:P6/`; `curl -sS -6 -x http://127.0.0.1:Q http://x.test/`; `curl -sS -6 --connect-to ::127.0.0.1:P http://x.test/`
- Expected: exit 0, 200 (curl 8.24.0 ignores -4/-6 for a numeric address).
- Actual: `curl: (7) Failed to connect to 127.0.0.1:P after 0 ms: Could not connect to server`, exit 7, nothing sent.
- Likely location: Curl.Networking TcpConnector, the address-family filter is applied to literal addresses on Linux.
- Acceptance check: all four commands exit 0 on Linux.

### STD-639 [Low] (new): A `url = ""` or `expand-url = "..."` line that expands to nothing in .curlrc does not stop the run

- Confidence: Confirmed
- Protocol/area: .curlrc, Windows and Linux
- Repro: `mkdir rc; printf 'url = ""\n' > rc/.curlrc; CURL_HOME=$PWD/rc curl -sS U/x; echo $?` (also `expand-url = "{{V}}"` with V not set)
- Expected (refcurl): the warning, then `curl: (2) no URL specified`, the "try" line, exit 2, no request.
- Actual: the warning `config file option 'url' blank argument where content is expected`, then the command-line URL is fetched, exit 0.
- Likely location: default-config reading in CommandLine/Cli/Curl.Cli.UnitLibrary (not traced).
- Acceptance check: exit 2 and no request.

### STD-640 [Low] (new): `--retry-all-errors` does not retry errors raised before a connection is made

- Confidence: Confirmed
- Protocol/area: --retry, Windows
- Repro: `curl -sS --retry 1 --retry-all-errors -w '[%{num_retries}|%{exitcode}]' foo://x` ; same with `http://`, `'http://a b/'`, `http://127.0.0.1:99999/`, `-x foo://y U/x`, `--resolve bad U/x`
- Expected (refcurl): the error twice (with the retry warning without -sS), `[1|1]` (`[1|3]`, `[1|7]`, `[1|49]`).
- Actual: one error, no retry, `[0|1]` (`[0|3]`, `[0|7]`, `[0|49]`).
- Likely location: the retry loop in Hosts/Curl/Curl.Console is entered only for performed transfers (not traced).
- Acceptance check: `num_retries` is 1 in each case.

### STD-641 [Low] (new): `--libcurl` leaves out many options, and writes port-only scheme names into CURLOPT_PROTOCOLS_STR

- Confidence: Confirmed
- Protocol/area: --libcurl, Linux (missing lines) and Windows
- Repro: `curl -s -o o --libcurl - <option> U/x` for each option below, diffed against refcurl; and `curl -s -o o --libcurl - --proto -ftp U/x | grep PROTOCOLS_STR`
- Expected (refcurl): `--cert-status` CURLOPT_SSL_VERIFYSTATUS; `--compressed-ssh` SSH_COMPRESSION; `--curves x` SSL_EC_CURVES; `--doh-cert-status` DOH_SSL_VERIFYSTATUS; `--engine x` SSLENGINE; `--hostpubsha256` SSH_HOST_PUBLIC_KEY_SHA256; `--hostpubmd5` SSH_HOST_PUBLIC_KEY_MD5; `--http2` and `--http2-prior-knowledge` HTTP_VERSION; `--key k` SSH_PRIVATE_KEYFILE; `--pubkey k` SSH_PUBLIC_KEYFILE; `--tls13-ciphers` TLS13_CIPHERS; `--proxy-tls13-ciphers` PROXY_TLS13_CIPHERS. PROTOCOLS_STR lists only libcurl protocols.
- Actual: none of those lines is generated (the generated program silently behaves differently: no SSH key, no HTTP/2 choice, no TLS 1.3 cipher limit). PROTOCOLS_STR starts `abfs,abfss,amqp,amqp1,...`, which real libcurl does not know (the generated setopt would fail: Probable).
- Likely location: the --libcurl source builder (ADR-0306, "built from the transfers performed"); Curl.Console / Curl.Cli (not traced).
- Acceptance check: the diff against refcurl is empty for each option.

### STD-642 [Low] (new): Linux: different exit codes and texts when stdout cannot be written

- Confidence: Confirmed
- Protocol/area: stdout errors, Linux
- Repro: `curl -V >/dev/full; echo $?` ; `curl --help >/dev/full; echo $?` ; `curl -sS U/x >/dev/full` (short body) ; `curl -sS -D - U/x >/dev/full`
- Expected (refcurl): 0 and silent for `-V` and `--help`; `curl: (23) Failure writing output to destination, passed 11 returned 0`; `-D -`: one `(23) Failure writing output ... passed 17 returned 0` line.
- Actual: `curl: (2) No space left on device`, exit 2 for `-V`/`--help`; `curl: Failed writing body` with no `(23)` line; `-D -`: `curl: Failed writing headers to -` plus `curl: (23) client returned ERROR on write of 17 bytes`.
- Likely location: console output paths in Hosts/Curl/Curl.Console.
- Acceptance check: exit codes and stderr equal refcurl.

### STD-643 [Low] (new): FTP: an extra `PWD` after `SITE NAMEFMT 1`, and a 227 reply with a number over 255 is exit 14

- Confidence: Confirmed
- Protocol/area: ftp
- Repro: (a) server answers PWD `257 "QSYS"`, SYST `215 OS/400 is the remote`, SITE `200 ok`: `curl -sS ftp://127.0.0.1:P/f` and compare the server's command log. (b) server refuses EPSV and answers PASV `227 Entering (999,0,0,1,1,1)`: `curl -sS ftp://127.0.0.1:P/f`.
- Expected: (a) `USER, PASS, PWD, SYST, SITE NAMEFMT 1, EPSV`. (b) 8.24.0 (which ignores the 227 address) tries port 257 and gives exit 7.
- Actual: (a) a second `PWD` follows `SITE NAMEFMT 1`. (b) `(14) Could not interpret the 227-response`, exit 14.
- Likely location: `FtpSession.cs` (login sequence and 227 parsing).
- Acceptance check: server log and exit code match curl.

### STD-644 [Low] (new): FTP `-v` lines are missing after login refusals and `-z` skips, and extra after a short download

- Confidence: Confirmed
- Protocol/area: ftp -v
- Repro: `curl -sv -m 5 ftp://127.0.0.1:P/f` against a scripted server: (a) `421` to USER; (b) `332` to PASS; (c) `332` to PASS and `200` to ACCT with `--ftp-account z`; (d) `-z "1 Jan 2030"` with MDTM 2020; (e) `SIZE` 100, 26 bytes sent.
- Expected (8.24.0): (a) `* closing connection #0`; (b) `* ACCT requested but none available` then the closing line; (c) `* ACCT rejected by server: 200` then the closing line; (d) `* Remembering we are in directory ""` and `* Connection #0 to host ... left intact`; (e) no "Remembering" line.
- Actual: (a)-(d) the lines are missing; (e) an extra `* Remembering we are in directory ""`.
- Likely location: `FtpSession.cs`, `FtpTransferMessages.cs`.
- Acceptance check: `-v` stderr matches apart from ports.

### STD-645 [Low] (new): CONNECT-UDP request for TFTP through an HTTP proxy puts `User-Agent` in a different place

- Confidence: Confirmed
- Protocol/area: tftp with `-x http://` proxy
- Repro: `curl -sS -m 4 -x http://127.0.0.1:P tftp://127.0.0.1:Q/f` with a proxy that logs the request.
- Expected (8.24.0): `GET http://P/.well-known/masque/udp/... `, `Host`, `Proxy-Connection`, `Connection: Upgrade`, `Upgrade: connect-udp`, `Capsule-Protocol: ?1`, `User-Agent`.
- Actual: `User-Agent` follows `Host`.
- Likely location: CONNECT-UDP request formatter.
- Acceptance check: identical header order.

### STD-646 [Low] (new): SFTP/SCP `-v` says `private key file ''` when a default `./id_rsa` or `~/.ssh/id_rsa` is found

- Confidence: Confirmed
- Protocol/area: sftp, scp -v
- Repro: with `id_rsa` in the current directory or `$HOME/.ssh/`, `curl -v -k -u test: sftp://127.0.0.1:P/config/f`
- Expected: first line `* SSH: private key file 'id_rsa'` (or the full `.ssh/id_rsa` path).
- Actual: `* SSH: private key file ''`; the later `trying private key file` line names the file correctly.
- Likely location: SSH setup info lines.
- Acceptance check: the first line names the file.

### STD-647 [Low] (new): Windows: `--hostpubmd5` is accepted and compared where the official curl 8.24.0 build refuses it

- Confidence: Confirmed
- Protocol/area: sftp, scp host key pinning
- Repro: `curl -sS -u test:test --hostpubmd5 <correct md5 of the host key> sftp://127.0.0.1:P/config/f` against OpenSSH 10.3.
- Expected (official curl 8.24.0 Windows, libssh2 1.11.1): exit 60, `Denied establishing ssh session: MD5 fingerprint not available`, for any value.
- Actual: the right value downloads the file, exit 0; a wrong value gives `mismatch MD5 fingerprint...`. ADR-0213 records this behaviour from an 8.21.0 WinCNG build; the reference build has changed. The maintainer may choose to keep it and record it.
- Likely location: `SshHostKeyChecker.cs`.
- Acceptance check: same output as 8.24.0, or an ADR entry for 8.24.0.

### STD-648 [Low] (new): A `file://` open failure reports `%{conn_id}` 0 and shifts later connection ids

- Confidence: Confirmed
- Protocol/area: file, write-out
- Repro: `curl -sS -w '%{conn_id} %{xfer_id}|' file:///nonexist ftp://127.0.0.1:P/f`
- Expected (8.24.0): `-1 0|` then the file and `0 1|`.
- Actual: `0 0|` then `1 1|`.
- Likely location: file handler / connection id assignment in the runner.
- Acceptance check: same output as curl.

### STD-649 [Low] (new): SMTP: an unrecognised line after the message data gives a different timeout text

- Confidence: Confirmed
- Protocol/area: smtp (Windows)
- Repro: an SMTP server that accepts EHLO, AUTH PLAIN, MAIL, RCPT and DATA, reads the message up to `.`, sends `junk\r\n` and nothing more. `curl -sS -m 3 -u u:p --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h`
- Expected (curl 8.24.0): `curl: (28) Timeout was reached`, exit 28.
- Actual: `curl: (28) Operation timed out after 3001 milliseconds with 0 bytes received`, exit 28.
- Likely location: the end-of-data wait in the SMTP handler.
- Acceptance check: the stderr text matches.

### STD-650 [Low] (new): RTSP reply with both Transfer-Encoding: chunked and Content-Length: the port writes a body curl does not

- Confidence: Confirmed
- Protocol/area: rtsp (Windows)
- Repro: server reads the request and sends `RTSP/1.0 200 OK\r\nCSeq: 1\r\nTransfer-Encoding: chunked\r\nContent-Length: 2\r\n\r\nhi`, then closes. `curl -sS -m 3 -w "[%{size_download}]" rtsp://127.0.0.1:P/a`
- Expected (curl 8.24.0): `[0]`, exit 0.
- Actual: `hi[2]`, exit 0.
- Likely location: RtspReplyReader.cs.
- Acceptance check: output is `[0]`.

### STD-651 [Low] (new): RTSP write-out counters are 0 when the reply is rejected

- Confidence: Confirmed
- Protocol/area: rtsp, -w (Windows)
- Repro: server sends `RTSP/1.0 200 OK\r\nCSeq: 1\r\nContent-Length: abc\r\n\r\nhi`. `curl -sS -m 3 -w "[%{response_code},%{size_header},%{num_headers}]" rtsp://127.0.0.1:P/a`. Second case: the reply holds a header `X: ` followed by 120000 `a` characters.
- Expected (curl 8.24.0): first `[200,26,1]`, exit 8; second `[200,26,1]`, exit 100. With `Content-Length: 2` then `Content-Length: 3`, `[200,45,2]`.
- Actual: `[200,26,0]`; `[000,0,0]`; `[200,45,0]`. Messages and exit codes match.
- Likely location: RtspProtocolHandler.cs, the transfer report on failure.
- Acceptance check: the write-out values match.

---

## Part B — .NET extended protocols and extension options

### EXT-302 [High] (new): syslogs exits 0 although the collector rejected the TLS connection and discarded every message

- Confidence: Confirmed (real syslog-ng 4 with mutual TLS, OpenSSL s_server, Python mock; Windows and Linux)
- Protocol/area: syslogs
- Repro: collector that requires a client certificate, e.g. syslog-ng `source s { syslog(transport("tls") port(6514) tls(key-file("srv.key") cert-file("srv.pem") ca-file("ca.pem") peer-verify(required-trusted))); };` (image balabit/syslog-ng), or `openssl s_server -accept 6514 -cert srv.pem -key srv.key -CAfile ca.pem -Verify 1 -verify_return_error -quiet`. Then, with no --cert: `curl -sS -k -d hi "syslogs://127.0.0.1:6514/"; echo $?`
- Expected: a non-zero exit (curl reports the TLS alert, as it does for https to the same server: 35/56). Nothing was accepted, so "sent" is false.
- Actual: exit 0, no stderr, the collector logs nothing / "peer did not return a certificate". syslog-ng direct on localhost: 8 of 8 runs exit 0. s_server, Linux: 6 of 6 exit 0. Against a Python mock on bare localhost it sometimes gives 55, but with 50 ms added latency 10 of 10 exit 0. TLS 1.3 only (with --tls-max 1.2 the same case exits 35), and TLS 1.3 is what is negotiated by default.
- Likely location: Curl.Extended.Protocol.Syslog SyslogOctetCountingChannel.CompleteAsync / SyslogTlsTransport: sends close_notify and closes without ever reading, so the server's alert is never seen. Read (bounded wait) until the peer's close or alert after shutting down sending.
- Acceptance check: the repro exits non-zero and names the alert on Windows and Linux, over a link with latency; with a valid --cert it still exits 0.

### EXT-303 [High] (new): `--sigstore-bundle` with `-C` verifies only the bytes received, so a file that does not match the bundle passes with exit 0

- Confidence: Confirmed
- Protocol/area: `--sigstore-bundle`, resume (`-C -`, `-C <n>`)
- Repro: make a valid bundle for the 12 bytes `body-from-W1` with a managed key and a local trusted root (Python with `cryptography`):
  ```
  import json,base64,hashlib,time
  from cryptography.hazmat.primitives.asymmetric import ec
  from cryptography.hazmat.primitives import hashes,serialization as S
  b=lambda x:base64.b64encode(x).decode()
  k=ec.generate_private_key(ec.SECP256R1()); lk=ec.generate_private_key(ec.SECP256R1())
  pem=k.public_key().public_bytes(S.Encoding.PEM,S.PublicFormat.SubjectPublicKeyInfo); open('sk.pub','wb').write(pem)
  der=lk.public_key().public_bytes(S.Encoding.DER,S.PublicFormat.SubjectPublicKeyInfo); lid=hashlib.sha256(der).digest()
  data=b'body-from-W1'; h=hashlib.sha256(data); sig=k.sign(data,ec.ECDSA(hashes.SHA256()))
  body=json.dumps({"apiVersion":"0.0.1","kind":"hashedrekord","spec":{"data":{"hash":{"algorithm":"sha256","value":h.hexdigest()}},"signature":{"content":b(sig),"publicKey":{"content":b(pem)}}}},separators=(',',':')).encode()
  t=int(time.time())-60
  setp=json.dumps({"body":b(body),"integratedTime":t,"logID":lid.hex(),"logIndex":1},separators=(',',':'),sort_keys=True).encode()
  entry={"logIndex":"1","logId":{"keyId":b(lid)},"kindVersion":{"kind":"hashedrekord","version":"0.0.1"},"integratedTime":str(t),"inclusionPromise":{"signedEntryTimestamp":b(lk.sign(setp,ec.ECDSA(hashes.SHA256())))},"canonicalizedBody":b(body)}
  json.dump({"mediaType":"application/vnd.dev.sigstore.bundle+json;version=0.1","verificationMaterial":{"publicKey":{"hint":"x"},"tlogEntries":[entry]},"messageSignature":{"messageDigest":{"algorithm":"SHA2_256","digest":b(h.digest())},"signature":b(sig)}},open('bundle.json','w'))
  json.dump({"mediaType":"application/vnd.dev.sigstore.trustedroot+json;version=0.1","tlogs":[{"baseUrl":"http://x","hashAlgorithm":"SHA2_256","publicKey":{"rawBytes":b(der),"keyDetails":"PKIX_ECDSA_P256_SHA_256","validFor":{"start":"2020-01-01T00:00:00Z"}},"logId":{"keyId":b(lid)}}],"certificateAuthorities":[],"ctlogs":[],"timestampAuthorities":[]},open('tr.json','w'))
  ```
  Server on 27306 that answers a Range request with 206 and the whole artifact labelled as the requested offset:
  ```
  import re
  from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
  D=b'body-from-W1'
  class H(BaseHTTPRequestHandler):
      protocol_version='HTTP/1.1'
      def do_GET(s):
          r=s.headers.get('Range')
          if r:
              a=int(re.match(r'bytes=(\d*)',r)[1] or 0); s.send_response(206); s.send_header('Content-Range','bytes %d-%d/%d'%(a,a+len(D)-1,a+len(D)))
          else: s.send_response(200)
          s.send_header('Content-Length',str(len(D))); s.end_headers(); s.wfile.write(D)
  ThreadingHTTPServer(('127.0.0.1',27306),H).serve_forever()
  ```
  `printf 'EVIL!' > o; curl --sigstore-bundle bundle.json --sigstore-key sk.pub --sigstore-trusted-root tr.json -C - -o o http://127.0.0.1:27306/x; echo $?; cat o`
- Expected: a non-zero exit, because `o` does not have the signed digest. Either the whole resulting file is verified, or `-C` is refused with exit 2 as `--checksum` does: `--checksum cannot verify a resumed download (-C): the hook hashes only the bytes received, not the file prefix the digest also covers`. Help: sigstore "Verifies a download against a Sigstore bundle ... before writing it".
- Actual: exit 0, no message; `o` is `EVIL!body-from-W1`. Same with `-C 5`, and with `-C 5 ... >> o`. A server that sent a bad first part can complete it on resume with the genuine artifact. With an honest server a resume fails every time (exit 60, "digest is not the bundle's message digest"), because only the tail is hashed.
- Likely location: `Curl.Extension.Sigstore.UnitLibrary/SigstoreTransferHook.cs`, `VerifiedTransferAsync` (buffers only what `next` writes; no `-C` refusal).
- Acceptance check: the repro exits non-zero and nothing is reported as verified (exit 2 naming `-C`, or exit 60).

### EXT-304 [High] (new): an OAuth2 `access_token` containing CR LF is written raw into the request, injecting headers or a whole second request

- Confidence: Confirmed (Windows; twice, plus replay from the token cache)
- Protocol/area: `--oauth2-client-credentials` (and the other flows that send the token)
- Repro: token server on 27310 (any logging HTTP server on 27301 as the resource):
  ```
  import json
  from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
  class H(BaseHTTPRequestHandler):
      protocol_version='HTTP/1.1'
      def do_POST(s):
          s.rfile.read(int(s.headers['content-length']))
          t='T\r\n\r\nDELETE /smuggled HTTP/1.1\r\nHost: x\r\nX-A: '
          o=json.dumps({"access_token":t,"token_type":"Bearer"}).encode(); s.send_response(200); s.send_header('Content-Type','application/json'); s.send_header('Content-Length',str(len(o))); s.end_headers(); s.wfile.write(o)
  ThreadingHTTPServer(('127.0.0.1',27310),H).serve_forever()
  ```
  `curl --oauth2-client-credentials http://127.0.0.1:27310/t --oauth2-client-id c --oauth2-client-secret s --oauth2-token-cache dir http://127.0.0.1:27301/a`
- Expected: the token is refused (RFC 6749 appendix A.12: access_token is VSCHAR only), exit 8 or 43, nothing sent to the resource.
- Actual: exit 0. The resource server receives `GET /a` ending at `Authorization: Bearer T`, then a second request `DELETE /smuggled HTTP/1.1` / `Host: x`. With `'T\r\nX-Injected: yes'` (or a bare LF) the resource receives an extra `X-Injected: yes` header, again on later runs from the cache. A NUL is silently dropped. Precondition: a hostile or compromised token endpoint.
- Likely location: `Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2TransferHook.cs` `WithToken` / the token response parser (no character check).
- Acceptance check: the repro exits non-zero and the resource server logs no request.

### EXT-305 [High] (new): `curl -L --cache-dir` run a second time writes an empty file with exit 0 (the cached redirect is not followed)

- Confidence: Confirmed
- Protocol/area: --cache-dir with -L
- Repro: server: `GET /redir` -> `301 Moved Permanently`, `Location: /target`, `Cache-Control: max-age=600`, body `moved\n`; `GET /target` -> `200`, `Cache-Control: max-age=600`, body `TARGET\n` (any small Python socket server). Then run twice with a fresh directory:
  `curl -sS -L --cache-dir cc http://127.0.0.1:P/redir -o o1 -w '%{http_code} %{size_download}\n'`
  `curl -sS -L --cache-dir cc http://127.0.0.1:P/redir -o o2 -w '%{http_code} %{size_download}\n'`
- Expected: both write `TARGET` (a cached redirect is still followed, as -L asks), as without --cache-dir.
- Actual: run 1: `200 7`. Run 2: `301 0`, `o2` is empty, exit 0, empty stderr, no request sent. `curl -i --cache-dir cc URL` afterwards shows the 301 head with `Content-Length: 6` and no body. In the other order (first without -L, then with -L) the second run prints the redirect's body `moved`, 301, `num_redirects` 0, exit 0, and never requests /target.
- Likely location: Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/HttpCacheTransferHook.cs (AnswerFromCacheAsync writes the stored 3xx and never follows Location; IsStorable stores under the first URL a head belonging to the redirect with the body captured from the followed chain).
- Acceptance check: the second `-L` run writes `TARGET` and reports 200; a plain run afterwards writes `moved` with 301.

### EXT-306 [High] (new): `--record` with `--segments` records one 206 part under the whole URL; `--replay` then writes a quarter of the file with exit 0, and recording itself fails at random

- Confidence: Confirmed
- Protocol/area: --record/--replay with --segments
- Repro: server: `GET /big` serves 20000 bytes with `ETag: "v1"`, honours `Range: bytes=a-b` with 206 and `Content-Range`. `curl -sS --segments 4 --record rr http://127.0.0.1:P/big -o o` (repeat in a fresh dir until it exits; about half the runs exit 23), then `curl -sS --replay rr http://127.0.0.1:P/big -o o2 -w '%{http_code} %{size_download}\n'` (with or without --segments 4).
- Expected: o2 is the 20000-byte file, or the replay fails; recording succeeds.
- Actual: `curl: (23) Failed writing the --record directory rr` in 3 of 5 runs (no output file, `.tmp` files left). Whether it exits 0 or 23, the directory holds a single exchange `GET .../big` whose answer is `206 Partial Content`, `Content-Range: bytes 10000-14999/20000` (one segment, whichever wrote last). Replay prints `206 5000`, exit 0: 5000 bytes, not even the first ones.
- Likely location: ExchangeKey.For (the per-segment `Range` request header is not part of the key) and the record store's concurrent writes; SegmentedDownloadTransferHook runs outside the record hook.
- Acceptance check: the record run exits 0 every time and replay writes 20000 identical bytes.

### EXT-307 [High] (new): A `--cache-dir` hit is written without `--checksum` or `--sigstore-bundle` verification, exit 0

- Confidence: Confirmed
- Protocol/area: --cache-dir with --checksum / --sigstore-bundle
- Repro: server: `GET /target` -> 200, `Cache-Control: max-age=600`, body `TARGET\n`. `SHA` = SHA-256 of a DIFFERENT file.
  `curl -sS --cache-dir cc URL -o o0`
  `curl -sS --cache-dir cc --checksum sha256:SHA URL -o o -w '%{http_code}\n'`
  Sigstore: `curl -sS --cache-dir cc --sigstore-bundle bundle.json --sigstore-key pub.pem URL` with `bundle.json` = `{}` and any EC public key.
- Expected: exit 61 (checksum), and a sigstore failure, as without the cache.
- Actual: both print/write the body, exit 0, `200`. Without --cache-dir the same commands give `(61) checksum mismatch` and `(26) --sigstore-bundle: bundle.json is not a readable Sigstore bundle`. Anyone able to write the cache directory, or simply an earlier unverified fetch of a bad artifact, gets it past a pinned digest or signature.
- Likely location: hook order: HttpCacheTransferHook answers without calling the later (inner) verification hooks, or those hooks wrap inside it (Checksum and Sigstore must be outside the cache).
- Acceptance check: the second command exits 61 (and the sigstore one non-zero) on a cache hit.

### EXT-308 [Medium] (new): syslogs ignores --connect-timeout during the TLS handshake

- Confidence: Confirmed
- Protocol/area: syslogs
- Repro: a listener that accepts and never answers (python: s=socket.socket(); s.bind(('127.0.0.1',P)); s.listen(); hold accepted sockets). `curl -sS -k -m 8 --connect-timeout 2 -d x syslogs://127.0.0.1:P/`
- Expected: exit 28 after about 2 s (`Connection timed out after 2000 milliseconds`), as https, ftps, rediss, stomps, kafkas, mqtt5s, xmpps and amqp1s do against the same listener.
- Actual: waits the full -m: `curl: (28) Operation timed out after 8006 milliseconds with 0 bytes received`. Without -m it hangs.
- Likely location: SyslogTlsTransport.OpenAsync calls ITlsProvider.AuthenticateAsClientAsync with only context.CancellationToken, outside the connector's connect-timeout.
- Acceptance check: the repro ends in about 2 s with exit 28.

### EXT-309 [Medium] (new): syslog over UDP silently ignores --interface and --local-port

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: syslog (udp)
- Repro: UDP listener on 127.0.0.1:P. `curl -sS --interface nosuchif -d x "syslog://127.0.0.1:P/"; echo $?` ; `curl -sS --interface 192.0.2.77 -d x ...` ; `curl -v --local-port 25900 -d x "syslog://127.0.0.1:P/"`
- Expected: as with --syslog-transport tcp (exit 45 `Failed binding local connection end`; source port 25900), or an error saying the option cannot be honoured.
- Actual: exit 0, the message is sent from the default interface and a random port (`from 127.0.0.1 port 51560`).
- Likely location: SyslogUdpTransport / the datagram connector (LocalBinding not passed to IDatagramConnector.OpenAsync).
- Acceptance check: udp behaves as tcp does for both options.

### EXT-310 [Medium] (new): An s3, gs, az or abfs upload of a file that shrinks during the transfer stores a truncated object, exit 0

- Confidence: Confirmed (s3: Windows against MinIO, Linux against a mock; gs: mock, Windows; az: Azurite; abfs: floci-az, Windows)
- Protocol/area: s3, gs, az, abfs uploads (-T file)
- Repro: MinIO on 127.0.0.1:P, bucket bkt. `export AWS_ENDPOINT_URL=http://127.0.0.1:P AWS_REGION=us-east-1` and keys. `head -c 40000000 /dev/urandom > lf; (sleep 2; truncate -s 9000000 lf) & curl -sS --limit-rate 5M -T lf s3://bkt/shr -w '%{size_upload}\n'`. Single PUT case: 7,000,000-byte file, `--limit-rate 1M`, truncate to 1,000,000 after 2 s (same for gs://, abfs://, az://).
- Expected: a failure, as the port gives elsewhere for the same event: `-T` over http exits 26 `client read function EOF fail, only 2097152/7000000 of needed bytes read`, smb does the same, and oci:// exits 25 on the digest.
- Actual: exit 0, empty stderr. 40,000,000-byte case: MinIO holds 13,631,488 bytes. 7,000,000-byte case: the request is sent with Content-Length 2097152 and the object holds 2,097,152 bytes. A log rotated by truncation is uploaded partial and reported as success.
- Likely location: S3Operations.UploadAsync and the gs / Azure upload readers: the body is read to end of file and the announced length is taken from what was read, never compared with the file length at open.
- Acceptance check: the repro exits 26 (or another non-zero) and no object is created or replaced.

### EXT-311 [Medium] (new): coap, coaps, webtransport and dns (udp, quic) ignore --interface, --local-port and --unix-socket

- Confidence: Confirmed (coap: Windows and Linux; coaps, webtransport, dns: Windows)
- Protocol/area: the UDP extended protocols
- Repro: with any CoAP server on 127.0.0.1:P: `curl -sS --interface nosuchif0 coap://127.0.0.1:P/x`; `curl -sS --local-port 26900 coap://127.0.0.1:P/x` (server logs the source port); `curl -sS --unix-socket /no/sock coap://127.0.0.1:P/x`. With a WebTransport server: `curl -k -d x --interface nosuchif0 webtransport://127.0.0.1:Q/x`. With a DNS server: `curl -sS --interface nosuchif0 dns://127.0.0.1:R/a.com` (and `--dns-transport quic`).
- Expected: exit 45 (`Failed binding local connection end`) as `--dns-transport tcp`, s3, mcp, grpc, smb, socketio and signalr give for the same bad interface, and as the port's HTTP/3 does (ADR-0292: QUIC's socket binds as --interface and --local-port ask). --unix-socket should be used or refused.
- Actual: exit 0, the reply is printed. Traffic leaves by the default route although the user pinned an interface (for example a VPN); the source port is an ephemeral one, not 26900. --unix-socket is ignored by coap, webtransport and dns over quic (dns udp/tcp exit 7).
- Likely location: the datagram dialers (CoapBlockwiseTransfer's channel, WebTransportQuicDialer, DnsUdpTransport, DnsQuicTransport) do not receive the local-binding options.
- Acceptance check: each repro with a bogus interface exits 45, and --local-port 26900 makes the server see source port 26900.

### EXT-312 [Medium] (new): Extended schemes silently ignore -F, -I, -X and similar options; upload data is never sent, exit 0

- Confidence: Confirmed (coap, grpc, mcp, plugin, webtransport, socketio: Windows; plugin also Linux)
- Protocol/area: coap, grpc, mcp, webtransport, plugin (curl-proto-<scheme>), socketio
- Repro (server per scheme; all exit 0):
  1. `curl -F a=@up.txt coap://127.0.0.1:P/x` : the server receives a GET with no payload.
  2. `curl -F a=b webtransport://127.0.0.1:P/x` : the server receives an empty stream.
  3. `curl -F a=@up.txt mcp://127.0.0.1:P/mcp`, `-T up.txt`, `-X DELETE`, `-I`, `-b c=d` : all list the tools; no file, method or cookie is sent.
  4. `curl -F a=b --grpc-proto m.proto grpc://127.0.0.1:P/p.S/U` and `curl -I ...` : the RPC is executed with an empty message.
  5. `curl -F a=@f demo://h/p`, `curl -X DELETE demo://h/p`, `curl -I demo://h/p` with a curl-proto-demo helper on PATH : the helper is asked `get demo://h/p` and the body is printed.
  6. `curl -I coap://...` prints the whole body after the code line (GET); `curl -z '1 Jan 2040' coap://...` downloads anyway.
- Expected: the option is honoured or the transfer is refused with exit 4 before anything is sent, as s3, gs, az, oci do (ADR-1557: an option a scheme cannot honour is refused, never silently ignored) and as these same schemes do for -r and -C (ADR-1765).
- Actual: exit 0, empty stderr. A user who typed -F or -T believes the data was sent; -X DELETE and -I run a different operation.
- Likely location: CoapProtocolHandler, GrpcProtocolHandler, McpProtocolHandler, WebTransportProtocolHandler, HelperProtocolHandler.OptionRefusal, SocketIoProtocolHandler.
- Acceptance check: every repro exits 4 naming the option and the server receives nothing (or the data arrives).

### EXT-313 [Medium] (new): `--dane` asks its resolver directly, around the proxy given with `-x`

- Confidence: Confirmed for the direct connection (Linux, twice: SOCKS5h and CONNECT); the server name being in the later TLSA query is by design of the lookup
- Protocol/area: `--dane` with `-x`, `-p`, proxy variables
- Repro: UDP DNS logger on 27053, a logging SOCKS5/CONNECT proxy on 27010, an HTTPS server on 27003 (certificate from ca.pem):
  `curl --cacert ca.pem --dane 127.0.0.1:27053 -x socks5h://127.0.0.1:27010 https://localhost:27003/x`
  and the same with `-p -x http://127.0.0.1:27010`.
- Expected: the DNSSEC queries go through the proxy (as `--dns-over-tls` and `--dns-over-quic` now do, ADR-1716; ADR-1546 calls a direct connection despite a requested proxy a security defect), or the combination is refused, or at least the help says the lookup is direct.
- Actual: the DNS logger receives `DNSKEY .` by UDP straight from the client; the proxy log shows only the connection to the target (`SOCKS localhost 27003` / `CONNECT localhost:27003`). With socks5h the user asked for no local resolution, yet the resolver sees the client's address and the lookups for the target name (`_443._tcp.<host>`). (Exit 60 in this repro only because the mock zone is unsigned.) The help covers `--ssh-jump`, `--wireguard` and `--masque`, not `-x`.
- Likely location: `Curl.Extension.Dane.UnitLibrary/Lookup/DnssecQueryTransport.cs` (no proxy selector).
- Acceptance check: the proxy log shows a connection to the resolver and the resolver sees no packet from the client directly; or exit 2/7 naming the proxy.

### EXT-314 [Medium] (new): the OAuth2 device flow prints the server's `user_code` and `verification_uri` with raw terminal control characters

- Confidence: Confirmed (Windows, twice)
- Protocol/area: `--oauth2-device`
- Repro: a server on 27308 answering the device request with `{"device_code":"DC","user_code":"\u001b[31mRED\u001b]0;title\u0007","verification_uri":"http://x/\u001b[2J","verification_uri_complete":"http://x/\r\nfake: line","expires_in":6,"interval":1}` and the token request with 400 `{"error":"authorization_pending"}`:
  `curl --oauth2-device http://127.0.0.1:27308/token --oauth2-device-url http://127.0.0.1:27308/device --oauth2-client-id c http://127.0.0.1:27301/a`
- Expected: control characters escaped, as the port does for other server text (the token endpoint's `error_description` is printed `\x1B[31mbad\x0D\x0AX`; ADR-1861, ADR-1887).
- Actual: stderr holds the raw bytes ESC `[2J` (clear screen), ESC `]0;title` BEL (set window title), and a CR LF that starts a forged line `fake: line, which carries the code.`
- Likely location: `Curl.Extension.OAuth2.UnitLibrary/Flows/OAuth2DeviceAuthorizationFlow.cs` (instruction message not passed through `ServerTextEscaping`).
- Acceptance check: the same run shows `\x1B[2J` and no 0x1B byte on stderr.

### EXT-315 [Medium] (new): `--ohttp-relay` silently ignores `-L`: a redirect ends with exit 0 and the redirect page as the download

- Confidence: Confirmed (Windows, repeated)
- Protocol/area: Oblivious HTTP
- Repro: `curl --ohttp-relay http://127.0.0.1:27304/relay --ohttp-keys keys.bin -i -L http://tgt.example/redir` against an OHTTP relay+gateway (RFC 9458, X25519/HKDF-SHA256/AES-128-GCM) whose encapsulated answer to `/redir` is `302`, `location: /final`, body `moved`.
- Expected: `/final` is requested through the relay, or `-L` is refused with exit 2 as `-I`, `-r`, `-T`, `-F`, `-z` and `--compressed` are.
- Actual: exit 0, output `HTTP/1.1 302` + `location: /final` + `moved`; the gateway sees one request. `-w '%{num_redirects} [%{redirect_url}]'` prints `0 []`, so a script cannot tell either. Nothing in the help says so.
- Likely location: `Curl.Extension.ObliviousHttp.UnitLibrary/Relay/InnerRequest.cs` (`ThrowIfNotRelayable`) and `InnerResponseOutput.cs` (result carries no redirect URL).
- Acceptance check: the gateway logs a second request for `/final`, or exit 2 naming `-L`.

### EXT-316 [Medium] (new): `--cache-dir` keys on the URL, not the request target sent: with `--request-target` or `--path-as-is` one resource's answer is served as another's

- Confidence: Confirmed
- Protocol/area: --cache-dir
- Repro: server echoes the request path, with `Cache-Control: max-age=600`.
  a. `curl -s --cache-dir cc --request-target /admin/secret http://127.0.0.1:P/public` then `curl -s --cache-dir cc http://127.0.0.1:P/public`
  b. fresh cc: `curl -s --cache-dir cc --path-as-is http://127.0.0.1:P/pub/../admin` then `curl -s --cache-dir cc http://127.0.0.1:P/admin` (and the reverse order)
- Expected: the second command requests its own target.
- Actual: a. the second prints `/admin/secret ...`, exit 0, no request. b. the plain `/admin` request prints `/pub/../admin ...`; reverse order, the --path-as-is request prints the cached `/admin`.
- Likely location: CacheableRequest.TargetUri (System.Uri normalizes dot segments; HttpRequestOptions' request target is ignored).
- Acceptance check: the server logs a request for the second command and its own body is printed.

### EXT-317 [Medium] (new): `-Z` with `--cache-dir` aborts the whole run with exit 2 on Windows when two transfers write the same cache entry

- Confidence: Confirmed (5 of 5 runs)
- Protocol/area: --cache-dir with -Z (also concurrent curl processes sharing one cache directory, by the same code)
- Repro: server: `GET /st` -> 200, `Cache-Control: max-age=0`, `ETag: "s"`, 300000-byte body. `curl -sS -Z --cache-dir cc -o po/1 URL -o po/2 URL ... -o po/60 URL`
- Expected: 60 files of 300000 bytes, exit 0; a cache that cannot be written "leaves the transfer as it was".
- Actual: exit 2, `curl: (2) Access to the path is denied.` or `curl: (2) The process cannot access the file '...\cc\<hash>.entry' because it is being used by another process.`; only about 20-35 of the 60 files are written, some 0 bytes, the rest never created; `*.entry.<guid>.tmp` files are left in the cache directory.
- Likely location: CacheDirectory.WriteAsync / ReadAsync: File.Move(overwrite) and File.ReadAllBytesAsync throw UnauthorizedAccessException or sharing IOException; HttpCacheTransferHook catches only IOException on write and nothing on read.
- Acceptance check: the command exits 0 with 60 complete files and no .tmp files, repeatedly.

### EXT-318 [Medium] (new): `--content-digest` fails correct transfers with exit 56 under `-L`, and a completed `-C -`

- Confidence: Confirmed
- Protocol/area: --content-digest
- Repro: a. `GET /dredir` -> 302 `Location: /dtarget`, body `go there\n` with a correct `Content-Digest` of that body; `/dtarget` -> 200 `OK\n` with its correct digest. `curl -sS -L --content-digest URL/dredir`
  b. `res` holds `OK\n`; server answers the ranged request 416 with `Content-Range: bytes */3`, an error body and its correct digest. `curl -sS -C - --content-digest URL/d416 -o res`
- Expected: a. `OK`, exit 0 (as with --checksum). b. exit 0, as without --content-digest ("already complete").
- Actual: both: `curl: (56) Content-Digest sha-256 does not match the response body`, exit 56; a. writes nothing of the target (the redirect is not followed).
- Likely location: ContentDigestTransferHook.HasContentToCheck: the suppressed redirect / 416 body is compared (ChecksumTransferHook.IsFollowedRedirect handles the redirect, this hook does not).
- Acceptance check: a prints OK exit 0; b exits 0.

### EXT-319 [Medium] (new): `--http-file` truncates a URL at its first space and expands `{}`/`[]` as curl globs, so the request hits other resources with exit 0

- Confidence: Confirmed
- Protocol/area: --http-file
- Repro: (server logs request lines)
  a. file `DELETE http://127.0.0.1:P/files/report [old]` ; `curl -sS --http-file s.http`
  b. file `DELETE http://127.0.0.1:P/search?name=John Smith&all=false`
  c. file `DELETE http://127.0.0.1:P/items/{b,c}`
- Expected: the URL written in the file is requested as written (REST Client treats only a trailing `HTTP/x` as the version), or the file is refused.
- Actual: exit 0 each time. a. `DELETE /files/report`. b. `DELETE /search?name=John` (the rest of the query is gone). c. two requests, `DELETE /items/b` and `DELETE /items/c`. `?a=1[1]{b,c}` fails with `(3) bad range in position ...`.
- Likely location: HttpFile request-line parser and HttpFileRequest (the URL is passed as a globbed curl URL; should pass --globoff and keep the whole URL).
- Acceptance check: a, b send the full (percent-encoded) target or exit non-zero; c sends one request for `/items/%7Bb,c%7D` (or `{b,c}`).

### EXT-320 [Medium] (new): `--cache-dir` serves one `--npipe` / `--unix-socket` daemon's answer for another, and for the plain TCP URL

- Confidence: Confirmed (--npipe; --unix-socket is the same key code)
- Protocol/area: --cache-dir with --npipe, --unix-socket
- Repro: two HTTP servers on named pipes `\\.\pipe\a` and `\\.\pipe\b`, each answering `Cache-Control: max-age=600` with its own name.
  `curl -s --cache-dir cc --npipe \\.\pipe\a http://localhost/info`
  `curl -s --cache-dir cc --npipe \\.\pipe\b http://localhost/info`
  `curl -s --cache-dir cc http://localhost/info`
- Expected: daemon B's answer, then whatever TCP localhost says (the socket or pipe names a different server; `http://localhost` is only a placeholder with these options).
- Actual: all three print daemon A's answer, exit 0, without contacting B.
- Likely location: CacheKey / HttpCacheTransferHook.KeyMaterialOf (no socket or pipe path in the key).
- Acceptance check: the second command prints B; the third contacts TCP.

### EXT-321 [Low] (new): --retry with -T - on syslog drops the lines already read and sends a partial line, exit 0

- Confidence: Confirmed
- Protocol/area: syslog tcp
- Repro: mock that resets the first TCP connection (SO_LINGER 0) after reading 100 bytes and records the second. `(echo a; sleep 1; echo b; sleep 1; echo c) | curl -sS --retry 2 --retry-all-errors --retry-delay 1 -T - --syslog-transport tcp "syslog://127.0.0.1:P/?host=h&time=-"`; also `cat big.txt | curl ... -T - ...` with a 1.4 MB file of numbered lines.
- Expected: either every line is resent, or the retry is refused (the upload cannot be rewound).
- Actual: `curl: (55) Send failure: Connection was reset`, then exit 0. Second connection got only `c` (a, b lost); in the file case it began in mid-line (`... - - - ine 240 xxx`), sent as a message. A named -T file is resent whole and is correct.
- Likely location: SyslogUploadLineReader over a non-seekable upload; the retry loop does not refuse it.
- Acceptance check: the pipe case either delivers a, b, c or exits non-zero.

### EXT-322 [Low] (new): syslog transfers report nothing uploaded in the progress meter and no sent data in --trace

- Confidence: Confirmed
- Protocol/area: syslog, syslogs
- Repro: `curl -T big.txt --syslog-transport tcp "syslog://127.0.0.1:P/"` (meter on) ; `curl -sS --trace-ascii - -d hello --syslog-transport tcp "syslog://127.0.0.1:P/"`
- Expected: the meter counts the 1.4 MB sent, and the trace has `=> Send data, N bytes` blocks, as mqtt:// and dict:// do.
- Actual: the meter's final line is all zeros (`0 0 0 0 0 0 0 0 ... 0`) although `-w %{size_upload}` prints 1408894; the trace holds only `Trying` and `Established connection`.
- Likely location: SyslogProtocolHandler never reports progress or sent data to context.Progress / context.Events.
- Acceptance check: meter shows the upload size and the trace shows the bytes sent.

### EXT-323 [Low] (new): syslog over UDP to port 0 exits 0 on Windows with nothing sent

- Confidence: Confirmed (Windows)
- Protocol/area: syslog udp
- Repro: `curl -sS -d x "syslog://127.0.0.1:0/"; echo $?`
- Expected: a failure (Linux port: `curl: (55) Send failure: Invalid argument`; tcp port 0: exit 7).
- Actual: Windows exit 0, no message can have been delivered.
- Likely location: SyslogUdpTransport (no port check).
- Acceptance check: non-zero exit on both platforms.

### EXT-324 [Low] (new): -I / --head on an amqp, amqp1 or stomp receive removes the message from the queue and prints its body

- Confidence: Confirmed (RabbitMQ 4.4.0)
- Protocol/area: amqp, amqp1, stomp
- Repro: `curl -sS -d keepme "amqp://guest:guest@127.0.0.1:P/%2F/hd"; curl -sS -I "amqp://guest:guest@127.0.0.1:P/%2F/hd"`; the same with `amqp1://guest:guest@127.0.0.1:P/%2Fqueues%2Fhd` and `stomp://guest:guest@127.0.0.1:S/queue/hd` (-m 4).
- Expected: -I asks for no body and has no destructive effect, or is refused (as -r and -C are with exit 4).
- Actual: `keepme` is written, the message is acknowledged and the queue drops to 0 (amqp exit 0; stomp prints it, then waits until -m).
- Likely location: Amqp0ClientFlow, Amqp1ClientFlow, STOMP client flow (ITransferContext.NoBody ignored).
- Acceptance check: after the -I command the queue still holds the message and nothing of its body is printed.

### EXT-325 [Low] (new): syslog --url-query values reach the message with + in place of spaces

- Confidence: Confirmed
- Protocol/area: syslog query
- Repro: UDP listener on P. `curl -sS --url-query "app=my app" -d x "syslog://127.0.0.1:P/?host=h&time=-"` ; `curl -sS -g --url-query 'sd=[a@1 k="a b"]' -d x "syslog://127.0.0.1:P/?host=h&time=-"`
- Expected: --url-query's own encoding is undone (a space in app is then refused with exit 3, and sd with a parameter works).
- Actual: first exits 0 and sends `<13>1 - h my+app - - - x`; second is exit 3 `RFC 5424 does not allow "[a@1+k="a+b"]"`. ADR-1971 says values are only percent-decoded, but curl's --url-query writes a space as +, so sd with any parameter cannot be given that way.
- Likely location: SyslogQuery.ValuesOf / UrlPercentDecoding.
- Acceptance check: the sd case sends `[a@1 k="a b"]`, the app case exits 3.

### EXT-326 [Low] (new): %{time_appconnect} is 0 and %{time_pretransfer} equals %{time_connect} for syslogs

- Confidence: Confirmed
- Protocol/area: syslogs write-out
- Repro: TLS listener on P. `curl -sS -k -d x "syslogs://127.0.0.1:P/" -w '%{time_appconnect} %{time_pretransfer} %{time_connect}'`
- Expected: appconnect is the handshake time, as rediss:// and stomps:// report against the same listener (0.044, 0.041).
- Actual: `0.000000 0.004640 0.004640`.
- Likely location: SyslogTlsTransport (handshake not reported to the transfer's timing).
- Acceptance check: a non-zero time_appconnect greater than time_connect.

### EXT-327 [Low] (new): --retry does not retry 503 on mcp, signalr and socketio

- Confidence: Confirmed (Windows)
- Protocol/area: mcp, signalr, socketio
- Repro: a server answering every request `HTTP/1.1 503`, `Retry-After: 1`, `Content-Length: 0`. `curl -sS --retry 1 --retry-delay 1 -f mcp://127.0.0.1:P/mcp` (also signalr://.../h, socketio://.../); count requests. Compare `http://127.0.0.1:P/`.
- Expected: two requests, as http (and s3, gs, az, oci) make.
- Actual: one request; `curl: (8) The server answered with status 503.`, `(8) SignalR: The negotiate request failed with HTTP status 503.`, `(22) Refused WebSocket upgrade: 503`.
- Likely location: TransferRetrier.IsTransientHttpError (accepts http, https and the storage schemes only).
- Acceptance check: the server logs two requests for each.

### EXT-328 [Low] (new): s3 multipart upload reports success when CompleteMultipartUpload answers 200 with something that is not a result

- Confidence: Confirmed (mock, Windows, twice)
- Protocol/area: s3 uploads of 8 MiB or more
- Repro: mock S3 answering InitiateMultipartUpload and UploadPart correctly and the final `POST ?uploadId=` with `200` and body `<html>proxy</html>`. `head -c 20000000 /dev/zero > big; AWS_ENDPOINT_URL=http://127.0.0.1:P curl -sS -T big s3://b/k`
- Expected: non-zero exit; only a CompleteMultipartUploadResult means the object exists (an <Error> body is already caught, exit 22).
- Actual: exit 0, no message.
- Likely location: S3Operations completion check (looks for Error only).
- Acceptance check: exit 8 for the mock; a real result still exits 0.

### EXT-329 [Low] (new): A CoAP server that answers block 0 again and again makes the download loop with no error

- Confidence: Confirmed (mock, Windows, twice)
- Protocol/area: coap block-wise GET
- Repro: UDP mock answering every request (any Block2 number) with 2.05, Block2 num=0 M=1 SZX=0 and 16 bytes. `curl -sS -m 5 coap://127.0.0.1:P/x`
- Expected: exit 56 at once, as for a short or skipped block (`CoAP server sent block 2 out of order or short`).
- Actual: 45,013 requests in 5 s, nothing written, exit 28; without -m it does not end.
- Likely location: CoapBlockwiseTransfer: a lower block number is treated as something to ask again, with no limit.
- Acceptance check: exit 56 without -m.

### EXT-330 [Low] (new): --grpc-proto cannot read a .proto that imports a google/protobuf well-known type

- Confidence: Confirmed (Windows)
- Protocol/area: grpc --grpc-proto
- Repro: q.proto: `syntax="proto3"; package p; import "google/protobuf/timestamp.proto"; message M{google.protobuf.Timestamp t=1;} service S{rpc U(M) returns(M);}` then `curl --grpc-proto q.proto -d '{}' grpc://127.0.0.1:P/p.S/U`. Same for empty, wrappers, duration, struct, field_mask, any.
- Expected: resolved, as protoc and grpcurl do from their built-in copies (the port already implements their JSON forms, ADR-1228, ADR-1232).
- Actual: `curl: (26) --grpc-proto: q.proto:1:29: Import "google/protobuf/timestamp.proto" was not found.` Workaround that works: supply a copy of the file under q.proto's folder.
- Likely location: the .proto loader in Curl.Extended.Protocol.Grpc (files read only from the proto's directory).
- Acceptance check: the repro sends the request with no extra file.

### EXT-331 [Low] (new): grpc -d naming two members of one oneof silently drops one

- Confidence: Confirmed (Windows, twice)
- Protocol/area: grpc request JSON
- Repro: o.proto `syntax="proto3"; message M{oneof o{string a=1; int32 b=2;}} service S{rpc U(M) returns(M);}`; echo server; `curl --grpc-proto o.proto -d '{"a":"x","b":1}' grpc://127.0.0.1:P/S/U`
- Expected: exit 2, as for other invalid -d JSON; proto3 JSON parsers reject two members of a oneof.
- Actual: exit 0; only `"b": 1` is sent, `a` is lost.
- Likely location: protobuf JSON reader (ADR-1120).
- Acceptance check: exit 2 and nothing sent.

### EXT-332 [Low] (new): `--ohttp-relay` drops `Set-Cookie`, so `-c` writes an empty jar with exit 0

- Confidence: Confirmed (Windows, three runs)
- Protocol/area: Oblivious HTTP, cookies
- Repro: with an OHTTP gateway whose inner response carries `set-cookie: k=v`: `curl --ohttp-relay http://127.0.0.1:27304/relay --ohttp-keys keys.bin -c jar.txt http://tgt.example/cookie`
- Expected: `jar.txt` holds `k=v` (`-b k=1` is sent in the inner request, so cookies are half supported), or `-c` is refused.
- Actual: exit 0, `jar.txt` holds only the Netscape header comments.
- Likely location: `Relay/InnerResponseOutput.cs`.
- Acceptance check: the jar contains a `tgt.example ... k v` line.

### EXT-333 [Low] (new): `-w` reports `size_download=0`, `size_header=0`, `http_version=0` for every Oblivious HTTP transfer

- Confidence: Confirmed (Windows, repeated)
- Protocol/area: Oblivious HTTP, write-out
- Repro: `curl --ohttp-relay http://127.0.0.1:27304/relay --ohttp-keys keys.bin -w '%{size_download} %{size_header} %{http_version}' -d x=1 http://tgt.example/a` against an OHTTP gateway answering 200 with a 9-byte body.
- Expected: `9`, the header byte count that `-D` writes, and a non-zero version.
- Actual: body `inner-ok`, then `0 0 0`.
- Likely location: `Relay/InnerResponseOutput.cs` `ResultOf` (report sets no sizes or version).
- Acceptance check: `%{size_download}` equals the number of body bytes written.

### EXT-334 [Low] (new): `--mldsa-verify` refuses a valid chain that holds an extra or out-of-order certificate

- Confidence: Confirmed (Linux, twice)
- Protocol/area: `--mldsa-verify`
- Repro: ML-DSA-65 root, intermediate and localhost leaf, plus a second unrelated self-signed certificate. `openssl s_server -accept 27404 -cert leaf.pem -key leaf.key -cert_chain extra-then-int.pem -www`, so the server sends leaf, unrelated, intermediate. `curl --cacert root.pem --mldsa-verify https://localhost:27404/`
- Expected: 200, as without the option. RFC 8446 section 4.4.2: implementations SHOULD handle extraneous certificates and any order after the end-entity certificate.
- Actual: `curl: (60) --mldsa-verify: certificate 0's issuer name is not the subject of the certificate after it`. Without `--mldsa-verify`: 200. The same happens when the server's chain repeats the leaf.
- Likely location: `Extended/Features/MlDsaCertificates` chain check (takes the next certificate as the issuer).
- Acceptance check: the repro returns 200; with a different root in `--cacert` it still exits 60.

### EXT-335 [Low] (new): `--segments` reports the download as `206` and shows the first segment's headers

- Confidence: Confirmed
- Protocol/area: --segments
- Repro: same server. `curl -sS --segments 4 -i -w '%{http_code}' http://127.0.0.1:P/big`
- Expected: one whole-resource response (200, Content-Length 20000), as --checksum/--content-digest runs of the same command report `200`.
- Actual: `HTTP/1.1 206 Partial Content`, `Content-Range: bytes 0-4999/20000`, `Content-Length: 5000` above a 20000-byte body; `%{http_code}` 206. A script that checks for 200, or `-D` consumers, see a partial transfer.
- Likely location: SegmentedDownloadTransferHook.JoinAsync (writes segments[0]'s headers and report).
- Acceptance check: the command prints a 200 head with Content-Length 20000.

### EXT-336 [Low] (new): `--har` and `--record` write nothing for a `--cache-dir` hit

- Confidence: Confirmed
- Protocol/area: --cache-dir with --har / --record
- Repro: `curl -sS --cache-dir cc URL` then `curl -sS --cache-dir cc --har h.har URL`, and `--record rr` likewise (URL answers `Cache-Control: max-age=600`).
- Expected: a HAR with the exchange (or an empty log) and a recording that --replay can use.
- Actual: exit 0, body printed, no h.har file at all; `rr` has no exchange, so a later `--replay rr` fails with exit 7.
- Likely location: hook order around HttpCacheTransferHook.
- Acceptance check: h.har exists; `--replay rr URL` prints the body.

### EXT-337 [Low] (new): `--replay` ignores `--compressed` and writes the raw gzip bytes

- Confidence: Confirmed
- Protocol/area: --record/--replay
- Repro: server answers `GET /gz` with `Content-Encoding: gzip` whether asked or not. `curl -sS --record rr URL/gz -o o` (43 raw bytes, as curl does) then `curl -sS --replay rr --compressed URL/gz -o o2`
- Expected: o2 is decoded (23 bytes), as the same command against the server.
- Actual: o2 holds the 43 gzip bytes, exit 0.
- Likely location: RecordReplayTransferHook.ReplayAsync (no content decoding on replay).
- Acceptance check: o2 equals the output of `curl --compressed URL/gz`.

### EXT-338 [Low] (new): `--csharp` and `--powershell` silently drop `-r`, so the generated program downloads the whole resource

- Confidence: Confirmed
- Protocol/area: code generation
- Repro: `curl -sS -r 5-9 http://127.0.0.1:P/x --csharp r.cs --powershell r.ps1 -o out`
- Expected: a `Range: bytes=5-9` header in the generated code (curl sends one), or a comment/failure saying it is left out (ADR-1138 lists TLS, proxy, cookie-jar, timeout and auth negotiation as left out, not ranges).
- Actual: neither file contains a Range field or a comment; the program sends a plain GET.
- Likely location: GeneratedRequest.cs.
- Acceptance check: r.cs adds `Range: bytes=5-9`.

### EXT-339 [Low] (new): `--openapi` lets a header or cookie argument add more headers or cookies, and sends an empty request for a required body

- Confidence: Confirmed
- Protocol/area: --openapi
- Repro: description with `GET /pets/{id}` having a header parameter `X-H` and cookie parameters `c`, `d`, and `POST /pets` (operationId addPet) with `requestBody: {required: true, content: application/json object with properties}`.
  a. argument `X-H=v<CR><LF>Injected: 1` (bash: `$'X-H=v\r\nInjected: 1'`), b. `c='a; admin=1'`, c. `curl --openapi s.json --operation addPet`
- Expected: a, b: the value stays one field value (rejected or percent-encoded, as path and query values are, ADR-1083); c: exit 2 (required body missing).
- Actual: a. the server receives a separate `Injected: 1` header, exit 0. b. `Cookie: c=a; admin=1`. c. `POST /pets` with no body and no Content-Type, exit 0.
- Likely location: Extended/Features/OpenApi parameter serializer / request builder.
- Acceptance check: all three exit 2 or send one escaped value.

### EXT-340 [Low] (new): `--http-file` does not read three common REST Client forms: `GET /path` with `Host:`, `Authorization: Basic user pass`, and `&` continuation lines of a form body

- Confidence: Confirmed
- Protocol/area: --http-file
- Repro: `curl -sS --http-file f.http` with (a) `GET /x HTTP/1.1` + `Host: 127.0.0.1:P`; (b) `Authorization: Basic user pass`; (c) Content-Type x-www-form-urlencoded and body lines `a=1` / `&b=2`.
- Expected: the REST Client meaning (the help says it runs REST Client files): a. GET http://127.0.0.1:P/x; b. Basic base64(user:pass); c. body `a=1&b=2`.
- Actual: a. `(3) URL rejected: No host present`; b. `Basic user pass` sent literally (server would answer 401); c. body `a=1\n&b=2` sent, exit 0.
- Likely location: HttpFile parser.
- Acceptance check: the three files send the expected requests.

### EXT-341 [Low] (new): `--webdav-sync` exits 0 when it refused members, so an incomplete copy looks like success

- Confidence: Confirmed
- Protocol/area: --webdav-sync
- Repro: PROPFIND lists members `con.txt`, `aux.`, `x%3Ay`, `trail%20`, `dot`. `curl -sS --webdav-sync sy http://127.0.0.1:P/dav/names/`
- Expected: a non-zero exit (as the case-collision refusal gives, exit 23) since not every member was copied.
- Actual: `refused <href>` lines on stdout, only `dot` downloaded, exit 0, empty stderr. (ADR-1164 decides to refuse the names; it does not decide the exit status.)
- Likely location: WebDavSync transfer flow / WebDavSyncPlanner.
- Acceptance check: the command exits 23 and names the refused members.

---

## Appendix — how this run differed

- The machine had no WSL Ubuntu and no cached review images. Linux was tested in a temporary Ubuntu 26.04 WSL distro.
- Nine reviewers ran instead of eight.
- The test servers used for new reasons are listed in `TestServers.md`, "New uses in the 2026-12-27 review".
- Status of earlier findings: those not listed in this report as NOT FIXED or PARTLY FIXED were re-run and are fixed, with the limits given under "Limits of this verdict". STD-617 is fixed as filed; the Windows HTTP/2 upload failures that remain are the two High findings in Part A.
