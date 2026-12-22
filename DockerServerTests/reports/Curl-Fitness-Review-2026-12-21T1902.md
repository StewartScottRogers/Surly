# Curl Fitness Review — 2026-12-21T1902

An outside fitness review of the .NET curl port against the original C curl, run as a deep, adversarial pass.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-21T1902 (local); testing ran the same evening |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `f741b751317cfe04cb7a56f1ccb7f62c4041e957`, 275 commits after `ba57f4c` (report 2026-12-18T1524) |
| Binaries tested | Official `preview` release (published 2026-12-20 00:16 UTC), `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified; release `targetCommitish` equals the cloned HEAD. |
| Target version | **curl 8.24.0** (ADR-1641, `Gap/Baselines/target.json`), unchanged since the last report |
| Primary reference (Part A) | Official curl 8.24.0 for Windows from curl.se (`curl-8.24.0_1-win64-mingw`, LibreSSL 4.4.1; no NTLM) |
| Linux references | curl 8.24.0 in `curlimages/curl:8.24.0` (OpenSSL 3.5.10, libssh2) and `i81b4u/byo-curl:8.24.0-2026121601` (OpenSSL 4.1.1, libssh, HTTP/3, GSS-API, OpenLDAP) |
| Secondary references | Windows' own `curl.exe` 8.23.0 and Git for Windows `curl.exe` 8.22.0, for Schannel-only text. `i81b4u/byo-curl:8.23.0-2026120101`, only to tell 8.23 to 8.24 changes apart. |
| Platforms | Windows 11 x64; Linux x64 (WSL Ubuntu and a Debian container) |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 9 | 25 | 45 | 79 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 9 | 16 | 16 | 41 |

The counts include what is left of earlier findings, which keep their old ID and are marked PARTLY FIXED or NOT FIXED.

Seven parallel reviewers ran several thousand cases. Every finding of report 2026-12-18T1524 was re-checked. Findings are **Confirmed** unless they say otherwise. The orchestrator reproduced **every High finding** at least twice, on the platform named here:

- **Windows:** STD-525, STD-517, STD-522, STD-523, STD-524, EXT-236, EXT-229 (`--mldsa-verify` and `--require-sct`, not `--dane`), EXT-230, EXT-231 (s3 only), EXT-232, EXT-233, EXT-234
- **Linux:** STD-521 (`-c` only), STD-518, STD-519 (1024-bit leaf and SHA-1 leaf), STD-520
- **Windows and Linux:** EXT-218, EXT-235 (stomp only)
- **Medium findings also reproduced:** EXT-217 (Windows and Linux), STD-531, STD-542, STD-543 (Windows)

### Protocols

- **Original (C curl) protocols, Part A:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`, `ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss` (`ipfs`/`ipns` are rewritten into HTTP gateway requests).
- **Extended (.NET-only) protocols, Part B:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`, `grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`, `natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`, `stomps`, `webtransport`, `xmpp`, `xmpps`, and the plugin protocol (`curl-proto-<scheme>` helpers). The list is unchanged since the last report.
- **Part B also covers** the extension options listed by `curl --extended-help`, including `--ntlm`.

### Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: 9 High findings in Part B. Two of them weaken security, and the others lose or overwrite data or return a wrong result.** There is no Critical finding. The last report's blockers are fixed for the cases it reported, except where a remainder is listed below. This run went into areas that had not been tested before, and most of the new High findings come from there.

**Blockers: fix before any release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-229 | High | `--mldsa-verify`, `--require-sct` and `--dane` are skipped without notice over HTTP/3; a server can trigger this itself with an Alt-Svc header |
| EXT-234 | High | `--privacy-pass` ignores `-x` and `ALL_PROXY` and contacts the token issuer directly |
| EXT-237 | Medium | Oblivious DoH requests bypass a SOCKS proxy given with `-x` |
| EXT-238 | Medium | `--ohttp-relay` picks its proxy by the hidden target's URL, so a selected proxy can be bypassed |
| EXT-239 | Medium | `--sigstore-bundle` trusts an unsigned time, so an expired signing certificate is accepted |
| EXT-264 | Low | `--ssl-reqd` is ignored by plaintext extended schemes, so credentials are sent unencrypted |
| EXT-205 | Low | some credential query names are still written in clear to `--log-file` and otel `url.full` |
| EXT-221 | Low | on Linux, an existing 0644 output file keeps that mode when credentials are written to it |
| EXT-255 | Low | on Linux, `--compression-dictionary` stores response bodies world-readable |

**Before claiming ready for release: data loss or silent wrong operation:**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-218 | High | a stomp subscribe acknowledges small messages it could not write to stdout |
| EXT-235 | High | `--retry` with `-o` erases stomp and mqtt5 messages already received and acknowledged |
| EXT-236 | High | smb `-a -T` replaces the remote file instead of appending, exit 0 |
| EXT-230 | High | `-T file "s3://bucket/key?tagging"` drops the query and overwrites the object |
| EXT-231 | High | `-a -T` on s3, gs, az and abfs replaces the object, exit 0 |
| EXT-232 | High | `--cache-dir` empties the output file, exit 0, when a 304 repeats no validator |
| EXT-233 | High | `--resumable-upload` leaves an incomplete upload with exit 0 after a broken connection |
| EXT-217 | Medium | amqp and amqp1 acknowledge a message under 4096 bytes that never reached stdout |
| EXT-246 | Medium | `-C`, `-r` and `--max-filesize` are ignored by many extended protocols; `-C -` corrupts the local file |
| EXT-247 | Medium | an mcp result with a line over 65536 bytes is lost after the tool ran |
| EXT-250 | Medium | socketio, signalr and nats exit 0 with a missing or partial result; amqp1 writes an aborted delivery |
| EXT-251 | Medium | smb uploads with a non-ASCII name create a garbled name, exit 0 |
| EXT-240 | Medium | `--resumable-upload` treats an append with a smaller stated offset as complete |
| EXT-241 | Medium | a resumable upload ignores the server's append size limit; nothing is stored, exit 0 |
| EXT-242 | Medium | a `--cache-dir` hit ignores `-f` and `--max-filesize` |
| EXT-243 | Medium | `--cache-dir` mixes `--compressed` and plain requests, writing raw gzip bytes |
| EXT-244 | Medium | on Windows, `--webdav-sync` loses one of two names that differ only by case |
| EXT-261 | Low | amqp1 accepts and discards a message whose body it cannot print |
| EXT-262 | Low | the plugin protocol drops a given password without notice when the URL names a user |
| EXT-253 | Low | the storage schemes ignore `--max-filesize` |
| EXT-256 | Low | `--replay` answers a different `-r` range with the recorded one |
| EXT-257 | Low | `--http-file` sends a `<@ file` body line as text |

**The last report's Part B findings (2026-12-18T1524), status now:**

| ID | Status | Evidence |
| --- | --- | --- |
| EXT-215 (High) | **FIXED** | Windows and Linux: a server without resumable support gets a plain upload; the file is never emptied |
| EXT-216 (blocker) | **FIXED** | a remote `--preproxy` with a client secret over plain http is refused with exit 2; device and PKCE flows too |
| EXT-217 | **PARTLY FIXED** | `-o` and bodies of 4096 bytes or more keep the message; smaller bodies on stdout lose it |
| EXT-218 | **PARTLY FIXED** | `-o` to a missing folder keeps every message; small messages on stdout are lost |
| EXT-219 | **FIXED** | `{{$processEnv NAME}}` works in URL, headers and body |
| EXT-220 (blocker) | **FIXED** | the token request and the otel export pick their proxy by their own URL |
| EXT-205 (blocker) | **PARTLY FIXED** | the reported names are redacted; percent-encoded and further names are not |
| EXT-221 (blocker) | **PARTLY FIXED** | new files are 0600; an existing 0644 file keeps its mode |
| EXT-222 to EXT-228 | **FIXED** | all seven, on Windows and Linux |

**The last report's Part A findings: 42 of 51 are FIXED for their reported cases.** The other nine:

| ID | Status |
| --- | --- |
| **STD-472** | **WITHDRAWN: this finding was wrong, and its fix caused STD-517.** Windows LDAP does not check the certificate name under `-k`. The repro failed in C curl because WinLDAP resolves host names itself and ignores `--resolve`: plain `ldap://` with the same `--resolve`, where no certificate is involved, also exits 38. Undo the BL-6881 change. |
| STD-475 | PARTLY FIXED: a chunked 407 body is still drained |
| STD-493 | NOT FIXED in the released Linux binary |
| STD-494 | FIXED for its repro, but over-corrected for a connection reset: STD-555 |
| STD-495, STD-497, STD-507 | PARTLY FIXED |
| STD-433, STD-448 | Unchanged, and now recorded as deliberate in `Documentation/Known-Upstream-Curl-Defects.md`. Closed here and not counted. |

Two fixes made since the last report caused regressions: STD-472 (STD-517) and STD-509 (STD-542).

**Strengths:**
- **TLS checks over TCP:** 14 extended schemes and xmpp STARTTLS refuse an untrusted CA and a wrong host name before sending credentials (56 cases), and a wrong pin gives exit 90.
- **Secrets:** OAuth2 client secrets stay off plain http for every proxy form tried, no token crosses origins in the OAuth2 and oci redirect cases, and the plugin protocol refuses `--netrc-file`, `--dpop` and `-u` by name.
- **Data:** 5 MB messages over amqp, amqp1 and redis, 900 KB over nats, mqtt5 and Kafka, and multipart s3 and az uploads arrived intact.
- **Kafka:** SCRAM-256, SCRAM-512, PLAIN and OAUTHBEARER logins work, also over TLS.
- **Verification options over TCP:** `--checksum`, `--require-sct` and `--sigstore-*` refused every tampered input tried, apart from the unsigned time in EXT-239.
- **Part A:** `file://`, DoH, HSTS, the four real FTP and FTPS set-ups and four real mail servers matched curl 8.24.0 almost completely.

**Limits of this verdict:**
- **Platforms:** Windows x64 and Linux x64 only. No macOS and no Linux arm64.
- **Real servers and mocks in Part B:** real servers for the brokers, s3, gs, az, smb, tus, grpc, signalr, mcp, coap, dns, webtransport and Privacy Pass. Mocks for the OAuth2 token servers, the IETF resumable upload draft, the oci edge cases, socketio and amqp1 malformed cases, and the s3 10,000-part limit.
- **Not tested in Part B:** `--dane` with a valid answer, `--masque` through a real proxy, `--mldsa-verify` with a passing chain, s3 `aws-chunked`, `abfss://` against real storage, coaps PSK (no option found), smb through most proxy forms, proxies on Linux beyond redis and smb, `--dpop` success paths, `--openapi`, `--graphql`, `--jsonrpc`, `--sse`, `--ratelimit-pace`, `--content-digest`, `--connect-rpc`, `--grpc-web`, `--user-from-keychain`, `--vm-socket`, `--quic-migrate`.
- **Not tested in Part A:** Windows Negotiate with a real ticket (non-domain machine), so the Negotiate findings are proven on Linux only; online OCSP and CRL download; real HTTP/2 proxy products; HTTP/3 under packet loss; the Autobahn WebSocket suite; RTSP media streams; mail logins with GSSAPI or real OAuth tokens; a real IPFS node.
- **Schannel text:** no Schannel build of curl 8.24.0 exists, so Schannel-only `-v` text was judged against 8.23.0 and 8.22.0.

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, **9 High**, and data-loss findings on both platforms.

---

## Part A — Original C curl protocols

Each finding compares the port with curl 8.24.0. Source paths are relative to the Curl repository or name the class. `P`, `P1` and `P2` are free local ports. A "mock" is a small scripted server that sends the bytes described. "`curlimages/curl` 8.24.0" and "`byo-curl` 8.24.0" are the two Linux references in the run header. Findings marked "changed in curl 8.24.0" are cases where the port still behaves like curl 8.23.0.

### STD-517: Windows: LDAPS with `-k` now fails when the certificate does not name the host; every WinLDAP curl succeeds (regression)

- **Severity:** High. **Confidence:** Confirmed (12 certificates, 3 host names, up to 3 passes). **Area:** LDAPS `-k`. **Platform:** Windows.
- **Server:** `curlreview/openldap26:1`, port 636 published on `127.0.0.1:P`, with a mounted certificate whose SAN is only `other.example`.
- **Repro:**
  1. `curl -sS -u ":" -k "ldaps://localhost:P/uid=alice,ou=people,dc=example,dc=org?uid"`; the same with `ldaps://127.0.0.1:P/` and with `-u cn=admin,dc=example,dc=org:admin`.
  2. With a certificate for `localhost`: `curl -sS -u ":" -k "ldaps://foo.localhost:P/uid=alice,ou=people,dc=example,dc=org?uid"`
- **Expected (the official Windows curl 8.24.0 and Windows' own curl 8.23.0):** exit 0, printing `DN: uid=alice,…` and `uid: alice`.
- **Actual:** `curl: (38) LDAP local: bind via ldap_win_bind Server Down`, exit 38.
- **Cause:** WinLDAP does not check the name under `-k`. For `localhost` and `127.0.0.1` the reference builds accepted all 12 certificates, including CN=foo with no SAN.
  - `--resolve zz.example:P:127.0.0.1` fails in the reference builds because WinLDAP resolves the name itself and does not see `--resolve`.
  - Proof: plain `ldap://zz.example:P/…` with `--resolve`, which has no certificate at all, also exits 38 there (`bind via ldap_win_bind Unavailable`). The port exits 0 for that command.
- **Likely source:** `LdapsCertificateHostName.cs` and its use in `LdapProtocolHandler.ConnectAsync` (`Curl.Original.Protocol.Ldap.UnitLibrary`), added by BL-6881.
- **Acceptance check:** repros 1 and 2 exit 0 and print the entry. If the `--resolve` case is to stay at exit 38, it must depend on name resolution, not on the certificate.

### STD-518: Linux: `--cert` sends only the first certificate; the intermediates in the PEM or PKCS#12 file are dropped

- **Certificates:** `root.pem` signs `int.pem`, which signs the leaf for `localhost` and `127.0.0.1`; `leaf.pem` holds the leaf plus the intermediate, unless stated otherwise.
- **Severity:** High. **Confidence:** Confirmed (many cases, two runs). **Area:** client certificates. **Platform:** Linux.
- **Server:** `openssl s_server -accept P -www -cert leaf.pem -key leaf.key -cert_chain int.pem -Verify 5 -verify_return_error -CAfile root.pem`. `cli.pem` holds the client certificate followed by its issuing intermediate `int.pem`.
- **Repro:** `curl -sS --cacert root.pem --cert cli.pem --key cli.key https://localhost:P/`. It also fails with:
  - `--cert cli.p12:secret --cert-type P12`
  - an encrypted key with `--pass`
  - an EC client certificate
  - `--proxy-cert` to an HTTPS proxy
  - `--ssl-reqd imap://`
- **Expected (Linux reference builds):** exit 0; the server logs the chain at depth 2, 1 and 0.
- **Actual:** the server logs only depth 0, with `unable to get local issuer certificate`.
  - TLS 1.3: `curl: (56) OpenSSL SSL_read: OpenSSL/3.5.5: error:0A000418:SSL routines::tlsv1 alert unknown ca, errno 0`, exit 56.
  - TLS 1.2: `curl: (35) TLS connect error: error:0A000418:SSL routines::tlsv1 alert unknown ca`, exit 35.
  - IMAP: exit 56, `response reading failed (errno: 115)`.
  - A client certificate issued directly by the root works.
- **Likely source:** `HandBuiltTlsProvider.ToTlsClientCertificate` (`HandBuiltTlsProvider.cs`, about line 819) builds `new TlsClientCertificate([certificate.RawData], key)`. `ClientCertificateLoader` does not keep the extra certificates.
- **Acceptance check:** the repro exits 0 for the PEM, P12, encrypted-key and `--proxy-cert` forms, over TLS 1.2 and 1.3.

### STD-519: Linux: certificates with 1024-bit keys or SHA-1 signatures are accepted; curl refuses them with exit 60

- **Certificates:** `root.pem` signs `int.pem`, which signs the leaf for `localhost` and `127.0.0.1`; `leaf.pem` holds the leaf plus the intermediate, unless stated otherwise.
- **Severity:** High (security weakening). **Confidence:** Confirmed (two runs, both reference builds). **Area:** certificate verification. **Platform:** Linux.
- **Server:** `openssl s_server -www -cipher ALL:@SECLEVEL=0` with a chain that otherwise verifies against `root.pem`: (a) a 1024-bit RSA leaf, (b) a leaf from a 1024-bit CA, (c) a leaf or an intermediate signed with SHA-1.
- **Repro:** `curl -sS --cacert root.pem https://localhost:P/`. Also for an HTTPS proxy with `--proxy-cacert root.pem`, and against a normal 2048-bit leaf with `--ciphers DEFAULT@SECLEVEL=3`.
- **Expected (Linux reference builds):** exit 60 and `%{ssl_verify_result}` 66, 67 or 68:
  - (a) `SSL certificate problem: EE certificate key too weak`
  - (b) `… CA certificate key too weak`
  - (c) `… CA signature digest algorithm too weak`
  - `DEFAULT@SECLEVEL=3` with the 2048-bit leaf gives (a).
- **Actual:** exit 0, HTTP 200, verify result 0, with no warning. With `-k` against (a) the verify result is 20 instead of 66. SHA-1 is still accepted under `DEFAULT@SECLEVEL=1`, which curl refuses.
- **Likely source:** `ServerCertificateVerification*.cs` has no security-level check. `HandBuiltTlsProvider` reads `@SECLEVEL` only for protocol versions. I found no mention of this in the port's documentation.
- **Acceptance check:** (a) to (c) exit 60 with the texts and codes above, for servers and HTTPS proxies. `--ciphers DEFAULT@SECLEVEL=0` accepts them, as curl does.

### STD-520: Linux: after Negotiate, a request with no credentials or other credentials reuses the authenticated connection

- **Severity:** High (security: a request runs as the wrong identity). **Confidence:** Confirmed (real Apache; `byo-curl` 8.24.0 and `curlimages/curl` 8.24.0, and `byo-curl` 8.23.0). **Area:** HTTP Negotiate, connection reuse. **Platform:** Linux.
- **Server:** `curlreview/krb5-kdc:1` with `curlreview/apache-gssapi:1`, where `/both/` has `GssapiConnectionBound On`; after `kinit test`.
- **Repro:** with `U=http://web.test.local/both/hello.txt`:
  1. `curl -sS --negotiate -u : $U -w "%{http_code} %{num_connects}\n" --next -sS $U -o /dev/null -w "%{http_code} %{num_connects}\n"`
  2. The second request with `-u a:b`.
  3. The second request with `--negotiate -u x:`.
- **Expected:** the second request opens a new connection: (1) `401 1`, (2) `401 1`, (3) `200 1`.
- **Actual:** the second request reuses the first connection: (1) **`200 0`**, so protected content is served to a request that carries no credentials; (2) `401 0`; (3) `200 0`. Requests with the same credentials reuse in all builds, which is correct.
- **Likely source:** `PooledConnection.cs` and `PoolEntry.cs` (no credential match for Negotiate connections). ADR-1674 names this gap ("Not done here", test4702).
- **Acceptance check:** the repros print `401 1`, `401 1` and `200 1`. Two requests that both use `--negotiate -u :` still share one connection.

### STD-521: Saving cookies, HSTS or alt-svc empties the existing file when it cannot be replaced

- **Severity:** High. **Confidence:** Confirmed. **Area:** `-c`, `--hsts`, `--alt-svc`. **Platform:** Linux only (Windows equal, including with create denied on the folder).
- **Set-up:** HTTP server on P answering 200 with `Set-Cookie: s=1; path=/` and `Content-Length: 1`. Run as a non-root user.
- **Repro 1, folder not writable:**
  ```
  mkdir d; printf 'other.example\tFALSE\t/\tFALSE\t0\tk\tv\n' > d/jar; chmod 555 d
  curl -sS -c d/jar http://127.0.0.1:P/ -o /dev/null; wc -c d/jar
  ```
- **Repro 2, link:** `echo KEEP > real; ln -s real jar; curl -sS -c jar http://127.0.0.1:P/ -o /dev/null; cat real` (a hard link behaves the same).
- **Expected:** exit 0. In repro 1 the old jar keeps its content. In repro 2 `real` still holds `KEEP` and `jar` becomes a new regular file.
- **Actual:** exit 0, no message. In repro 1 `d/jar` is 0 bytes. In repro 2 `real` is 0 bytes. `--hsts` and `--alt-svc` do the same.
- **Cause:** the file is opened with truncation before the temporary file is made. ADR-1368 copied this from curl 8.18; 8.24.0 no longer does it.
- **Source:** `Transfer/Core/Curl.Core.UnitLibrary/FileSystem/PhysicalFileSystem.cs`, `OpenForReplace`.
- **Acceptance:** both repros keep the old content for all three options, and a normal save still works.

### STD-522: With `-Z`, a GOAWAY that refuses one HTTP/2 stream aborts every stream on the connection and leaves truncated files

- **Severity / confidence:** High / Confirmed. **Area:** HTTP/2 multiplexing. **Platform:** Windows and Linux, h2c and TLS.
- **Set-up:** `nginx:1.30.8-alpine`, `f.bin` of 300000 bytes, and this server block:
  `server { listen P ssl; http2 on; ssl_certificate cert.pem; ssl_certificate_key key.pem; keepalive_requests 5; limit_rate 200k; root /srv; }`
- **Repro:** `curl -sSk -m 20 -Z --no-progress-meter "https://127.0.0.1:P/f.bin?[1-10]" -o "out#1" -w "%{exitcode}:%{size_download}\n"`
- **Expected (curl 8.24.0):** ten times `0:300000`. Seen in 3 of 3 Windows runs and 2 of 2 Linux runs.
- **Actual:**
  - Windows, 3 of 3 runs: eight times `18:32768`, twice `0:300000`, stderr `curl: (18) Transferred a partial file`.
  - Linux, 2 of 2 runs: 8 and 4 of the 10 files truncated.
- **Default nginx is affected too** (`keepalive_requests` 1000, no rate limit, 1100 URLs). curl never failed in 5 runs.
  - Port on Windows: 27 truncated files in one of 2 runs.
  - Port on Linux: 1, 3 and 37 failed transfers in 3 runs, exits 18 and 16.
- **Mock detail:** with GOAWAY last-stream-id 3 while streams 1, 3 and 5 are active, curl finishes 1 and 3 and fails only 5. The port fails all three.
- **Likely source:** `Wire/Http2/Curl.Http2.UnitLibrary/Http2Connection.cs`, `ReceiveGoAway` / `IsGoAwayFatal`. It throws `Http2GoAwayException` for the connection if any open stream is above the last ID. `Http2Session.cs` appears to pass that on to every stream.
- **Acceptance check:** the repro prints ten times `0:300000` in 5 consecutive runs on both platforms. All files match `f.bin`.

### STD-523: A reset, refused or closed CONNECT stream on an HTTP/2 proxy ends the whole run with exit 2

- **Severity / confidence:** High / Confirmed. **Area:** `--proxy-http2`. **Platform:** Windows and Linux.
- **Set-up:** mock TLS proxy that negotiates h2. For host `bad.test` it answers CONNECT with RST_STREAM (REFUSED_STREAM). For other hosts it tunnels. `https://127.0.0.1:P2/ok` is a working h2 server.
- **Repro:** `curl -sS -m 5 -k -x https://127.0.0.1:P --proxy-insecure --proxy-http2 -w "[%{http_code} %{exitcode}]\n" https://bad.test/ https://127.0.0.1:P2/ok`
- **Expected:** stderr `curl: (56) Failure when receiving data from the peer`, output `[000 56]`, then `ok` and `[200 0]`. Final exit 0.
- **Actual:** stderr `curl: (2) HTTP/2 stream 1 was reset by the peer: RefusedStream.`, exit 2. No `-w` line is written and the second URL is never fetched.
- **Same result with:**
  - `-Z`, and `--retry 1 --retry-all-errors` (no retry happens).
  - GOAWAY with last stream 0: `HTTP/2 GOAWAY from the peer: NoError, last stream 0.`
  - The proxy closing the connection: `schannel: server closed abruptly (missing close_notify)` on Windows, `Unexpected TLS EOF (missing close_notify)` on Linux.
  - `-p http://...` with a reset in mid-tunnel: curl exits 56, the port 2.
- **Related:** a CONNECT reply without `:status` makes curl exit 56 at once with `process_pending_input: nghttp2_session_mem_recv() returned -902:The user callback function failed`. The port waits until `-m` and exits 28.
- **Likely source:** `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.Http2ProxyTunnel.cs`. `Http2StreamResetException`, `Http2GoAwayException` and the I/O failure are not turned into a transfer failure.
- **Acceptance check:** the repro prints both `-w` lines and exits 0. With only `https://bad.test/` it exits 56.

### STD-524: FTP download writes an empty file with exit 0 when `SIZE` answers `213 0` but the file has data (8.23.0 and 8.24.0 agree)

- **Severity / confidence:** High, Confirmed. **Area:** FTP and FTPS downloads. **Platform:** Windows and Linux.
- **Set-up:** `python mock.py P size0`. Also reproduced on Linux with a real server: pyftpdlib 2.2.0 with `use_sendfile=False` and root `/`, fetching `ftp://127.0.0.1:P/%2fproc/version`.
- **Repro:** `curl -sS -m 5 -w '[%{exitcode} %{size_download}]' ftp://127.0.0.1:P/f`
- **Expected:** `abcdefghijklmnopqrstuvwxyz[0 26]`. curl treats 0 as unknown; `-v` shows `Getting file with size: -1`.
- **Actual:** `[0 0]`, no error, `-v` shows `Getting file with size: 0`. With `-o`, a 0-byte file. From pyftpdlib curl gets 166 bytes and the port gets 0.
- **Limits:** vsftpd and ProFTPD send no data for such files, so they do not show the fault. The bytes do arrive if the 150 reply carries a byte count, or with `-C 3`.
- **Source:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `PositionAsync` (`expectedSize = LimitToWindow(fileSize)`, about line 2580) and the `expectedSize == 0 ? AwaitEmptyDownloadAsync()` branch (about line 2725).
- **Acceptance:** the repro prints `abcdefghijklmnopqrstuvwxyz[0 26]`. A truly empty file still gives exit 0 and a 0-byte output, and `-v` shows size `-1`.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-525: `-F` mail with `-H "Content-Type: ..."` or `-H "MIME-Version: ..."` is sent with duplicate, conflicting headers

- **Confidence:** Confirmed.
- **Severity:** High. **Area:** MIME mail, SMTP and IMAP APPEND. **Platform:** Windows, Linux.
- **Server:** any SMTP or IMAP server that logs the message.
- **Repro:** `curl --mail-from a@b --mail-rcpt c@d -H "Subject: x" -H "MIME-Version: 1.0" -H "Content-Type: multipart/related" -F "=hi;type=text/html" -F "=img;type=image/png" smtp://127.0.0.1:P/h`. The same with `imap://u:p@127.0.0.1:P/INBOX`.
- **Expected** (8.24.0 on Windows and Linux, and System32 8.23.0): one `Content-Type: multipart/related; boundary=...` and one `MIME-Version: 1.0`. The user's type replaces the default and gets the boundary, and the user's MIME-Version replaces curl's.
- **Actual:** `Content-Type: multipart/mixed; boundary=...`, `Mime-Version: 1.0`, `Subject: x`, `MIME-Version: 1.0`, then `Content-Type: multipart/related` with no boundary. Exit 0.
  - RFC 5322/2045 allow each header once. A mail reader that uses the last one cannot split the parts.
  - `multipart/alternative`, `multipart/mixed`, `text/plain`, `Content-Type:` (removal) and `MIME-Version:` (removal) are wrong too.
- **Source:** `Transfer/Core/Curl.Core.UnitLibrary/Multipart/MultipartFormBodyBuilder.cs`, `BuildBodyAsync`. It always writes both defaults and then appends every `-H` header.
- **Acceptance check:** the repro sends exactly one Content-Type (`multipart/related; boundary=...`) and one MIME-Version. `-H "Content-Type: multipart/alternative"` alone sends one Content-Type.

### STD-526: Linux: a server's certificate alerts give different exit codes with and without `-v`

- **Severity:** Medium. **Confidence:** Confirmed (more than 3 runs). **Area:** TLS alerts. **Platform:** Linux.
- **Server:** a mock that reads the ClientHello and answers `15 03 03 00 02 02 2d` (alert 45) or `15 03 03 00 02 02 74` (alert 116).
- **Repro:** `curl -sS -k https://localhost:P/`, then the same with `-v` or `--trace-ascii /dev/null`.
- **Expected (Linux reference builds):** with or without `-v`:
  - alert 45: `curl: (60) SSL certificate verification failed`, exit 60
  - alert 116: `curl: (98) TLS cert problem: error:0A00045C:SSL routines::tlsv13 alert certificate required`, exit 98
- **Actual:**
  - alert 45: exit 35 without `-v` (`error:0A000415:SSL routines::ssl/tls alert certificate expired`), exit 60 with `-v`. BL-6971 / ADR-1673 fixed only the hand-built route.
  - alert 116: exit 35 in both modes.
- **Likely source:** the `SslStream` route in `SslStreamTlsProvider.cs`; `TlsFailureMessages.cs` (`OpenSslHandBuiltHandshakeExitCode`, `OpenSslSslConnectError`).
- **Acceptance check:** alert 45 exits 60 and alert 116 exits 98, with and without `-v`.

### STD-527: Linux: Negotiate failures are missed on a comma-joined challenge and on a proxy connection; one case loops 50 times and exits 47

- **Severity:** Medium. **Confidence:** Confirmed (several runs; every `--proxy-negotiate` mode I tried). **Area:** HTTP Negotiate. **Platform:** Linux.
- **Server:** a keep-alive mock that always answers 401 (407 as a proxy) with a configurable header; a KDC and a ticket for `HTTP/web.test.local`.
- **Repro:**
  1. Header `WWW-Authenticate: Basic realm="x", Negotiate`: `curl -sS --negotiate -u : http://web.test.local:P/ http://web.test.local:P/ -w "%{http_code} %{num_connects} %{exitcode}\n"`
  2. As a plain HTTP proxy with `Proxy-Authenticate: Negotiate`, or `Negotiate oQcwBaADCgEC`: `curl -sS -x http://web.test.local:P --proxy-negotiate -U : http://t.test/ http://t.test/ -w "%{http_code} %{num_connects}\n"`
  3. The same proxy with `-v -p`.
- **Expected (`curlimages/curl` 8.24.0; `byo-curl` 8.24.0 also for repro 1):**
  - (1) `Negotiate failed after a token was sent, closing connection`; both URLs give `401 1 0`.
  - (2) `407 1` twice.
  - (3) `* Proxy auth using Negotiate with user ''`, then the `Negotiate failed after a token was sent, closing connection` line.
- **Actual:**
  - (1) No closing line. The second URL is requested about 50 times on the same connection and ends `curl: (47) Maximum (50) redirects followed`, exit 47.
  - (2) `407 1`, then `407 0`: the connection is reused.
  - (3) Both lines are missing, and `* Ignore N bytes of response-body` appears instead.
- **Likely source:** `HttpProtocolHandler.NegotiatePersistence.cs` (`ReadNegotiateChallenge` reads only a header that starts with `Negotiate`, and handles only the origin). The proxy and CONNECT paths do not use `HttpNegotiateConnectionState`.
- **Acceptance check:** repro 1 sends two requests and exits 0; repro 2 prints `407 1` twice; repro 3 shows both lines.

### STD-528: Linux: `--negotiate` sends the Kerberos token even when `-H "Authorization: …"` replaces or removes the header

- **Severity:** Medium. **Confidence:** Confirmed (`byo-curl` 8.24.0 and `curlimages/curl` 8.24.0, `byo-curl` 8.23.0). **Area:** HTTP Negotiate. **Platform:** Linux.
- **Server:** `curlreview/krb5-kdc:1` with `curlreview/apache-gssapi:1`, after `kinit test`; path `/negotiate/`.
- **Repro:** `curl -v -sS --negotiate -u : -H "Authorization: x" http://web.test.local/negotiate/hello.txt -o /dev/null`, and with `-H "Authorization:"`.
- **Expected:** only `Authorization: x` is sent (or no Authorization header at all); the result is 401.
- **Actual:** `Authorization: Negotiate YII…` is also sent, and the result is 200. The user's header does not suppress the credential.
- **Note:** ADR-0272 chose this for Negotiate from reading source, not from a measurement. The measurement contradicts it. For `--proxy-negotiate` with `-H "Proxy-Authorization: x"`, curl does send both, and the port matches.
- **Likely source:** `HttpRequestHeadFormatter.Format` (scheme list from ADR-0272).
- **Acceptance check:** the repros send no `Negotiate` value and return 401.

### STD-529: `%{num_certs}` and `%{certs}` are wrong for reused connections, FTPS, and refused certificates

- **Certificates:** `root.pem` signs `int.pem`, which signs the leaf for `localhost` and `127.0.0.1`; `leaf.pem` holds the leaf plus the intermediate, unless stated otherwise.
- **Severity:** Medium. **Confidence:** Confirmed. **Area:** `--write-out`. **Platform:** Windows and Linux (3 is Linux only).
- **Server:** any TLS server that sends 2 certificates.
- **Repro:**
  1. `curl -sS -k https://localhost:P/a https://localhost:P/b -o /dev/null -o /dev/null -w "%{num_certs} %{num_connects}\n"`
  2. `curl -sS -k --ssl-reqd ftp://localhost:P/ -Q NOOP -I -w "%{num_certs}\n"`
  3. `curl -sS --cacert root.pem https://localhost:P/ -w "%{num_certs} %{certs}\n"` with a certificate for another name; also with a wrong `--pinnedpubkey`, and with `--cert-status` when nothing is stapled.
- **Expected (Linux reference builds for all three; Windows' own curl 8.23.0 and Git for Windows curl 8.22.0 for 1 and 2):** (1) `2 1`, then `0 0`; (2) `2`; (3) `2` and the certificate text.
- **Actual:** (1) `2 1`, then `2 0`; (2) `0`; (3) `0` and nothing. Exit codes match (0, 60, 90, 91).
- **Likely source:** `TransferWriteOutVariables.cs`, and the handshake report of a refused connection.
- **Acceptance check:** the three repros print the expected values.

### STD-530: Windows: data received before a corrupted TLS record is lost

- **Severity:** Medium. **Confidence:** Confirmed (3 of 3 without `-v`). **Area:** TLS reads. **Platform:** Windows.
- **Server:** a TLS mock that sends one record with `HTTP/1.1 200 OK`, `Content-Length: 20` and the body bytes `12345`, then a second record with its last byte flipped. Tested over TLS 1.2 and 1.3.
- **Repro:** `curl -sS --ssl-no-revoke -k https://localhost:P/ -w "[%{size_download}]"`
- **Expected (the official Windows curl 8.24.0, Windows' own curl 8.23.0, Git for Windows curl 8.22.0; the Linux port also writes the data):** `12345[5]`, exit 56.
- **Actual:** `[0]`, exit 56. With `-v` over TLS 1.3 the data did appear once, so timing plays a part.
- **Likely source:** the Windows `SslStream` read path; the failure of the second record replaces the bytes already decrypted.
- **Acceptance check:** the repro prints `12345[5]` and exits 56.

### STD-531: Custom Host header, and cookies derived from it, go to a different port or scheme after a redirect

- **Severity:** Medium. **Confidence:** Confirmed. **Area:** redirects. **Platform:** both.
- **Set-up:** P answers `302` with `Location: http://127.0.0.1:P1/x` and `Set-Cookie: a=b; domain=foo`. P1 records the request.
- **Repro:** `curl -sSL -b "" -H "Host: foo" http://127.0.0.1:P/`
- **Expected at P1:** `Host: 127.0.0.1:P1`, no Cookie.
- **Actual at P1:** `Host: foo` and `Cookie: a=b`. A redirect from http to https on another port also keeps `Host: foo`. Same-port redirects are correct.
- **Source:** `Transfer/Core/Curl.Core.UnitLibrary/RedirectFollower.cs:1080`; `FollowedToAnotherHost` compares only the host name.
- **Acceptance:** P1 receives its own Host value and no `a=b` cookie; a same-port redirect still sends `Host: foo`.

### STD-475 (PARTLY FIXED): A chunked 407 body after rejected proxy credentials is still read to the end

- **Severity:** Medium. **Confidence:** Confirmed. **Area:** CONNECT. **Platform:** both. Remainder of STD-475.
- **Set-up:** proxy on P answers CONNECT with `407`, `Proxy-Authenticate: Basic realm="p"`, `Transfer-Encoding: chunked`, then sends `5\r\nhello\r\n` every 0.3 s forever.
- **Repro:** `curl -sS -p -x http://127.0.0.1:P -U a:b -m 5 -w "[%{http_connect} %{exitcode}]" http://s.example/`
- **Expected:** at once `curl: (7) CONNECT tunnel failed, response 407`, `[407 7]`.
- **Actual:** after 5 s `curl: (28) Connection timed out after N milliseconds`, `[407 28]`. A truncated chunked body or a bad chunk size gives exit 56 instead of 7.
- **Source:** `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.ProxyChallenge.cs`, `GiveUpOnUnanswered407Async` (skips the body only when `!reply.IsChunked`).
- **Acceptance:** endless, truncated and malformed chunked bodies all give exit 7 at once.

### STD-532: A URL whose query cannot be set no longer stops the run, and exit 0 hides the error

- **Severity:** Medium. **Confidence:** Confirmed. **Area:** command line. **Platform:** both.
- **Set-up:** any HTTP server on P.
- **Repro 1:** `curl -sS -G -d a "http://a b/" http://127.0.0.1:P/e -o x -o y -w "[%{exitcode}]"`
- **Repro 2:** `curl -sS -T f "http://a b/" --next http://127.0.0.1:P/`
- **Expected:** no request sent, exit 3. Repro 1 prints `curl: (3) Could not parse the URL, failed to set query` and `[3]`. Repro 2 prints `curl: (3) URL using bad/illegal format or missing URL`.
- **Actual:** the error is printed, the second request is still sent, exit 0 (`[3][0]`). `--url-query a` does the same. With `-Z` the exit is 3 but the request is still sent. Without `-G`, `--url-query` or `-T`, both tools continue, which is correct.
- **Source:** `Hosts/Curl/Curl.Console/CurlCommandRunner.UrlChecks.cs`.
- **Acceptance:** both repros exit 3 and the server on P receives nothing.

### STD-493 (NOT FIXED): Directories and unreadable files given to `-K`, `-H @`, `-d @` and similar are still refused

- **Severity:** Medium. **Confidence:** Confirmed. **Area:** option files. **Platform:** Linux. STD-493, not fixed in the released binary.
- **Repro:** `mkdir d; curl -sS -K d http://127.0.0.1:P/`, and the same with `-H @d`, `--proxy-header @d`, `--url @d`.
- **Expected:** exit 0, request sent.
- **Actual:** exit 26, nothing sent. `-K`: `curl: cannot read config from 'd'`. `-H`: `Failed to open d`.
- **Also:** `-d @d`, `--data-binary @d`, `--data-urlencode a@d`, `--json @d`, `--url-query @d`, `-w @d` and `--variable x@d` fail in both, but the port prints an extra `curl: Failed to open d` line. `/proc/self/mem`, which opens but cannot be read, behaves the same way.
- **Source:** `Hosts/Curl/Curl.Console/RecordingDataFileReader.cs` wraps the reader without forwarding `OpensAsUnreadableDirectory`, so the interface default `false` is used. The unit tests use `DiskDataFileReader` directly and miss it.
- **Acceptance:** the four repros exit 0 in the published binary, and the extra line is gone.

### STD-533: `-b file` after `--next` replaces a live cookie with the stale file value

- **Severity:** Medium. **Confidence:** Confirmed. **Area:** cookies. **Platform:** both.
- **Set-up:** file `j` holds `127.0.0.1<TAB>FALSE<TAB>/<TAB>FALSE<TAB>0<TAB>s<TAB>old`. The server's first reply has `Set-Cookie: s=1; path=/`.
- **Repro:** `curl -sS -b j http://127.0.0.1:P/a -o o --next -sS -b j http://127.0.0.1:P/b`
- **Expected:** second request `Cookie: s=1`.
- **Actual:** second request `Cookie: s=old`. If the first reply deletes the cookie (`max-age=0`), curl sends none and the port sends `s=old`.
- **Source:** not located; the cookie engine's load of `-b` files per `--next` group.
- **Acceptance:** second request sends `s=1`, and nothing after a delete.

### STD-534: An empty user (`-u :`) with Digest fails or answers where curl does not

- **Severity:** Medium on Windows, Low on Linux. **Confidence:** Confirmed. **Area:** auth. **Platform:** both.
- **Set-up:** server answers 401 with `WWW-Authenticate: Digest realm="r", nonce="n"` and a body.
- **Repro:** `curl -sS --digest -u : http://127.0.0.1:P/` (also `--anyauth`)
- **Expected:** one request, the 401 body printed, exit 0.
- **Actual, Windows:** no body, `curl: (67) Login denied`, exit 67. `--proxy-digest -U :` also gives 67, where curl gives 0, or 7 with `-p`.
- **Actual, Linux:** a second request with `Authorization: Digest username=""...`.
- **Source:** not located; Digest answer selection.
- **Acceptance:** one request, body printed, exit 0 on both platforms.

### STD-535: `--no-clobber` fails when the output name is an existing directory

- **Severity:** Medium. **Confidence:** Confirmed on Linux; not checked on Windows.
- **Repro:** `mkdir d; curl -sS --no-clobber -o d http://127.0.0.1:P/`. Also `--no-clobber -OJ http://127.0.0.1:P/d`.
- **Expected:** exit 0, body saved to `d.1`.
- **Actual:** `curl: (23) client returned ERROR on write of 79 bytes`, exit 23, nothing saved.
- **Source:** `Hosts/Curl/Curl.Console/NoClobberFileName.cs`, `DeferredOutputFileStream.cs`.
- **Acceptance:** both forms save `d.1` with exit 0.

### STD-536: A GOAWAY with an error code before the response head fails a stream the server still completes

- **Severity / confidence:** Medium / Confirmed. **Area:** HTTP/2. **Platform:** Windows and Linux; h2c, TLS and through an h2 proxy.
- **Set-up:** h2c mock. After the request on stream 1 it sends GOAWAY(last-stream-id 1, code 11 ENHANCE_YOUR_CALM), then HEADERS `:status 200`, then DATA `abcdef` with END_STREAM. Codes 1, 2 and 13 behave the same.
- **Repro:** `curl -sS -m 5 --http2-prior-knowledge -w "[%{http_code} %{exitcode}]\n" http://127.0.0.1:P/`
- **Expected:** `abcdef[200 0]`, exit 0.
- **Actual:** `[000 56]`, stderr `curl: (56) Recv failure: Connection reset by peer`.
- **Likely source:** `Http2StreamConnection.cs`, `GoAwayFailure`; `Http2Connection.cs`, `IsGoAwayFatal`.
- **Acceptance check:** the repro prints `abcdef[200 0]` for codes 1, 2, 11 and 13.

### STD-537: `-I` on a WebSocket URL exits 52 at once when the server stays open after 101

- **Severity / confidence:** Medium / Confirmed. **Area:** ws and wss. **Platform:** Windows and Linux. This is the item left untested last time.
- **Set-up:** mock that sends a valid 101 with the correct `Sec-WebSocket-Accept`, then sends nothing and keeps the connection open.
- **Repro:** `curl -sS -m 4 -I -w "[%{http_code} %{exitcode}]\n" ws://127.0.0.1:P/`
- **Expected:** `[101 28]` after 4 seconds, stderr `curl: (28) Operation timed out after 4000 milliseconds with 0 bytes received`.
- **Actual:** `[101 52]` at once, stderr `curl: (52) Empty reply from server`.
- **Likely source:** `WsProtocolHandler.EndWithoutFrames` in `Curl.Original.Protocol.Ws.UnitLibrary`. Its comment says it follows curl 8.21.0 (BL-788); the target is now 8.24.0.
- **Acceptance check:** the repro waits for `-m` and exits 28 for ws and wss.

### STD-538: WebSocket upgrade heads over 100 KB are refused, and curl's 300 KB total limit is missing

- **Severity / confidence:** Medium / Confirmed. **Area:** WebSocket upgrade. **Platform:** Windows and Linux.
- **Repro:** `curl -sS -m 4 -w "[%{http_code} %{exitcode}]\n" ws://127.0.0.1:P/`

| Mock reply | curl 8.24.0 | Port |
|---|---|---|
| 101 with four 50 KB headers, then text frame `x` and a close | `x[101 0]` | `[000 100]`, `A value or data field grew larger than allowed` |
| 404 with 200 KB of headers | exit 22, `Refused WebSocket upgrade: 404` | exit 100, same text as above |
| Several 1xx heads totalling 360 KB, then a valid 101 | exit 56, `Too large response headers: 360154 > 307200` | exit 0, accepted |

- **Likely source:** `WsUpgradeResponseReader.MaximumHeadLength = 102400`. It limits the whole head; curl limits the total to 307200.
- **Acceptance check:** all three cases give curl's exit code and text.

### STD-539: `Expect: 100-continue` over HTTP/2 answered with 417 is not sent again

- **Severity / confidence:** Medium / Confirmed. **Area:** HTTP/2 upload. **Platform:** Windows and Linux.
- **Set-up:** h2c mock that answers the first request with 417 and the next with 200 and the posted body.
- **Repro:** `curl -sS -m 5 --http2-prior-knowledge -H "Expect: 100-continue" -d abc -w "[%{http_code} %{num_redirects}]\n" http://127.0.0.1:P/`
- **Expected:** `abc[200 1]`.
- **Actual:** `[417 0]`; one request only.
- **Note:** ADR-1585 already adopts curl's resend for HTTP/1.1.
- **Likely source:** `HttpProtocolHandler`, the 417 resend path, which appears not to cover HTTP/2.
- **Acceptance check:** the repro prints `abc[200 1]`.

### STD-540: An interim response is lost when the transfer then fails (remainder of STD-478)

- **Severity / confidence:** Medium / Confirmed. **Area:** ws upgrade, HTTP/2, HTTP/3, HTTP/1.1. **Platform:** Windows and Linux for ws and HTTP/3.
- **Set-up:** mock that sends `HTTP/1.1 103 Info` with `Link: </a>`, then closes.
- **Repro:** `curl -sS -m 4 -D head.txt -w "[%{http_code} %{exitcode} %{size_header} %{size_request}]\n" ws://127.0.0.1:P/`
- **Expected:** `[103 52 33 N]` with N the request size, and `head.txt` holds the 103 head.
- **Actual:** `[000 52 0 0]` and an empty `head.txt`.
- **Exit codes that also differ on ws:**

| Mock reply | curl | Port |
|---|---|---|
| 103, then a garbage line | 8, `Invalid status line` | 1, `Received HTTP/0.9 when not allowed` |
| 103, then `HTTP/2 200` | 22, `Refused WebSocket upgrade: 200` | 1, `Unsupported HTTP version (2.0) in response` |
| `HTTP/2 101` first | 8, `Version mismatch (from HTTP/1 to HTTP/2)` | 1, `Unsupported HTTP version (2.0) in response` |

- **Other protocols:** a 103 followed by a failure also gives `000` and an empty `-D` file over HTTP/2 and HTTP/3. Over plain HTTP/1.1 a 103 followed by an `-m` timeout leaves the `-D` file empty.
- **Likely source:** `WsUpgradeResponseReader`; the response head reader used by `HttpProtocolHandler`.
- **Acceptance check:** the repro gives code 103, a non-zero header size and the 103 head in `head.txt`. The three table cases match curl.

### STD-541: HTTP/3 accepts DATA and a second trailer section after trailers

- **Severity / confidence:** Medium / Confirmed. **Area:** HTTP/3. **Platform:** Windows and Linux.
- **Set-up:** aioquic mock on one request stream: HEADERS 200, DATA `ok\n`, HEADERS (trailers), DATA `more`, FIN.
- **Repro:** `curl -sSk -m 4 --http3-only -w "[%{http_code} %{exitcode}]\n" https://127.0.0.1:P/`
- **Expected:** `ok`, then `[200 56]`, stderr `curl: (56) ngtcp2_conn_writev_stream returned error: ERR_CALLBACK_FAILURE`.
- **Actual:** `ok`, `more[200 0]`, exit 0.
- **Also accepted with exit 0, where curl exits 56:** a second trailer section, and a 204 with `content-length: 3`.
- **Likely source:** `Http3StreamConnection.cs`, frame-order check.
- **Acceptance check:** all three cases exit 56.

### STD-542: RTSP reuses a connection after `Connection: close`, so the next URL fails (regression from ADR-1671)

- **Severity / confidence:** Medium, Confirmed. **Area:** RTSP connection reuse. **Platform:** Windows and Linux.
- **Set-up:** `python mock.py P rtsp`
- **Repro:** `curl -s -m 5 -w '[%{exitcode} %{num_connects}]' rtsp://127.0.0.1:P/a rtsp://127.0.0.1:P/b`
- **Expected:** `hello[0 1]hello[0 1]`. curl prints `shutting down connection #0` and opens a new connection.
- **Actual:** the first URL works. The second prints `Reusing existing rtsp: connection`, then fails with exit 56 (`Recv failure: Connection was aborted`) on Windows and 52 on Linux. If the server says `close` but stays open, the port still reuses the connection.
- **Source:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspReplyHeadParser.cs` calls `session.CloseConnection()` only for an oversized Content-Length (about line 289); nothing I found handles `Connection: close`. ADR-1671 removed the dead-connection check in `PoolingConnector.cs`, which had hidden this.
- **Acceptance:** the repro prints `hello[0 1]hello[0 1]` on both platforms. A server that closes without the header still behaves as ADR-1671 measured.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-543: FTP cuts a download at the `SIZE` value and exits 0 when the server sends more (changed in curl 8.24.0)

- **Severity / confidence:** Medium, Confirmed. **Area:** FTP downloads, such as a file that grows during transfer. **Platform:** Windows and Linux.
- **Set-up:** `python mock.py P grow`; also mode `neg` (`213 -4`).
- **Repro:** `curl -sS -m 5 -w '[%{exitcode}]' ftp://127.0.0.1:P/f`
- **Expected:** `grow`: all 31 bytes, exit 18, `transfer closed with -5 bytes remaining to read`. `neg`: all 26 bytes, exit 18, `-22 bytes`.
- **Actual:** `grow`: 26 bytes, exit 0, no error. `neg`: `abcd`, exit 0. `213 26 5` gives 5 bytes, exit 0. The same happens when the size comes from `150 … (26 bytes)`.
- **Source:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `IsExpectedSizeRead` and `NextDataReadLength` (about lines 2860 to 2873). Their comments cite curl 8.21.0.
- **Acceptance:** `grow` writes 31 bytes and exits 18 with the text above.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-544: `--connect-timeout` is ignored while an FTP data connection is being made (changed in curl 8.24.0)

- **Severity / confidence:** Medium, Confirmed. **Area:** FTP active and passive. **Platform:** Windows and Linux.
- **Set-up and repro:**
  1. `python mock.py P noconnect`; `curl -sS -m 5 -P 127.0.0.1 --connect-timeout 1 ftp://127.0.0.1:P/f`
  2. `python mock.py P pasv`; `curl -sS -m 5 --connect-timeout 1 --disable-epsv --no-ftp-skip-pasv-ip ftp://127.0.0.1:P/f`
- **Expected:** (1) exit 12, `Accept timeout occurred while waiting server connect`, about 1 s after the wait begins. (2) exit 28, `Connection timeout after N ms`, in 1 to 2 s.
- **Actual:** both run until `-m`: exit 28, `Operation timed out after 50xx milliseconds…`. Without `-m`, (1) waits 60 s and (2) waits for the OS timeout, 21 s on Windows. Active uploads and lists behave the same.
- **Source:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs` lines about 2082 and 3600 use only `context.FtpAcceptTimeout`. `FtpDataConnectLimit.cs` holds the right limit, but it appears to be applied only to the TLS handshake (about line 2235).
- **Acceptance:** (1) exits 12 and (2) exits 28 with the texts above, in under 3 s.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-545: RTSP reply handling differs in several cases

- **Severity / confidence:** Medium for the first item, Low for the rest; Confirmed. **Platform:** Windows and Linux.
- **Set-up:** `python mock.py P rtsp404` for the first item. For the others, change the mock's status line.

| Case | curl 8.24.0 | Port |
|---|---|---|
| `--fail-with-body` on a 404 | `hello`, exit 22, `HTTP response code said error` | body lost, exit 22, `The requested URL returned error: 404` |
| 204 or 304 with a body | body not written | body written |
| 199 with a body | exit 8 at once, `Invalid status line` | waits for `-m`, exit 28 |
| `-C 3` on a 200 | exit 33, `HTTP server does not seem to support byte ranges. Cannot resume.` | sends `Range: 3-`, exit 0 |
| `-r 1-2` | no Range header sent | sends Range |
| Reused connection reset by the server | exit 56, `Recv failure` | exit 55, `Send failure` |

- **Also:** `%{size_request}` is 0 on failed requests; curl reports the bytes sent.
- **Source:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspProtocolHandler.cs` (about line 163), `RtspReplyReader.cs`, `RtspRequestFormatter.cs`.
- **Acceptance:** `curl -s -m 5 --fail-with-body rtsp://127.0.0.1:P/a` prints `hello` and exits 22; each other row matches.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-546: `-T` to the root of an `ipfs://` or `ipns://` URL drops the file name

- **Severity / confidence:** Medium, Confirmed. **Platform:** Windows and Linux.
- **Set-up:** any HTTP server on P that logs request lines.
- **Repro:** `curl -sS -m 5 -T '{f,g}.txt' --ipfs-gateway http://127.0.0.1:P ipfs://<CID>/`
- **Expected:** `PUT /ipfs/<CID>/f.txt`, then `PUT /ipfs/<CID>/g.txt`.
- **Actual:** `PUT /ipfs/<CID>` twice, exit 0, so the second file goes to the same URL as the first. `ipfs://<CID>` and `ipns://name/` do the same. A subfolder ending in a slash works.
- **Source:** `Hosts/Curl/Curl.Console/CurlCommandRunner.Ipfs.cs` (`TryRewriteIpfsUrl`), `IpfsGatewayRewriter.cs`, `UploadTransferUrl.cs`. Probably the root slash is lost in the rewrite, or the name is added to the wrong URL.
- **Related, Low:** curl ignores HTTP-only options (`-L`, `--compressed`, `-b`, `-c`, `--http1.0`) on ipfs URLs; the port honours them. This is not in the known-defects file: document it or match it.
- **Acceptance:** the two PUT lines above.

### STD-547: POP3 downloads and SMTP command output to a file that cannot be created exit 2, print no `-w`, and drop the remaining URLs

- **Confidence:** Confirmed.
- **Severity:** Medium. **Area:** `-o`. **Platform:** Windows, Linux.
- **Repro:** `curl -sS -o no/dir/f pop3://u:p@127.0.0.1:P/1 -o good pop3://u:p@127.0.0.1:P/1 -w "[%{exitcode}]\n"` (`no/dir` does not exist). Also with `-Z`, with `pop3://.../` (LIST), and `curl -sS --mail-rcpt x -o no/dir/f smtp://127.0.0.1:P/h`.
- **Expected:** `curl: (23) client returned ERROR on write of 9 bytes` and `[23]`. The second URL is then fetched, `good` is written, and `[0]` is printed.
- **Actual:** `curl: (2) Could not create the output file no/dir/f.`, exit 2, no `-w` output, and `good` is never fetched. IMAP and HTTP behave correctly.
- **Source:** `Hosts/Curl/Curl.Console/DeferredOutputFileStream.cs` throws an `IOException` that the POP3 handler and `SmtpCommandTransfer.cs` do not turn into exit 23.
- **Acceptance check:** the repro prints `[23]` then `[0]`, and `good` holds the message.

### STD-548: a CRAM-MD5 challenge of `=` is answered as an empty challenge instead of cancelled

- **Confidence:** Confirmed.
- **Severity:** Medium. **Area:** SASL, SMTP/IMAP/POP3. **Platform:** Windows, Linux.
- **Server:** a mock offering CRAM-MD5 that sends `334 =` (IMAP and POP3: `+ =`) as the challenge.
- **Repro:** `curl -v -u user:pw --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h`; `curl -v pop3://user:pw@127.0.0.1:P/1`; `curl -v "imap://user:pw@127.0.0.1:P/INBOX/;UID=1"`.
- **Expected:** curl sends `*`. SMTP then ends `(67) Authentication cancelled`, or uses the next mechanism (PLAIN) if offered. POP3 goes on to USER/PASS and IMAP to LOGIN.
- **Actual:** it sends `dXNlciA4MGZl...`, the HMAC of an empty challenge, a fixed value that can be attacked offline. If the server rejects it, the port ends with `(67) Login denied` where curl falls back to PLAIN and exits 0.
- **Source:** the challenge decoding in `SmtpSaslAuthentication.cs`, `ImapAuthentication.cs` and `Pop3Login.cs`, which treats text starting with `=` as empty.
- **Acceptance check:** `*` goes on the wire and nothing else. With PLAIN also offered on SMTP, exit 0.
- `mail.txt` is any small message.

### STD-497 (PARTLY FIXED): Linux: TLS record errors still name the wrong cause, and differ with `-v` (rest of STD-497)

- **Severity:** Low. **Confidence:** Confirmed (more than 3 runs). **Area:** malformed TLS records. **Platform:** Linux.
- **Server:** a TLS mock.
  - After the handshake and the request it sends (a) `17 03 03 00 20` plus 32 random bytes, or (b) `17 03 03 48 01` plus 0x4801 zero bytes.
  - In answer to the ClientHello it sends (c) a handshake record of length 0x4801, (e) a warning `close_notify`, (g) an empty handshake record `16 03 03 00 00`, (h) a one-byte alert record, (i) an alert of level 5, or (j) six warning alerts of type 90.
- **Repro:** `curl -sS -k https://localhost:P/`, then with `-v`.
- **Expected (`curlimages/curl` 8.24.0), same text in both modes:**
  - (a) `(56) … error:0A000119:SSL routines::decryption failed or bad record mac, errno 0` (`byo-curl` 8.24.0, OpenSSL 4, words this one differently)
  - (b) `(56) … error:0A000096:SSL routines::encrypted length too long, errno 0`
  - (c) `(35) … error:0A000092:SSL routines::data length too long`
  - (e) `(35) … error:00000000:lib(0)::reason(0)`
  - (g) `unexpected eof while reading`, (h) `invalid alert`, (i) `unknown alert type`, (j) `too many warn alerts`
- **Actual:** exit codes match.
  - Without `-v`, (a) and (b) say `error:0A000139:SSL routines::record layer failure`; the others match.
  - With `-v`: (a) and (b) say `curl: (56) Failure when receiving data from the peer`; (c) `tlsv1 alert record overflow`; (e) `error:0A0003E8:SSL routines::reason(1000)`; (g) `unexpected message`; (h) `length mismatch`; (i) `ssl/tls alert handshake failure`; (j) `tlsv1 alert user cancelled`.
  - With `-v`, a missing close_notify also lacks the `(OUT), TLS alert, decode error (562)` line.
- **Likely source:** `TlsFailureMessages.cs` (`OpenSslAlertReadFailure`) and the hand-built read path.
- **Acceptance check:** each mode prints `curlimages/curl` 8.24.0's text, with and without `-v`.

### STD-495 (PARTLY FIXED): Windows `-v`: the certificate-info block covers every certificate and words the key size differently (rest of STD-495)

- **Certificates:** `root.pem` signs `int.pem`, which signs the leaf for `localhost` and `127.0.0.1`; `leaf.pem` holds the leaf plus the intermediate, unless stated otherwise.
- **Severity:** Low. **Confidence:** Confirmed against Windows' own curl 8.23.0 in about 10 cases (https, IMAP, FTPS, proxy). **Area:** TLS `-v`. **Platform:** Windows.
- **Server:** any TLS server sending a leaf and an intermediate.
- **Repro:** `curl --ssl-no-revoke -v -sS -o NUL --cacert root.pem https://localhost:P/ -w "%{http_code}\n"`
- **Expected:** one block, for the first certificate only, with `*    RSA Public Key (2048 bits)` (`ECC Public Key (256 bits)` for EC).
- **Actual:** a block for each certificate, with `*    RSA Public Key: 2048` or `ECC Public Key: 256`. The `%{certs}` output matches.
- **Related, same writer:** with `--ciphers bogus`, the port omits `* schannel: WARNING: This version of Schannel negotiates a less-secure TLS version than TLS 1.3 because the user set an algorithm cipher list.`
- **Likely source:** `PeerCertificateText.cs`.
- **Acceptance check:** the block equals that of Windows' own curl 8.23.0: one certificate, `(N bits)`.

### STD-549: Linux: remaining TLS `-v` line differences

- **Certificates:** `root.pem` signs `int.pem`, which signs the leaf for `localhost` and `127.0.0.1`; `leaf.pem` holds the leaf plus the intermediate, unless stated otherwise.
- **Severity:** Low. **Confidence:** Confirmed against `curlimages/curl` 8.24.0 (LDAP StartTLS against `byo-curl` 8.24.0). **Area:** TLS `-v`. **Platform:** Linux.
- **Server and repro:** `curl -v -sS -o /dev/null --cacert root.pem <URL>` against `openssl s_server`, an HTTPS proxy, or `curlreview/openldap26:1`.
- **Expected → actual:**
  1. No line after `Connection #0 … left intact` → an extra `} [5 bytes data]`-style line.
  2. After a chain refusal on TLS 1.2, the alert follows `Certificate (11)` → an extra `Server key exchange (12)` pair comes first.
  3. Ed25519 certificate: `Public key type ED25519 (256/128 Bits/secBits)` → `(253/128 …)`.
  4. Second connection to the same server: `* SSL reusing session with ALPN 'http/1.1'`, `* SSL verify result: 0`, and a short handshake → no resumption, full handshake.
  5. TLS through an HTTPS proxy: no second `SSL Trust Anchors:` block → an extra one before the inner Server hello, and shifted `[N bytes data]` lines.
  6. LDAP StartTLS: `* Established connection to …` after the certificate check → missing. On a chain refusal the `SSL certificate problem` line is printed twice.
- **Likely source:** `HandBuiltHandshakeMessageTrace.cs`, `OpenSslTrustText.cs`, `LdapVerboseLines`; for 4, the `SslStream`/hand-built session choice.
- **Acceptance check:** the `-v` output of each case equals `curlimages/curl` 8.24.0's, ignoring ports and byte counts.

### STD-550: `--http1.0` over TLS offers only `http/1.1` in ALPN

- **Severity:** Low. **Confidence:** Confirmed (`curlimages/curl` 8.24.0, `byo-curl` 8.24.0; Windows' own curl 8.23.0). **Area:** ALPN. **Platform:** Windows, Linux.
- **Server:** any TLS server.
- **Repro:** `curl -v -sS -k --http1.0 https://localhost:P/`
- **Expected:** `* ALPN: curl offers http/1.0,http/1.1`
- **Actual:** `* ALPN: curl offers http/1.1`
- **Likely source:** the ALPN list built for the TLS providers; I found no `http/1.0` string in `Transfer`, `Security` or `Original`.
- **Acceptance check:** the repro prints the expected line and the ClientHello carries both names.

### STD-551: Linux: some certificate failures get another exit code or reason

- **Certificates:** `root.pem` signs `int.pem`, which signs the leaf for `localhost` and `127.0.0.1`; `leaf.pem` holds the leaf plus the intermediate, unless stated otherwise.
- **Severity:** Low. **Confidence:** Confirmed (both reference builds). **Area:** certificate verification. **Platform:** Linux.
- **Repro and result** (base command `curl -sS --cacert root.pem https://localhost:P/`):

| Case | Linux reference builds | Port |
|---|---|---|
| Leaf with a damaged signature | `(35) TLS connect error: error:0200008A:rsa routines::invalid padding` | `(60) SSL certificate problem: certificate signature failure` |
| Intermediate with violated name constraints, plus `--crlfile` lacking its CRL | verify result 3, `unable to get certificate CRL` | 47, `permitted subtree violation` |
| Expired intermediate, same `--crlfile` | 3, `unable to get certificate CRL` | 10, `certificate has expired` |
| `--cacert int.pem` (partial chain), path length exceeded | 25, `path length constraint exceeded` | 20, `unable to get local issuer certificate` |
| Origin chain refused inside an HTTPS-proxy tunnel (`-x https://… --proxy-cacert root.pem`) | `(35) TLS connect error: error:00000000:lib(0)::reason(0)` | `(60) SSL certificate problem: unable to get local issuer certificate` |

- **Note:** the last row looks like a curl 8.24.0 defect, and the port's answer is better. It is not in `Known-Upstream-Curl-Defects.md`, so recording it there may be the right fix. The first row may be the same kind of case.
- **Likely source:** `ServerCertificateVerification.ChainErrors.cs`.
- **Acceptance check:** each row matches, or is recorded as a known upstream defect.

### STD-552: Linux: GSS failure texts lack or change the minor message

- **Severity:** Low. **Confidence:** Confirmed against `curlimages/curl` 8.24.0 (the `Negotiate aGVs…` and `oQcwBaADCgEA`/`EB` rows repeat across the origin and proxy modes; the credential-cache and `krb5.conf` rows ran once). **Area:** Kerberos `-v` text. **Platform:** Linux.
- **Repro:** `curl -v -sS --negotiate -u : http://web.test.local/…`:

| Condition | `curlimages/curl` 8.24.0 | Port |
|---|---|---|
| Server token `Negotiate aGVsbG8gd29ybGQ=` | `Invalid token was supplied. Unknown error.` | `Invalid token was supplied.` |
| Server token `Negotiate oQcwBaADCgEA` or `oQcwBaADCgEB` | `… SPNEGO acceptor did not return a valid token.` | `Invalid token was supplied.` |
| `KRB5CCNAME` names a file that is not a cache | `gss_acquire_cred() failed: … Unsupported credentials cache format version number (filename: …).` | `gss_init_sec_context() failed: … SPNEGO cannot find mechanisms to negotiate.` |
| `KRB5CCNAME=MEMORY:` | `gss_acquire_cred() failed: … No Kerberos credentials available (default cache: MEMORY:).` | same as the row above |
| No `krb5.conf` | `Cannot find KDC for realm "TEST.LOCAL".` | `Unspecified GSS failure.  Minor code may provide more information.` |

- **Likely source:** the GSS message text in `Curl.Kerberos.UnitLibrary`.
- **Acceptance check:** the lines equal `curlimages/curl` 8.24.0's.

### STD-553: Unreadable, locked and device files use the wrong upload framing

- **Severity:** Low. **Confidence:** Confirmed. **Area:** `-F`, `-T`. All rows are one cause: how the file's size and openability are decided.

| Platform | Command | curl | port |
|---|---|---|---|
| Linux | `chmod 000 n; curl -F a=@n URL` | `Content-Length: 209`, exit 26 | chunked with `Expect: 100-continue`, exit 26 |
| Linux | `curl --http1.0 -F a=@n URL` | `(26) read error getting mime data` | `(25) Chunky upload is not supported by HTTP 1.0` |
| Linux | `curl -T /dev/null URL` | chunked with `Expect` | `Content-Length: 0` |
| Linux | `curl -F "a=@/proc/version;encoder=base64" URL` | empty part, valid form | cut-off base64, closing boundary missing, exit 0 |
| Windows | `-F a=@n`, `n` locked by another process | sends the form start, `(26) read error getting mime data` | sends nothing, `(26) Failed to open/read local data from file/application` |
| Windows | `curl -F a=@NUL URL` | chunked with `Expect` | `Content-Length: 204` |
| Windows | `curl --http1.0 -F a=@NUL URL` | exit 25 | exit 0 |

- **Source:** `Transfer/Core/Curl.Core.UnitLibrary/Multipart/MultipartFormBodyBuilder.cs`.
- **Acceptance:** each row matches the curl column.

### STD-554: A cut-short 407 body is retried on a new connection instead of failing

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both.
- **Set-up:** proxy answers the first CONNECT `407` with a Digest challenge and `Content-Length: 100`, sends `abc` and closes. It accepts any later connection.
- **Repro:** `curl -sS -p -x http://127.0.0.1:P --proxy-digest -U u:p http://h.example/`
- **Expected:** `curl: (56) Proxy CONNECT aborted`, exit 56, one connection.
- **Actual:** reconnects, sends the Digest answer, exit 0.
- **Source:** `TcpConnector.ProxyChallenge.cs`, `DiscardRejectedBodyAsync`.
- **Acceptance:** exit 56 after one connection.

### STD-555: A reset on the second CONNECT is reported as "Proxy CONNECT aborted"

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both. Caused by the STD-494 fix.
- **Set-up:** proxy answers the first CONNECT with a Digest 407 and `Content-Length`, then resets the connection (RST) on the second.
- **Repro:** `curl -sS -p -x http://127.0.0.1:P --proxy-digest -U u:p http://h.example/`
- **Expected:** exit 56 with `Recv failure: Connection reset by peer` (Linux), or `Recv failure: Connection was reset` / `was aborted` (Windows).
- **Actual:** `curl: (56) Proxy CONNECT aborted`. A clean close and a reset on the first CONNECT are correct.
- **Source:** `HttpProxyTunnel.cs`, `ReadReplyAsync`.
- **Acceptance:** RST gives the `Recv failure` text; FIN keeps `Proxy CONNECT aborted`.

### STD-556: The `%header{name:all:separator}` separator is not unescaped

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both.
- **Set-up:** server sends `X-M: 1` and `X-M: 2`.
- **Repro:** `curl -s -o o -w '%header{x-m:all:\n}' http://127.0.0.1:P/`
- **Expected:** `1`, newline, `2`.
- **Actual:** the literal text `1\n2`. `\t` has the same fault.
- **Source:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTemplateRenderer.cs`.
- **Acceptance:** `\n` and `\t` are written as newline and tab.

### STD-557: `{{x:json}}` leaves invalid UTF-8 bytes unescaped

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both. New in 8.24.0; 8.23.0 behaves like the port.
- **Repro:** `printf '\377\376' > f; curl -s --variable x@f --expand-data '{{x:json}}' http://127.0.0.1:P/`
- **Expected body:** `\u00ff\u00fe`.
- **Actual body:** raw bytes FF FE. Valid UTF-8 is equal.
- **Source:** `CommandLine/Cli/Curl.Cli.UnitLibrary/VariableFunctions.cs`, `JsonQuote`.
- **Acceptance:** the body is the 12 ASCII characters above.

### STD-558: Timeout messages differ during handshakes

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both. The exit code is 28 in every row. The first row is new wording in 8.24.0; the SOCKS row also differs from 8.23.0.

| Silent server on P | Command | curl | port |
|---|---|---|---|
| HTTP proxy | `--connect-timeout 1 -m 4 -p -x 127.0.0.1:P http://h.example/` | `Proxy CONNECT aborted due to timeout` | `Connection timeout after N ms` |
| SOCKS4 or SOCKS5 | `--connect-timeout 1 -m 4 --socks5-hostname 127.0.0.1:P http://h.example/` | `Connection timed out after N milliseconds` | `Connection timeout after N ms` |

- **Source:** `Transfer/Networking/Curl.Networking.UnitLibrary/TcpConnector.ConnectTimeout.cs`, `ConnectWithinTimeoutAsync`, for the proxy rows.
- **Acceptance:** each row matches the curl column.

### STD-559: `%{url_effective}` after a followed redirect is not normalised

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both.
- **Set-up:** server answers 302 with the Location below.
- **Repro:** `curl -s -L -o o -w "%{url_effective}" http://127.0.0.1:P/`

| Location | curl | port |
|---|---|---|
| `HTTP://127.0.0.1:1/a/../b?x y` | `http://127.0.0.1:1/b?x+y` | `HTTP://127.0.0.1:1/a/../b?x+y` |
| `http://127.0.0.1:01/x` | `http://127.0.0.1:1/x` | `http://127.0.0.1:01/x` |
| `http://127.0.0.1:1/%7ea/./b` | `http://127.0.0.1:1/%7Ea/b` | `http://127.0.0.1:1/%7ea/b` |

- **Source:** `Transfer/Core/Curl.Core.UnitLibrary/RedirectFollower.cs`.
- **Acceptance:** the three outputs match curl.

### STD-560: A non-ASCII label starting `xn--` is accepted

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both.
- **Repro:** `curl -sS -x http://127.0.0.1:P http://xn--ü.example/`
- **Expected:** `curl: (3) URL using bad/illegal format or missing URL`, exit 3.
- **Actual:** exit 0, sends `Host: xn--xn---3ra.example`. This also breaks the port's own documented rule against `--` in positions 3 and 4.
- **Source:** not located; IDN host conversion.
- **Acceptance:** exit 3, nothing sent.

### STD-561: Windows `NUL` is not treated as the null device by some options

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows.
- **Repro 1:** `curl -sS --netrc-file NUL http://127.0.0.1:P/` (also `nul:`, `\\.\NUL` and `--cacert NUL`). Expected: exit 0. Actual: `curl: The file 'NUL' provided to --netrc-file does not exist`, exit 2.
- **Repro 2:** `curl -sS --xattr -o NUL http://127.0.0.1:P/`. Expected: no file. Actual: creates an empty file really named `NUL`, which Explorer cannot easily delete. Plain `-o NUL` is correct.
- **Repro 3:** `curl -sS --create-dirs -o NUL/x/y http://127.0.0.1:P/`. Expected: exit 23. Actual: creates a folder named `NUL`, exit 0.
- **Source:** `CommandLine/Cli/Curl.Cli.UnitLibrary/CommandLineParser.cs`, `PathExistsFollowingLinks` (repro 1). Repros 2 and 3 not located.
- **Acceptance:** exit codes as expected, and no `NUL` file or folder appears.

### STD-562: SOCKS5 reply with an unknown address type

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both.
- **Set-up:** SOCKS5 server accepts the greeting, answers the request with address type 9 and a short reply, and keeps the connection open.
- **Repro:** `curl -sS -m 3 --socks5-hostname 127.0.0.1:P http://h.example/`
- **Expected:** waits for the rest, exit 28. If the server closes: `cannot complete SOCKS5 connection to h.example. (0)`.
- **Actual:** at once `SOCKS5 reply has wrong address type.`, exit 97.
- **Related `-v` text:** an IPv6 host is shown as `::1:81` instead of `[::1]:81`.
- **Source:** not located.
- **Acceptance:** exit 28 when held open, and the `cannot complete` text on close.

### STD-563: Digest and Negotiate edge cases

- **Severity:** Low. **Confidence:** Confirmed.
- **Windows, unusable Digest challenge.** Repro: `curl -v --proxy-digest -U "a<0x01>b:p" -p -x http://127.0.0.1:P http://h.example/`, proxy answering a Digest 407. Exit 94 in both. curl says `Failed sending CONNECT to proxy`; the port says `An authentication function returned an error` and lacks the `schannel: InitializeSecurityContext failed` line. Unsupported algorithms and a missing nonce differ in the same way.
- **Both, `--proxy-anyauth` with only Negotiate usable and no ticket.** Repro: `curl -sS -p --proxy-anyauth -U a:b -x http://127.0.0.1:P http://h.example/`, proxy sending `Proxy-Authenticate: Negotiate` then accepting the second CONNECT. curl resends CONNECT once and exits 0; the port stops after the first with exit 7. On Linux this was run once, against both references.
- **Source:** `TcpConnector.ProxyChallenge.cs`, `HttpAuthProblemLines.cs`.
- **Acceptance:** same message as curl for exit 94, and one more CONNECT for Negotiate.

### STD-564: `-v`, `--libcurl` and counter differences

- **Severity:** Low. **Confidence:** Confirmed. **Platform:** both unless noted. Exit codes are equal.
- **Truncated compressed body.** `curl -sS --compressed URL/ URL/b -w "%{num_connects} %{exitcode}|"`: curl prints `1 61|0 0|`, the port `1 61|1 0|`. curl reuses the connection. `-v` also lacks `* Gzip stream ended before completion`.
- **Broken CONNECT reply head** (cut-off header, NUL byte, oversize). curl shows the received header lines and sets `%{http_connect}`; the port shows none and prints `000`.
- **Rejected Basic on CONNECT.** The port adds `* Ignore N bytes of response-body`.
- **Missing lines:** `* Carriage return found in header`, `* Could not find host ... in the nr file; using defaults` (after a redirect to a URL with credentials), and `* Ignoring duplicate digest auth header.`
- **`--libcurl`:** lacks `CURLOPT_SSH_KNOWNHOSTS`.
- **`-vv`:** prints `[SETUP] added`, and lacks 8.24.0's `[SETUP] query ALPN` and `[SETUP] using HTTP/1.x`.
- **Linux:** the "from" address of a refused connection shows `0.0.0.0` where curl shows `127.0.0.1`.
- **Acceptance:** `-v` output equals curl 8.24.0 for each case, and the truncated-body case reuses the connection.

### STD-565: `--http2` upgrade with `-I` fails when the server sends body DATA

- **Severity / confidence:** Low / Confirmed. **Area:** h2c upgrade. **Platform:** Windows and Linux.
- **Set-up:** mock that accepts the `Upgrade: h2c` HEAD request, then sends HEADERS 200 and DATA `ok\n` with END_STREAM on stream 1.
- **Repro:** `curl -sS -m 5 --http2 -I -w "[%{http_code} %{exitcode}]\n" http://127.0.0.1:P/`
- **Expected:** `[200 0]`.
- **Actual:** `[200 92]`, stderr `[HTTP2] [1] received invalid frame: FRAME[DATA, len=3, eos=1, padlen=0], error -505: Protocol error`.
- **Likely source:** `Http2StreamConnection.cs`, HEAD handling on the upgraded stream.
- **Acceptance check:** the repro exits 0. `--http2-prior-knowledge -I` must stay as it is; it already matches.

### STD-566: An alt-svc entry with `ma=0` is stored and used

- **Severity / confidence:** Low / Confirmed. **Area:** alt-svc. **Platform:** Windows and Linux.
- **Set-up:** h2 server that sends `Alt-Svc: h3=":P2"; ma=0` on `/set`, with a working HTTP/3 server on P2.
- **Repro:** `curl -sSk --alt-svc as.txt https://localhost:P/set; curl -sSk --alt-svc as.txt -w "%{http_version}\n" https://localhost:P/ok` (run back to back)
- **Expected:** `as.txt` has no entry and the second run prints `2`. curl also removes an entry stored earlier.
- **Actual:** `as.txt` holds an `h3` entry that expires now. A second run within the same second prints `3`.
- **Likely source:** `Transfer/Core/Curl.Core.UnitLibrary/AltSvc/AltSvcCache.cs`, near `ExpiryAfter`.
- **Acceptance check:** after `ma=0`, `as.txt` has no entry for the host and the second run prints `2`.

### STD-567: `--http3` through an HTTP/2 proxy uses HTTP/1.1 CONNECT-UDP

- **Severity / confidence:** Low / Confirmed for the difference. The Linux exit 2 depends on how the proxy answers. **Area:** HTTP/3 through a proxy. **Platform:** Windows and Linux.
- **Set-up:** mock TLS proxy that offers h2, tunnels CONNECT, and answers any HTTP/1.1 request with `200 OK`, `Content-Length: 3`, then closes.
- **Repro:** `curl -sS -m 5 -k -x https://127.0.0.1:P --proxy-insecure --proxy-http2 --http3 -D head.txt https://127.0.0.1:P2/ok`
- **Expected:** curl sends an h2 extended CONNECT (`:protocol connect-udp`), falls back to a TCP tunnel, prints `ok` and exits 0.
- **Actual:** the port sends `GET https://127.0.0.1:P/.well-known/masque/udp/127.0.0.1/P2/ HTTP/1.1`.
  - Windows: `ok`, exit 0, but the proxy's HTTP/1.1 head is written to `head.txt`.
  - Linux, 4 of 4 runs: `curl: (2) Unable to write data to the transport connection: Broken pipe.`
- **Note:** ADR-0250, decision point 6, documents HTTP/1.1 here "until measured otherwise". It was measured on curl 8.22.0.
- **Likely source:** `TcpConnector.UdpTunnel.cs`.
- **Acceptance check:** the request to the proxy is an h2 extended CONNECT, and the repro exits 0 on Linux.

### STD-568: HTTP/3 malformed-stream results and connect texts differ (remainder of STD-501)

- **Severity / confidence:** Low / Confirmed. **Area:** HTTP/3. **Platform:** Windows and Linux.
- **Repro:** `curl -sSk -m 4 --http3-only -D head.txt -w "[%{http_code} %{exitcode}]\n" https://127.0.0.1:P/`

| Mock behaviour | curl 8.24.0 | Port |
|---|---|---|
| DATA first; SETTINGS, GOAWAY, PUSH_PROMISE or MAX_PUSH_ID on a request stream; bad QPACK; truncated frame; second SETTINGS; control stream closed | 56, `ngtcp2_conn_writev_stream returned error: ERR_CALLBACK_FAILURE` | 56, `nghttp3_conn_read_stream returned error: ERR_H3_FRAME_UNEXPECTED` (or `ERR_QPACK_DECOMPRESSION_FAILED`, `ERR_H3_FRAME_ERROR`, `ERR_H3_CLOSED_CRITICAL_STREAM`) |
| FIN with no headers, or after only a 103 | 56, same `ERR_CALLBACK_FAILURE` text | **95**, `HTTP/3 stream 0 was closed cleanly, but before getting all response header fields, treated as error` |
| 60 KB header field | `[200 56]`, status and earlier headers in `head.txt` | `[000 56]`, empty `head.txt` |

- **Connect texts, same exit code:**
  - `--tls-max 1.2`: curl ends `SSL connect error`, port `Could not connect to server`.
  - Untrusted certificate: curl `Failed to connect to H port P after N ms: SSL peer certificate or SSH remote key was not OK`. The port on Linux: `SSL certificate problem: self-signed certificate`.
  - Wrong pin: curl `Failed to connect to ... SSL public key does not match pinned public key`. The port on Linux: `SSL: public key does not match pinned public key`.
  - A route from `--connect-to` or alt-svc: the port omits curl's `via HOST:ALTPORT`.
- **Likely source:** `Http3StreamConnection.cs`; the QUIC dial failure messages.
- **Acceptance check:** each row gives curl's exit code and text.

### STD-569: HTTP/2 validation differs from curl's nghttp2 in several malformed cases

- **Severity / confidence:** Low / Confirmed. **Area:** HTTP/2. **Platform:** Windows and Linux.
- **Repro:** `curl -sS -m 5 --http2-prior-knowledge -D head.txt http://127.0.0.1:P/`

| Mock behaviour | curl | Port |
|---|---|---|
| `content-length` in a 103 | 92, `Invalid HTTP header field was received: frame type: 1, stream: 1, name: [content-length], value: [9]` | 0 |
| `content-length` in trailers | 92 | 0 |
| 204 with a non-zero `content-length` | 92, header-field text | 92, DATA-frame text |
| Second GOAWAY with a higher last ID; unexpected SETTINGS ACK; SETTINGS_ENABLE_CONNECT_PROTOCOL = 2 | 16 | 0 |
| PRIORITY that depends on itself | 0 | 16 |
| TCP close after HEADERS 200, no body and no length | 16, `Error in the HTTP2 framing layer` | 18, `Transferred a partial file`; with `-I` 0 |
| DATA frame cut off by a close after 3 bytes | the 3 bytes are written | nothing written |

- **Likely source:** `Http2Connection.cs` and `Http2StreamConnection.cs`. A port comment on the close case cites BL-5468.
- **Acceptance check:** each row gives curl's exit code.

### STD-570: Header fields curl drops are written to the output, and trailer bytes are not counted

- **Severity / confidence:** Low / Confirmed. **Area:** HTTP/2 and HTTP/3. **Platform:** Windows and Linux.
- **Repro:** `curl -sSk -m 4 --http3-only -D head.txt -w "%{size_header}\n" https://127.0.0.1:P/`; for HTTP/2 use `--http2-prior-knowledge http://127.0.0.1:P/`.
- **Expected and actual:**
  - Header values holding byte 0x01 or 0x7F: curl drops the field, the port writes the raw byte to `head.txt` (h2 and h3).
  - HTTP/3 values with a leading or trailing space: curl drops the field, the port writes it.
  - `content-length: 0` on a 204: curl drops it, the port writes it. Over HTTP/3 the same happens to `content-length` in a 103 or in trailers.
  - Trailers: `%{size_header}` is 50 in curl and 34 in the port for the same response.
- **Likely source:** field-value validation shared by the HTTP/2 and HTTP/3 head readers. ADR-0890 covers only CR, LF and NUL.
- **Acceptance check:** `head.txt` and `%{size_header}` match curl for these responses.

### STD-571: Transfer counters are wrong at an `-m` timeout over HTTP/2 and HTTP/3

- **Severity / confidence:** Low / Confirmed. **Area:** `--limit-rate`, uploads. **Platform:** Windows and Linux.
- **Repro 1:** `curl -sS -m 3 --http2-prior-knowledge --limit-rate 1K -o out -w "%{size_download}\n" http://127.0.0.1:P/300000-byte-file`
  - Expected: the message and the counter agree (curl: `8192 out of 300000 bytes received` and `8192`).
  - Actual: `with 0 out of 300000 bytes received`, while `%{size_download}` is 16384 (6916 over HTTP/3).
- **Repro 2:** upload 1 MB with `--data-binary @file -m 2` to an h2c server that never opens the window. `-w "%{size_upload} %{size_request}\n"`
  - Expected: `130914 131072`. Actual: `0 158`.
- **Likely source:** progress reporting in `Http2StreamConnection` / `Http3StreamConnection`.
- **Acceptance check:** the byte count in the message equals `%{size_download}`, and `%{size_upload}` is not 0 in repro 2.

### STD-572: `%{proxy_used}` is 0 for WebSocket through a proxy

- **Severity / confidence:** Low / Confirmed. **Area:** `-w`. **Platform:** Windows and Linux.
- **Repro:** `curl -sS -m 5 -x http://127.0.0.1:P -w "%{proxy_used}\n" ws://127.0.0.1:P2/` (any CONNECT proxy; also wss through an HTTPS h2 proxy)
- **Expected:** `1`. **Actual:** `0`.
- **Likely source:** the transfer report built in `WsProtocolHandler`.
- **Acceptance check:** the repro prints `1`.
- **Also:** `dict://` through a proxy prints 0 where curl 8.24.0 prints 1.

### STD-573: Small WebSocket text differences

- **Severity / confidence:** Low / Confirmed. **Area:** WebSocket output. **Platform:** folded header on both; the trace lines were checked on Windows.
- **Repro:** `curl -sS -m 4 -D head.txt --trace-config ws -v ws://127.0.0.1:P/`
- **Expected and actual:**
  - A folded header in the 101: curl writes one line, `X: a b`; the port keeps two lines.
  - Trace: curl prints `decoded head [...]` and `seen CLOSE from server, stop receiving`; the port prints `decoded decoded [...]`.
- **Likely source:** `WsFrameTrace.cs:42`; `WsUpgradeResponseReader`.
- **Acceptance check:** the `-D` file and those lines match curl.

### STD-574: FTP login timeouts give the wrong message (changed in curl 8.24.0)

- **Severity / confidence:** Low, Confirmed. **Platform:** Windows and Linux.
- **Set-up:** `python mock.py P silent`. **Repro:** `curl -sv -m 5 --connect-timeout 1 ftp://127.0.0.1:P/f`
- **Expected:** exit 28, `curl: (28) server response timeout`, with `* server response timeout` and `* closing connection #0`.
- **Actual:** exit 28, `Operation timed out after 1003 milliseconds with 0 bytes received`, without those two lines.
- **Related:** `-m` ending before login completes, including a stalled control TLS handshake, should say `Connection timed out after N milliseconds`; the port says `Operation timed out…`.
- **Source:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpConnectPhaseLimit.cs`, `FtpTransferMessages.ServerResponseTimeout`.
- **Acceptance:** the repro prints `server response timeout`.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-575: FTP data connection reset after the last byte is reported as success (changed in curl 8.24.0)

- **Severity / confidence:** Low, Confirmed. **Platform:** Windows and Linux.
- **Set-up:** `python mock.py P reset`. **Repro:** `curl -sS -m 5 ftp://127.0.0.1:P/f`
- **Expected:** 26 bytes, exit 56, `Recv failure: Connection was reset` (Linux: `Connection reset by peer`).
- **Actual:** 26 bytes, exit 0. A reset in mid-file already matches.
- **Source:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`; the read stops at `expectedSize` and never sees the reset.
- **Acceptance:** exit 56.
- **`mock.py`** (run as `python mock.py P <mode>`):

```python
import socket,struct,sys,threading,time
port,mode=int(sys.argv[1]),sys.argv[2]; D=b'abcdefghijklmnopqrstuvwxyz'
size={'size0':b'0','neg':b'-4'}.get(mode,b'26')
def one(c):
    f=c.makefile('rb'); say=lambda b:c.sendall(b+b'\r\n')
    if mode=='silent': time.sleep(60)
    say(b'220 hi')
    for l in f:
        k=l.split()[0].upper()
        if k==b'EPSV': s=socket.create_server(('127.0.0.1',0)); say(b'229 ok (|||%d|)'%s.getsockname()[1])
        elif k==b'PASV': say(b'227 ok (10,9,8,7,1,2)')
        elif k in(b'RETR',b'STOR'):
            say(b'150 go')
            if mode=='noconnect': time.sleep(90)
            d=s.accept()[0]; d.sendall(D+(b'EXTRA' if mode=='grow' else b''))
            if mode=='reset': d.setsockopt(socket.SOL_SOCKET,socket.SO_LINGER,struct.pack('hh' if sys.platform=='win32' else 'ii',1,0))
            d.close(); say(b'226 done')
        else: say({b'USER':b'331 p',b'PASS':b'230 in',b'PWD':b'257 "/" x',b'SIZE':b'213 '+size}.get(k,b'200 ok'))
def rtsp(c):
    q=b'0'
    for l in c.makefile('rb'):
        if l.lower().startswith(b'cseq:'): q=l[5:].strip()
        if not l.strip(): c.sendall(b'RTSP/1.0 '+{'rtsp404':b'404 X'}.get(mode,b'200 OK')+b'\r\nCSeq: '+q+b'\r\nConnection: close\r\nContent-Length: 5\r\n\r\nhello'); c.close(); return
L=socket.create_server(('127.0.0.1',port))
while 1: threading.Thread(target=rtsp if mode[:4]=='rtsp' else one,args=(L.accept()[0],),daemon=True).start()
```

### STD-507 (PARTLY FIXED): FTP `-v` text and small reply differences

- **Severity / confidence:** Low, Confirmed. **Platform:** Windows and Linux unless stated.
- **Set-up:** an FTP server that answers as each item says. **Repro:** `curl -sv -m 5 ftp://127.0.0.1:P/f` with the options named.

1. `-C 99 -T file`, `-C - -T` when already complete, and a `450` LIST reply: `Remembering we are in directory` and `Connection #0 … left intact` are missing. curl 8.23.0 also prints them (checked for `-C 99`).
2. Windows only: active mode where the server connects before its `150`. curl prints `Ready to accept…` and `Connection accepted…` first; the port prints `Data conn was not available immediately` first. `AcceptsDataConnectionBeforeTransferReply` in `FtpSession.cs` looks to be on for Linux only.
3. `Established connection to…` is printed before login; curl 8.24.0 prints it after `Entry path is`.
4. `-r 26-30` on a 26-byte file: the port reads the reply to `ABOR` (`%{http_code}` 226, curl 213).
5. FTPS transfers that stop before data (missing file, `-C` at full size, `--max-filesize`): extra line `Recv failure: The I/O operation has been aborted…` (Linux: `Operation canceled`).
6. Empty upload prints `upload completely sent off: 0 bytes`; curl prints `Request completely sent off`.
7. `%2fproc/x` prints directory `//proc/`; curl prints `/proc/`.

- **Source:** `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpSession.cs`, `FtpTransferMessages.cs`.
- **Acceptance:** the `-v` output of each case equals curl 8.24.0's.

### STD-576: TFTP and TELNET edge cases

- **Severity / confidence:** Low, Confirmed. **Platform:** Windows and Linux unless stated.

1. **TFTP ACK to a read request** (`00 04 00 00`): curl exits 71, `TFTP: Illegal operation`; the port starts sending DATA and ends with exit 28.
2. **TFTP `--crlf -T` with a 4-byte file:** curl sends `tsize 4`; the port sends `tsize 0`.
3. **TFTP counters and `-v`:** `%{size_download}` is 0, not 512, when an error follows a full block. Lines such as `Internal error: Unexpected packet` are missing.
4. **TELNET `-y 1 -Y 10`:** the port stops after 1 s, `Operation too slow`; curl runs until `-m` and says `Timeout was reached`.
5. **TELNET, Windows, server reset after data:** curl exits 0; the port exits 56.
6. **TELNET `%{size_request}`** leaves out doubled 0xFF bytes and is 0 on failed transfers.

- **Source:** `TftpProtocolHandler.cs`, `TftpUnexpectedOpcode.cs`, `TftpOptionAcknowledgement.cs`, `TelnetProtocolHandler.cs`, `TelnetOutbox.cs`.
- **Acceptance:** each case gives curl's exit code, bytes and counters.

### STD-577: SFTP, SCP and `file://` uploads: `-B` and counters

- **Severity / confidence:** Low, Confirmed. `u.txt` is `line1\nline2\n`.

1. **`scp://` with `-B -T u.txt`** (both platforms): curl uploads nothing, exit 25, `SCP cannot do CRLF conversions on upload`; the port uploads it, exit 0.
2. **Linux `sftp://` and `file://` with `-B -T`:** curl turns LF into CRLF (12 bytes become 14); the port does not. Windows matches curl.
3. **`%{size_request}` for SFTP and SCP uploads** is 0; curl gives the bytes uploaded.
4. **`--pubkey file -v`:** the line `* SSH: public key file '<path>'` is missing.
5. **A `known_hosts` file starting with a UTF-8 BOM:** curl exits 60; the port accepts it.

- **Source:** `FileProtocolHandler.cs` (about line 1234, `CrlfUploadConverter`); the SFTP and SCP handlers and `Wire/Ssh/Curl.Ssh.UnitLibrary` (exact class not found).
- **Acceptance:** item 1 exits 25 with no file on the server; item 2 writes 14 bytes on Linux.

### STD-578: Shared `-v` and write-out differences, plus MQTT

- **Severity / confidence:** Low, Confirmed. **Platform:** Windows and Linux.

1. When `-m` or `-Y`/`-y` ends a transfer, `-v` lacks curl's `* Operation timed out after ...` (or `* Operation too slow ...`) and `* closing connection #0` lines, or says `shutting down`. Seen on DICT, GOPHER, TFTP, SFTP, HTTP (`-Y`/`-y`), WebSocket, SMTP, IMAP and POP3, so one shared cause in `Transfer/Engine` or `LowSpeedWatchdog.cs` is likely.
2. `%{size_request}` is 0 on failed DICT and GOPHER transfers; curl reports the bytes sent.
3. MQTT through a proxy that never answers: `%{num_connects}` is 0 (curl 1). With an HTTP proxy, `%{size_request}` is the CONNECT size (curl 0).
4. `--proto-default mqtt` lacks `* Applied default protocol 'mqtt'`.
5. MQTT reading a reply in pieces prints extra `EEEE AAAAGAIN` lines.

- **Acceptance:** the outputs equal curl 8.24.0's.

### STD-579: `--connect-timeout` expiring during greeting, capability, STARTTLS or login prints the wrong text

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** SMTP/IMAP/POP3. **Platform:** Windows, Linux.
- **Repro:** `curl -sS --connect-timeout 2 -m 6 -u u:p --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h` with a server silent at the greeting, EHLO, HELO, STARTTLS or AUTH. The same for IMAP (greeting, CAPABILITY, STARTTLS, AUTHENTICATE, LOGIN) and POP3 (greeting, CAPA, STLS, AUTH, USER, PASS). 16 phases per platform.
- **Expected:** `curl: (28) server response timeout`.
- **Actual:** `curl: (28) Operation timed out after 2005 milliseconds with 0 bytes received`. `%{errormsg}` is wrong too.
- **Note:** a stall inside the STARTTLS handshake shows the same difference on Linux. On Windows, System32 8.23.0 prints the port's text there.
- **Source:** `Failure()` in `SmtpConnectPhaseLimit.cs`, `ImapConnectPhaseLimit.cs` and `Pop3ConnectPhaseLimit.cs`. Its text was measured on curl 8.22.0.
- **Acceptance check:** the repro prints `server response timeout`.
- `mail.txt` is any small message.

### STD-580: IMAP FETCH with the literal received but no tagged completion reports the wrong text and size

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** IMAP. **Platform:** Windows, Linux.
- **Server:** a mock that sends `* 1 FETCH (BODY[] {3}\r\nabc` and then stays silent, or ends with the wrong tag.
- **Repro:** `curl -sS -m 2 "imap://u:p@127.0.0.1:P/INBOX/;MAILINDEX=1" -w "[%{exitcode} %{size_download}]\n"`, and without `-m` (about 60 s).
- **Expected:** `curl: (28) Timeout was reached` and `[28 3]` in both cases.
- **Actual:** with `-m`, `Operation timed out after N milliseconds with 3 out of 3 bytes received`. Without `-m`, `server response timeout` and `[28 0]`, although 3 bytes were written.
- **Source:** the FETCH completion read in `ImapSession.cs`. It should use the `ReplyToMessageTimeoutException` path added for APPEND.
- **Acceptance check:** both forms print `Timeout was reached` and `[28 3]`.

### STD-581: a failed IMAP APPEND loses `%{size_upload}`, and a failed mail upload loses `%{size_request}`

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** `-w`. **Platform:** Windows, Linux.
- **Repro:** (a) `curl -sS -m 2 -T mail.txt imap://u:p@127.0.0.1:P/INBOX -w "[%{size_upload} %{size_request}]\n"` with a server that reads the message and then stalls or closes. (b) `curl -sS -Y 1 -y 2 --mail-from a@b --mail-rcpt c@d -T big.bin smtp://127.0.0.1:P/h -w "[%{size_upload} %{size_request}]\n"` with a server that stops reading after `354`.
- **Expected:** (a) `[63 63]` for a 63-byte message. (b) both numbers equal, e.g. `[327680 327680]`.
- **Actual:** (a) `[0 0]`. (b) `[327680 0]`; IMAP uploads show the same.
- **Source:** `ImapAppend.cs`, and the failure report in `SmtpMailTransaction.cs`.
- **Acceptance check:** the repros print the expected pairs.
- `mail.txt` is any small message.

### STD-582: SMTP `%{response_code}` differs after failures other than a plain timeout

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** SMTP `-w`. **Platform:** Windows, Linux.
- **Repro:** `curl -sS -u u:p --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h -w "[%{exitcode} %{response_code}]\n"` with these server behaviours:

| Server behaviour | curl 8.24.0 | Port |
|---|---|---|
| Closes or resets at MAIL (after AUTH) | `[56 000]` | `[56 235]` |
| Sends NUL in the MAIL reply | `[8 000]` | `[8 235]` |
| Sends part of a reply line, then closes (EHLO / RCPT / end-of-data) | `[56 000]` | `[56 220]` / `[56 250]` / `[56 354]` |
| Sends a 70000-byte reply line (MAIL / RCPT / end-of-data) | `[100 000]` | `[100 235]` / `[100 250]` / `[100 354]` |
| Sends a partial or junk line at end-of-data, then stalls (`-m 2`) | `[28 000]` | `[28 354]` |
| Accepts STARTTLS (`220`), then stalls the TLS handshake (`--ssl-reqd -k -m 2`) | `[28 220]` | `[28 000]` |

- **Note:** the last row is a side effect of the STD-514 fix. A clean close at RCPT, DATA or end-of-data already matches.
- **Source:** `SmtpControlChannel.cs` (`LastReplyCode`, `ReplyCodeKeptByTimeout`).
- **Acceptance check:** each row prints curl's value.
- `mail.txt` is any small message.

### STD-583: URL login options are not percent-decoded

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** SMTP/IMAP/POP3 URLs. **Platform:** Windows, Linux.
- **Repro:** `curl "pop3://user;AUTH=%2A:pw@127.0.0.1:P/1"`. The same form for `imap://` and `smtp://`.
- **Expected:** the option is read as `AUTH=*`; exit 0.
- **Actual:** `curl: (3) URL using bad/illegal format or missing URL`. Unencoded options work.
- **Source:** where the URL's user info is split into user and options, before `SmtpSaslAuthentication`, `ImapLoginOptions` and `Pop3LoginOptions`.
- **Acceptance check:** the repro exits 0.

### STD-584: Linux says `errno: 115` when the server closes; curl 8.24.0 says `errno: 11`

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** SMTP/IMAP/POP3. **Platform:** Linux.
- **Repro:** `echo hi | curl -sS -T - --mail-from a@b --mail-rcpt c@d smtp://127.0.0.1:P/h` with a server that closes after the greeting. It happens in every phase of the three protocols.
- **Expected** (byo-curl, curlimages 8.24.0, Debian 8.24.0-rc2): `curl: (56) response reading failed (errno: 11)`.
- **Actual:** `(errno: 115)`.
- **Source:** `SmtpSessionMessages.cs:39`, `ImapSessionMessages.cs:43`, `Pop3SessionMessages.cs:39`. ADR-1669 already notes this gap.
- **Acceptance check:** the repro prints `errno: 11`.

### STD-585: IMAP `--crlf` upload of an empty file fails

- **Confidence:** Confirmed.
- **Severity:** Low. **Platform:** Windows, Linux.
- **Repro:** `curl --crlf -T empty.txt imap://u:p@127.0.0.1:P/INBOX`
- **Expected:** `APPEND INBOX (\Seen) {0}`, exit 0.
- **Actual:** `curl: (25) Cannot APPEND with CRLF conversion making size unknown`. Non-empty files match curl.
- **Source:** `ImapAppend.cs`.
- **Acceptance check:** exit 0 with `{0}` on the wire.

### STD-586: an empty IMAP `;UID=` or `;MAILINDEX=` sends an invalid FETCH

- **Confidence:** Confirmed.
- **Severity:** Low. **Platform:** Windows, Linux.
- **Repro:** `curl "imap://u:p@127.0.0.1:P/INBOX/;UID="`, and with `;MAILINDEX=`.
- **Expected:** the empty value is ignored and `LIST "INBOX" *` is sent.
- **Actual:** `SELECT INBOX`, then `UID FETCH  BODY[]` (or `FETCH  BODY[]`) with no number.
- **Source:** `ImapUrlPath.cs`.
- **Acceptance check:** the repro sends LIST.

### STD-587: after some failures curl still says goodbye; the port just closes

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** bytes sent. **Platform:** Windows, Linux.
- **Repro:** (a) end-of-data or APPEND completion stall with `-m 2`. (b) RCPT, SELECT or RETR stall without `-m`. (c) a 70000-byte reply line at MAIL, RCPT, DATA, end-of-data, SELECT, FETCH or RETR. (d) the FETCH completion stall of an IMAP message.
- **Expected:** curl sends `QUIT` or `LOGOUT` before closing, and waits up to 2 s for the reply.
- **Actual:** nothing is sent.
- **Source:** the failure paths of `SmtpSession.cs`, `ImapSession.cs` and `Pop3Session.cs`.
- **Acceptance check:** the server log shows `QUIT` or `LOGOUT` in each case.

### STD-588: on Linux `--speed-time` ends a stalled upload about 12 s earlier than curl

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** `-Y`/`-y` on uploads (SMTP and IMAP; HTTP `-T` too). **Platform:** Linux.
- **Server:** accepts the upload and stops reading.
- **Repro:** `curl -sS -Y 1 -y 2 -m 60 --mail-from a@b --mail-rcpt c@d -T big.bin smtp://127.0.0.1:P/h -w "[%{exitcode} %{time_total}]\n"` with a 30 MB file.
- **Expected** (three Linux 8.24 builds): `[28 20.07]`, and about 23 s with `-y 5`. If the server resumes after 12 s the upload succeeds.
- **Actual:** `[28 8.00]`, and about 11 s with `-y 5`. The upload that resumes after 12 s fails with exit 28.
- **Note:** Windows matches its reference (8 s and 11 s).
- **Source:** `Transfer/Core/Curl.Core.UnitLibrary/LowSpeedWatchdog.cs`. I did not find why curl waits longer on Linux.
- **Acceptance check:** the server that pauses 12 s receives the whole message and curl exits 0.

### STD-589: `-v` differences around failures

- **Confidence:** Confirmed.
- **Severity:** Low. **Area:** `-v`. **Platform:** Windows and Linux unless noted.

| Case | curl 8.24.0 | Port |
|---|---|---|
| Second URL with another user, password or bearer token (IMAP, POP3, SMTP) | no reuse line | false `* Reusing existing imap: connection with host 127.0.0.1`; it does open a new connection and logs in correctly |
| DIGEST-MD5 challenge `=`, and an empty challenge on Linux | no line | extra `* DIGEST-MD5 handshake failure (empty challenge message)` |
| DIGEST-MD5 challenge SSPI refuses (Windows, exit 94) | `* schannel: InitializeSecurityContext failed: SEC_E_... ` | missing; IMAP and POP3 print `* An authentication function returned an error` instead |
| SMTP offering only GSSAPI, no ticket | `* SASL: no auth mechanism offered could be selected` | `* SASL: no overlap between offered and configured auth mechanisms` |
| SMTP failure at MAIL, RCPT or DATA | `* shutting down connection #0` | `* closing connection #0` |
| SMTP failure at end-of-data | `* Connection #0 to host ... left intact` | `* closing connection #0` or `* shutting down ...`; a timeout adds `* Timeout was reached` |
| POP3 body cut off; IMAP `-o` write error | `* closing connection #0` | `* shutting down connection #0` |
| Reply line too long (SMTP) | no `*` line | extra `* A value or data field grew larger than allowed` |
| CR or LF in `-u` (exit 43) | `* control code detected in credentials` | missing |
| Extra data after the SMTP STARTTLS reply (exit 8) | `* closing connection #0` | `* Connection #0 ... left intact` |

- **Source:** the info-line classes of the three handlers, and `Transfer/Engine` for the timeout and reuse lines.
- **Acceptance check:** each row's `-v` output matches the curl column.

### STD-590: smaller `-w` differences

- **Confidence:** Confirmed.
- **Severity:** Low.
- `%{num_connects}` is 0 where curl gives 1 when implicit TLS fails on `--cert nofile` (Windows, Linux) or `--cert-status` (Linux), for `smtps`, `imaps` and `pop3s`. HTTPS gives 1 for `--cert nofile`.
- `%{scheme}` is `smtp` where curl prints nothing when `-F "=x;encoder=foo"` fails with exit 43.
- **Acceptance check:** the values match curl.

**Differences I do not count as findings**
- With `-Y`/`-y`, curl exits 28 when an IMAP message is complete but the tagged OK is late. The port exits 0.
- Curl hangs on `imap://host/;UID=1`; the port lists.
- A custom `FETCH 1:*` prints its lines (ADR-1549), and `-X` with an IMAP upload stores the message (ADR-1588).
- Non-ASCII arguments on Windows go out as UTF-8, as the Schannel (Unicode) build does.

---

## Part B — .NET extended protocols and extension options

Each finding is judged against the port's own help text (`curl --extended-help`), its documentation and ADRs, the protocol's specification, and how the port handles its own other protocols. Never against C curl. Unless a finding says otherwise, it was seen on Windows and Linux.

### EXT-229: `--mldsa-verify`, `--require-sct` and `--dane` are silently skipped over HTTP/3, including when the server's own Alt-Svc moves the client there

- **Severity / confidence:** High (security weakening), Confirmed. Area: certificate-check extensions.
- Set-up: Caddy 2.11.9 with an ordinary ECDSA certificate that has no SCT and no TLSA record, serving h1/h2/h3 on port P. `logs.json` is `{"version":"3","operators":[]}`.
- Repro (add `--ssl-no-revoke` on Windows):
  - a. `curl --cacert ca.pem --mldsa-verify https://localhost:P/`
  - b. `curl --cacert ca.pem --http3 --mldsa-verify https://localhost:P/`, then the same with `--require-sct logs.json` and with `--dane 127.0.0.1:53`, and with `--http3-only`
  - c. `curl --cacert ca.pem --alt-svc as.txt https://localhost:P/ -o x`, then `curl --cacert ca.pem --alt-svc as.txt --require-sct logs.json https://localhost:P/`
- Expected (help):
  - `--require-sct`: "Refuses a server certificate (exit 60) unless it carries a valid embedded Signed Certificate Timestamp"
  - `--mldsa-verify`: "Requires the server's certificate to be signed with ML-DSA"
  - `--dane`: "refuses a certificate chain they do not match (exit 60)"
- Actual: a exits 60. b and the second command of c print the body with HTTP version 3 and exit 0. Nothing in `-v` or stderr warns of it. In c the server being checked chooses to escape the check.
- Note: ADR-1016 and ADR-1126 record that a QUIC connect "passes through unchecked". The help and output never say so, and the user loses the protection asked for.
- Source: `Extended/Abstractions/Curl.Extension.Abstractions.UnitLibrary/Certificates/CertificateCheckingConnector.cs` (`ConnectMultiplexedAsync` reports no chain).
- Acceptance: b and the second command of c exit 60, or refuse HTTP/3 and use TCP with the check applied.

### EXT-230: `curl -T file "s3://bucket/key?tagging"` drops the query and replaces the object with the uploaded file

- **Severity / confidence:** High (data loss), Confirmed. Area: s3.
- Set-up: versitygw v1.11.0 and pgsty/minio 2026-08-04, bucket `b`. Set `AWS_ENDPOINT_URL=http://127.0.0.1:P`, `AWS_REGION=us-east-1` and the two key variables.
- Repro: `curl -T obj.txt s3://b/k`; `curl -T tags.xml "s3://b/k?tagging"`; `curl s3://b/k`.
- Expected: help says "a ?query goes to S3 too". ADR-1315 says the query is sent "with every request".
- Actual: exit 0, status 200. `s3://b/k` now holds the tagging XML, the original content is gone, and the tag set is empty. The same upload with `--aws-sigv4` over http sets the tags correctly. gs:// and az:// do send the query on uploads. Any sub-resource (`?acl`, `?retention`, `?partNumber=..&uploadId=..`) goes through the same code.
- Source: `S3Operations.UploadAsync(key, upload, progress)` receives no query; `S3ProtocolHandler` passes none.
- Acceptance: after the repro, `s3://b/k` is unchanged and `s3://b/k?tagging` returns the tag. Refusing the query on `-T` with exit 4 would also do.

### EXT-231: `-a/--append` with `-T` on s3, gs, az and abfs silently replaces the object

- **Severity / confidence:** High (data loss), Confirmed.
- Servers: versitygw, gcpemu, Azurite, floci-az.
- Repro: `curl -T old s3://b/log`; `curl -a -T new s3://b/log`; `curl s3://b/log`.
- Expected (ADR-1557): "An option a scheme cannot honour is refused, never silently ignored" (exit 4, as `-C`, `-z` and `-H` are).
- Actual: exit 0, and the object holds only `new`. The result is the same on `gs://`, `az://` and `abfs://`. oci was not tested.
- Source: `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/UnsentRequestOptionRefusal.cs` and each scheme's `*RequestMethod`.
- Acceptance: the second command exits 4 with a message and the object still holds `old`.

### EXT-232: `--cache-dir` returns an empty body with status 304 and exit 0 when a revalidation 304 repeats no validator

- **Severity / confidence:** High (wrong result, empties the output file), Confirmed.
- Server: `python -m http.server` (Python 3.12). Its 304 carries only `Server` and `Date`.
- Repro, run twice: `curl -sS -H 'Cache-Control: no-cache' --cache-dir rc http://127.0.0.1:P/f.txt -o o1 -w '%{http_code} %{size_download}\n'`.
- Expected: `200 10` both times. RFC 9110 15.4.5 does not require `Last-Modified` in a 304.
- Actual: `200 10`, then `304 0`, exit 0, and `o1` is 0 bytes. It also happens after `Cache-Control: max-age=0`, with a Last-Modified-only or an ETag entry. nginx and Apache repeat the validators and work.
- Source: `Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/CacheValidation.cs` (`SelectsStoredResponse`) and `HttpCacheTransferHook.FetchAsync`.
- Acceptance: the second run gives a 200 result with 10 bytes in `o1`.

### EXT-233: `--resumable-upload` resends the PATCH at the old offset after a broken connection, leaving the upload incomplete with exit 0

- **Severity / confidence:** High (data loss), Confirmed.
- Set-up: tusd v2.10.3 behind a TCP proxy that breaks one connection after about 100 KB, once the whole remaining body has been sent. Tested with FIN and RST.
- Repro: `curl -v --resumable-upload -T f170k http://127.0.0.1:P/files -w '%{http_code} %{size_upload}\n'` (170000-byte file).
- Expected: HEAD to learn the offset, then PATCH from there, as already happens for an 8 MB upload broken mid-body.
- Actual: `-v` shows "Connection died, retrying a fresh connect (retry count: 1)". tusd then answers 409 `ERR_MISMATCHED_OFFSET`. Output is `409 170000`, exit 0 (22 with `-f`), and tusd holds 112730 to 162112 of 170000 bytes. Windows failed 4 times with tusd. Linux failed once with tusd, and also with a tus mock and an IETF-draft mock.
- Source: `Extended/Features/ResumableUpload/Curl.Extension.ResumableUpload.UnitLibrary/Transfer/ResumableUploadSession.cs`; the engine's reused-connection retry must not apply to an append.
- Acceptance: the server's `Upload-Offset` ends at 170000 with exit 0, or the exit code is non-zero.
- **Note:** the upload URL has no trailing slash. With one, the file name is appended to the creation URL and tusd answers 405. The orchestrator reproduced this three times on Windows: 409, exit 0, 99533 of 170000 bytes stored; an unbroken control upload stored all 170000.

### EXT-234: `--privacy-pass` ignores `-x` and `ALL_PROXY` and contacts the token issuer directly

- **Severity / confidence:** High (defeats the proxy of a privacy feature), Confirmed.
- Set-up: Cloudflare issuer on P1, origin on P2, logging HTTP proxy on P3.
- Repro: `curl -x http://127.0.0.1:P3 --privacy-pass http://localhost:P1 http://localhost:P2/login`, and the same with `ALL_PROXY`.
- Expected (ADR-1546): "A user who asks for a proxy and gets a direct connection has lost what the proxy was for, so this is a security defect".
- Actual: exit 0, 200. The proxy log shows only the two GETs for `/login`. The issuer directory and token requests never pass through it, so the issuer sees the client's address.
- Source: `Extended/Features/PrivacyPass/Curl.Extension.PrivacyPass.UnitLibrary/Http/PrivacyPassHttpClient.cs`; its `ConnectTarget` has no proxy. ADR-1662's `EndpointProxySelector` is not used here.
- Acceptance: the proxy log shows the directory and token requests; with a dead proxy, nothing reaches the issuer.

### EXT-218 (PARTLY FIXED): stomp subscribe acks small messages it could not write to stdout (remainder of EXT-218)

- **Severity / confidence:** High (data loss), Confirmed.
- **Area / platform:** stomp, stomps. Windows and Linux.
- **Set-up:** RabbitMQ with the STOMP plug-in on 127.0.0.1:P.
- **Repro:**
  1. Publish 3 times: `curl -sS -u guest:guest stomp://127.0.0.1:P/queue/q -d hello`
  2. Linux: `curl -sS -m 5 -u guest:guest stomp://127.0.0.1:P/queue/q > /dev/full`. Either platform: `curl -sS -m 5 -u guest:guest stomp://127.0.0.1:P/queue/q | true`
  3. Count the queue.
  4. Repeat with 1000 messages of 10 bytes.
- **Expected:** a MESSAGE is acked only once its body is written. `-o nodir/x` behaves this way: exit 23, every message kept.
- **Actual:**
  - 3 messages: the queue is empty, the exit is 28 (from `-m`), and no write error is shown.
  - 1000 messages of 10 bytes, reader dead: 811 left (Windows), 859 left (Linux). With `/dev/full`: 881 left.
  - `-o /dev/full` with 10-byte messages also lost about 119.
  - 1000-byte messages to `/dev/full` were all kept. With a dead pipe reader, Linux kept all of them. Windows lost only what the pipe had already buffered.
- **Cause:** `StompClientFlow.WriteOutputAsync` does not flush before `AcknowledgeAsync`. For stdout, a flush alone would not help, because `StandardOutputFailureDeferringStream.cs` hides failures for the first 4096 bytes.
- **Acceptance check:** the 3-message run exits 23 with 3 messages left. The 1000-message run to `/dev/full` exits 23 with 1000 left, for stdout and for `-o /dev/full`.

### EXT-235: `--retry` with `-o` erases stomp and mqtt5 messages that were already received and acknowledged

- **Severity / confidence:** High (data loss), Confirmed.
- **Area / platform:** stomp and mqtt5 subscribe with `--retry`. Windows and Linux, 2x each.
- **Set-up:** RabbitMQ with STOMP on P and MQTT on P2.
- **Repro:**
  1. Publish `msg1 `, `msg2 ` and `msg3 ` with `curl -sS -u guest:guest stomp://127.0.0.1:P/queue/q -d "msg1 "` and so on.
  2. `curl -sS -m 3 --retry 1 --retry-delay 1 -u guest:guest stomp://127.0.0.1:P/queue/q -o out.txt`
  3. Read `out.txt`, then subscribe again.
  4. mqtt5: run `curl -sS -m 3 --retry 1 --retry-delay 1 -u guest:guest mqtt5://127.0.0.1:P2/t -o out.txt` and publish `mm` to `t` in the first second.
- **Expected:** acked messages stay in the output file. A subscription has no natural end on these brokers, so `-m` is the usual way to stop one. The retry should append or not happen once messages have been delivered.
- **Actual:** the first attempt reports `(28) Operation timed out after 3009 milliseconds with 15 bytes received`, the second `... with 0 bytes received`. `out.txt` is then empty and the stomp queue is empty: 3 of 3 messages lost. mqtt5 loses its one message the same way.
- **Likely source:** `Hosts/Curl/Curl.Console/CurlCommandRunner.Retry.cs` and `CurlCommandRunner.OutputFileTransfer.cs`. The output is emptied before the retry, although a repeat cannot fetch the same data. Not traced further.
- **Acceptance check:** after step 2, `out.txt` holds `msg1 msg2 msg3 `. The mqtt5 file holds `mm`.

### EXT-236: smb `-a -T` replaces the remote file instead of appending, with exit 0

- **Severity / confidence:** High (overwrites remote data; realistic for log uploads), Confirmed.
- **Area / platform:** smb, smbs. Windows and Linux.
- **Set-up:** Samba with `server min protocol = NT1`, share `s`, user `alice:apw`, remote file `log.txt` holding `ORIGINAL-LOG`.
- **Repro:** `curl -sS -a -u alice:apw -T new.txt smb://127.0.0.1:P/s/log.txt`
- **Expected:** the data is appended, or the option is refused before anything is written. The port already refuses unsupported options with exit 4 for the `oci`, `az` and `abfs` schemes.
- **Actual:** exit 0, no message, and `log.txt` holds only the new text. `-C 1 -T` is ignored in the same way: the whole file is rewritten.
- **Likely source:** `SmbProtocolHandler.cs`.
- **Acceptance check:** the file is `ORIGINAL-LOG` followed by the new text, or the command fails and the file is unchanged.

### EXT-237: `--odoh-proxy`/`--odoh-target` requests bypass a SOCKS proxy given with `-x`

- **Severity / confidence:** Medium, Confirmed.
- Repro: `curl --odoh-proxy http://127.0.0.1:P/proxy --odoh-target http://127.0.0.1:P -x socks5://127.0.0.1:PS http://www.example.test/`.
- Expected: requests go through the selected proxy (ADR-1546's rule). ADR-0904 has DoH requests choose a proxy for their own URL.
- Actual: `GET /.well-known/odohconfigs` reaches P directly, and the SOCKS log shows no connection to it.
- Source: `Extended/Features/ObliviousDoh/.../Http/ObliviousDohHttpClient.cs` and `ObliviousDohResolverHook.cs`.
- Acceptance: the SOCKS log shows the ODoH connections.

### EXT-238: `--ohttp-relay` picks its proxy by the hidden target's URL, not the relay's

- **Severity / confidence:** Medium, Confirmed.
- Repro: relay at `http://127.0.0.1:PR/`, key file `k.bin`, logging proxy `PX`.
  - a. `http_proxy=http://127.0.0.1:PX curl --ohttp-relay http://127.0.0.1:PR/ --ohttp-keys k.bin https://target/a`
  - b. `NO_PROXY=127.0.0.1 http_proxy=http://127.0.0.1:PX curl --ohttp-relay http://127.0.0.1:PR/ --ohttp-keys k.bin http://target/a`
- Expected (ADR-1662): "curl itself picks a proxy for each URL it fetches by that URL's scheme"; `NO_PROXY` is matched against the endpoint's host.
- Actual: in a the relay is contacted directly, bypassing `http_proxy`. In b the relay request goes through the proxy although `NO_PROXY` names it. With `https_proxy` set and an https target, the http relay request goes through `https_proxy`.
- Source: `ObliviousHttpTransferHook`.
- Acceptance: a appears in the proxy log; b does not.

### EXT-239: `--sigstore-bundle` trusts the bundle's unsigned `integratedTime`, so an expired signing certificate is accepted

- **Severity / confidence:** Medium (security weakening), Confirmed.
- Set-up: a self-made Fulcio-style CA; a leaf valid for 20 minutes 400 days ago; a bundle signed now with that old key, whose `tlogEntries` holds only `{"integratedTime":"<400 days ago>"}`.
- Repro: `curl --sigstore-bundle stolen.json --sigstore-root fulcio.pem --sigstore-identity dev@example.test --sigstore-issuer https://issuer.test http://127.0.0.1:P/evil` (I served the file with `file://`).
- Expected: refusal, or at least a warning. Help promises verification of "digest, signature, Fulcio certificate chain and signer identity" and does not say the time is unverified.
- Actual: `evil body`, exit 0, no warning. A leaked short-lived key therefore signs for ever. ADR-1101 lists log proofs as left out, but the user is never told.
- Source: `Extended/Features/Sigstore/Curl.Extension.Sigstore.UnitLibrary/SigstoreBundle.cs` and `SigstoreVerification.cs`.
- Acceptance: an entry without a verifiable signed entry timestamp or inclusion proof fails with exit 60, or prints a warning and help says so.

### EXT-240: `--resumable-upload` treats a 2xx append that states a smaller offset as complete

- **Severity / confidence:** Medium, Confirmed (mock, tus and IETF draft).
- Repro: a server whose PATCH answers 204 with `Upload-Offset: 10000` for a 20000-byte body; `curl --resumable-upload -T f20k http://127.0.0.1:P/files`.
- Expected: continue from 10000, or fail.
- Actual: exit 0 with half the file stored. `Upload-Complete: ?0` is ignored in the same way.
- Source: `ResumableUploadFlow.UploadAsync` never checks the append response's offset.
- Acceptance: 20000 bytes stored, or a non-zero exit.

### EXT-241: The IETF resumable upload ignores the server's `Upload-Limit: max-append-size`

- **Severity / confidence:** Medium, Confirmed (mock).
- Repro: a draft server whose OPTIONS states `Upload-Limit: max-append-size=1000`; upload 3000 bytes.
- Expected: appends of at most 1000 bytes. The draft says a client must not send larger ones.
- Actual: one 3000-byte PATCH, answered 413; exit 0, nothing stored.
- Source: `ResumableUploadTransferHook.OffersIetfDraft` parses the limit and drops it.
- Acceptance: three appends, 3000 bytes stored.

### EXT-242: A `--cache-dir` hit ignores `-f`, `--fail-with-body` and `--max-filesize`

- **Severity / confidence:** Medium, Confirmed.
- Repro: a server answering 404 with `Cache-Control: max-age=600`. `curl -s --cache-dir c http://127.0.0.1:P/x`, then `curl -sS -f --cache-dir c http://127.0.0.1:P/x`.
- Expected: exit 22, as without the cache; a `--replay` answer already applies `-f`.
- Actual: the 404 body is written, exit 0. `--max-filesize 5` on a larger cached body also exits 0. A cached 503 also answers `--retry`.
- Source: `HttpCacheTransferHook.Answered` always returns success.
- Acceptance: the second command exits 22; `--max-filesize` exits 63.

### EXT-243: `--cache-dir` does not separate `--compressed` requests

- **Severity / confidence:** Medium, Confirmed.
- Repro: a resource always sent with `Content-Encoding: gzip` and `max-age=600`. `curl -s --cache-dir c URL -o a`, then `curl -s --compressed --cache-dir c URL -o b`.
- Expected: `b` is decoded.
- Actual: `b` holds raw gzip bytes, exit 0. In the reverse order, the plain request gets decoded data.
- Source: `CacheableRequest` cache key.
- Acceptance: `b` equals the output of an uncached `--compressed` run.

### EXT-244: `--webdav-sync` on Windows loses one of two members whose names differ only by case

- **Severity / confidence:** Medium (silent loss in the local copy), Confirmed, Windows only.
- Server: dufs with `A.txt` = `UPPER` and `a.txt` = `lower`.
- Repro: `curl --webdav-sync sy http://127.0.0.1:P/dir/`, run twice.
- Expected: both contents kept, or an error naming the collision.
- Actual: both are reported `downloaded`, exit 0, but one file exists, holding `UPPER`. The second run reports both `current`. Linux keeps both.
- Source: `Extended/Features/WebDavTools/.../Sync/WebDavSyncPlanner.cs`.
- Acceptance: non-zero exit and a message naming the two members, or two files.

### EXT-245: `oci://` never answers a 401 that offers Basic before Bearer

- **Severity / confidence:** Medium, Confirmed (mock registry over TLS).
- Repro: the registry answers 401 with `WWW-Authenticate: Basic realm="r"` and then `WWW-Authenticate: Bearer realm="https://127.0.0.1:P/token",service="r",scope="repository:two:pull"`; `curl -u u:p oci://127.0.0.1:P/two:latest`. A single combined header line behaves the same.
- Expected (help): "a 401 is answered with the registry's Bearer token".
- Actual: exit 67, `The requested URL returned error: 401 (UNAUTHORIZED: auth)`; no token request is made. With Bearer alone it works.
- Source: `Extended/Protocols/OciRegistry/.../Auth/OciBearerChallengeParser.cs` and `OciRegistrySession.cs`.
- Acceptance: the token endpoint is asked and the manifest arrives, exit 0.

### EXT-217 (PARTLY FIXED): amqp and amqp1 ack a message whose body never reached stdout, when the body is under 4096 bytes (remainder of EXT-217)

- **Severity / confidence:** Medium (data loss; one message per failed receive, and exit 23 is reported), Confirmed.
- **Area / platform:** amqp, amqp1. Windows and Linux, 2x each.
- **Set-up:** RabbitMQ 4 on 127.0.0.1:P, `guest:guest`, durable queue `q` with 4 short messages. The same happens over amqp1 on ActiveMQ Artemis.
- **Repro:**
  - `curl -sS -u guest:guest amqp://127.0.0.1:P/%2F/q | true`
  - `curl -sS -u guest:guest amqp1://127.0.0.1:P/%2Fqueues%2Fq | true`
  - On Linux, also with `> /dev/full`.
  - Count with `rabbitmqctl list_queues name messages`.
- **Expected:** a message that could not be written is not acknowledged. The port already does this for `-o /dev/full` and for a 5000-byte body on stdout: exit 23, message kept.
- **Actual:** `curl: Failed writing body`, exit 23, and the queue goes from 4 to 3. On Artemis the next receives return messages 2 and 3, then nothing.
- **Cause:** `Hosts/Curl/Curl.Console/StandardOutputFailureDeferringStream.cs` swallows a stdout write failure until 4096 bytes have been offered, and its flush never throws. The write and flush in `WriteOutputAsync` (`Amqp0ClientFlow`, `Amqp1ClientFlow`) therefore succeed, and the ack follows.
- **Acceptance check:** with 4 short messages queued, each command above exits 23 and the queue still holds 4, for amqp and amqp1, on Windows (`| true`) and Linux (`| true` and `> /dev/full`).

### EXT-246: `-C`, `-r` and `--max-filesize` are silently ignored by many extended protocols

- **Severity / confidence:** Medium (exit 0 with a corrupted file), Confirmed.
- **Area / platform:** redis, amqp, amqp1, stomp, kafka, coap, dns, nats and the plugin protocol. grpc, mcp and signalr ignore `-r` and `--max-filesize`. Windows and Linux.
- **Set-up:** Redis on P, with key `k` = `0123456789`.
- **Repro:**
  - `printf ABCDE > f; curl -sS -C - -o f redis://127.0.0.1:P/0/GET/k`
  - `curl -sS -r 2-4 redis://127.0.0.1:P/0/GET/k`
  - `curl -sS --max-filesize 4 redis://127.0.0.1:P/0/GET/k`
- **Expected:** honoured, or refused. smb honours all three (exit 63 for `--max-filesize`). oci, az and abfs refuse `-r` and `-C` with exit 4.
- **Actual:** all exit 0. `f` becomes `ABCDE0123456789`, `-r` returns the whole value, and `--max-filesize 4` returns all 10 bytes.
- **Likely source:** each protocol handler; there is no shared check of the resume offset, range and size limit.
- **Acceptance check:** the first two commands either give the right bytes or exit 4 with `f` unchanged. The third exits 63.

### EXT-247: mcp: a result with an event-stream line over 65,536 bytes is lost with exit 8, after the tool ran

- **Severity / confidence:** Medium, Confirmed.
- **Area / platform:** mcp, mcps. Windows and Linux.
- **Set-up:** the MCP reference server ("everything", streamable HTTP) on P.
- **Repro:** build `body.json` as `{"name":"echo","arguments":{"message":"<66000 x characters>"}}`, then `curl -sS mcp://127.0.0.1:P/mcp -d @body.json`
- **Expected:** the tool's text on stdout, exit 0. The help states no limit, and tool results of this size (file contents, images) are normal.
- **Actual:** `curl: (8) An event stream line is longer than 65536 bytes.` 60,000 characters work; 66,000 and 200,000 fail. The tool has already run, so any side effect has happened and its result cannot be recovered.
- **Likely source:** `McpHttpConnectionReader.cs`, `MaxLineLength = 65536`, used by `McpEventStreamReader.TakeUntilLineEnd`.
- **Acceptance check:** messages of 66,000 and 1,000,000 characters are printed whole with exit 0.

### EXT-248: kafka consume fails when the broker throttles the client

- **Severity / confidence:** Medium, Confirmed.
- **Area / platform:** kafka, kafkas consume. Windows 2x, Linux 2x.
- **Set-up:** Kafka 4.x with about 6 MB in topic `t`, then `kafka-configs.sh --bootstrap-server localhost:9092 --alter --add-config consumer_byte_rate=500000 --entity-type clients --entity-name curl`.
- **Repro:** `curl -sS kafka://127.0.0.1:P/t -o out.bin`
- **Expected:** the client waits for the broker's throttle time and fetches again. Under a quota, Kafka answers Fetch with an empty response and a non-zero `throttle_time_ms` (KIP-219).
- **Actual:** `curl: (8) Kafka response holds 0 entries where the request named one`, with nothing written. A producer quota causes no failure.
- **Likely source:** `KafkaResponses.ReadFetch` / `ExpectOne`, and `KafkaClientFlow.ConsumeAsync`.
- **Acceptance check:** the repro exits 0 with the same bytes as without the quota.

### EXT-249: smb hangs when the server closes the connection

- **Severity / confidence:** Medium, Confirmed.
- **Area / platform:** smb, smbs. Windows and Linux.
- **Set-up:** a TCP listener on P that accepts, reads the first request and closes the connection.
- **Repro:** `curl -sS -u a:b smb://127.0.0.1:P/s/f`
- **Expected:** a prompt receive error such as exit 56, as redis and nats give.
- **Actual:** no output and no exit. The process was still running when killed: after 20 s (Windows, 2x) and after 7 s (Windows and Linux). With `-m` it ends only at the limit, with exit 28. Cutting a real Samba session at 38 different byte positions gave exit 28 every time (Windows).
- **Likely source:** `SmbMessageReader` and `SmbSessionEstablisher`; a zero-byte read is not treated as end of stream.
- **Acceptance check:** the repro exits non-zero within 2 seconds without `-m`.

### EXT-250: Exit 0 with a missing or partial result when a peer ends the exchange early

One symptom in four protocols, each with its own source location.
- **Severity / confidence:** Medium, Confirmed. Windows and Linux.
- **socketio** (`SocketIoSession.RunAsync`):
  - Set-up: a mock completes the handshake, sends `42["first",1]`, then either sends half a WebSocket frame or closes TCP. No Close frame, no Socket.IO disconnect.
  - Repro: `curl -sS socketio://127.0.0.1:P/`
  - Actual: `["first",1]`, exit 0. A `signalr://` connection cut the same way gives exit 8, `closed the connection without a WebSocket Close frame`.
- **signalr** (`SignalRHubSession.ReadUntilEndAsync`, `Ends`):
  - Set-up: a mock hub completes the handshake, reads the invocation, then sends `{"type":7}` or a WebSocket Close with code 1011, with no completion message.
  - Repro: `curl -sS signalr://127.0.0.1:P/hub -d '{"type":1,"target":"DeleteAll","arguments":[]}'`
  - Actual: no output, exit 0. A stream invocation (type 4) cut after one item also exits 0. Help: it "writes its result or each stream item". Here no result ever came.
- **nats** (`NatsSession`; only status 503 is recognised):
  - Set-up: a JetStream stream `S` with an empty durable pull consumer `D`.
  - Repro: `curl -sS "nats://127.0.0.1:P/%24JS.API.CONSUMER.MSG.NEXT.S.D?request" -d '{"batch":1,"no_wait":true}'`
  - Actual: empty output, exit 0, and nothing in `-v`. A script cannot tell this from an empty message. The same happens when a pull with `expires` runs out.
- **amqp1** (`Amqp1ClientFlow.ReceiveMessageAsync`, which never reads the transfer's `aborted` field):
  - Set-up: a mock sends a transfer with `more=true` and data `HALF`, then a transfer for the same delivery with `aborted=true`, then a complete message `WHOLE`.
  - Repro: `curl -sS amqp1://127.0.0.1:P/q`
  - Actual: writes `HALF`, sends an `accepted` disposition, then exits 8 (`transfer where detach was expected`). AMQP 1.0 says an aborted delivery must be discarded. The case with no following message was not run.
- **Expected:** a non-zero exit with a text naming the cause. For amqp1, `HALF` is never written.
- **Acceptance check:** socketio exits 8. signalr exits non-zero for both endings. The nats request exits non-zero naming the 404 or 408 status. amqp1 does not print `HALF`.

### EXT-251: smb file names outside ASCII cannot be read, and uploads create garbled names

- **Severity / confidence:** Medium, Confirmed.
- **Area / platform:** smb, smbs. Windows and Linux.
- **Set-up:** Samba with NT1 allowed, share `s`, holding `höhe ü.txt`.
- **Repro:**
  - `curl -sS -u alice:apw "smb://127.0.0.1:P/s/h%C3%B6he%20%C3%BC.txt"`
  - `curl -sS -u alice:apw -T a.txt "smb://127.0.0.1:P/s/%C3%B1ame.txt"`, then list the share on the server.
- **Expected:** the first returns the file. The second creates `ñame.txt`.
- **Actual:** the first gives `curl: (78) Remote file not found`. The second exits 0 but creates a file with a garbled name.
- **Likely source:** the smb message encoder sends raw UTF-8 bytes without the SMB1 Unicode flag.
- **Acceptance check:** both commands exit 0, and the server lists `ñame.txt`.

### EXT-205 (PARTLY FIXED): Some credential query names are still written in clear to `--log-file` redirect lines and otel `url.full`

- **Severity / confidence:** Low, Confirmed. Area: log/otel redaction.
- Repro: a server answering 302 with `Location: http://127.0.0.1:P/x?access%5Ftoken=SECRET&private_token=SECRET&client_assertion=SECRET`, then `curl -sS -L --log-level verbose --log-file l.txt http://127.0.0.1:P/redir`.
- Expected (ADR-1617): "replaces the value of each credential query parameter".
- Actual: `SECRET` appears in `l.txt`. The names that leak are:
  - percent-encoded: `access%5Ftoken`, `ap%69key`
  - tokens and OAuth: `private_token`, `job_token`, `oauth_token`, `client_assertion`, `code_verifier`, `jwt`, `bearer`, `auth`
  - passwords and keys: `passwd`, `pwd`, `session`, `secret_key`, `subscription-key`, `x-functions-key`
  - `;token=`
- Source: `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CredentialQueryRedactor.cs`; it compares undecoded names with a fixed list.
- Acceptance: `grep SECRET l.txt` is empty, and so is the exported span.

### EXT-221 (PARTLY FIXED): An existing 0644 output file keeps 0644 when credentials are written to it

- **Severity / confidence:** Low, Confirmed, Linux.
- Repro: `touch h.har; chmod 644 h.har; curl -sS --har h.har -H 'X-Api-Key: S' http://127.0.0.1:P/ -o /dev/null; stat -c %a h.har`.
- Expected: 600, as for a new file. `--oauth2-token-cache` does tighten an existing file.
- Actual: 644. The same happens for `--log-file`, `--csharp` and `--powershell`.
- Source: `UnixCreateMode` applies only when a file is created (`HarTransferHook`, the code-file writer, `DiagnosticLogWriter`).
- Acceptance: `stat` prints 600.

### EXT-252: s3 uploads above 78.1 GiB fail only after sending 78 GiB

- **Severity / confidence:** Low, Confirmed twice on Linux with a mock enforcing S3's 10,000-part limit; the code is shared with Windows.
- Repro: `truncate -s 83886080001 big; curl -u a:b -T big s3://b/k`.
- Expected: a part size that fits a known length, as Azure does (ADR-1213), or a refusal up front.
- Actual: 10,000 parts are sent, then exit 22 `InvalidArgument: Part number must be an integer between 1 and 10000`. The parts stay on the server, because no abort is sent (documented).
- Source: `S3Operations.UploadAsync`, fixed 8 MiB `partSize`.
- Acceptance: part numbers stay at 10000 or below and the upload completes.

### EXT-253: `--max-filesize` is ignored by s3, gs, az, abfs and oci

- **Severity / confidence:** Low, Confirmed.
- Repro: `curl --max-filesize 2 s3://b/k -o o` on a longer object.
- Expected: exit 63, as over http, or a refusal with exit 4.
- Actual: the whole object is written, exit 0.
- Source: the storage protocol handlers.
- Acceptance: exit 63.

### EXT-254: `--mldsa-verify` refuses a normal chain that leaves out the root

- **Severity / confidence:** Low, Confirmed on Linux. On Windows, Schannel failed these ML-DSA handshakes with exit 35.
- Server: `curlreview/nginx-mldsa:1`, which sends leaf and intermediate.
- Repro: `curl --cacert root-mldsa.pem --mldsa-verify https://localhost:P/`.
- Expected: accepted. RFC 8446 4.4.2 lets a server omit the root, and ADR-1126 itself says the server "sends its intermediates".
- Actual: exit 60, `the issuer of certificate 1 is not in the server's chain`. The option passes an all-ML-DSA chain only if the server also sends its root.
- Source: `MlDsaCertificateCheckHook.cs`.
- Acceptance: the repro exits 0; with a wrong `--cacert` it exits 60.

### EXT-255: `--compression-dictionary` stores response bodies world-readable

- **Severity / confidence:** Low, Confirmed, Linux.
- Repro: `curl --compression-dictionary dd URL_WITH_Use-As-Dictionary -o x; stat -c %a dd dd/*`.
- Expected: 700/600, as `--cache-dir` (ADR-1594).
- Actual: 755/644.
- Source: `DictionaryStore.StoreAsync`.
- Acceptance: `stat` prints 700 and 600.

### EXT-256: `--replay` answers a different `-r` range with the recorded one

- **Severity / confidence:** Low, Confirmed.
- Repro: `curl --record rec -r 0-4 URL`, then `curl --replay rec -r 5-9 URL`.
- Expected: no match, or the limit stated in help. ADR-1135 leaves request headers out of the key but does not mention ranges.
- Actual: bytes 0-4, exit 0.
- Source: the record-replay key.
- Acceptance: a non-zero exit, or bytes 5-9.

### EXT-257: `--http-file` sends a REST Client `<@ file` body line as text

- **Severity / confidence:** Low, Confirmed.
- Repro: a `.http` file whose body is `<@ body.txt`; `curl --http-file r.http`.
- Expected: the file's content with variables filled in, or an error. ADR-1073 does not list it as left out.
- Actual: the literal `<@ body.txt` is sent, exit 0. Also, `QUERY url` and lower-case `get url` are taken as host names (exit 6).
- Source: `HttpFileParser.cs`.
- Acceptance: the server receives the file's content, or a non-zero exit.

### EXT-258: `oci://` fails when a registry redirects to itself

- **Severity / confidence:** Low, Confirmed (mock).
- Repro: a blob GET answered 307 to another path on the same registry, which also needs the token; `curl -u u:p oci://127.0.0.1:P/name@sha256:...`.
- Expected: the token is kept on the same origin, or the 401 is answered.
- Actual: the redirect is sent without `Authorization`, giving exit 67. Withholding the token from other hosts is correct.
- Source: `OciPullFlow.FollowRedirectsAsync`.
- Acceptance: exit 0 with the blob.

### EXT-259: `--ohttp-relay` without `--ohttp-keys` contacts the target directly, and help does not say so

- **Severity / confidence:** Low, Confirmed.
- Repro: `curl --ohttp-relay http://127.0.0.1:PR/ http://127.0.0.1:P/secretpath`.
- Expected: help warns that the target sees the client's address (ADR-1157 documents the direct fetch).
- Actual: P receives `GET /.well-known/ohttp-gateway` straight from the client.
- Source: the ohttp-relay extension description.
- Acceptance: the help text states it.

### EXT-260: `--resumable-upload`: two small reporting and fallback errors

- **Severity / confidence:** Low, Confirmed (mock).
- a. When the creation request is refused (413 or 500) or redirected (307), `%{size_upload}` prints 20000 although no byte was sent. Source: `ResumableUploadOutcome.WriteAsync`.
- b. When the server closes the OPTIONS connection, curl exits 52. ADR-1658 says "An OPTIONS that fails ... counts as no support", which means a plain upload.
- Acceptance: a prints 0; b stores the file.

### EXT-261: amqp1 accepts and discards a message whose body it cannot print

- **Severity / confidence:** Low, Confirmed.
- **Area / platform:** amqp1. Windows and Linux, 2x each, against a mock.
- **Set-up:** a mock sends one unsettled message whose amqp-value body is the map `{"k1":"val1"}`.
- **Repro:** `curl -sS amqp1://127.0.0.1:P/q -w '%{exitcode} %{size_download}'`
- **Expected:** the value is written, or an error is given and the message is not accepted. The documented decision covers only binary, strings, symbols and scalars, and says nothing about maps or lists.
- **Actual:** `0 0`, no output even with `-v`, and an `accepted` disposition, so the message is removed from the queue. ActiveMQ's own JMS map message arrived as JSON and is not affected.
- **Likely source:** `Amqp1ClientFlow.WriteOutputAsync`.
- **Acceptance check:** the repro prints the map, or exits non-zero without sending `accepted`.

### EXT-262: plugin protocol: a password from `-u` or netrc is dropped silently when the URL names a user

- **Severity / confidence:** Low, Confirmed.
- **Area / platform:** plugin protocol. Windows and Linux.
- **Set-up:** any helper `curl-proto-x` on PATH that logs its commands. `nrc` holds `machine h login nu password SECRET`.
- **Repro:** `curl -sS -u nu:SECRET x://nu@h/p` and `curl -sS --netrc-file nrc x://nu@h/p`
- **Expected:** help: "one with -u fails with exit 4, before the helper runs".
- **Actual:** exit 0. The helper runs with `get x://nu@h/p` and is never told that a password was given.
- **Likely source:** `HelperProtocolHandler.OptionRefusal`, the condition `context.Url.User is null`.
- **Acceptance check:** both commands exit 4 and the helper does not start.

### EXT-263: Misleading errors: refused Kafka tokens, malformed Kafka metadata, and early helper replies

- **Severity / confidence:** Low, Confirmed. Each has its own cause.
- **Refused Kafka OAUTHBEARER token** (Windows and Linux):
  - Set-up: a SASL_PLAINTEXT listener with OAUTHBEARER and the unsecured validator.
  - Repro: `curl -sS --oauth2-bearer garbage kafka://127.0.0.1:P/t -d x` (an expired token does the same).
  - Actual: `curl: (8) Kafka broker answered error 34 (UNNAMED) for topic t partition 0`.
  - Expected: exit 67, which the code's own comment promises when a broker "refuses the token".
  - Source: `KafkaClientFlow.AuthenticateBearerAsync` ignores the `{"status":"invalid_token"}` reply.
- **Negative port in Kafka metadata** (Windows and Linux, 2x each):
  - Set-up: a mock broker answers Metadata v4 with port -1493145194.
  - Repro: `curl -sS kafka://127.0.0.1:P/t`
  - Actual: `curl: (2) Port ('-1493145194') must be a non-negative value. (Parameter 'Port')` plus a second line of .NET text.
  - Expected: exit 8.
- **A helper answers before reading a large upload** (plugin protocol):
  - Set-up: a helper `curl-proto-x` that answers `error denied` without reading stdin.
  - Repro: `curl -sS -T 3MB.bin x://h/p`
  - Actual: `(56) Failure talking to curl-proto-x: The pipe has been ended.` (Windows) or `Broken pipe` (Linux).
  - Expected: the helper's own message.
  - Source: `HelperExchange.RunAsync` / `WriteUploadAsync`.
- **Acceptance check:** exits 67 and 8 for the two kafka cases, and the text `denied` for the helper case.

### EXT-264: `--ssl-reqd` is ignored by plaintext extended schemes

- **Severity / confidence:** Low, Confirmed. The TLS schemes are the documented way to get TLS, but the option gives false assurance.
- **Area / platform:** nats, redis, stomp, amqp, amqp1, mqtt5. Windows and Linux, 2x each.
- **Set-up:** plaintext servers. The nats, redis, stomp, amqp and amqp1 runs all sent a password.
- **Repro:** `curl -sS --ssl-reqd -u bob:bpw nats://127.0.0.1:P/a -d x`
- **Expected:** exit 64 before credentials are sent, as `xmpp://` does with `--ssl-reqd` when the server offers no TLS.
- **Actual:** exit 0. The login and data go over the unencrypted connection with no warning.
- **Acceptance check:** exit 64 and no credentials on the wire, or help text saying the option does not apply to these schemes.

### EXT-265: `%{proxy_used}` is 0 for transfers that went through a proxy

- **Severity / confidence:** Low, Confirmed.
- **Area / platform:** seen for every extended scheme that completed through a proxy (Windows); redis and smb rechecked on Linux.
- **Set-up:** an HTTP CONNECT proxy on P, Redis on P2.
- **Repro:** `curl -sS -x http://127.0.0.1:P redis://127.0.0.1:P2/0/PING -w '%{proxy_used}'`
- **Expected:** 1. The proxy log shows the CONNECT. The port prints 1 for `http://` and `ftp://` through the same proxy.
- **Actual:** `PONG` and 0.
- **Note for Part A:** `dict://` through the port also prints 0, where the reference curl 8.24.0 prints 1. The cause is probably shared.
- **Acceptance check:** the repro prints 1, and 0 without `-x`.

---

## Appendix — servers and how this run differed

- The last report's STD-472 is withdrawn; see the status table in the verdict section.
- Severity changes made by the orchestrator: EXT-217 is Medium, as in the last report, because one message is lost per failed receive and exit 23 is reported. EXT-236 is High, the same as the identical fault on the storage schemes.
- The Linux port ran in WSL Ubuntu and inside `curlreview/debian-curl:1` or Debian-based Python containers, next to the reference containers on the same network namespace.
- No new Docker image was needed. New uses of existing images are in `TestServers.md`.
