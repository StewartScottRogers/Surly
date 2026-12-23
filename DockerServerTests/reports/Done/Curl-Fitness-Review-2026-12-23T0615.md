# Curl Fitness Review — 2026-12-23T0615

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-23T0615 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `23b14fca0e54489ee0e3140bcac17b3a4ce52863`, 94 commits after `f741b75` (report 2026-12-21T1902) |
| Binaries tested | Official `preview` release (published 2026-12-23 07:44 UTC), `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified; release `targetCommitish` equals the cloned HEAD |
| Target version | **curl 8.24.0** (ADR-1641, `Gap/Baselines/target.json`), unchanged since the last report |
| Primary reference (Part A) | Official curl 8.24.0 for Windows from curl.se (`curl-8.24.0_1-win64-mingw`, LibreSSL 4.4.1; no NTLM) |
| Linux references | curl 8.24.0 in `curlimages/curl:8.24.0` (OpenSSL, libssh2) and `i81b4u/byo-curl:8.24.0-2026121601` (HTTP/3, GSS-API, OpenLDAP) |
| Secondary references | Windows' own `curl.exe` 8.23.0 for Schannel-only text; `i81b4u/byo-curl:8.23.0-2026120101` to tell 8.23 to 8.24 changes apart |
| Platforms | Windows 11 x64; Linux x64 (WSL Ubuntu) |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 10 | 29 | 61 | 100 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 8 | 32 | 21 | 61 |

The counts include what is left of earlier findings, which keep their old ID and are marked PARTLY FIXED or NOT FIXED. Findings are sorted by severity within each part.

Eight parallel reviewers did the testing and re-checked every finding of report 2026-12-21T1902. The orchestrator then reproduced **every High finding** itself; each one says below exactly which cases that covered.

### Protocols

- **Original (C curl) protocols, Part A:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`, `ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss` (`ipfs`/`ipns` are rewritten into HTTP gateway requests).
- **Extended (.NET-only) protocols, Part B:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`, `grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`, `natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`, `stomps`, `webtransport`, `xmpp`, `xmpps`, and the plugin protocol (`curl-proto-<scheme>` helpers). The list is unchanged since the last report.
- **Part B also covers** the extension options listed by `curl --extended-help`, including `--ntlm`.

## Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: 8 High findings in Part B. Five of them weaken security or privacy, and three lose or overwrite data with exit 0.** There is no Critical finding. All 9 High findings of the last report are fixed, and so are all 9 of its security blockers. Seven of today's eight are new, mostly from options tested in depth for the first time or used together; the eighth (EXT-240) is an open finding raised from Medium.

**Blockers: fix before any release (security and privacy):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-266 | High | `--dane` accepts an impostor that also sends the real site's intermediate certificates |
| EXT-267 | High | `--ssh-jump` and `--wireguard` silently ignore a SOCKS proxy or CONNECT tunnel and connect without it |
| EXT-268 | High | OAuth2 token requests (with the client secret), telemetry and Privacy Pass requests go around `--ssh-jump` and `--wireguard` |
| EXT-269 | High | `--masque` with `--http3` connects straight to the target when the proxy refuses or is slow |
| EXT-289 | High | `--cache-dir` with `-c` serves one user's logged-in page to another session |
| EXT-270 | Medium | `--dns-over-quic` ignores `--cacert` and trusts public roots the user replaced |
| EXT-273 | Medium | `--dns-over-tls` lookups bypass the proxy given with `-x`, and the help does not say so |
| EXT-291 | Medium | `--ws-extended-connect` ignores `-x` and `ALL_PROXY` and connects directly; it also drops credentials and headers |
| EXT-259 | Low | `--ohttp-relay` without `--ohttp-keys` shows the client's address to the target, and the help does not say so |
| EXT-274 | Low | a password in a `--masque` template is sent in the request line, where proxies log it |
| EXT-301 | Low | server text reaches the terminal with raw control characters |

**Before claiming ready for release: data loss or silent wrong operation:**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-240 | High | `--resumable-upload` reports success when the server stored only part of the file |
| EXT-277 | High | a coap upload over 1024 bytes stops after the first block, exit 0, when the server handles blocks one by one |
| EXT-282 | High | `-T tags.xml "az://…?comp=tags"` replaces the blob with the tags file (seen on Azurite) |
| EXT-217 | Medium | amqp and amqp1 acknowledge a short message that never reached stdout |
| EXT-242 | Medium | a `--cache-dir` hit ignores `-f` and `--max-filesize` |
| EXT-243 | Medium | `--cache-dir` mixes `--compressed` and plain requests, writing raw gzip bytes |
| EXT-244 | Medium | on Windows, `--webdav-sync` loses one of two names that differ only by case |
| EXT-246 | Medium | `-C`, `-r` and `--max-filesize` are ignored by the messaging protocols; `-C -` corrupts the local file |
| EXT-247 | Medium | an mcp result with a line over 65,536 bytes is lost after the tool ran |
| EXT-250 | Medium | socketio, signalr, nats and amqp1 exit 0 with a missing or partial result |
| EXT-251 | Medium | smb uploads with a non-ASCII name create a garbled name, exit 0 |
| EXT-256 | Medium | `--replay` ignores ranges, and with `-C -` corrupts the file |
| EXT-283 | Medium | an smb download is cut short with exit 0 when the remote file shrinks |
| EXT-290 | Medium | `--cache-dir` empties the output file, exit 0, when a 304 carries another validator |
| EXT-292 | Medium | `--ws-extended-connect` reports success for a message that was cut off |
| EXT-293 | Medium | plugin and mcp transfers ignore `-C` and `-r`; `-C -` corrupts the local file |
| EXT-295 | Medium | `--openapi` sends a request, even a DELETE, to another resource when a path value is `..` or empty |
| EXT-296 | Medium | code from `--csharp` and `--powershell` empties the remote file when the command was a `-T` upload |
| EXT-297 | Medium | `--http-file` can send the wrong file, because it looks in the current folder |
| EXT-253 | Low | the storage schemes ignore `--max-filesize` |
| EXT-257 | Low | `--http-file` sends a `<@ file` body line as text |
| EXT-261 | Low | amqp1 accepts and discards a message whose body it cannot print |
| EXT-262 | Low | the plugin protocol drops a given password without notice when the URL names a user |
| EXT-276 | Low | `--dpop` sends a refused POST twice |
| EXT-286 | Low | `-R` and `--compressed` are silently ignored by storage downloads |
| EXT-299 | Low | mcp prints nothing, exit 0, for a result that has only `structuredContent` |

**The last report's Part B findings (2026-12-21T1902), status now: 16 of 41 are fixed.** EXT-229, EXT-234, EXT-237, EXT-238, EXT-239, EXT-264, EXT-205, EXT-221 and EXT-255 were its security blockers; all nine are fixed.

| ID | Status now | Evidence |
| --- | --- | --- |
| EXT-205 | **FIXED** | Lin; The log file and HAR contain none of the listed secrets, percent-encoded names included. The orchestrator checked `url.full` in the OpenTelemetry export on Windows: 16 credential names, percent-encoded ones included, were all redacted. |
| EXT-217 | NOT FIXED | Win, Linux; amqp and amqp1: 4 short messages queued. Each receive with a dead stdout exits 23, yet the queue goes 4, 3, 2, 1, 0. (Port task BL-7028 is open.) |
| EXT-218 | **FIXED** | Win, Linux; stomp(s): dead pipe, closed stdout, `-o nodir/x`, `/dev/full`: exit 23, all 3 messages kept. 1000 messages kept too. |
| EXT-221 | **FIXED** | Lin; Existing 0644 output files become 0600, also through a symlink. |
| EXT-229 | **FIXED** | Win, Lin; `--require-sct`, `--mldsa-verify` and `--dane` with a failing check all exit 60 over TCP, h2, `--http3`, `--http3-only`, Alt-Svc and `--next` reuse. WebTransport and coaps also exit 60. The DoT and DoH resolvers exit 6 and name the check. The control without the check gives 200 over HTTP/3. |
| EXT-230 | **FIXED** | Windows; versitygw and MinIO: `-T tags.xml "s3://b/k?tagging"` sets the tags and leaves the object unchanged. A query at 8 MiB or more, from a file or stdin, exits 4 with the object intact. One byte below 8 MiB, the query is sent and the server rejects the body; object intact. The az counterpart still has a gap (EXT-282). |
| EXT-231 | **FIXED** | Windows (all six schemes), Linux (s3); `-a -T` exits 4 on s3, gs, az, abfs, abfss and oci. On s3 the object was re-read and is unchanged. |
| EXT-232 | **FIXED** | Windows, Linux; Python `http.server`: `200 10` on both runs, also with `max-age=0`. Conflicting validators still fail, see EXT-290 |
| EXT-233 | **FIXED** | Windows, tusd v2.10.3; 12 breaks (FIN, RST, whole body consumed; 170 KB and 8 MB; proxy set to break 1 or 3 connections): full offset, same SHA-1, exit 0 |
| EXT-234 | **FIXED** | Win; The Privacy Pass directory request appears in the HTTP proxy log (`-x`, `ALL_PROXY`) and the SOCKS log. With a dead proxy: exit 7, nothing reaches the issuer. |
| EXT-235 | **FIXED** | Win, Linux; stomp `--retry 2 -o f` gives `msg1 msg2 msg3 late`. mqtt5 keeps its bytes as well. Also good with `-Z`, `--no-clobber`, `-O`, `--output-dir`, `-C -`. |
| EXT-236 | **FIXED** | Windows, Linux (`-a`); Samba: `-a` appends. `-C -` and `-C N` add at the end. Missing, empty and over-4 GiB remote files work. After a cut transfer, `-a --retry` adds the whole file again behind the partial data, exit 0. |
| EXT-237 | **FIXED** | Win; The SOCKS log shows the endpoint connection. With a dead SOCKS proxy nothing reaches the server. |
| EXT-238 | **FIXED** | Win; The relay request and the keys URL use the proxy chosen for their own URL. Dead proxy: exit 7. |
| EXT-239 | **FIXED** | Win; An expired certificate with an unsigned `integratedTime` gives exit 60, "the bundle does not prove when it was signed". A bundle with a proven late signing time, a wrong key or a wrong log is refused too; a real public cosign bundle passes. |
| EXT-240 | NOT FIXED | Windows, Linux; 10000 of 20000 bytes stored, exit 0, tus and IETF |
| EXT-241 | PARTLY FIXED | Windows, Linux; Now exits 22 instead of 0, but still sends one oversized PATCH |
| EXT-242 | NOT FIXED | Windows (all variants), Linux (`-f`); Cached 404 with `-f`: body, exit 0 |
| EXT-243 | NOT FIXED | Windows (both orders), Linux (plain first); `--compressed` hit gives raw gzip bytes |
| EXT-244 | NOT FIXED | Windows; `A.txt` and `a.txt` both "downloaded", one file kept. Folders `D/` and `d/` merge too |
| EXT-245 | NOT FIXED | Windows; Basic before Bearer, in two header lines or one combined line: exit 67, no token request. Backlog BL-7027 is open. |
| EXT-246 | NOT FIXED | Win, Linux; redis `-C -` corrupts the file, exit 0. `-r` and `--max-filesize` are ignored. (BL-7029 is open.) / Windows; s3, gs and smb honour `-r` and `-C` on downloads. abfss refuses both; oci refuses `-r` (`-C` not run on oci; az not run for either). smb gives exit 63 for `--max-filesize`; the storage schemes ignore it (EXT-253). |
| EXT-247 | NOT FIXED | Windows, Linux; 66,000 characters: exit 8. 1,000,000 also fails on Windows |
| EXT-248 | NOT FIXED | Win 2x, Linux 2x; A throttled Kafka consume exits 8, with nothing or part of the data written. (BL-7031 is open.) |
| EXT-249 | NOT FIXED | Windows, Linux; Server closes after the first request: no exit without `-m` (killed after 8 s on Windows, 7 s on Linux). With `-m 4`: exit 28. |
| EXT-250 | NOT FIXED | Win, Linux; All four protocols still behave as reported. amqp1 also exits 0 with `HALF` when no message follows. (BL-7033 is open.) |
| EXT-251 | NOT FIXED | Windows; Linux read only; `%C3%B1ame.txt` uploads with exit 0 under a garbled server name. |
| EXT-252 | NOT FIXED | Linux; For an 83,886,080,001-byte file, every part sent is still 8,388,608 bytes and nothing is refused up front. I stopped after 37 parts and did not repeat the 78 GiB run. |
| EXT-253 | NOT FIXED | Windows (s3, gs, az, abfss, oci), Linux (s3); `--max-filesize 2` on an 8-byte object: exit 0, whole object delivered. |
| EXT-254 | NOT FIXED | Lin, Win; A normal chain without the root is still refused with 60. Port task BL-7035 is still in Backlog. |
| EXT-255 | **FIXED** | Lin; Directory 0700, files 0600. |
| EXT-256 | NOT FIXED, worse than reported | Windows, Linux; `-C -` with `--replay` corrupts the output file |
| EXT-257 | NOT FIXED | Windows, Linux; `<@ body.txt` sent as text |
| EXT-258 | NOT FIXED | Windows; Same-origin 307: the second request has no `Authorization`, exit 67. |
| EXT-259 | NOT FIXED | Win; The help still does not say the target is contacted directly without `--ohttp-keys`. |
| EXT-260 | NOT FIXED (a and b) | Windows, Linux; a: `413 20000`. b: exit 52 |
| EXT-261 | NOT FIXED | Win, Linux; Map and list bodies: no output, exit 0, message accepted. (BL-7039 is open.) |
| EXT-262 | NOT FIXED | Windows, Linux; Helper runs, exit 0, password dropped |
| EXT-263 | NOT FIXED | Win, Linux; All three parts still reproduce. (BL-7061 is open.) |
| EXT-264 | **FIXED** | Win; redis, nats, stomp, amqp, amqp1, mqtt5, kafka, coap, grpc, mcp, signalr and socketio all exit 64 with nothing on the wire. `smb://` still proceeds (ADR-1704, deliberate). `s3`/`az` http endpoints are the known BL-7105, not tested. |
| EXT-265 | NOT FIXED | Win; `%{proxy_used}` prints 0 for redis and nats through a proxy. |

**Strengths:**
- **The fixes hold.** The nine High fixes survived close variants: 12 broken resumable uploads all completed, 1,000 stomp messages survived a dead reader, and certificate checks now refuse over TCP, HTTP/2, HTTP/3, WebTransport, coaps and the encrypted DNS resolvers.
- **Credentials over cleartext:** `--ssl-reqd` stops 12 cleartext extended protocols with exit 64 before anything is sent.
- **TLS and logins:** 10 extended schemes refuse an untrusted certificate, and refused logins exit 67 on seven protocols.
- **Data:** bodies up to 60 MiB over amqp and amqp1, 14 MiB over mqtt5 and 7 MiB over Kafka, NATS, Redis and WebTransport arrived intact, and bursts of 20,000 to 50,000 messages lost none.
- **Storage:** uploads around the 8 MiB part boundary were correct on s3 and az, a failed part left the old object in place, and tampered or mismatched digests were refused.
- **Path safety:** `--webdav-sync` refused 10 hostile names and wrote nothing outside its folder.

**Limits of this verdict:**
- **Platforms:** Windows x64 and Linux x64 only. No macOS and no Linux arm64. Several Part B findings were run on one platform only; each says which.
- **Mocks, not products:** EXT-240, EXT-277, EXT-278 and EXT-290 rest on scripted servers. The MASQUE proxy, SSH jump host and NTLM server were also our own.
- **EXT-282 was seen on Azurite, Microsoft's emulator, not on real Azure.** A second emulator did not overwrite the blob. If real Azure does not either, Medium fits better.
- **Not tested in Part B:** real AWS, Azure or Google Cloud; `--user-from-keychain` (it would touch the user's real store); mcps and MCP behind OAuth; `--ws-extended-connect h3`; the OAuth2 device flow; NTLM on Linux and against IIS; a real IETF-draft upload server; WebTransport through SOCKS5; CoAP observe with a failing output; `--graphql`, `--connect-rpc`, `--grpc-web` and `--ws-subprotocol` against real servers; most storage cases on Linux.
- **Not tested in Part A:** Windows Negotiate with a real ticket; `--ech`; LDAP StartTLS; the full option sweep on Linux; `--ssl-sessions` and HTTPSIG against a Linux reference (no reference build has them); real mail servers and live RTSP servers this time.

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, **8 High**, and data-loss findings on both platforms.

---

## Part A — Original C curl protocols

Each finding compares the port with curl 8.24.0. Source paths are relative to the Curl repository or name the class. `BL-` and `ADR-` numbers are the Curl repository's own.

**The last report's Part A findings, status now: 13 of 79 are fixed.** Of its 9 High findings, 8 are fixed; STD-518 is partly fixed, and what is left of it is Medium.

| ID | Status now | Evidence |
| --- | --- | --- |
| STD-475 | NOT FIXED | Endless chunked 407: exit 28 after 5 s; curl exits 7 at once |
| STD-493 | NOT FIXED | Linux; `-K d`, `-H @d`, `--proxy-header @d`, `--url @d` exit 26. The extra `Failed to open d` line remains. |
| STD-495 | NOT FIXED | Windows; `RSA Public Key: 2048`, `sys` has `RSA Public Key (2048 bits)`. |
| STD-497 | NOT FIXED | Linux; Error texts still differ; exit codes match. |
| STD-507 | NOT FIXED | Both; Items 1, 2, 3, 4, 6 and 7 differ. Item 5 was not verified. |
| STD-517 | **FIXED** | Windows; With a cert for `other.example` only, `-k ldaps://localhost` and `127.0.0.1`, and `foo.localhost`, exit 0 and print the entry. System32 curl 8.23.0 does the same; 8.24.0 was not run on these cases. Without `-k`, still exit 60. A matching `--cacert` with the wrong name also gives 60. |
| STD-518 | PARTLY FIXED | Linux; Chain sent for PEM, all-in-one PEM, P12, encrypted and DER keys, `--proxy-cert` and STARTTLS. Fails when the issuer is only in the trust store. |
| STD-519 | **FIXED** | Linux; 222 weak and strong certificate cases equal the references on both routes; 222 on Windows equal `sys`. No good certificate refused. |
| STD-520 | **FIXED** | Linux; Apache mod_auth_gssapi plus a KDC: no reuse across identities, same-identity reuse kept. |
| STD-521 | **FIXED** | Linux, Windows; Old content is kept for an unwritable folder, symbolic and hard links, dangling link, modes 444 and 000, and a full tmpfs, for `-c`, `--hsts` and `--alt-svc`. One gap in file modes: STD-608. |
| STD-522 | **FIXED** | 5 runs of 10 files all complete per platform; 3 runs of 1,100 URLs against default nginx all correct |
| STD-523 | **FIXED** | 12 proxy behaviours, each plain, with `-Z`, `-p` and retry, equal curl |
| STD-524 | **FIXED** | Both; `213 0` with data gives 26 bytes, exit 0. 13 variants (`-o`, `-C`, `-r`, `-B`, `-P`, `-I`, `-z`, `--max-filesize`, empty file and others) match in result and output. `150 … (0 bytes)` still loses data; see STD-543. |
| STD-525 | **FIXED** | Both; 16 header combinations on SMTP and IMAP, plus attachments, nested parts and encoders, match. The only differences were non-ASCII arguments on Windows, where the reference is an ANSI build. |
| STD-526 | **FIXED** | Linux; 19 alerts, both routes, HTTPS proxy and imaps: exit codes equal. |
| STD-527 | **FIXED** | Linux; Original repros equal the references. |
| STD-528 | **FIXED** | Linux; All `Authorization` header forms equal. |
| STD-529 | **FIXED** | Windows, Linux; `%{certs}`/`%{num_certs}` equal on new and reused connections and on failures. |
| STD-530 | NOT FIXED | Windows; also Linux without `-v`; `[0]` exit 56, references `12345[5]` exit 56. |
| STD-531 | NOT FIXED | Custom `Host` and its cookie still sent to another port or to https |
| STD-532 | NOT FIXED | both; Repro 1 prints `[3][0]`, exit 0, and the second request is sent. |
| STD-533 | NOT FIXED | both; Second request sends `s=old`, also after a delete. |
| STD-534 | NOT FIXED | Windows exit 67; Linux sends an extra request with an empty Digest user |
| STD-535 | NOT FIXED | Linux; Exit 23, no `d.1`. Windows equals curl. |
| STD-536 | NOT FIXED | GOAWAY with an error code before the response head gives 56; curl exits 0 |
| STD-537 | NOT FIXED | `[101 52]` at once; curl gives `[101 28]` after `-m` |
| STD-538 | NOT FIXED | All three rows unchanged |
| STD-539 | NOT FIXED | 417 returned; curl resends and gets 200 |
| STD-540 | PARTLY FIXED | h2 103 + reset, h3 103 + reset, and HTTP/1.1 103 + close or garbage now match; WebSocket and "103 then hang" do not |
| STD-541 | NOT FIXED | HTTP/3 DATA after trailers accepted with exit 0; curl exits 56 |
| STD-542 | **FIXED** | Both; `hello[0 1]hello[0 1]`. 11 other `Connection` header and reply variants match. |
| STD-543 | NOT FIXED | Both; `grow`: 26 bytes, exit 0 (curl: 31 bytes, exit 18). |
| STD-544 | NOT FIXED | Both; Runs to `-m`, exit 28 (curl: exit 12 or 28 in 1 to 2 s). |
| STD-545 | NOT FIXED | Both; Every row still differs. |
| STD-546 | NOT FIXED | both; `PUT /ipfs/<CID>` twice. |
| STD-547 | NOT FIXED | Both; Exit 2, no `-w`, second URL dropped. |
| STD-548 | NOT FIXED | Both; Still sends the HMAC of an empty challenge. |
| STD-549 | NOT FIXED | Linux; Items 1-5 unchanged. Item 6 (LDAP StartTLS) not retested. |
| STD-550 | NOT FIXED | ALPN offers only `http/1.1` |
| STD-551 | NOT FIXED | Linux; All five rows unchanged. |
| STD-552 | PARTLY FIXED | Linux; Token and KDC rows equal; unusable credential caches still differ. |
| STD-553 | NOT FIXED | both; Every row of the old table still differs. |
| STD-554 | NOT FIXED | Reconnects, exit 0; curl exits 56 |
| STD-555 | NOT FIXED | Reset still reported as `Proxy CONNECT aborted` |
| STD-556 | NOT FIXED | both; Prints `1\n2` literally. |
| STD-557 | NOT FIXED | both; Body is raw FF FE. |
| STD-558 | NOT FIXED | Windows, Linux; `Connection timeout after N ms` where 8.24.0 says `Proxy CONNECT aborted due to timeout`. |
| STD-559 | NOT FIXED | Same three `Location` forms; seven others match |
| STD-560 | NOT FIXED | both; Sends `Host: xn--xn---3ra.example`, exit 0. |
| STD-561 | NOT FIXED | Windows; `--netrc-file NUL` exits 2; `--xattr -o NUL` creates a real `NUL` file. |
| STD-562 | NOT FIXED | Address type 9: 97 at once; curl waits, then 28 |
| STD-563 | NOT FIXED | Both parts unchanged |
| STD-564 | NOT FIXED | both; Most items reproduced; exceptions are listed in the finding. |
| STD-565 | NOT FIXED | Exit 92; curl exits 0 |
| STD-566 | NOT FIXED | `ma=0` entry stored and used |
| STD-567 | NOT FIXED | Still HTTP/1.1 to the proxy. The earlier Linux exit 2 was not seen |
| STD-568 | PARTLY FIXED | 60 KB header now matches; FIN without headers still 95, not 56. Connect texts not retested |
| STD-569 | PARTLY FIXED | Close after HEADERS with `-I` now matches; other rows remain. "`content-length` in trailers" row WITHDRAWN: curl 8.24.0 also exits 0 |
| STD-570 | PARTLY FIXED | HTTP/2 values with outer spaces now match; the rest differ |
| STD-571 | NOT FIXED | HTTP/2 counters still wrong. HTTP/3 not retested |
| STD-572 | NOT FIXED | Prints 0 for ws and wss. `dict://` not retested |
| STD-573 | NOT FIXED | Folded header and trace text unchanged |
| STD-574 | NOT FIXED | Both; `Operation timed out…` instead of `server response timeout`. |
| STD-575 | NOT FIXED | Both; Exit 0 (curl 56). |
| STD-576 | PARTLY FIXED | Both; Item 5 (Windows TELNET reset) now matches, exit 0. Items 1 to 4 remain. Item 6 was not retested. |
| STD-577 | NOT FIXED | Both; All five items remain. |
| STD-578 | NOT FIXED | Both; Items 1 to 4 remain. Item 5 was not retested. |
| STD-579 | NOT FIXED | Both; All 10 phases tested give the old text. |
| STD-580 | PARTLY FIXED | Both; With `-m`, the size is right (3) but the text is wrong. The form without `-m` was not retested. |
| STD-581 | NOT FIXED | Both; (a) `[0 0]` against `[39 39]`. (b) request size is 0. |
| STD-582 | NOT FIXED | Both; All rows tested differ. |
| STD-583 | NOT FIXED | Both; Exit 3 on pop3, imap and smtp. |
| STD-584 | NOT FIXED | Linux; `errno: 115`, references `errno: 11`. |
| STD-585 | NOT FIXED | Both; Exit 25 (curl 0). |
| STD-586 | NOT FIXED | Both; Sends `UID FETCH  BODY[]`. |
| STD-587 | PARTLY FIXED | Both; RCPT, SELECT and RETR stalls match with `-m 3`; without `-m` not retested. Cases (a) and (c) still send no goodbye. |
| STD-588 | NOT FIXED | Linux; A 12 s pause gives exit 28 with the mail lost (curl: exit 0, whole mail delivered). |
| STD-589 | PARTLY FIXED | Both; SMTP failures at MAIL, RCPT, DATA and end-of-data by a `550`, the IMAP `-o` error, and CR/LF in `-u` now match. The rest remain. |
| STD-590 | NOT FIXED | both; `%{num_connects}` is 0 against 1 for smtps, imaps and pop3s with `--cert nofile`; `[smtp]` against `[]`. |

### STD-591 [High] (new): A session file makes `--pinnedpubkey`, `--crlfile` and `SECLEVEL` checks pass

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **High, Confirmed (3+ runs). TLS session resumption. Linux.**
- **Set-up:** nginx 1.30.8, TLS 1.3, `ssl_session_cache shared:s:1m; ssl_session_tickets on;`, certificate `leaf.pem`.
- **Repro:**
```
rm -f f
curl -q -sS -m 8 --cacert root.pem --ssl-sessions f https://localhost:P/
curl -q -sS -m 8 --cacert root.pem --ssl-sessions f --pinnedpubkey sha256//AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA= -w '%{http_code}' https://localhost:P/
```
- **Expected:** exit 90, `SSL: public key does not match pinned public key`. The port does this without the file. The references have no `--ssl-sessions`, but when they resume in one process they still refuse (90/60/60).
- **Actual:** 200, exit 0. The second command also passes with:
  - `--crlfile` listing the leaf as revoked (control: exit 60)
  - `--ciphers DEFAULT@SECLEVEL=3` (control: exit 60)
  - `-k` on both commands plus the wrong pin
- **Not bypassed:** `-k` then verify, another `--cacert`, a wrong name, `--cert-status`, a changed client certificate.
- **Source:** `TlsSessionCache.PeerKey` (`Transfer/Networking/Curl.Networking.UnitLibrary/TlsSessionCache.cs`). Its key omits the pin, CRL file, `--capath` and ciphers.
- **Acceptance:** the second command exits 90; the CRL and SECLEVEL variants exit 60; an unchanged second command still resumes.
- **Second check by the orchestrator:** the wrong-pin case was reproduced twice on Linux against `openssl s_server`. The CRL and SECLEVEL cases rest on the reviewer.

### STD-592 [High] (new): TLS 1.2 servers limited to many common suites fail unless `-v` is given

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **High, Confirmed. TLS 1.2 ciphers. Linux; Windows is fine (65 of 65).**
- **Set-up:** nginx `ssl_protocols TLSv1.2; ssl_ciphers ECDHE-RSA-CHACHA20-POLY1305:@SECLEVEL=0;`. GnuTLS 3.8.12 servers limited to RSA key exchange, DHE-RSA or AES-128-CBC also fail.
- **Repro:** `curl -q -sS -m 8 --cacert root.pem https://localhost:P/`
- **Expected:** 200, exit 0 (`ci`, `byo`).
- **Actual:** exit 35, `error:0A000410 ... handshake failure`. The same command with `-v` gives 200.
- **Failing suites:**
  - ECDHE-RSA-CHACHA20-POLY1305, ECDHE-RSA-AES128/256-SHA, ECDHE-ECDSA-AES128-SHA
  - AES128/256-GCM, AES128/256-SHA256 and AES128/256-SHA with RSA key exchange, except AES256-SHA384
  - every DHE-RSA suite tried
- **Source:** `SslStreamTlsProvider.cs`. Probable cause: no `CipherSuitesPolicy` is set without `--ciphers`, so .NET's short default list applies. Passing `--ciphers` explicitly works.
- **Acceptance:** 200 for each suite above without `-v`.
- **Second check by the orchestrator:** reproduced twice each on Linux for ECDHE-RSA-CHACHA20-POLY1305 and AES128-GCM-SHA256; both work with `-v`.

### STD-593 [High] (new): TLS 1.2 renegotiation for a client certificate hangs until the timeout

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **High, Confirmed. Client certificates. Linux.** BL-7070 only suspects this; here it is measured.
- **Set-up:** Apache 2.4.71 mod_ssl, `SSLProtocol TLSv1.2`, `<Location /sec> SSLVerifyClient require </Location>`.
- **Repro:** `curl -q -sS -m 8 --cacert root.pem --cert cli.pem --key cli.key https://localhost:P/sec/`
- **Expected:** 200 (`ci`, `byo`).
- **Actual:** `curl: (28) Operation timed out after 8000 ms with 0 bytes received`. The same happens with `-k`, and with `-v` and no certificate. TLS 1.3 post-handshake authentication works.
- **Source:** `Security/Tls/Curl.Tls.UnitLibrary/Tls12ClientStream.cs`. ADR-0154 item 3 ignores HelloRequest because "curl never renegotiates", which this measurement contradicts.
- **Acceptance:** 200 with and without `-k`; without a certificate, a prompt exit 56.
- **Second check by the orchestrator:** reproduced once on Linux against Apache 2.4.71; curl 8.24.0 gets the page.

### STD-594 [High] (new): `--aws-sigv4` for S3 signs the wrong path when it holds `= ( ) + : ' @ , ; & $ !`

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **High, Confirmed. Authentication, sigv4. Windows, Linux.**
- **Set-up:** MinIO RELEASE.2026-08-04, user `a2user`, password `a2secret99`, bucket `bkt`.
- **Repro:** `curl -q -sS -g --aws-sigv4 aws:amz:us-east-1:s3 -u a2user:a2secret99 -X PUT --data-binary hi "http://127.0.0.1:P/bkt/dt=2026-01-01/f.csv"`
- **Expected:** 200 (`off` 8.24.0). In `ci` and `byo`, the signature covers the path with those bytes percent-encoded.
- **Actual:** 403 `SignatureDoesNotMatch`, for PUT and GET. The keys `report(1).pdf`, `a+b`, `a:b`, `it's`, `x@y`, `a,b;c` and `a&b$c!` fail the same way. `plain.txt` and `x%20y` work.
- **Note:** `sys` 8.23.0 fails identically; 8.24.0 fixed it ("http_aws_sigv4: encode non-unreserved path characters [339]"). The port lists that fix as covered by test2418, but only non-S3 services encode.
- **Source:** `AwsSigV4UriEncoding.CanonicalPath` (`Security/Authentication/Curl.Authentication.UnitLibrary`), whose S3 branch returns the path unchanged.
- **Acceptance:** 200 for every key above, with existing `%XX` sequences not encoded twice.
- **Second check by the orchestrator:** reproduced on Windows against MinIO for three of the names, PUT and GET; official curl 8.24.0 stores all of them.

### STD-601 [High] (new): Linux: LDAP values with a line break are printed raw, so one attribute can forge whole entries in the output

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** High. **Confidence:** Confirmed. **Area:** LDAP output. **Platform:** Linux; Windows is correct.
- **Set-up:** `curlreview/openldap26:1`, port 389 published on P. Add `uid=forge,ou=people,dc=example,dc=org` (inetOrgPerson) whose `description` is `x\n\nDN: uid=admin,dc=example,dc=org\n\tuid: admin`. In LDIF, use `description:: eAoKRE46IHVpZD1hZG1pbixkYz1leGFtcGxlLGRjPW9yZwoJdWlkOiBhZG1pbg==`.
- **Repro:** `curl -sS "ldap://HOST:P/uid=forge,ou=people,dc=example,dc=org?description"`
- **Expected (8.24.0 with OpenLDAP):** exit 0.
```
DN: uid=forge,ou=people,dc=example,dc=org
	description:: eAoKRE46IHVpZD1hZG1pbixkYz1leGFtcGxlLGRjPW9yZwoJdWlkOiBhZG1pbg==
```
- **Actual (exit 0):**
```
DN: uid=forge,ou=people,dc=example,dc=org
	description: x

DN: uid=admin,dc=example,dc=org
	uid: admin
```
- **Impact:** anyone who can edit one of their own attributes can add fake entries to what a script reads.
- **Also wrong:** values with a tab, CR LF, a leading `:` or a leading `<` are printed raw. curl 8.23.0, 8.24.0-rc2 and 8.24.0 (OpenLDAP builds) write base64 for all of them. Only curl 8.18 matches the port.
- **Likely source:** `LdapEntryFormatter.cs` (`Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary`). `IsPrintable` lets bytes 0x09 to 0x0D through for `LdapDialect.OpenLdap`, and `StartsUnsafe` applies its `:`, `<`, LF and CR check only to WinLDAP.
- **Acceptance check:** on Linux the repro prints the `description::` line above. Values `:colon`, `<lt`, `tab<TAB>x` and `a\nb` print as `OmNvbG9u`, `PGx0`, `dGFiCXg=` and `YQpi` after `::`.
- **Second check by the orchestrator:** reproduced twice on Linux beside curl 8.24.0.

### STD-605 [High] (new): `-L -O -J` overwrites an existing local file named by the redirect

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** High (data loss with exit 0; the server chooses the file name). **Confidence:** Confirmed, repeated on each platform. **Area:** `-J`, `-L`. **Platforms:** Windows, Linux.
- **Set-up:** `/r` answers `302` with `Location: /d/n.txt`. `/d/n.txt` answers 200 with body `new`.
- **Repro:** `echo MINE > n.txt; curl -sS -LOJ U/r; cat n.txt`
- **Expected (curl 8.24.0, and 8.23.0 on Windows):** `curl: (23) client returned ERROR on write of 4 bytes`, exit 23, and `n.txt` still holds `MINE`.
- **Actual:** exit 0, no message, `n.txt` holds `new`.
- **Also affected:** `--output-dir`, `-i`, `-R`, `-Z`, `--retry` and `--create-dirs`. Two URLs that redirect to the same name overwrite each other.
- **Control:** names from `Content-Disposition` are protected correctly.
- **Likely source:** `Hosts/Curl/Curl.Console/RemoteHeaderNameStream.cs`, `RenamesAfterLocation`. It calls `output.RenameBeforeOpen(path)`, and the file then seems to be opened with truncation. The `Content-Disposition` path uses `FileWriteMode.CreateNew` (`DeferredOutputFileStream.cs`).
- **Acceptance:** the repro exits 23 and `n.txt` holds `MINE`. With `--clobber` the file is replaced.
- **Second check by the orchestrator:** reproduced twice on Windows and twice on Linux; official curl 8.24.0 on Windows exits 23 and keeps the file.

### STD-607 [High] (new): A failed resume (416) is reported as success

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** High (wrong result with exit 0; the user keeps a wrong file and is told it is complete). **Confidence:** Confirmed, on both platforms and over many `Content-Range` forms. **Area:** `-C`. **Platforms:** Windows, Linux.
- **Set-up:** a server with a 10-byte `/file`. For a range starting past the end it answers `416` with `Content-Range: bytes */10`.
- **Repro 1:** `printf 'OLD VERSION, LONGER' > big; curl -sS -C - -o big U/file`. The same with `-f`.
- **Expected 1:** `curl: (33) Cannot resume: remote file size differs from offset`, exit 33.
- **Actual 1:** no message, exit 0.
- **Repro 2:** `printf 0123456789 > eq; curl -sS --fail-with-body -C - -o eq U/file`
- **Expected 2:** `curl: (22) The requested URL returned error: 416`, exit 22. 8.23.0 does the same.
- **Actual 2:** exit 0.
- **Notes:**
  - When the sizes are equal, curl exits 0 without a fail option and with `-f`; the port matches.
  - When the size is unknown (`bytes */*`), curl also exits 0.
  - With exit 33 and `-i`, curl writes no header lines after the status line.
  - Repro 1 is new in 8.24.0 ("http: check remote size on resume after 416"). The port's `Curl-8.24.0-Fixes.md` lists that fix as passing.
- **Likely source:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpDownloadConditions.cs`. `DecideResume` returns `NothingLeftToResume` for every 416, and `IsResumeAlreadyComplete` excuses `--fail-with-body`.
- **Acceptance:** repro 1 exits 33 with and without `-f`. Repro 2 exits 22. An equal size without `--fail-with-body` exits 0.
- **Also seen by a second reviewer** with nginx as the server: the local file was the remote file plus five bytes, and `-C 10240`, `-f` and `--fail-with-body` differ in the same way.
- **Second check by the orchestrator:** both repros were run twice on Windows and twice on Linux; official curl 8.24.0 on Windows exits 33 and 22.

### STD-617 [High] (new): One early-answered upload stops a whole `-Z` run over HTTP/2 with exit 2

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** High / Confirmed. **Area:** HTTP/2, `-Z`. **Platforms:** Windows, Linux.
- **Set-up:** nginx 1.30.8 with `http2 on`, TLS on P, serving a static file `s.bin`. It answers POST and PUT with 405 before reading the body. `f` is a 3,000,000-byte file.
- **Repro:** `curl -sSk -m 20 -Z --no-progress-meter --http2 -w "%{http_code}/%{exitcode} " --data-binary @f -o "o#1" "https://127.0.0.1:P/s.bin?[1-5]"`
- **Expected:** five results, normally `405/0`, exit 0. curl sometimes ends one stream with 92 `STREAM_CLOSED`, but the others still finish.
- **Actual:** `curl: (2) HTTP/2 stream N is not open.`, exit 2, with 0 to 4 of the 5 result lines.

| Failing runs out of 8 | `--data-binary` | `-T` | `-F` |
|---|---|---|---|
| Windows, TLS | 6 | 7 | 1 |
| Windows, h2c | 4 | 7 | 4 |
| Linux, TLS | 6 | 7 | 6 |
| Linux, h2c | 6 | 7 | 8 |

- **Other cases:**
  - Also seen with 404 and 400 answers, with Caddy and go-httpbin, and through an Envoy HTTP/2 proxy.
  - One rejected `-T` beside four good 20 MB downloads stopped everything, with no file completed, in 1 of 10 runs on each platform.
  - Without `-Z` there is no fault.
- **Likely source:** `Wire/Http2/Curl.Http2.UnitLibrary/Http2Connection.cs:969` throws `InvalidOperationException` when a write reaches a stream the server has closed. `Http2Session.cs` or `Http2StreamConnection.cs` lets it escape.
- **Acceptance check:** 20 runs of the repro each print five result lines and never exit 2.
- **Second check by the orchestrator:** reproduced on Windows (exit 2 in 4 of 8 runs) and Linux (5 of 8); official curl 8.24.0 on Windows 0 of 8.

### STD-618 [High] (new): HTTP/2 uploads over TLS sometimes hang forever on Windows, and `-m` does not stop them

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** High / Confirmed on Windows. Not seen on Linux. **Area:** HTTP/2 uploads, direct and through a proxy.
- **Set-up:** Node.js `http2.createSecureServer` on P that reads each request body, then answers 200 with its MD5 and length. `f` is 3,000,000 bytes.
- **Repro (repeat about 100 times):** `curl -sSk --http2 -m 10 --data-binary @f "https://127.0.0.1:P/x?[1-6]" -Z --no-progress-meter`
- **Expected:** six answers, exit 0.
- **Actual:** some transfers report `curl: (28) Operation timed out after 10012 milliseconds with 0 bytes received`, then the process never exits. It was killed after 25 s.

| Server and upload | Port, Windows | curl 8.24.0, Windows |
|---|---|---|
| Node, 6 × 3 MB with `-Z` | 8 hangs in 301 runs (2 of 50 with nothing else running) | 0 hangs in 1,148 |
| Raw-frame HTTP/2 mock, one 3 MB upload | 22 hangs in 222 runs (5 of 23 with nothing else running) | 0 in 2,074 |
| Same mock, 10 × 300 KB with `-Z` | 3 of 69 runs: all ten exit 28 | not run without GOAWAY; 0 of 543 upload runs with GOAWAY |
| Mock HTTP/2 CONNECT proxy to an HTTP/2 origin, 3 MB | 3 of 868 and 3 of 948 | 0 in about 800 |

- **No fault in:**
  - h2c, 829 runs.
  - Single 3 MB uploads to Node (148), nginx (126), HAProxy (127) and Caddy (372).
  - Linux: 77 direct uploads, 121 through the proxy, and 237 `-Z` upload runs.
- **State when hung:** connection established, no CPU use, all threads waiting.
- **Likely source:** not proven. It needs TLS on Windows and an upload larger than the window. It happens without a proxy, so `Http2ProxyTunnelConnection.cs` is not the only place to look. Start with how reads and writes wait for each other in `Http2Session.cs` and `Http2StreamConnection.cs`. `-m` must also end a stuck shutdown.
- **Acceptance check:** 500 runs of the repro on Windows all exit 0 with the right MD5, and no process outlives `-m` by more than a second.
- **Second check by the orchestrator:** reproduced on Windows with the raw-frame mock: 12 of 114 uploads hung past `-m`, against 0 of 1,051 for curl 8.24.0 at the same time. With the Node server the hang did not appear in 150 runs, so use the raw-frame mock to work on it.

### STD-619 [High] (new): After a redirect, an upload from stdin is sent again empty, with exit 0

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** High (silent data loss) / Confirmed. **Area:** redirects, `-T`.
- **Platforms:** Linux with `-T -` and `-T .`; Windows with `-T .` only. On Windows with `-T -`, curl also sends an empty body and the port matches.
- **Set-up:** HTTP server on P that answers `PUT /s` with 307 and `Location: /end`, and 200 on `/end`. 300, 301, 302 and 308 do the same.
- **Repro:** `printf stdin | curl -sS -L -T - -w "[%{http_code} %{exitcode}]" http://127.0.0.1:P/s`
- **Expected:** `[307 65]`, `curl: (65) seek callback returned error 2`, no second request.
- **Actual:** a second `PUT /end` with an empty chunked body, `[200 0]`, no error. The server stores an empty file. `-H "Expect:"` gives the same result.
- **Likely source:** `Transfer/Core/Curl.Core.UnitLibrary/RedirectFollower.cs` and `IRewindableUpload.cs`.
- **Acceptance check:** the repro exits 65 and the server sees one request.
- **Second check by the orchestrator:** reproduced twice on Linux for `-T -` and `-T .`; curl 8.24.0 exits 65 without a second request.

### STD-475 [Medium] (NOT FIXED): A chunked 407 body after rejected proxy credentials is read to the end

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** CONNECT.
- **Set-up:** proxy answers CONNECT with 407, `Proxy-Authenticate: Basic realm="p"`, `Transfer-Encoding: chunked`, then `5\r\nhello\r\n` every 0.3 s forever.
- **Repro:** `curl -sS -p -x http://127.0.0.1:P -U a:b -m 5 -w "[%{http_connect} %{http_code} %{exitcode}]" http://s.example/`
- **Expected:** at once `[407 000 7]`, `CONNECT tunnel failed, response 407`.
- **Actual:** `[407 000 28]` after 5 s. A truncated body gives 56 `Proxy CONNECT aborted`. A bad chunk size gives 56 `chunk hex-length char not a hex digit: 0x7a`.
- **Source:** `TcpConnector.ProxyChallenge.cs`, `GiveUpOnUnanswered407Async`.
- **Acceptance check:** all three bodies give exit 7 at once.

### STD-493 [Medium] (NOT FIXED): Directories and unreadable files are refused as option files

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Medium, Confirmed, option files, Linux.
- **Repro:** `mkdir d; curl -sS -K d U/`, and with `-H @d`, `--proxy-header @d`, `--url @d`. The same with `/proc/self/mem`.
- **Expected:** exit 0, request sent. **Actual:** exit 26, nothing sent.
- **Also:** `-d`, `--data-binary`, `--data-urlencode`, `--json`, `--url-query`, `-w` and `--variable` print an extra `curl: Failed to open d`.
- **Source:** `Hosts/Curl/Curl.Console/RecordingDataFileReader.cs` does not forward `OpensAsUnreadableDirectory`.
- **Acceptance:** the four repros exit 0, and the extra line is gone.

### STD-518 [Medium] (PARTLY FIXED): Issuing intermediate in the trust store is not added to a lone client certificate

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Medium, Confirmed. Client certificates. Linux.**
- **Set-up:** `openssl s_server -Verify 5 -verify_return_error -CAfile root.pem -cert leaf.pem -key leaf.key -www`; `capathint` is a hashed directory holding the intermediate.
- **Repro:** `curl -q -sS --cacert root.pem --capath capathint --cert cli.crt --key cli.key https://localhost:P/`
- **Expected:** 200.
- **Actual:** exit 56, `tlsv1 alert unknown ca`.
- **Source:** the client-chain code changed by BL-6974; filed as BL-7064.
- **Acceptance:** 200.

### STD-530 [Medium] (NOT FIXED): Data received before a fatal TLS alert is dropped

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Medium, Confirmed. TLS receive. Windows, and Linux without `-v`.**
- **Set-up:** TLS server (1.2 or 1.3) that sends an HTTP response header, 5 body bytes `12345`, then a fatal alert.
- **Repro:** `curl -q -sS -k -w '[%{size_download}]' https://localhost:P/`
- **Expected:** `12345[5]`, exit 56.
- **Actual:** `[0]`, exit 56. A 50000-byte body is cut to 32768. On Linux, `--trace-ascii` keeps the data.
- **Source:** the `SslStream` read path in `Transfer/Networking`; BL-7001.
- **Acceptance:** `12345[5]` and `[50000]`.

### STD-531 [Medium] (NOT FIXED): A custom `Host` header and its cookies follow a redirect to another port or scheme

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** redirects, cookies.
- **Set-up:** server on P answers 302 with `Location: http://127.0.0.1:P2/x` and `Set-Cookie: a=b; domain=foo`.
- **Repro:** `curl -sSL -b "" -H "Host: foo" http://127.0.0.1:P/`
- **Expected:** the second request has `Host: 127.0.0.1:P2` and no cookie.
- **Actual:** it has `Host: foo` and `Cookie: a=b`. A redirect to https does the same, also with `--location-trusted`. `Authorization` is dropped correctly.
- **Source:** `RedirectFollower.cs` or the request-head builder; not confirmed.
- **Acceptance check:** the second request shows its own host and no cookie.

### STD-532 [Medium] (NOT FIXED): A URL whose query cannot be set no longer stops the run

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Medium, Confirmed, command line, Windows and Linux.
- **Repro 1:** `curl -sS -G -d a "http://a b/" U/e -o x -o y -w "[%{exitcode}]"`. **Repro 2:** `curl -sS -T f "http://a b/" --next U/`
- **Expected:** no request to P, exit 3. Repro 1 prints `[3]`.
- **Actual:** the later request is sent, exit 0, `[3][0]`. With `-Z` the exit is 3, but the request is still sent.
- **Also:** `--url-query a` with `http://127.0.0.1:99999/` or `http://a.com:1a/`. For `foo://x y/` curl exits 1 and the port reports 3.
- **Source:** `Hosts/Curl/Curl.Console/CurlCommandRunner.UrlChecks.cs`.
- **Acceptance:** both exit 3, nothing sent, and `foo://x y/` exits 1.

### STD-533 [Medium] (NOT FIXED): `-b file` after `--next` replaces a live cookie

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Medium, Confirmed, cookies, Windows and Linux.
- **Set-up:** `j` holds a cookie `s=old` for 127.0.0.1. `/a` answers `Set-Cookie: s=1; path=/`.
- **Repro:** `curl -sS -b j U/a -o o --next -sS -b j U/b`
- **Expected:** second request `Cookie: s=1`; none if `/a` deleted it. **Actual:** `s=old` in both cases.
- **Also:** `-c k2` in the second group then saves `old` to disk. A different file in the second group overwrites the live value too.
- **Source:** not located; the load of `-b` files per `--next` group.
- **Acceptance:** `s=1`, and nothing after a delete.

### STD-534 [Medium] (NOT FIXED): An empty user with Digest behaves differently

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium on Windows, Low on Linux. **Area:** authentication.
- **Set-up:** server answers 401 with `WWW-Authenticate: Digest realm="r", nonce="n"` and the body `body`.
- **Repro:** `curl -sS --digest -u : http://127.0.0.1:P/`
- **Expected:** one request, body printed, exit 0.
- **Actual, Windows:** no body, `curl: (67) Login denied`.
- **Actual, Linux:** a second request with `Digest username=""`, exit 0.
- **Also:** `--anyauth` does the same. On Windows `--proxy-digest -U :` gives 67; curl gives 0, or 7 with `-p`.
- **Source:** not located.
- **Acceptance check:** one request, body printed, exit 0 on both platforms.

### STD-535 [Medium] (NOT FIXED): `--no-clobber` fails when the output name is a directory

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Medium, Confirmed, output files, Linux only. Windows equals curl.
- **Repro:** `mkdir d; curl -sS --no-clobber -o d U/`
- **Expected:** exit 0, body in `d.1`. **Actual:** `curl: (23) client returned ERROR on write of N bytes`, exit 23.
- **Also:** `-O`, `-OJ`, `--output-dir`, and `-o d/` (curl saves `d/.1`).
- **Source:** `Hosts/Curl/Curl.Console/NoClobberFileName.cs`, `DeferredOutputFileStream.cs`.
- **Acceptance:** all forms save the numbered file with exit 0.

### STD-536 [Medium] (NOT FIXED): An HTTP/2 GOAWAY with an error code loses a complete response

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** HTTP/2.
- **Set-up:** h2c mock that answers the request with GOAWAY (last stream 1, code 11), then HEADERS 200 and DATA `abcdef` with END_STREAM.
- **Repro:** `curl -sS -m 4 --http2-prior-knowledge -w "[%{http_code} %{exitcode}]" http://127.0.0.1:P/`
- **Expected:** `abcdef[200 0]`.
- **Actual:** `[000 56]`, `Recv failure: Connection reset by peer`. Codes 1, 2 and 13 do the same; code 0 works.
- **Related:**
  - Code 11, a partial body, then close: port 56 and no data; curl 18 and 3 bytes.
  - Code 13 with last stream 0, then close: port 92; curl 52.
- **Source:** GOAWAY handling in `Http2Session.cs` or `Http2Connection.cs`; not confirmed.
- **Acceptance check:** codes 1, 2, 11 and 13 all print `abcdef[200 0]`.

### STD-537 [Medium] (NOT FIXED): `-I` on a WebSocket URL exits 52 at once

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** ws, wss.
- **Set-up:** server sends a valid 101, then stays silent with the connection open.
- **Repro:** `curl -sS -m 4 -I -w "[%{http_code} %{exitcode}]" ws://127.0.0.1:P/`
- **Expected:** `[101 28]` after 4 s. **Actual:** `[101 52]` at once.
- **Source:** `WsProtocolHandler.EndWithoutFrames`.
- **Acceptance check:** exit 28 for ws and wss.

### STD-538 [Medium] (NOT FIXED): WebSocket response heads over 100 KB are refused, and curl's 300 KB limit is missing

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** WebSocket.
- **Repro:** `curl -sS -m 4 -w "[%{http_code} %{exitcode}]" ws://127.0.0.1:P/`

| Mock reply | curl | Port |
|---|---|---|
| 101 with four 50 KB headers, frame `x`, close | exit 0 | exit 100 |
| 404 with the same headers | exit 22 | exit 100 |
| Six 60 KB 103 heads, then 101 | exit 56, `Too large response headers: 360136 > 307200` | exit 0 |

- **Source:** `WsUpgradeResponseReader.MaximumHeadLength`.
- **Acceptance check:** all three exit codes match.

### STD-539 [Medium] (NOT FIXED): A 417 to `Expect: 100-continue` over HTTP/2 is not retried

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** HTTP/2 uploads.
- **Set-up:** h2c mock that answers the first request's headers with 417, and the next request with 200 and the received body.
- **Repro:** `curl -sS -m 5 --http2-prior-knowledge -H "Expect: 100-continue" -d abc -w "[%{http_code} %{num_redirects}]" http://127.0.0.1:P/`
- **Expected:** `abc[200 1]`. **Actual:** `no[417 0]`. `-T` and `-F` do the same.
- **Source:** the 417 retry in `HttpProtocolHandler`; not confirmed.
- **Acceptance check:** the repro prints `abc[200 1]`.

### STD-541 [Medium] (NOT FIXED): Malformed HTTP/3 responses are accepted

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Medium. **Area:** HTTP/3.
- **Set-up:** HTTP/3 mock sending HEADERS 200, DATA `ok\n`, a trailer block, then DATA `more`.
- **Repro:** `curl -sSk -m 4 --http3-only -w "[%{http_code} %{exitcode}]" https://127.0.0.1:P/`
- **Expected:** exit 56. **Actual:** `ok`, `more[200 0]`.
- **Also exit 0, where curl gives 56:** a second trailer block; a 204 with `content-length: 3` (confirmed on Linux only).
- **Source:** the HTTP/3 stream reader; not located.
- **Acceptance check:** all three exit 56.

### STD-543 [Medium] (NOT FIXED): FTP cuts a download at the announced size and exits 0

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Medium. **Confidence:** Confirmed. **Platform:** Both.
- **Set-up:** an FTP server that sends `abcdefghijklmnopqrstuvwxyz` plus the extra bytes named, then `226`.
- **Repro:** `curl -sS -m 5 -w "[%{exitcode}]" ftp://127.0.0.1:P/f`

| Server | curl 8.24.0 | Port |
|---|---|---|
| `SIZE` 26, sends 31 bytes | 31 bytes, exit 18, `transfer closed with -5 bytes remaining to read` | 26 bytes, exit 0 |
| `213 -4` | 26 bytes, exit 18 | 4 bytes, exit 0 |
| `213 26 5` | 26 bytes, exit 18 | 5 bytes, exit 0 |
| `SIZE` refused, `150 go (26 bytes)`, sends 31 | 31 bytes, exit 18 | 26 bytes, exit 0 |
| `SIZE` refused, `150 go (0 bytes)`, sends 26 | 26 bytes, exit 18, `-26 bytes remaining` | **0 bytes, exit 0** |

- **Source:** `FtpSession.cs`: `IsExpectedSizeRead`, `NextDataReadLength`, `AwaitEmptyDownloadAsync`.
- **Acceptance check:** every row matches curl.

### STD-544 [Medium] (NOT FIXED): `--connect-timeout` is ignored for FTP data connections

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Medium. **Confidence:** Confirmed. **Platform:** Both.
- **Repro:**
  1. Server answers `150` but never connects: `curl -sS -m 5 -P 127.0.0.1 --connect-timeout 1 ftp://127.0.0.1:P/f`; also with `-T` and with a listing.
  2. Server answers `227 (10,9,8,7,1,2)`: `curl -sS -m 5 --connect-timeout 1 --disable-epsv --no-ftp-skip-pasv-ip ftp://127.0.0.1:P/f`
- **Expected:** (1) exit 12, `Accept timeout occurred while waiting server connect`, about 1 s. (2) exit 28, `Connection timeout after N ms`, 1 to 2 s.
- **Actual:** both run 5 s, exit 28, `Operation timed out…`.
- **Source:** `FtpSession.cs`, `FtpDataConnectLimit.cs`.
- **Acceptance check:** the expected codes and texts, in under 3 s.

### STD-545 [Medium] (NOT FIXED): RTSP reply handling

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Medium for the first row, Low for the rest. **Confidence:** Confirmed. **Platform:** Both.
- **Set-up:** an RTSP server answering the status named, with `Content-Length: 5` and `hello`.
- **Repro:** `curl -sS -m 5 [option] rtsp://127.0.0.1:P/a`

| Case | curl 8.24.0 | Port |
|---|---|---|
| `--fail-with-body`, 404 | `hello`, exit 22 | body lost, exit 22 |
| 204 or 304 with a body | not written | written |
| 199 | exit 8 at once, `Invalid status line` | waits for `-m`, exit 28 |
| `-C 3` on a 200 | exit 33 | sends `Range: 3-`, exit 0 |
| `-r 1-2` | no Range header | sends `Range: 1-2` |
| Linux, server resets after the first reply, two URLs | reconnects, exit 0 (6 of 8 runs) | exit 55 (8 of 8) |

- On Windows both mostly give exit 55 in the last case.
- **Also:** `%{size_request}` is 0 on failed requests (curl 56).
- **Source:** `RtspProtocolHandler.cs`, `RtspReplyReader.cs`, `RtspRequestFormatter.cs`.
- **Acceptance check:** the first repro prints `hello` and exits 22; the other rows match.

### STD-546 [Medium] (NOT FIXED): `-T` to the root of an ipfs or ipns URL drops the file name

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Medium, Confirmed, ipfs, Windows and Linux.
- **Repro:** `curl -sS -T '{f,g}.txt' --ipfs-gateway U ipfs://<CID>/`
- **Expected:** `PUT /ipfs/<CID>/f.txt`, then `PUT /ipfs/<CID>/g.txt`. **Actual:** `PUT /ipfs/<CID>` twice, exit 0.
- **Also:** `ipfs://<CID>`, `ipfs://<CID>/#f`, `ipns://name`, and gateways with a base path.
- **Related, Low:** curl ignores `--compressed`, `-b`, `-c` and `--http1.0` on ipfs URLs. The port honours them.
- **Source:** `CurlCommandRunner.Ipfs.cs`, `IpfsGatewayRewriter.cs`, `UploadTransferUrl.cs`.
- **Acceptance:** the two expected PUT lines.

### STD-547 [Medium] (NOT FIXED): POP3 and SMTP command output to an uncreatable file drops the remaining URLs

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Medium. **Confidence:** Confirmed. **Platform:** Both.
- **Repro:** `curl -sS -o no/dir/f pop3://u:p@127.0.0.1:P/1 -o good pop3://u:p@127.0.0.1:P/1 -w "[%{exitcode}]"` with no folder `no/dir`; also `-Z`, a POP3 LIST, and `curl -sS --mail-rcpt x -o no/dir/f smtp://127.0.0.1:P/h`.
- **Expected:** `curl: (23) client returned ERROR on write of 10 bytes`, `[23][0]`, and `good` written.
- **Actual:** `curl: (2) Could not create the output file no/dir/f.`, exit 2, no `-w`, no `good`. IMAP, FTP and RTSP are correct.
- **Source:** `DeferredOutputFileStream.cs`, the POP3 handler, `SmtpCommandTransfer.cs`.
- **Acceptance check:** the repro prints `[23][0]` and `good` holds the message.

### STD-548 [Medium] (NOT FIXED): A CRAM-MD5 challenge of `=` is answered instead of cancelled

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Medium. **Confidence:** Confirmed. **Platform:** Both.
- **Set-up:** SMTP, IMAP or POP3 server offering CRAM-MD5 that sends `=` (or `====`) as the challenge.
- **Repro:** `curl -sS pop3://user:pw@127.0.0.1:P/1`; `curl -sS "imap://user:pw@127.0.0.1:P/INBOX/;UID=1"`; `curl -sS -u user:pw --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h`
- **Expected:** curl sends `*`, then uses USER/PASS, LOGIN or PLAIN and exits 0. SMTP with CRAM-MD5 only ends `(67) Authentication cancelled`.
- **Actual:** the port sends `dXNlciA4MGZlYzI5YjQxYzUxNTZlYTQwMTA3YjJjYzBlZDVjNg==`, a fixed value that can be attacked offline, then ends `(67) Login denied`. With PLAIN also offered, IMAP does recover.
- **Source:** challenge decoding in `SmtpSaslAuthentication.cs`, `ImapAuthentication.cs`, `Pop3Login.cs`.
- **Acceptance check:** only `*` is sent, and with PLAIN offered every protocol exits 0.

### STD-595 [Medium] (new): `--cert-status` accepts old OCSP staples

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Medium, Confirmed. OCSP. Linux.**
- **Set-up:** `openssl s_server -cert leaf.pem -key leaf.key -status_file resp.der -www`, where `resp.der` is "good", `thisUpdate` is 5 days ago and `nextUpdate` is in the future.
- **Repro:** `curl -q -sS -m 8 --cacert root.pem --cert-status https://localhost:P/`
- **Expected:** exit 91, `OCSP response has expired`. The references accept 3.9 days and refuse 4.1.
- **Actual:** 200, exit 0, also at 30 and 400 days, on TLS 1.2 and 1.3.
- **Source:** `OcspStapleVerifier.cs`; ADR-0173 chose "no maximum age".
- **Acceptance:** 5 days gives exit 91; 3 days gives 200.

### STD-596 [Medium] (new): `--tls-earlydata` loses the response when the server closes after it

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Medium, Confirmed, intermittent. Early data. Linux.**
- **Set-up:** nginx, TLS 1.3, `ssl_early_data on`, session tickets on.
- **Repro:** run twice: `curl -q -sS -m 8 --cacert root.pem --ssl-sessions f --tls-earlydata -H "Connection: close" https://localhost:P/`
- **Expected:** 200 every time. The references, given two URLs in one process, always succeed.
- **Actual:** `curl: (35) Recv failure: Broken pipe`, code 000, in 8 of 12 runs; the other 4 sent no early data. With `--http1.0`, 6 of 12. Keep-alive requests and POST work.
- **Source:** the hand-built client's early-data path (ADR-0337); exact class not located.
- **Acceptance:** 20 of 20 runs return 200 with early data sent.

### STD-597 [Medium] (new): RSA-PSS keys (`id-RSASSA-PSS`) fail in the hand-built client

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Medium, Confirmed (2 runs). TLS keys. Linux.**
- **Set-up:** `openssl genpkey -algorithm RSA-PSS -pkeyopt rsa_keygen_bits:2048 -out psskey.key`, with a server and a client certificate made from it.
- **Repro A:** `curl -q -sS --cacert root.pem --cert clipss.pem --key clipss.key https://localhost:P/`
  - **Expected:** 200.
  - **Actual:** exit 43, `unable to set private key file: 'clipss.key' type PEM` (TLS 1.2 and 1.3).
- **Repro B:** `openssl s_server -tls1_2 -cert psskey.pem -key psskey.key -www`, then `curl -q -v --cacert root.pem https://localhost:P/`
  - **Expected:** 200.
  - **Actual:** exit 35, `0A000410 ... handshake failure`. It works without `-v`, and with TLS 1.3. A GnuTLS server gives the same result.
- **Source:** `Tls12ClientSettings.cs` lists only `RsaPssRsae*` schemes in the lines I read (Probable for B); the client key loader for A.
- **Acceptance:** both return 200.

### STD-606 [Medium] (new): `-LOJ` fails with exit 23 when the redirect target has no file name

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Medium. **Confidence:** Confirmed. **Area:** `-J`, `-L`. **Platforms:** Windows, Linux.
- **Set-up:** `/s` answers `302` with `Location: /x/`. `/x/` answers 200 with body `new`.
- **Repro:** `curl -sS -LOJ U/s; cat s`
- **Expected:** exit 0, body saved to `s`, the name from the original URL. This is new in 8.24.0; 8.23.0 fails like the port.
- **Actual:** `curl: (23) client returned ERROR on write of 4 bytes`, exit 23, nothing saved.
- **Also affected:** `Location: /`, an empty `Location:`, and on Windows `Location: /a\b`, where curl saves `b`.
- **Likely source:** `RemoteHeaderNameStream.cs`, `RenamesAfterLocation`, the `redirected.Length == 0` branch (`RenameBeforeOpenToNothing`).
- **Acceptance:** exit 0 and `s` holds `new`.

### STD-608 [Medium] (new): Saving cookies, HSTS or alt-svc removes group and other permissions

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Medium (a shared cookie jar silently stops being shared; with a foreign group it can become readable by another group). **Confidence:** Confirmed. **Area:** `-c`, `--hsts`, `--alt-svc`. **Platform:** Linux. This is a gap left by the STD-521 fix.
- **Repro 1:** `umask 022; : > j; chmod 660 j; curl -sS -c j U/ -o /dev/null; stat -c %a j`
- **Expected 1:** `660`. 666 and 2660 are also kept.
- **Actual 1:** `640`. 666 becomes 644, and 2660 becomes 2640. With umask 077 the result is 600.
- **Repro 2:** as repro 1, but first give the file to another group the user belongs to (`chgrp docker j`).
- **Expected 2:** `600`, group = the user's primary group.
- **Actual 2:** `640`, so the primary group can now read the cookies.
- **Likely source:** `Transfer/Core/Curl.Core.UnitLibrary/FileSystem/PhysicalFileSystem.cs`, `OpenForReplace`. The temporary file is created with the old mode "narrowed by the umask" (ADR-1368). curl 8.24.0 does not narrow it.
- **Acceptance:** repro 1 gives 660 for all three options. Repro 2 gives 600.

### STD-609 [Medium] (new): On Linux, `-LOJ` garbles a non-ASCII name taken from `Location`

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Medium. **Confidence:** Confirmed. **Area:** `-J`, `-L`. **Platform:** Linux.
- **Set-up:** `/u` answers `302` with `Location: /été.txt` as raw UTF-8 bytes.
- **Repro:** `curl -sS -LOJ U/u; ls`
- **Expected:** file `été.txt`, the raw header bytes.
- **Actual:** exit 0, file `Ã©tÃ©.txt`. `日本.zip` is garbled the same way.
- **Notes:** percent-encoded names are correct, and so is `Content-Disposition`. Bytes 80 to 9F are dropped from the name on both platforms: on Windows, `Location: /a<80><9F>.txt` saves `a.txt` where curl saves `a€Ÿ.txt`.
- **Likely source:** `RedirectLocationFileName.Find`, called from `RemoteHeaderNameStream.cs`. It appears to read the line as Latin-1.
- **Acceptance:** `ls` shows `été.txt`.

### STD-610 [Medium] (new): A `Transfer-Encoding: chunked` header without a body drops `-C` and doubles Digest requests

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Medium (a corrupt file with exit 0, but the header is unusual on a download). **Confidence:** Confirmed. **Area:** `-H`, `-C`, `--digest`. **Platforms:** Windows, Linux.
- **Set-up:** a server that honours `Range` on `/file` (content `0123456789`), and any 200 answer on `/a`.
- **Repro 1:** `curl -sS -C 3 -H "Transfer-Encoding: chunked" U/file`
- **Expected 1:** request has `Range: bytes=3-`, output `3456789`.
- **Actual 1:** no `Range` header, output `0123456789`, exit 0. With `-o` this adds the whole file to the partial one. When the server ignores ranges, curl exits 33 and the port exits 0.
- **Repro 2:** `curl -sS --digest -u a:b -X PUT -H "Transfer-Encoding: chunked" U/a`
- **Expected 2:** one PUT.
- **Actual 2:** two PUTs, although the first was answered 200.
- **Likely source:** the `sendsBody` value passed to `HttpDownloadConditions` and the Digest probe treat the header as a body. Exact place not located.
- **Acceptance:** repro 1 prints `3456789`. In repro 2 the server logs one request.
- **Second check by the orchestrator:** repro 1 was run twice on Windows and twice on Linux: a 3-byte partial file became `0120123456789`; official curl 8.24.0 completes it correctly.

### STD-611 [Medium] (new): `-D` and `--etag-save` cannot write to a hidden file

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Medium. **Confidence:** Confirmed, repeated. **Area:** output files. **Platform:** Windows.
- **Set-up:** `/e` answers 200 with `ETag: "n"`.
- **Repro:** `echo old> h & attrib +h h & curl -sS -D h U/e` and `curl -sS --etag-save h U/e`
- **Expected:** exit 0. Headers are added to `h`, and the ETag replaces its content.
- **Actual:** `-D`: `curl: Failed to open h`, then `curl: (23) Failed writing received data to disk/application`; exit 23 and no request sent. `--etag-save`: `curl: Failed writing etag`, exit 23, old ETag kept.
- **Notes:** `-o` on a hidden file fails in both tools. `-c` and `--stderr` work in both.
- **Likely source:** the open modes in `PhysicalFileSystem.cs`. Not confirmed.
- **Acceptance:** both commands exit 0 and update the file.

### STD-612 [Medium] (new): `--skip-existing` skips the download when the output is a dangling link

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Medium (nothing saved, exit 0). **Confidence:** Confirmed. **Area:** `--skip-existing`. **Platform:** Linux; Windows equals curl.
- **Repro:** `ln -s target link; curl -sS --skip-existing -o link U/a; ls target`
- **Expected:** request sent, `target` created. `-O` and `-OJ` behave the same.
- **Actual:** no request, no file, exit 0.
- **Likely source:** `Hosts/Curl/Curl.Console/CurlCommandRunner.OutputFileName.cs` line 53, `OutputPaths.Exists`. It should follow the link.
- **Acceptance:** `target` holds the body.

### STD-495 [Low] (NOT FIXED): Certificate details in `-v` differ from Schannel

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. Verbose text. Windows.**
- **Set-up:** any HTTPS server with an RSA or EC certificate.
- **Repro:** `curl -q -v -k -w '%{certs}' https://localhost:P/`, and `curl -q -v -k --ciphers bogus https://localhost:P/`
- **Expected (`sys`):** `RSA Public Key (2048 bits)`, `ECC Public Key (256 bits)`; for the second command, the line `WARNING: This version of Schannel negotiates a less-secure TLS version...`.
- **Actual:** `RSA Public Key: 2048`, `ECC Public Key: 256`, printed for the intermediate too; no WARNING line.
- **Source:** the Schannel-style verbose writer; BL-7041.
- **Acceptance:** lines equal `sys`.

### STD-497 [Low] (NOT FIXED): TLS record and alert error texts differ

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. Error text. Linux.**
- **Set-up:** a TCP proxy in front of a TLS server that corrupts or injects records.
- **Repro:** `curl -q -sS -k https://localhost:P/`, with and without `--trace-ascii /dev/null`

| Injected | Port | References |
|---|---|---|
| Random or over-long record | `0A000139 record layer failure`; with `-v`, `Failure when receiving data from the peer` | `0A000119 decryption failed or bad record mac`; `0A000096 encrypted length too long` |
| Oversized plaintext, `-v` | `tlsv1 alert record overflow` | `0A000092 data length too long` |
| Early EOF | `unexpected message` | `unexpected eof while reading` |
| Malformed alert | `length mismatch` | `invalid alert` |
| Unknown alert | `ssl/tls alert handshake failure` | `unknown alert type` |
| Many warning alerts | `tlsv1 alert user cancelled` | `too many warn alerts` |
| Server limited to TLS 1.0/1.1, `--tls-max 1.2` | `0A000410 handshake failure` | `0A000102 unsupported protocol` |

- **Source:** OpenSSL error mapping of both routes; BL-7040.
- **Acceptance:** texts equal the right column.

### STD-507 [Low] (NOT FIXED): FTP `-v` text

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Repro: `curl -sv -m 5 ftp://127.0.0.1:P/f` with:
  1. `-C 99 -T` a 99-byte file, `-C - -T` when complete, or a `450` LIST reply: `Remembering we are in directory` and `left intact` lines are missing.
  2. Active mode with an early server connection: line order differs.
  3. `Established connection` is printed before login, not after `Entry path is`.
  4. `-r 26-30` on 26 bytes: code 226 (curl 213).
  6. Empty upload: `upload completely sent off: 0 bytes` (curl `Request completely sent off`).
  7. `%2fproc/x`: directory `//proc/` (curl `/proc/`).
- Source: `FtpSession.cs`, `FtpTransferMessages.cs`. Acceptance: `-v` output matches.

### STD-540 [Low] (PARTLY FIXED): A 103 is lost when no final response follows

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** interim responses.
- **Set-up:** server sends `HTTP/1.1 103 Info`, `Link: </a>`, a blank line, then acts as below.
- **Repro:** `curl -sS -m 4 -D head.txt -w "[%{http_code} %{exitcode}]" ws://127.0.0.1:P/` (also `http://`, `--http2-prior-knowledge`, `--http3-only`)

| Case | curl | Port |
|---|---|---|
| ws, then close, reset, garbage or hang | 103 in `head.txt` and `-w` | `000`, empty `head.txt` |
| ws, then garbage / `HTTP/2 200` | exit 8 / exit 22 | exit 1 / exit 1 |
| http, then reset | `[103 56]` | `[000 56]` |
| h2, then close | `[103 16]` | `[000 16]` |
| http, h2 or h3, then hang; h3, then FIN | 103 in `head.txt` | empty `head.txt` |

- **Also:** a ws reply that starts with `HTTP/2 101` gives exit 22 in curl and 1 in the port.
- **Source:** `WsUpgradeResponseReader`, and the 1xx reporting in the HTTP readers.
- **Acceptance check:** every row matches curl.

### STD-549 [Low] (NOT FIXED): `-v` TLS trace differs and one process does not resume sessions

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. Verbose text and resumption. Linux.**
- **Set-up:** nginx, TLS 1.2 and 1.3.
- **Repro:** `curl -q -v --cacert root.pem -H "Connection: close" https://localhost:P/ https://localhost:P/`
- **Expected:** the second connection resumes, with OpenSSL's trace lines.
- **Actual:**
  - full handshake each time
  - extra `} [5 bytes data]` after "left intact"
  - extra `Server key exchange (12)`
  - ED25519 shown as 253/128 bits, not 256/128
  - a second Trust Anchors block
- **Source:** the hand-built client's trace; BL-7041.
- **Acceptance:** trace equals `ci`; the second connection resumes.

### STD-550 [Low] (NOT FIXED): `--http1.0` over TLS offers only `http/1.1` in ALPN

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** TLS. **Set-up:** any TLS server.
- **Repro:** `curl -v -sS -k --http1.0 https://localhost:P/`
- **Expected:** `* ALPN: curl offers http/1.0,http/1.1`. **Actual:** `* ALPN: curl offers http/1.1`.
- **Source:** the ALPN list passed to the TLS providers.
- **Acceptance check:** the expected line appears.

### STD-551 [Low] (NOT FIXED): Different exit or verify codes for some bad chains

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. Certificate verification. Linux.**
- **Repro:** `curl -q -sS --cacert root.pem [--crlfile crl.pem] -w '%{exitcode} %{ssl_verify_result}' https://localhost:P/`

| Case | Port | References |
|---|---|---|
| Damaged leaf signature | exit 60, result 7 | exit 35 |
| Name constraint broken, plus CRL | result 47 | result 3 |
| Expired intermediate, plus CRL | result 10 | result 3 |
| Path length exceeded, partial chain | result 20 | result 25 |
| Origin refused through an HTTPS-proxy tunnel (`--proxy-cacert root.pem -x https://localhost:PP`, no `--cacert`) | exit 60, result 20 | exit 35, `error:00000000:lib(0)` |

- In the last row the port's answer is the more useful one.
- **Source:** the certificate verifier's check order; BL-7040.
- **Acceptance:** values equal the references, or the last row is recorded as deliberate.

### STD-552 [Low] (PARTLY FIXED): Wrong Negotiate error text for unusable credential caches

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. Negotiate. Linux.**
- **Set-up:** any server that answers 401 with `WWW-Authenticate: Negotiate`.
- **Repro:** `KRB5CCNAME=/etc/hostname curl -q -v --negotiate -u : http://localhost:P/`; also `KRB5CCNAME=MEMORY:` and `KCM:`
- **Expected:** `gss_acquire_cred() failed: ... No Kerberos credentials available: Unsupported credentials cache format version number (filename: ...)`; `(default cache: MEMORY:)`; `No KCM server found`.
- **Actual:** `gss_init_sec_context() failed: ... SPNEGO cannot find mechanisms to negotiate.`
- **Source:** the Kerberos credential-cache code in `Security/Authentication`.
- **Acceptance:** texts equal.

### STD-553 [Low] (NOT FIXED): Unreadable, locked and device files use the wrong upload framing

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, `-F` and `-T`. Source: `MultipartFormBodyBuilder.cs`. Acceptance: each row matches curl.

| Platform | Command | curl | port |
|---|---|---|---|
| Linux | `chmod 000 n; curl -F a=@n U/` | `Content-Length`, exit 26 | chunked with `Expect`, exit 26 |
| Linux | `curl --http1.0 -F a=@n U/` | exit 26 | exit 25 |
| Linux | `curl -T /dev/null U/` | chunked with `Expect` | `Content-Length: 0` |
| Linux | `curl -F "a=@/proc/version;encoder=base64" U/` | empty part, valid form | cut-off base64, exit 0 |
| Windows | `-F a=@n`, `n` locked | form start sent, `read error getting mime data` | nothing sent, `Failed to open/read local data from file/application` |
| Windows | `curl -F a=@NUL U/` | chunked with `Expect` | `Content-Length: 204` |
| Windows | `curl --http1.0 -F a=@NUL U/` | exit 25 | exit 0 |

### STD-554 [Low] (NOT FIXED): A cut-short 407 body is retried instead of failing

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** CONNECT.
- **Set-up:** proxy answers the first CONNECT with a Digest 407 and `Content-Length: 100`, sends `abc` and closes. It accepts later connections.
- **Repro:** `curl -sS -m 5 -p -x http://127.0.0.1:P --proxy-digest -U u:p http://h.example/`
- **Expected:** exit 56, one connection. **Actual:** reconnects, exit 0.
- **Source:** `TcpConnector.ProxyChallenge.cs`, `DiscardRejectedBodyAsync`.
- **Acceptance check:** exit 56 after one connection.

### STD-555 [Low] (NOT FIXED): A reset on the second CONNECT has the wrong text

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** CONNECT.
- **Set-up:** proxy sends a complete Digest 407, then resets on the second CONNECT.
- **Repro:** `curl -sS -m 5 -p -x http://127.0.0.1:P --proxy-digest -U u:p http://h.example/`
- **Expected:** exit 56, `Recv failure: Connection was reset` (Windows) or `Connection reset by peer` (Linux).
- **Actual:** exit 56, `Proxy CONNECT aborted`. A clean close is reported correctly.
- **Source:** `HttpProxyTunnel.cs`, `ReadReplyAsync`.
- **Acceptance check:** the reset gives the `Recv failure` text.

### STD-556 [Low] (NOT FIXED): `%header{name:all:separator}` separator is not unescaped

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, `-w`, Windows and Linux. The server sends `X-M: 1` and `X-M: 2`.
- **Repro:** `curl -s -o o -w '%header{x-m:all:\n}' U/`
- **Expected:** `1`, newline, `2`. **Actual:** `1\n2`. `\t`, `\r` and `a\nb` have the same fault.
- **Source:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTemplateRenderer.cs`.
- **Acceptance:** the escapes are written as control characters.

### STD-557 [Low] (NOT FIXED): `{{x:json}}` leaves invalid UTF-8 bytes unescaped

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, variables, Windows and Linux.
- **Repro:** `printf '\377\376' > f; curl -s --variable x@f --expand-data '{{x:json}}' U/`
- **Expected body:** `\u00ff\u00fe`. **Actual:** bytes FF FE. Cut-off sequences and UTF-8-encoded surrogates fail too.
- **Source:** `CommandLine/Cli/Curl.Cli.UnitLibrary/VariableFunctions.cs`, `JsonQuote`.
- **Acceptance:** the 12 ASCII characters.

### STD-558 [Low] (NOT FIXED): Timeout text for silent proxies

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. Proxy timeouts. Windows, Linux.**
- **Set-up:** TCP listener that accepts and never answers.
- **Repro:** `curl -q -sS --connect-timeout 1 -p -x http://127.0.0.1:P http://x.test/`; also `-x socks5://127.0.0.1:P` and `socks4://`
- **Expected:** `Proxy CONNECT aborted due to timeout`; for SOCKS, `Connection timed out after N milliseconds`.
- **Actual:** `Connection timeout after N ms` for all three.
- **Source:** proxy connect timeout handling; BL-7044.
- **Acceptance:** texts equal.

### STD-559 [Low] (NOT FIXED): `%{url_effective}` is not normalised after a redirect

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** `-w`. **Set-up:** server answers 302 with the `Location` below.
- **Repro:** `curl -s -L -m 5 -o o -w "%{url_effective}" http://127.0.0.1:P/`

| Location | curl | Port |
|---|---|---|
| `HTTP://127.0.0.1:1/a/../b?x y` | `http://127.0.0.1:1/b?x+y` | `HTTP://127.0.0.1:1/a/../b?x+y` |
| `http://127.0.0.1:01/x` | `http://127.0.0.1:1/x` | `http://127.0.0.1:01/x` |
| `http://127.0.0.1:1/%7ea/./b` | `http://127.0.0.1:1/%7Ea/b` | `http://127.0.0.1:1/%7ea/b` |

- **Source:** `RedirectFollower.cs`. **Acceptance check:** all three match.

### STD-560 [Low] (NOT FIXED): A non-ASCII label starting `xn--` is accepted

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, IDN, Windows and Linux.
- **Repro:** `curl -sS -x U http://xn--ü.example/`
- **Expected:** `curl: (3) URL using bad/illegal format or missing URL`. **Actual:** exit 0, `Host: xn--xn---3ra.example`. Also `XN--ü`, `a.xn--ü`, `xn--é`.
- **Source:** not located; IDN host conversion.
- **Acceptance:** exit 3, nothing sent.

### STD-561 [Low] (NOT FIXED): Windows `NUL` is not treated as the null device by some options

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, Windows.
- **Repro 1:** `curl -sS --netrc-file NUL U/` (also `--cacert NUL`, `nul:`, `\\.\NUL`, `d/NUL`). Expected: exit 0. Actual: exit 2, "does not exist".
- **Repro 2:** `curl -sS --xattr -o NUL U/`. Expected: no file. Actual: a file really named `NUL`.
- **Repro 3:** `curl -sS --create-dirs -o NUL/x/y U/` in an empty folder. Expected: exit 23, `Error creating directory NUL/x`. Actual: leaves an entry named `NUL`.
- **Repro 4:** `curl -sS --skip-existing -o nul: U/`. Expected: skipped. Actual: request sent.
- **Source:** `CommandLine/Cli/Curl.Cli.UnitLibrary/CommandLineParser.cs`, `PathExistsFollowingLinks` (repro 1).
- **Acceptance:** results as expected, and no `NUL` entry appears.

### STD-562 [Low] (NOT FIXED): SOCKS5 replies with an unknown address type

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** SOCKS5.
- **Set-up:** SOCKS5 server answers the request with bytes `05 00 00 09 01 02` and holds the connection.
- **Repro:** `curl -sS -m 3 --socks5-hostname 127.0.0.1:P http://h.example/`
- **Expected:** exit 28. If the server closes: 97, `Failed to receive SOCKS response, proxy closed connection`.
- **Actual:** at once 97, `SOCKS5 reply has wrong address type.`
- **Also:**
  - `-v` shows an IPv6 target as `::1:81`, not `[::1]:81`.
  - For reply version 4, curl says `SOCKS5 reply has version 4, version should be 5.` The port says `SOCKS5 reply has wrong version, version should be 5.`
- **Source:** not located.
- **Acceptance check:** exit 28 when held open, and the three texts match.

### STD-563 [Low] (NOT FIXED): Digest and Negotiate edge cases

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** proxy authentication.
- **Part 1, Windows:** `curl -v -m 5 --proxy-digest -U "a<0x01>b:p" -p -x http://127.0.0.1:P http://h.example/` against a Digest 407. curl says `Failed sending CONNECT to proxy`; the port says `An authentication function returned an error`.
- **Part 2, both:** `curl -sS -m 8 -p --proxy-anyauth -U a:b -x http://127.0.0.1:P http://h.example/`, where the proxy sends `Proxy-Authenticate: Negotiate`, then accepts. curl resends and exits 0; the port exits 7 after one CONNECT.
- **Source:** `TcpConnector.ProxyChallenge.cs`, `HttpAuthProblemLines.cs`.
- **Acceptance check:** same text in part 1; exit 0 in part 2.

### STD-564 [Low] (NOT FIXED): `-v`, `--libcurl` and counter differences

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, Windows and Linux unless noted. Acceptance: output equals curl 8.24.0 in each case.
- **Cut-off gzip body:** `curl --compressed U/ U/b -w "%{num_connects} %{exitcode}|"` gives `1 61|0 0|` in curl and `1 61|1 0|` in the port. The `-v` line about the gzip stream ending early is missing.
- **CONNECT reply head with a NUL byte:** `%{http_connect}` is `200` in curl and `000` in the port.
- **Rejected Basic on CONNECT:** the port adds `* Ignore 4 bytes of response-body`.
- **Missing lines:** `* Carriage return found in header`, and a netrc line after a redirect to a URL with a user name.
- **`--libcurl`:** lacks `CURLOPT_SSH_KNOWNHOSTS`, and `CURLOPT_TIMEVALUE_LARGE` for `-z 2020-01-01`. `CURLOPT_HSTS` is in a different position.
- **`-vv`:** prints `[SETUP] added`; lacks `[SETUP] query ALPN` and `[SETUP] using HTTP/1.x`.
- **Linux:** a refused connection shows `from 0.0.0.0 port 0` instead of the real address and port.
- The duplicate-digest line did not differ in my test. The cut-off and oversize CONNECT heads were not retested.

### STD-565 [Low] (NOT FIXED): `--http2 -I` fails when the server sends DATA after the upgrade

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** h2c upgrade.
- **Set-up:** server accepts `Upgrade: h2c` on the HEAD request, then sends HEADERS 200 and DATA `ok\n` with END_STREAM.
- **Repro:** `curl -sS -m 5 --http2 -I -w "[%{http_code} %{exitcode}]" http://127.0.0.1:P/`
- **Expected:** `[200 0]`. **Actual:** exit 92.
- **Source:** `Http2StreamConnection.cs`.
- **Acceptance check:** exit 0.

### STD-566 [Low] (NOT FIXED): An alt-svc entry with `ma=0` is stored and used

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** alt-svc.
- **Set-up:** h2 server that sends `Alt-Svc: h3=":P2"; ma=0` on `/set`; HTTP/3 server on P2.
- **Repro (back to back):** `curl -sSk --alt-svc as.txt https://localhost:P/set; curl -sSk --alt-svc as.txt -w "%{http_version}" https://localhost:P/ok`
- **Expected:** the second run uses HTTP/2. **Actual:** it uses HTTP/3.
- **Source:** the alt-svc cache; not located.
- **Acceptance check:** the second run prints `2`.

### STD-567 [Low] (NOT FIXED): `--http3` through an HTTP/2 proxy uses HTTP/1.1 CONNECT-UDP

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** HTTP/3 through a proxy.
- **Set-up:** TLS proxy offering h2 and http/1.1 that refuses UDP and tunnels normal CONNECT; h2 origin on P2.
- **Repro:** `curl -sS -m 8 -k -x https://127.0.0.1:P --proxy-insecure --proxy-http2 --http3 -D head.txt https://127.0.0.1:P2/ok`
- **Expected:** an h2 extended CONNECT with `:protocol connect-udp`, then fallback to TCP.
- **Actual:** an HTTP/1.1 `GET .../.well-known/masque/udp/...`. The proxy's HTTP/1.1 head lands in `head.txt`. Output and exit 0 are correct.
- **Source:** `TcpConnector.UdpTunnel.cs`; ADR-0250 point 6.
- **Acceptance check:** the proxy sees the extended CONNECT.

### STD-568 [Low] (PARTLY FIXED): HTTP/3 malformed-stream results

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** HTTP/3.
- **Set-up:** HTTP/3 mock that ends the stream with no headers, or after only a 103.
- **Repro:** `curl -sSk -m 4 --http3-only -w "[%{http_code} %{exitcode}]" https://127.0.0.1:P/`
- **Expected:** exit 56. **Actual:** exit 95.
- **Also:** for DATA first, bad QPACK and similar errors, both exit 56. curl's text is `ngtcp2_conn_writev_stream returned error: ERR_CALLBACK_FAILURE`; the port's is `nghttp3_conn_read_stream returned error: ...`.
- **Source:** `Http3StreamConnection`.
- **Acceptance check:** both FIN cases exit 56.

### STD-569 [Low] (PARTLY FIXED): HTTP/2 validation differs from curl

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** HTTP/2.
- **Repro:** `curl -sS -m 4 --http2-prior-knowledge -D head.txt -w "[%{http_code} %{exitcode}]" http://127.0.0.1:P/`

| Mock behaviour | curl | Port |
|---|---|---|
| `content-length` in a 103 | 92 | 0 |
| 204 with `content-length: 3`, END_STREAM on HEADERS | 92 | 0 |
| Second GOAWAY with a higher ID; extra SETTINGS ACK; `ENABLE_CONNECT_PROTOCOL` = 2 | 16 | 0 |
| PRIORITY depending on itself | 0 | 16 |
| Close after HEADERS 200, no body | 16 | 18 |
| DATA frame cut after 3 bytes | 3 bytes written | nothing written |

- **Source:** `Wire/Http2/Curl.Http2.UnitLibrary`. **Acceptance check:** each row matches.

### STD-570 [Low] (PARTLY FIXED): Header fields curl drops are written out

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** HTTP/2, HTTP/3.
- **Repro:** `curl -sSk -m 4 --http3-only -D head.txt -w "%{size_header}" https://127.0.0.1:P/`, or `--http2-prior-knowledge http://127.0.0.1:P/`
- **Expected:** curl drops these fields. **Actual:** the port writes them:
  - values holding byte 0x01 or 0x7F (h2, h3);
  - values with outer spaces (h3 only);
  - `content-length: 0` on a 204 (h2, h3);
  - `content-length` in a 103 or in trailers (h3).
- **Also:** trailers are missing from `%{size_header}`: curl 33 and port 15 over h2; 21 and 15 over h3.
- **Source:** the shared field-value validation in the h2 and h3 head readers.
- **Acceptance check:** `head.txt` and `%{size_header}` match.

### STD-571 [Low] (NOT FIXED): HTTP/2 transfer counters are wrong at a timeout

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** `-w`.
- **Repro 1:** `curl -sS -m 3 --http2-prior-knowledge --limit-rate 1K -o out -w "%{size_download}" http://127.0.0.1:P/` with a 300,000-byte response. curl's message and counter both say 8192. The port's message says `0 out of 300000`; its counter says 16384.
- **Repro 2:** `curl -sS -m 2 --http2-prior-knowledge --data-binary @up -w "%{size_upload} %{size_request}" http://127.0.0.1:P/` with a 1.2 MB file, to a server that never opens the window. curl: `130920 131072`. Port: `0 152`.
- **Source:** progress reporting in `Http2StreamConnection`.
- **Acceptance check:** message and counter agree, and `%{size_upload}` is not 0.

### STD-572 [Low] (NOT FIXED): `%{proxy_used}` is 0 for WebSocket through a proxy

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** `-w`. **Set-up:** any CONNECT proxy on P, WebSocket server on P2.
- **Repro:** `curl -sS -m 5 -x http://127.0.0.1:P -w "%{proxy_used}" ws://127.0.0.1:P2/`
- **Expected:** `1`. **Actual:** `0`. wss through an HTTP/2 proxy does the same.
- **Also, Windows:** `%{proxy_ssl_verify_result}` is 0 with `--proxy-insecure`; curl gives 18.
- **Source:** the transfer report in `WsProtocolHandler`.
- **Acceptance check:** prints `1`.

### STD-573 [Low] (NOT FIXED): Small WebSocket text differences

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity:** Low. **Area:** WebSocket output.
- **Set-up:** server's 101 holds `X: a\r\n b`, followed by a text frame and a close.
- **Repro:** `curl -sS -m 4 -D head.txt --trace-config ws -v ws://127.0.0.1:P/`
- **Expected:** one header line, `X: a b`; trace `decoded head [...]`.
- **Actual:** two lines; trace `decoded decoded [...]`.
- **Source:** `WsFrameTrace.cs:42`, `WsUpgradeResponseReader`.
- **Acceptance check:** both match.

### STD-574 [Low] (NOT FIXED): FTP login timeout text

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Server silent at the greeting or at PASS. Repro: `curl -sv -m 5 --connect-timeout 1 ftp://127.0.0.1:P/f`
- Expected: `(28) server response timeout`, with `* server response timeout` and `* closing connection #0`. Actual: `Operation timed out after N milliseconds…`.
- With only `-m 2`, curl says `Connection timed out after N milliseconds` and `%{response_code}` 000; the port gives 331 at PASS.
- Source: `FtpConnectPhaseLimit.cs`. Acceptance: the texts match.

### STD-575 [Low] (NOT FIXED): FTP reset after the last byte

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Server sends all 26 bytes of a `SIZE` 26 file, then resets the data connection. Repro: `curl -sS -m 5 ftp://127.0.0.1:P/f`
- Expected: 26 bytes, exit 56, `Recv failure: Connection was reset` (Linux: `reset by peer`). Actual: exit 0.
- Source: `FtpSession.cs`. Acceptance: exit 56.

### STD-576 [Low] (PARTLY FIXED): TFTP and TELNET

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
  1. TFTP server answers a read request with ACK `00 04 00 00`: `curl -sS -m 4 tftp://127.0.0.1:P/f` should exit 71, `TFTP: Illegal operation`. The port sends DATA. **If the server ACKs that, the port exits 0 with an empty download.**
  2. `--crlf -T` with a 4-byte file: `tsize 0` sent (curl 4).
  3. `%{size_download}` is 0, not 512, when an error follows a full block.
  4. `telnet -y 1 -Y 10`: stops after 1 s, `Operation too slow` (curl runs to `-m`, `Timeout was reached`).
- Source: `TftpProtocolHandler.cs`, `TftpUnexpectedOpcode.cs`, `TelnetProtocolHandler.cs`. Acceptance: exit codes, bytes and counters match.

### STD-577 [Low] (NOT FIXED): SFTP, SCP and file uploads

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- `u.txt` = `line1\nline2\n`
  1. `curl -k -u test:test -B -T u.txt scp://HOST:P/config/x`: curl exits 25, `SCP cannot do CRLF conversions on upload`, no file. The port uploads it, exit 0.
  2. Linux `-B -T u.txt` to `sftp://` or `file://`: curl writes 14 bytes, the port 12.
  3. `%{size_request}` is 0 on SFTP and SCP uploads (curl: bytes sent).
  4. `--pubkey k.pub -v`: `* SSH: public key file 'k.pub'` is missing.
  5. A one-line `known_hosts` starting with a UTF-8 BOM: curl exits 60, the port 0. On Linux, CRLF line ends are also accepted where the libssh2 build of curl exits 60.
- Source: `FileProtocolHandler.cs`, SFTP and SCP handlers, `Curl.Ssh.UnitLibrary`. Acceptance: item 1 exits 25; item 2 writes 14 bytes on Linux; items 3 to 5 match.

### STD-578 [Low] (NOT FIXED): Shared `-v`, write-out and MQTT

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
  1. `-m` or `-Y`/`-y` expiry on dict, gopher and smtp lacks `* Operation timed out after…` (or `too slow`) and `* closing connection #0`.
  2. `%{size_request}` is 0 on failed dict (curl 41) and gopher (curl 3).
  3. MQTT through a proxy that never answers (`-x socks5://…`, `-x http://…`): `%{num_connects}` 0 (curl 1); HTTP proxy `%{size_request}` 106 (curl 0).
  4. `--proto-default mqtt -v` lacks `* Applied default protocol 'mqtt'`.
- Source: `Transfer/Engine`, `LowSpeedWatchdog.cs`. Acceptance: outputs match.

### STD-579 [Low] (NOT FIXED): Mail connect-phase timeout text

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Server silent at greeting, EHLO/CAPABILITY/CAPA, AUTH, or in the SMTP TLS handshake. Repro: `curl -sS --connect-timeout 2 -m 6 -u u:p pop3://127.0.0.1:P/1`
- Expected: `(28) server response timeout`. Actual: `Operation timed out after N milliseconds with 0 bytes received`.
- Source: `SmtpConnectPhaseLimit.cs`, `ImapConnectPhaseLimit.cs`, `Pop3ConnectPhaseLimit.cs`. Acceptance: the text matches.

### STD-580 [Low] (PARTLY FIXED): IMAP FETCH without completion

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Server sends `* 1 FETCH (BODY[] {3}\r\nabc` and stalls. Repro: `curl -sS -m 2 "imap://u:p@127.0.0.1:P/INBOX/;MAILINDEX=1"`
- Expected: `(28) Timeout was reached`. Actual: `Operation timed out after N milliseconds with 3 out of 3 bytes received`.
- Source: `ImapSession.cs`. Acceptance: the text matches.

### STD-581 [Low] (NOT FIXED): Upload counters on failure

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- (a) IMAP server stalls or closes after reading the message: `curl -sS -m 2 -T mail.txt imap://u:p@127.0.0.1:P/INBOX -w "[%{size_upload} %{size_request}]"` gives `[0 0]`; curl gives `[39 39]` for 39 bytes.
- (b) SMTP server stops reading after `354`, with `-Y 1 -y 2`: `%{size_request}` is 0; curl gives the bytes sent.
- Source: `ImapAppend.cs`, `SmtpMailTransaction.cs`. Acceptance: both pairs match.

### STD-582 [Low] (NOT FIXED): SMTP `%{response_code}` after failures

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Repro: `curl -sS -u u:p --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h -w "[%{exitcode} %{response_code}]"`
- curl gives 000 in these cases; the port gives the previous reply's code:
  - close, NUL or a 70000-byte line at MAIL: 235
  - partial line at EHLO: 220
  - partial or 70000-byte line at RCPT: 250
  - partial, 70000-byte or junk line at end-of-data: 354
  - 70000-byte line at DATA: 250
- STARTTLS accepted, then the handshake stalls: curl 220, port 000.
- Source: `SmtpControlChannel.cs`. Acceptance: codes match.

### STD-583 [Low] (NOT FIXED): Encoded login options

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Repro: `curl "pop3://user;AUTH=%2A:pw@127.0.0.1:P/1"`; also `AUTH=%50LAIN`, `imap://` and `smtp://`.
- Expected: exit 0. Actual: `(3) URL using bad/illegal format or missing URL`.
- Source: splitting of the URL's user info. Acceptance: exit 0.

### STD-584 [Low] (NOT FIXED): Wrong errno when a mail server closes after the capability command

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed. SMTP, IMAP, POP3. Linux.**
- **Set-up:** server that sends a greeting, reads EHLO/CAPABILITY/CAPA, then closes.
- **Repro:** `curl -q -sS -m 8 smtp://127.0.0.1:P/`; also `imap://` and `pop3://`
- **Expected:** text ending `errno: 11`.
- **Actual:** `errno: 115`.
- **Source:** the ping-pong response reader.
- **Acceptance:** `errno: 11`.

### STD-585 [Low] (NOT FIXED): Empty IMAP upload

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Repro: `curl --crlf -T empty.txt imap://u:p@127.0.0.1:P/INBOX`
- Expected: `APPEND INBOX (\Seen) {0}`, exit 0. Actual: `(25) Cannot APPEND with CRLF conversion making size unknown`.
- Source: `ImapAppend.cs`. Acceptance: exit 0 with `{0}` sent.

### STD-586 [Low] (NOT FIXED): Empty `;UID=`

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Repro: `curl "imap://u:p@127.0.0.1:P/INBOX/;UID="`; also `;MAILINDEX=`.
- Expected: `LIST "INBOX" *`. Actual: `SELECT INBOX`, then `UID FETCH  BODY[]` or `FETCH  BODY[]`.
- Source: `ImapUrlPath.cs`. Acceptance: LIST is sent.

### STD-587 [Low] (PARTLY FIXED): No goodbye after some failures

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- (a) SMTP end-of-data stall with `-m 2`. (c) A 70000-byte reply line at MAIL, RCPT, end-of-data, SELECT, FETCH or RETR, and at DATA on Linux.
- Expected: `QUIT` or `LOGOUT` is sent. Actual: nothing.
- Source: `SmtpSession.cs`, `ImapSession.cs`, `Pop3Session.cs`. Acceptance: the server log shows the goodbye.

### STD-588 [Low] (NOT FIXED): Linux: `--speed-time` ends a stalled upload about 10 s before curl

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low (mail that curl delivers is lost, but exit 28 says so). **Confidence:** Confirmed. **Platform:** Linux.
- **Set-up:** an SMTP server that stops reading for 12 s after `354`, then continues; `big.bin` is about 32 MB.
- **Repro:** `curl -sS -Y 1 -y 2 -m 60 --mail-from a@b --mail-rcpt c@d -T big.bin smtp://127.0.0.1:P/h -w "[%{exitcode} %{size_upload}]"`
- **Expected:** `[0 32000003]`. A server that never resumes ends curl at 20.1 s.
- **Actual:** exit 28, `Operation too slow. Less than 1 bytes/sec…`, 2686976 bytes sent. A server that never resumes ends the port at 10.9 s. Windows gives exit 28 in both.
- **Source:** `LowSpeedWatchdog.cs`.
- **Acceptance check:** the repro exits 0 on Linux.

### STD-589 [Low] (PARTLY FIXED): Mail `-v` lines

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Platform:** Windows and Linux unless a line says otherwise.
- Repro: `curl -v -u u:p pop3://127.0.0.1:P/1`, `curl -v -u u:p "imap://127.0.0.1:P/INBOX/;MAILINDEX=1"` and `curl -v -u u:p --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:P/h` against a mock server that behaves as named. Still different:
  - second URL with another user: false `* Reusing existing pop3: connection…` (the port does open a new one)
  - DIGEST-MD5 challenge `=` (and an empty one on Linux): extra `* DIGEST-MD5 handshake failure…`
  - DIGEST-MD5 challenge SSPI refuses, Windows: `* schannel: InitializeSecurityContext failed…` missing
  - SMTP offering only GSSAPI: `no overlap between offered and configured…` (curl `no auth mechanism offered could be selected`)
  - 70000-byte reply: extra `* A value or data field grew larger than allowed`
  - closing line: STARTTLS extra data, end-of-data timeout or close, close at RCPT, and POP3 cut-off
- Source: the info-line classes of the three handlers and `Transfer/Engine`. Acceptance: `-v` output matches.

### STD-590 [Low] (NOT FIXED): Smaller `-w` differences

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- Low, Confirmed, Windows and Linux.
- **Repro 1:** `curl -sS --cert nofile smtps://127.0.0.1:P/ -w "%{num_connects}"`, and `imaps`, `pop3s`. Expected `1`, actual `0`.
- **Repro 2:** `curl -sS -F "=x;encoder=foo" --mail-from a --mail-rcpt b smtp://127.0.0.1:P/ -w "[%{scheme}]"`. Expected `[]`, actual `[smtp]`. Exit 43 in both.
- `--cert-status` was not retested.
- **Acceptance:** values match curl.

### STD-598 [Low] (new): Ed25519 client certificate in PKCS#12 is refused

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed (repeated). Client certificates. Linux.**
- **Repro:** `curl -q -sS --cacert root.pem --cert clied.p12:secret --cert-type P12 https://localhost:P/` against `openssl s_server -Verify 5 -CAfile root.pem -cert leaf.pem -key leaf.key -www`
- **Expected:** 200.
- **Actual:** exit 58, `could not parse PKCS12 file, check password ... mac verify failure`. The password is right. The same key as PEM works, and so does an RSA P12.
- **Source:** PKCS#12 loading for `--cert`; class not located.
- **Acceptance:** 200.

### STD-599 [Low] (new): Host names that .NET calls invalid fail on TLS

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed (2 runs). Name check. Linux.**
- **Set-up:** server certificate with SAN `*.ex.test`.
- **Repro:** `curl -q -sS -v --cacert root.pem --resolve _x.ex.test:P:127.0.0.1 https://_x.ex.test:P/`
- **Expected:** 200.
- **Actual:** exit 35, `The provided value is not a valid DNS hostname or IP Address. (Parameter 'hostname')`. The same with `--cert`, and with `-k -v`. A 64-character label fails on both routes. `my_service.ex.test` works.
- **Source:** `HandBuiltCertificateVerifier.MatchesAsCurlDoes`, which calls `MatchesHostname`.
- **Acceptance:** 200 on both routes.

### STD-600 [Low] (new): Digest challenge with `qop=""` fails on Windows

- **Notation:** `P` is the server port. `port` is the .NET build. References are curl 8.24.0: `ci` = curlimages/curl, `byo` = byo-curl (both Linux, OpenSSL), `off` = the official Windows build; `sys` is Windows' own curl 8.23.0 (Schannel). `root.pem` signs `int.pem`, which signs the leaf for `localhost`; `leaf.pem` holds the leaf and the intermediate; `cli.*` is a client certificate from the same intermediate. On Linux the port uses .NET `SslStream` by default, and its hand-built TLS client with `-v`, `--trace*`, `--cert`, `--cert-status`, `--ssl-sessions` or `--tls-earlydata`.
- **Low, Confirmed in one run (6 request variants). Digest. Windows.**
- **Set-up:** server answers 401 with `WWW-Authenticate: Digest realm="r", nonce="n1", qop=""`.
- **Repro:** `curl -q -sS --digest -u joe:secret http://127.0.0.1:P/a`
- **Expected:** 200, with a Digest reply that has no `qop` (`off`, `sys`).
- **Actual:** exit 94, `An authentication function returned an error`. The port on Linux equals its references.
- **Source:** the Windows Digest path in `Security/Authentication`; class not located.
- **Acceptance:** 200.

### STD-602 [Low] (new): Gopher sends the selector and its CRLF far enough apart that a server reading once resets the connection

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed; it depends on timing. **Area:** gopher. **Platform:** Both.
- **Set-up:** a TCP server that calls `recv` once, sends `i\tx\r\n.\r\n` and closes.
- **Repro:** `curl -sS -m 5 gopher://127.0.0.1:P/1x`, 15 times.
- **Expected:** success. curl 8.24.0 failed 1 of 15 on Windows and 0 of 15 on Linux; its request normally arrives as one piece, `x\r\n`.
- **Actual:** exit 56 in 8 of 15 runs on Windows and 11 of 15 on Linux. On Linux the text is `Recv failure: Connection reset by peer`. The request always arrives as `x`, then `\r\n`. Servers that read a whole line are not affected.
- **Likely source:** `GopherProtocolHandler.cs`, which sends the selector and `LineEnd` separately.
- **Acceptance check:** a server that logs each `recv` sees one `x\r\n`, and the repro succeeds 15 of 15 times.

### STD-603 [Low] (new): SFTP and SCP open a new connection and log in again after a failed transfer

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Area:** SFTP and SCP reuse. **Platform:** Both.
- **Set-up:** `linuxserver/openssh-server:10.3_p1-r2-ls244` on port P, user `test:test`.
- **Repro:** `curl -s -k -u test:test sftp://HOST:P/config/no1 sftp://HOST:P/config/sshd.pid -w "[%{exitcode}|%{num_connects}]"`
- **Expected:** `[78|1]`, then the file and `[0|0]`.
- **Actual:** `[78|1]`, then the file and `[0|1]`. The same happens with SCP, a missing folder, a failed upload and `-C` past the end.
- **Likely source:** the failure paths of the SFTP and SCP handlers (exact class not found).
- **Acceptance check:** the repro prints `[0|0]` for the second URL.

### STD-604 [Low] (new): Linux: LDAP with `-u :` logs in anonymously where curl refuses

- **Notation:** `P` is the server port and `HOST` its address. "Expected" is curl 8.24.0 run with the same arguments. "Both" means Windows and Linux.
- **Severity:** Low. **Confidence:** Confirmed. **Area:** LDAP. **Platform:** Linux.
- **Set-up:** `curlreview/openldap26:1`, port 389 published on P.
- **Repro:** `curl -sS -u ":" "ldap://HOST:P/uid=alice,ou=people,dc=example,dc=org?uid"`; also `-u ":p"` and `-u "::"`.
- **Expected (8.23.0, 8.24.0-rc2 and 8.24.0 for `-u ":"`; 8.24.0 for the other two):** `curl: (3) LDAP local: bad URL`, exit 3.
- **Actual:** `-u ":"` prints the entry, exit 0. `:p` and `::` give exit 67, `Login denied`. This is what curl 8.18 does.
- **Likely source:** `OpenLdapUrlReader.cs` or `LdapBind.cs` (not traced). This may be an upstream defect worth recording rather than copying.
- **Acceptance check:** exit 3 with the text above, or an entry in `Known-Upstream-Curl-Defects.md`.

### STD-613 [Low] (new): An absolute redirect URL containing a tab is refused

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Low. **Confidence:** Confirmed. **Area:** `-L`. **Platforms:** Windows, Linux.
- **Set-up:** `/t` answers `302` with `Location: http://127.0.0.1:P/a<TAB>b`.
- **Repro:** `curl -sS -L U/t`
- **Expected:** second request `GET /a%09b`, exit 0.
- **Actual:** `curl: (3) The redirect target URL could not be parsed: Malformed input to a URL function`, exit 3. A tab in the query fails too. `/a<TAB>b` and `//host/a<TAB>b` work.
- **Likely source:** not located; the redirect URL parser's absolute-URL branch.
- **Acceptance:** exit 0 and `GET /a%09b`.

### STD-614 [Low] (new): A `--next` group without a URL is handled in the wrong order

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Low. **Confidence:** Confirmed. **Area:** `--next`, `-Z`, `--fail-early`. **Platforms:** Windows, Linux.
- **Repro 1:** `curl -sS -Z U/a --next -A x`
- **Expected 1:** no request; `curl: (2) no URL specified`, the "try" line, `curl: (2) Failed initialization`; exit 2.
- **Actual 1:** `U/a` is fetched and printed, then exit 2.
- **Repro 2:** `curl -sS --fail-early http://127.0.0.1:1/ --next -A x`
- **Expected 2:** exit 7.
- **Actual 2:** exit 2, with an extra `no URL specified`.
- **Likely source:** `Hosts/Curl/Curl.Console/CurlCommandRunner.NoUrlTransfers.cs`.
- **Acceptance:** exit codes and requests as expected.

### STD-615 [Low] (new): `-F f=@-` with several URLs fails before the second connection

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Low. **Confidence:** Confirmed. **Area:** `-F`. **Platforms:** Windows, Linux.
- **Repro:** `printf abc | curl -sS -F f=@- U/a http://127.0.0.1:1/`
- **Expected:** exit 7, connection refused.
- **Actual:** `curl: (26) client mime read EOF fail, only 162/165 of needed bytes read`, exit 26. With a reachable second URL both exit 26, but curl sends the request head first and says `read error getting mime data`.
- **Likely source:** `Transfer/Core/Curl.Core.UnitLibrary/Multipart/MultipartFormBodyBuilder.cs`. Not confirmed.
- **Acceptance:** the repro exits 7.

### STD-616 [Low] (new): Small command-line differences

- **Notation:** `P` is the port of any HTTP server and `U` is `http://127.0.0.1:P`. "Expected" is curl 8.24.0 run with the same arguments.
- **Severity:** Low. **Confidence:** Confirmed. **Platforms:** both unless noted.

| Command | curl | port |
|---|---|---|
| `--ignore-content-length --max-filesize 6` on a 10-byte body | prints 6 bytes, `(63) Exceeded the maximum allowed file size (6) with 6 bytes` | prints nothing, `(63) Maximum file size exceeded` |
| `-iOJ` on a chunked reply with a trailer | trailer not in the file | `X-T: 1` added to the file (`-iO` is equal) |
| `--etag-compare e`, `e` holding only a newline | no `If-None-Match` | `If-None-Match: ""` |
| `--trace-config -ids --trace-ids -v` | ids shown, the last option wins | no ids |
| `-S -T f -T f U/a` | `Warning: Got more output options than URLs` | no warning |
| `--httpsig-keyid k` alone (Windows) | second line `curl: (2) Failed initialization` | line missing |
| `--socks5-gssapi-service ""` | exit 2, blank argument | accepted, exit 0 |
| `-T f http://` | exit 3 | exit 6, `Could not resolve host: f` |
| `--libcurl /dev/full` (Linux), or a locked file (Windows) | exit 0, silent | exit 2, raw .NET message |
| `-b`, `--hsts` or `--alt-svc` on a file another process has locked (Windows) | exit 26, `Failed to open/read local data from file/application` | exit 2, raw .NET message with the full path |
| `--etag-compare /proc/self/mem` (Linux) | sends the request, exit 0 | exit 2, `Input/output error` |
| `-C - -o x`, `x` unreadable or a directory (Linux) | `cannot open 'x'`, no request, exit 23 | sends the request, then exit 23 |
| `-T f -C 2 file:///.../f`, the same file | adds the rest once, exit 0 | adds to itself until `-m` (9 MB in 8 s) |

- **Likely source:** not located, except where the option names the area.
- **Acceptance:** each row matches the curl column.

### STD-620 [Low] (new): Cookies in a 1xx response are stored and sent

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** Low / Confirmed. **Area:** cookies. **Platforms:** Windows, Linux.
- **Set-up:** server sends `HTTP/1.1 103 Early Hints` with `Set-Cookie: eh=1`, then 200 with `Set-Cookie: fin=1`.
- **Repro:** `curl -sS -c jar http://127.0.0.1:P/ http://127.0.0.1:P/2`
- **Expected (8.24.0):** the second request sends `Cookie: fin=1`; the jar holds only `fin`.
- **Actual:** the second request sends `Cookie: fin=1; eh=1`; the jar holds both. A `100` response does the same.
- **Note:** new behaviour in 8.24.0; curl 8.23.0 acts like the port.
- **Likely source:** the 1xx head handling in `HttpProtocolHandler`.
- **Acceptance check:** the jar holds only `fin`.

### STD-621 [Low] (new): Jar cookies for a single-label domain are dropped

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** Low / Confirmed. **Area:** cookie jar. **Platforms:** Windows, Linux.
- **Set-up:** any HTTP server on P. `jar` holds this tab-separated line: `.intranet  TRUE  /  FALSE  0  in  1`.
- **Repro:** `curl -sS -b jar --resolve intranet:P:127.0.0.1 http://intranet:P/`
- **Expected:** the request has `Cookie: in=1` (8.23.0 and 8.24.0). 8.24.0 keeps the entry as host-only.
- **Actual:** no `Cookie` header. `.test` does the same.
- **Likely source:** the public-suffix check applied when the jar is loaded.
- **Acceptance check:** the cookie is sent to `intranet`, and not to `a.intranet`.

### STD-622 [Low] (new): HTTPSIG set-up errors lack curl's final error line

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** Low / Confirmed on Windows. The Linux references have no HTTPSIG. **Area:** HTTPSIG.
- **Repro:** run an HTTPSIG request with an unreadable key file, then with an unknown algorithm, no key, or no key ID.
- **Expected:** a last line of `curl: (26) Failed to open/read local data from file/application` for the unreadable key, or `curl: (2) Failed initialization` for the others.
- **Actual:** same exit codes, but that line is missing.
- **Likely source:** not located.
- **Acceptance check:** stderr matches curl in all four cases.

### STD-623 [Low] (new): `%{method}` is wrong after `-C 5 -d x`

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** Low / Confirmed. **Area:** `-w`. **Platforms:** Windows, Linux.
- **Repro:** `curl -sS -C 5 -d x -w "%{method} %{exitcode}" http://127.0.0.1:P/`
- **Expected:** `GET 43`. **Actual:** `POST 43`.
- **Likely source:** not located.
- **Acceptance check:** the repro prints `GET 43`.

### STD-624 [Low] (new): Fewer WebSocket pongs when pings arrive one byte at a time

- **Notation:** `P` and `P2` are local ports. "curl" and "Expected" are curl 8.24.0 run with the same arguments; "port" is the .NET build. A mock is a small scripted server that sends the bytes described.
- **Severity / confidence:** Low / Confirmed on Windows, 3 of 3. The Linux mock run matched curl. **Area:** WebSocket.
- **Set-up:** Autobahn 25.10.1 fuzzing server on P, case 2.11 (ten pings, sent in one-byte pieces).
- **Repro:** `curl -sS -m 10 "ws://127.0.0.1:P/runCase?case=27&agent=x"`
- **Expected:** exit 0; ten pongs.
- **Actual:** exit 28. Against a mock sending the same bytes, the port sent 2 pongs and curl sent 10.
- **Note:** RFC 6455 allows answering only the latest ping, so this is a difference from curl, not a protocol error.
- **Likely source:** pong merging in `WsFrameReceiver.cs`, near lines 46 and 231.
- **Acceptance check:** case 2.11 passes with the repro.

All are Confirmed on Windows and Linux unless noted.

## Part B — .NET extended protocols and extension options

Each finding is judged against the port's own help text (`curl --extended-help`), its documentation and ADRs, the protocol's specification, and how the port handles its other protocols. Never against C curl. In this part `curl` is always the .NET build, and `P` is a server port.

### EXT-240 [High] (NOT FIXED): `--resumable-upload` treats a 2xx append with a smaller offset as complete

- **Severity / confidence:** High (raised from Medium: half the file is lost with exit 0). Confirmed with tus and IETF mocks. **Platforms:** Windows, Linux.
- **Repro:** a server whose first PATCH stores 10000 of 20000 bytes and answers 204 with `Upload-Offset: 10000` (IETF: also `Upload-Complete: ?0`). `curl -sS --resumable-upload -T f20k http://127.0.0.1:P/files -w '%{http_code} %{size_upload}\n'`
- **Expected:** continue from 10000, or fail.
- **Actual:** `204 20000`, exit 0, one PATCH, 10000 bytes stored.
- **Source:** `ResumableUploadFlow.UploadAsync`: `LeavesUploadIncomplete = !last.IsSuccess`.
- **Acceptance:** 20000 bytes stored, or a non-zero exit.
- **Second check by the orchestrator:** the tus case was reproduced twice on Windows and twice on Linux with a separate mock. The IETF-draft case rests on the reviewer.

### EXT-266 [High] (new): `--dane` accepts a server whose own chain does not match, if it also sends an unrelated certificate

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** High, Confirmed (Win; Lin twice; two sites)
- **Area:** `--dane`, TLSA usages 2 (DANE-TA) and 0 (PKIX-TA)
- **Set-up:**
  1. Make a private CA (`ca.pem`) and a leaf for `ripe.net` issued by it.
  2. Run a TLS server on 127.0.0.1:P1 that sends only that leaf.
  3. Run a second on 127.0.0.1:P2 that sends the same leaf followed by the intermediate certificates of the real ripe.net (from `openssl s_client -showcerts`).
- **Repro:** `curl --cacert ca.pem --dane 1.1.1.1 --connect-to ripe.net:443:127.0.0.1:P2 https://ripe.net/` (on Windows add `--ssl-no-revoke`)
- **Expected:** Exit 60. RFC 7671 section 5.2 and RFC 6698 section 2.1.1 require the matched trust anchor to be in the certification path of the server's certificate. The port's help says it "refuses a certificate chain they do not match (exit 60)".
- **Actual:** The impostor's body, exit 0. The control on P1 gives `curl: (60) DANE: no TLSA record of _443._tcp.ripe.net matches the server's certificate chain`. The same happens for internet.nl. Anyone holding a certificate from any trusted CA defeats DANE for such a domain.
- **Likely source:** `Extended/Features/Dane/Curl.Extension.Dane.UnitLibrary/Tlsa/TlsaCertificateMatcher.cs`. `CandidatesFor` uses `chain.Skip(1)`, which is every extra certificate sent. ADR-1128 assumes the path was already checked.
- **Acceptance:** The repro exits 60, and `curl --dane 1.1.1.1 https://ripe.net/` still succeeds.
- **Second check by the orchestrator:** reproduced on Windows and Linux with a control: the leaf alone exits 60, the leaf plus the real intermediates is accepted.

### EXT-267 [High] (new): `--ssh-jump` and `--wireguard` silently ignore SOCKS proxies and CONNECT tunnels

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** High, Confirmed (Win: both options, repeated; Lin: `--wireguard`)
- **Area:** connection extensions and `-x`
- **Set-up:** An SSH server on 127.0.0.1:J (user `jump`, password `jpw`, key in `kh`) that allows direct-tcpip. An HTTP server on 127.0.0.1:P. Nothing listens on port D.
- **Repro:**
  - `curl --knownhosts kh --ssh-jump jump:jpw@127.0.0.1:J -x socks5h://127.0.0.1:D http://127.0.0.1:P/`
  - The same with `ALL_PROXY=socks5h://127.0.0.1:D` and no `-x`
  - `curl --wireguard wg.conf -x socks5h://127.0.0.1:D http://10.66.0.1/`
  - `curl --wireguard wg.conf -p -x http://127.0.0.1:D http://10.66.0.1/`
- **Expected:** The proxy is used, or the combination is refused. ADR-1546: "A user who asks for a proxy and gets a direct connection has lost what the proxy was for, so this is a security defect."
- **Actual:** All return the body with exit 0. The jump host log shows a direct-tcpip channel straight to the target. The control without the extension gives exit 7. A plain `http://` URL with `-x http://…` does go through the proxy. Both options also ignore `--connect-to` and `--resolve` without saying so (exit 7 for ssh-jump, exit 6 for wireguard).
- **Likely source:** `Extended/Features/SshJump/…/SshJumpConnector.cs` and the WireGuard connector, which do not read the target's proxy.
- **Acceptance:** Each repro exits 7, or exits 2 with a message that the options cannot be combined. With a live SOCKS proxy, its log shows the request.
- **Second check by the orchestrator:** the `--ssh-jump` case with `-x socks5h://` was reproduced twice on Windows. The `--wireguard` and `ALL_PROXY` cases rest on the reviewer.

### EXT-268 [High] (new): OAuth2, OpenTelemetry and Privacy Pass requests bypass `--ssh-jump` and `--wireguard`

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** High, Confirmed (Win, repeated)
- **Area:** transfer hooks combined with connection extensions
- **Set-up:** The SSH jump server on J as in the repro below. An HTTP server on P1 answering `POST /token` with `{"access_token":"T","token_type":"Bearer","expires_in":3600}`. An HTTP server on P2.
- **Repro:** `curl --knownhosts kh --ssh-jump jump:jpw@127.0.0.1:J --oauth2-client-credentials http://127.0.0.1:P1/token --oauth2-client-id c --oauth2-client-secret S3 --oauth2-token-cache dir http://127.0.0.1:P2/res`
- **Expected:** Both connections go through the jump host. Help: "Reaches every server through an SSH jump host's direct-tcpip channel", and for WireGuard "Runs every transfer through a user-space WireGuard tunnel".
- **Actual:** Exit 0. P1 receives `POST /token` with the client secret, but the jump host log shows only a channel to P2. With `--wireguard`, an address outside `AllowedIPs` still received the token and `--otel-endpoint` POSTs, while a transfer to that address is refused with exit 7. The Privacy Pass issuer request is also direct. The client's address and secret go outside the tunnel, and an identity provider behind the jump host cannot be reached.
- **Likely source:** The connector handed to transfer hooks (`TransferHookServices`, built in `Hosts/Curl/Curl.Console/CurlComposition.cs`, `ExtensionHandlerHooksOf`) is not wrapped by the active connection hook.
- **Acceptance:** The jump host log shows channels to both P1 and P2. With `--wireguard` and a token endpoint outside `AllowedIPs`, curl exits 7 and nothing reaches that endpoint directly.
- **Second check by the orchestrator:** the `--oauth2-client-credentials` with `--ssh-jump` case was reproduced twice on Windows. The `--wireguard`, `--otel-endpoint` and Privacy Pass cases rest on the reviewer.

### EXT-269 [High] (new): `--masque` with `--http3` connects directly to the target when the proxy refuses or is slow

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** High, Confirmed (Win: three ways; Lin: refusal and closed connection, twice each)
- **Area:** `--masque`
- **Set-up:** An HTTPS server for HTTP/2 and HTTP/3 on localhost:P. A TLS server on localhost:M that answers every request with `407`.
- **Repro:** `curl --cacert ca.pem --http3 --masque "https://localhost:M/m?h={target_host}&p={target_port}" https://localhost:P/x -w '%{http_code} v%{http_version}'`
- **Expected:** Exit 7, as `--http3-only` gives: `MASQUE proxy refused the connect-udp upgrade with status 407`. Help: "CONNECT-UDP hands the proxy the target's host name to resolve, so the local resolver never sees it." ADR-1546 calls a direct connection despite a requested proxy a security defect.
- **Actual:** `200 v2`, exit 0, no warning. The connection is direct TCP and the local resolver receives the target's name. A proxy that takes 2 seconds to answer has the same effect. Without `--http3`, `--masque` is ignored for an https URL. ADR-1153 records that TCP stays direct, but the help does not.
- **Likely source:** `Extended/Features/Masque/…/Tunnel/MasqueConnectionHook.cs`, which leaves the stream connector direct, together with the HTTP/3 to HTTP/2 race.
- **Acceptance:** The repro exits 7 and the target sees no TCP connection. The help states what happens to TCP transfers.
- **Second check by the orchestrator:** the refusing-proxy case was reproduced on Windows and Linux, with `--http3-only` as the control. The slow-proxy case rests on the reviewer.

### EXT-277 [High] (new): Coap upload over 1024 bytes stops after the first block on a stateless server, exit 0

- **Severity / confidence:** High (silent data loss), Confirmed. 2x on each platform, against a mock.
- **Area / platforms:** coap, coaps (shared code; only coap was run). Windows and Linux.
- **Set-up:** a UDP mock on 127.0.0.1:P that stores each Block1 block at its offset. It answers every block `2.04 Changed` with a Block1 option of the same number and size and M=0. `u5k.bin` is 5000 bytes.
- **Repro:** `curl -q -sS -m 10 -X PUT -T u5k.bin -w '%{response_code} up=%{size_upload}\n' coap://127.0.0.1:P/f`
- **Expected:** all 5 blocks are sent. RFC 7959 section 2.3, on M unset in the response: "it indicates the block-wise request was enacted now specifically for this block ... the client is still expected to continue sending further blocks". Figure 8 is titled "Simple Stateless Block-Wise PUT".
- **Actual:** `204 up=5000`, exit 0, empty stderr. The server received block 0 only and stored 1024 bytes.
- **Control:** a mock answering `2.31 Continue` stores all 5000. A libcoap server round-trips the file unchanged.
- **Likely source:** `CoapBlockwiseTransfer.SendPayloadAsync`: `if (!more || response.Code != CoapCode.Continue) return response;`. ADR-1057 records the same reading ("Any other response ... is the final response") and needs correcting.
- **Acceptance check:** the repro exits 0 and the mock holds 5000 bytes. If the port stops early for any reason, it must exit non-zero.
- **Second check by the orchestrator:** reproduced twice on Windows and twice on Linux with a separate mock; the control server that answers 2.31 received all 5000 bytes.

### EXT-282 [High] (new): `curl -T tags.xml "az://…/blob?comp=tags"` replaces the blob with the tags document on Azurite, exit 0

- **Severity / confidence:** High (data loss with exit 0). Confirmed on Azurite, Microsoft's emulator; Windows several times, Linux once. **Real Azure was not tested.** A second emulator, floci-az 0.17.0, routes on the query and does not overwrite the blob. If real Azure behaves like floci-az, Medium fits better.
- **Area:** az, uploads below 8 MiB. A gap in BL-7079 / ADR-1700.
- **Set-up:** `mcr.microsoft.com/azure-storage/azurite:3.38.0` with `--cert`/`--key` on P, container `ctr`, blob `k` = `ORIGINAL`, `KEY` = Azurite's published development key. `tags.xml` = `<?xml version="1.0" encoding="utf-8"?><Tags><TagSet><Tag><Key>a</Key><Value>b</Value></Tag></TagSet></Tags>`
- **Repro:**
  - `curl -k -u devstoreaccount1:KEY -T tags.xml "az://127.0.0.1:P/devstoreaccount1/ctr/k?comp=tags"`
  - `curl -k -u devstoreaccount1:KEY az://127.0.0.1:P/devstoreaccount1/ctr/k`
- **Expected:** ADR-1700's title says such an upload "never writes the object". It assumes the service applies the query to the sub-resource, and records that nothing was sent to Azure or an emulator.
- **Actual:** exit 0. The blob now holds the XML and the tag set is empty. These queries also overwrote it: `comp=metadata`, `properties`, `tier`, `snapshot`, `lease`, `page`, `undelete`, `expiry`, `legalhold`, `immutabilityPolicies`, and `restype=container`.
- **Control:** an independent client sending the same PUT without `x-ms-blob-type` gets 204, the tags are set and the blob is intact. Adding `x-ms-blob-type: BlockBlob` gives 201 and overwrites the blob. The port always sends that header.
- **Likely source:** `AzureBlobOperations.UploadAsync`: the small-upload branch adds `x-ms-blob-type` whatever the query is, and `RefuseBlocksForSelector` runs only for block uploads.
- **Acceptance:** after the repro, `k` is still `ORIGINAL`, and either `?comp=tags` returns the tag or the upload exits 4. The same holds for the other selectors above.
- **Second check by the orchestrator:** reproduced twice on Windows against Azurite over TLS; an independent client setting the same tags left the blob intact.

### EXT-289 [High] (new): `--cache-dir` stores a logged-in page under the anonymous key when the cookie came from the same run, and serves it to other sessions

- **Severity / confidence:** High, Confirmed. **Area:** `--cache-dir` with the cookie engine. **Platforms:** Windows, Linux.
- **Set-up:** `/login` answers `Set-Cookie: sid=<user>; path=/`. `/me` answers `Cache-Control: private,max-age=600`, no `Vary`, and echoes the `Cookie` header it got.
- **Repro:**
  1. `curl -s --cache-dir cc -c jar1 http://127.0.0.1:P/login http://127.0.0.1:P/me` (Alice)
  2. `curl -s --cache-dir cc http://127.0.0.1:P/me` (no cookie)
  3. As step 1 with `-c jar2`, where login sets `sid=BOB`
- **Expected:** steps 2 and 3 reach the server. ADR-1614: "serving another session's response is silent wrong operation". It keys `-b name=value` and leaves `-b file` transfers uncached.
- **Actual:** steps 2 and 3 print Alice's page (`ck=sid=ALICE`), exit 0. Step 3 is worst: Bob has just logged in and gets Alice's page.
- **Variants (Windows):**
  - A login by redirect (`-L -c jar`) leaks the same way.
  - `-b s=1 -c jar -L` stores the page under the `s=1` key only.
  - `-b ""` is safe.
- **Likely source:** `CacheableRequest.cs`. `TargetUriOf` checks only `HasCookieFiles`, and `CredentialMaterialOf` sees only `-b` strings. A cookie engine turned on by `-c` alone is missed.
- **Acceptance:** after step 1, step 2 makes a new request without a cookie, and step 3 prints `sid=BOB`.
- **Second check by the orchestrator:** reproduced twice on Windows and twice on Linux with a separate mock; without `--cache-dir` Bob gets his own page.

### EXT-217 [Medium] (NOT FIXED): Amqp and amqp1 acknowledge a short message that never reached stdout

- **Severity / confidence:** Medium (one message lost per failed receive, though exit 23 is reported), Confirmed.
- **Area / platforms:** amqp, amqp1. Windows and Linux.
- **Set-up:** RabbitMQ 4.4.0 with 4 short messages in queue `q`. amqp1 was also confirmed on ActiveMQ Artemis 2.44.0.
- **Repro:** `curl -q -sS -u guest:guest amqp://127.0.0.1:P/%2F/q | true` and `curl -q -sS -u guest:guest amqp1://127.0.0.1:P/%2Fqueues%2Fq | true`. On Linux also with `> /dev/full`.
- **Expected:** exit 23 and the message stays queued, as stomp now does (ADR-1688).
- **Actual:** exit 23, `curl: Failed writing body`, and the message is gone. `-o /dev/full` and `-o nodir/x` correctly keep it.
- **Likely source:** the amqp and amqp1 client flows do not call `OutputDeliveryConfirmation.FlushConfirmingDeliveryAsync` before they acknowledge. Only stomp does.
- **Acceptance check:** after each command the queue still holds 4, for both protocols, on Windows (`| true`) and Linux (`| true`, `> /dev/full`).

### EXT-241 [Medium] (PARTLY FIXED): The IETF upload ignores `Upload-Limit: max-append-size`

- **Severity / confidence:** Medium, Confirmed (mock). **Platforms:** Windows, Linux.
- **Repro:** OPTIONS states `Upload-Limit: max-append-size=1000`. `curl -sS --resumable-upload -T f3k http://127.0.0.1:P/files` (3000 bytes)
- **Expected:** appends of at most 1000 bytes.
- **Actual:** one 3000-byte PATCH, answered 413. Now `curl: (22) The upload is incomplete: the server answered PATCH with 413.` (it was exit 0). Nothing is stored, so uploads to such a server cannot work.
- **Source:** `ResumableUploadTransferHook.OffersIetfDraft`, `ResumableUploadFlow`.
- **Acceptance:** three appends, 3000 bytes stored, exit 0.

### EXT-242 [Medium] (NOT FIXED): A `--cache-dir` hit ignores `-f`, `--fail-with-body` and `--max-filesize`

- **Severity / confidence:** Medium, Confirmed.
- **Repro:** a 404 with `Cache-Control: max-age=600`. `curl -s --cache-dir c URL`, then `curl -sS -f --cache-dir c URL`.
- **Expected:** exit 22, as without the cache.
- **Actual:** the body, exit 0. `--fail-with-body` also exits 0, and `--max-filesize 3` on a cached 5-byte body prints it, exit 0. A cached 503 answers every `--retry` attempt.
- **Source:** `HttpCacheTransferHook.Answered` always returns success.
- **Acceptance:** exit 22, 22 and 63.

### EXT-243 [Medium] (NOT FIXED): `--cache-dir` does not separate `--compressed` requests

- **Severity / confidence:** Medium, Confirmed.
- **Repro:** a resource sent with `Content-Encoding: gzip` and `max-age=600`. `curl -s --cache-dir c URL -o a; curl -s --compressed --cache-dir c URL -o b`
- **Expected:** `b` is decoded.
- **Actual:** `b` starts `1f 8b 08`, exit 0. In the reverse order the plain request gets decoded text.
- **Source:** `CacheableRequest.CredentialMaterialOf` and `CacheKey`.
- **Acceptance:** `b` equals an uncached `--compressed` download.

### EXT-244 [Medium] (NOT FIXED): `--webdav-sync` on Windows loses members whose names differ only by case

- **Severity / confidence:** Medium, Confirmed, Windows only.
- **Repro:** dufs with `dir/A.txt` (`UPPER`) and `dir/a.txt` (`lower`). `curl --webdav-sync sy http://127.0.0.1:P/dir/`, twice.
- **Expected:** both contents, or an error naming the collision.
- **Actual:** both "downloaded", then both "current", exit 0; one file, `UPPER`. Sub-collections `D/` and `d/` merge into one folder, and `D/f` is overwritten by `d/f`.
- **Source:** `WebDavSyncPlanner.cs`.
- **Acceptance:** a non-zero exit naming both members, for files and folders.

### EXT-245 [Medium] (NOT FIXED): `oci://` never answers a 401 that offers Basic before Bearer

- **Severity / confidence:** Medium, Confirmed (TLS mock, Windows).
- **Repro:** the registry answers 401 with `WWW-Authenticate: Basic realm="r"`, then `WWW-Authenticate: Bearer realm="https://127.0.0.1:P/token",service="r",scope="repository:two:pull"`. Run `curl -k -u u:p oci://127.0.0.1:P/two:latest`. One combined header line behaves the same.
- **Expected:** help: "a 401 is answered with the registry's Bearer token".
- **Actual:** exit 67, `The requested URL returned error: 401`, no token request. Bearer alone works.
- **Likely source:** `OciBearerChallengeParser.Parse` accepts only a value starting with `Bearer`; `OciRegistrySession.TokenRequest` reads one header.
- **Acceptance:** the token endpoint is asked and the manifest arrives, exit 0, for both header forms.

### EXT-246 [Medium] (NOT FIXED): `-C`, `-r` and `--max-filesize` are silently ignored

- **Severity / confidence:** Medium (exit 0 with a corrupted file), Confirmed.
- **Area / platforms:** redis, amqp, amqp1, stomp, kafka, nats, signalr. Windows and Linux.
- **Set-up:** a Redis server on P with key `k` = `0123456789`, and a file `f` holding `ABCDE`.
- **Repro:**
  1. `curl -q -sS -C - redis://127.0.0.1:P/k -o f`
  2. `curl -q -sS -r 2-4 redis://127.0.0.1:P/k`
  3. `curl -q -sS --max-filesize 4 redis://127.0.0.1:P/k`
- **Expected:** the option works, or it is refused before the output is touched. `--max-filesize` exits 63.
- **Actual:** `f` becomes `ABCDE0123456789`. The other two return all 10 bytes. All exit 0.
  - `--max-filesize` is also ignored by amqp and amqp1 (exit 0, and the message is removed from the queue), kafka, nats and signalr.
  - stomp ignores it too: it writes and acknowledges the message, then runs until `-m` (exit 28).
- **Likely source:** each protocol handler; there is no shared check of resume offset, range and size limit.
- **Acceptance check:** the first two give the right bytes, or a non-zero exit with `f` unchanged. The third exits 63, and amqp, amqp1 and stomp leave an oversized message queued.

### EXT-247 [Medium] (NOT FIXED): Mcp loses results with an event-stream line over 65,536 bytes

- **Severity / confidence:** Medium, Confirmed. **Platforms:** Windows, Linux.
- **Repro:** `body.json` = `{"name":"echo","arguments":{"message":"<66000 x>"}}`; `curl -sS mcp://127.0.0.1:P/mcp -d @body.json` against the "everything" server.
- **Expected:** the text, exit 0. mcp+stdio delivers 200,000 characters without trouble.
- **Actual:** `curl: (8) An event stream line is longer than 65536 bytes.` The tool has already run.
- **Source:** `McpEventStreamReader.cs` line 92 uses `McpHttpConnectionReader.MaxLineLength`.
- **Acceptance:** 66,000 and 1,000,000 characters print whole.

### EXT-248 [Medium] (NOT FIXED): Kafka consume fails when the broker throttles the client

- **Severity / confidence:** Medium, Confirmed.
- **Area / platforms:** kafka. Windows and Linux.
- **Set-up:** `apache/kafka:4.4.0`, a topic `t` holding 6,000,010 bytes of output, and a default client quota of `consumer_byte_rate=500000`.
- **Repro:** `curl -q -sS -m 60 kafka://127.0.0.1:P/t -o out.bin`
- **Expected:** exit 0 with 6,000,010 bytes. A throttled broker returns an empty fetch response with a throttle time, and the client should wait and fetch again.
- **Actual:** exit 8, `Kafka response holds 0 entries where the request named one`. One run wrote 3,000,005 bytes, the others none. Without the quota: exit 0, all bytes.
- **Likely source:** `KafkaResponses.ReadFetch` / `ExpectOne`, and `KafkaClientFlow.ConsumeAsync`.
- **Acceptance check:** the repro exits 0 with the same bytes as without the quota.

### EXT-249 [Medium] (NOT FIXED): Smb hangs when the server closes the connection

- **Severity / confidence:** Medium, Confirmed (Windows, Linux).
- **Repro:** a TCP listener on P reads the first request and closes; `curl -sS -u a:b smb://127.0.0.1:P/s/f`. An `-a -T` upload hangs too.
- **Expected:** a prompt receive error such as exit 56.
- **Actual:** no exit without `-m`; exit 28 with it. A real Samba session cut mid-transfer also waits for `-m`.
- **Likely source:** `SmbMessageReader.WaitUntilCancelledIfClosedAsync` waits forever on a zero-byte read, on purpose.
- **Acceptance:** exits non-zero within 2 s without `-m`.

### EXT-250 [Medium] (NOT FIXED): Exit 0 with a missing or partial result when a peer ends the exchange early

- **Severity / confidence:** Medium, Confirmed.
- **Area / platforms:** socketio, signalr, nats, amqp1. Windows and Linux.
- **socketio** (`SocketIoSession.RunAsync`)
  - Set-up: a mock completes the handshake, sends `42["first",1]`, then sends half a WebSocket frame, closes TCP, or sends Close 1011.
  - Repro: `curl -q -sS socketio://127.0.0.1:P/`
  - Actual: prints the event, exit 0.
- **signalr** (`SignalRHubSession.ReadUntilEndAsync`)
  - Set-up: a mock hub reads the invocation, then sends `{"type":7}` or Close 1011 with no completion.
  - Repro: `curl -q -sS signalr://127.0.0.1:P/hub -d '{"type":1,"target":"X","arguments":[]}'`
  - Actual: no output, exit 0. A stream cut after one item also exits 0.
- **nats** (`NatsSession`)
  - Set-up: JetStream stream `S` with an empty pull consumer `D`.
  - Repro: `curl -q -sS "nats://127.0.0.1:P/%24JS.API.CONSUMER.MSG.NEXT.S.D?request" -d '{"batch":1,"no_wait":true}'`
  - Actual: status 404 (or 408 with `expires`) is shown as empty output, exit 0.
- **amqp1** (`Amqp1ClientFlow`)
  - Set-up: a mock sends a first transfer `HALF` with more=true, then a transfer with aborted=true.
  - Repro: `curl -q -sS amqp1://127.0.0.1:P/q`
  - Actual: `HALF` is written and `accepted` is sent. **New detail:** with no following message it exits 0; with one it exits 8.
- **Expected:** a non-zero exit naming the cause. AMQP 1.0 requires an aborted delivery to be discarded.
- **Acceptance check:** every case above exits non-zero, nats names the 404 or 408 status, and amqp1 never prints `HALF`.

### EXT-251 [Medium] (NOT FIXED): Smb names outside ASCII cannot be read, and uploads create garbled names

- **Severity / confidence:** Medium, Confirmed (Windows; code shared with Linux).
- **Set-up:** Samba with NT1 on P, share `share`.
- **Repro:** `curl -sS -u alice:alice -T a.txt "smb://127.0.0.1:P/share/%C3%B1ame.txt"`, then list the share on the server.
- **Expected:** the server lists `ñame.txt`.
- **Actual:** exit 0, and the server lists a garbled name. The port reads the file back under the same URL, which hides the fault. I did not recreate a server-side non-ASCII file to retest reading.
- **Likely source:** `SmbUrlPath` and `SmbOpenRequest` send raw UTF-8 without the SMB1 Unicode flag.
- **Acceptance:** the server lists `ñame.txt`, and a file created there as `höhe.txt` downloads with exit 0.

### EXT-254 [Medium] (NOT FIXED): `--mldsa-verify` refuses a normal chain that leaves out the root

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Medium (raised from Low: a good server is refused, never a bad one accepted), Confirmed (Lin; Win for an EC leaf under ML-DSA issuers)
- **Area:** `--mldsa-verify`
- **Set-up:** An ML-DSA-65 root (`root-mldsa.pem`), an intermediate and a leaf for localhost. `openssl s_server -accept P -cert leaf.pem -key leaf.key -cert_chain int.pem -www`
- **Repro:** `curl --cacert root-mldsa.pem --mldsa-verify https://localhost:P/`
- **Expected:** 200. RFC 8446 section 4.4.2 lets a server omit the trust anchor, and the root is given with `--cacert`.
- **Actual:** `curl: (60) --mldsa-verify: the issuer of certificate 1 is not in the server's chain, so its ML-DSA signature cannot be verified`. Without the option: 200. When the server also sends the root: 200. On Windows a pure ML-DSA chain already fails in the TLS handshake (exit 35), so only the EC leaf case applies there.
- **Likely source:** The ML-DSA chain check looks for issuers only among the certificates sent, not in the `--cacert` store.
- **Acceptance:** The repro returns 200. With a different ML-DSA root in `--cacert` it exits 60.
- **Second check by the orchestrator:** reproduced on Linux: 200 without the option, 60 with it, 200 again when the server also sends the root.

### EXT-256 [Medium] (NOT FIXED): `--replay` ignores ranges, and with `-C -` corrupts the file

- **Severity / confidence:** Medium, Confirmed. **Platforms:** Windows, Linux.
- **Repro:**
  - `curl --record rq URL -o x`, then with the first 100 bytes of the file in `rp`: `curl -sS --replay rq -C - URL -o rp`
  - `curl --record rec -r 0-4 URL; curl --replay rec -r 5-9 URL`
- **Expected:** a non-zero exit, or the right bytes.
- **Actual:** `rp` is 16100 bytes instead of 16000, exit 0. The range case gives bytes 0-4, exit 0, and a recorded range also answers a request with no range.
- **Also (Windows):** `--max-filesize 10` is ignored on replay, and a second `-T` upload with different content gets the first upload's answer. ADR-1135 lists only headers and `-F` bodies as outside the key.
- **Source:** `ExchangeKey.For`, `RecordReplayTransferHook.ReplayAsync`.
- **Acceptance:** each command exits non-zero or gives the correct bytes, and `rp` is never longer than the file.

### EXT-270 [Medium] (new): `--dns-over-quic` ignores `--cacert`, `--capath` and `-k`

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Medium, Confirmed (Win, Lin)
- **Area:** encrypted DNS
- **Set-up:** A DoT and DoQ server on localhost:P with a certificate from `ca.pem`, resolving `a.test` to 127.0.0.1. An HTTP server on H.
- **Repro:**
  1. `curl --cacert ca.pem --dns-over-quic localhost:P http://a.test:H/`
  2. `curl -k --dns-over-quic 127.0.0.1:P http://a.test:H/`
  3. `curl --cacert ca.pem --dns-over-quic dns.adguard-dns.com http://example.com/`
- **Expected:** 1 and 2 succeed, and 3 fails, as with `--dns-over-tls`. That option's help says "its certificate is verified with --cacert/--capath". The `--dns-over-quic` help says nothing about trust.
- **Actual:** 1 and 2 give `curl: (6) Could not resolve host: a.test`, with no reason even under `-v`. 3 succeeds with 200, trusting public roots the user replaced. The `--dns-over-tls` controls give success for 1 and exit 6 for 3.
- **Likely source:** `Extended/Features/EncryptedDns/…/DnsOverQuic/DnsOverQuicResolverHook.cs`, `ServerJudgeUnder` uses `new TlsClientOptions()`.
- **Acceptance:** 1 and 2 return the page. 3 exits 6 and names the untrusted certificate.

### EXT-271 [Medium] (new): DPoP proofs carry the wrong method or URI for `mcp`, `signalr`, `socketio` and `ws`

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Medium, Confirmed (Win, twice)
- **Area:** `--dpop`
- **Set-up:** An HTTP server on P that logs the request line and the decoded `DPoP` header. `key.pem` is an EC P-256 key.
- **Repro:** `curl --dpop key.pem mcp://127.0.0.1:P/m`, then the same with `signalr://127.0.0.1:P/hub`, `socketio://127.0.0.1:P/` and `ws://127.0.0.1:P/w`
- **Expected:** RFC 9449 section 4.2: `htm` is the request's method and `htu` is the HTTP target URI.
- **Actual:** A conforming server must reject every one of these. `http://` is correct, and ADR-1439 fixed only gRPC.

| Request sent | `htm` | `htu` |
|---|---|---|
| `POST /m` | `GET` | `mcp://127.0.0.1:P/m` |
| `POST /hub/negotiate?negotiateVersion=1` | `GET` | `signalr://127.0.0.1:P/hub` |
| `GET /socket.io/?EIO=4&transport=websocket` | `GET` (one earlier run: `POST`) | `socketio://127.0.0.1:P/` |
| `GET /w` | `GET` | `ws://127.0.0.1:P/w` |

- **Likely source:** `Extended/Features/Dpop/…/DpopTransferHook.cs` (`HttpSchemeOf`, `MethodOf`, `TargetUriOf`).
- **Acceptance:** `mcp` gives `POST` and `http://127.0.0.1:P/m`; `signalr` gives `POST` and `http://127.0.0.1:P/hub/negotiate`; `socketio` gives `GET` and `http://127.0.0.1:P/socket.io/`; `ws` gives `GET` and `http://127.0.0.1:P/w`.

### EXT-272 [Medium] (new): `--quic-migrate` does not save a download when the network path is lost

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Medium, Confirmed (Lin; 5 of 5 downloads that lost their path failed)
- **Area:** `--quic-migrate`
- **Set-up:** In a Linux network namespace, two veth pairs lead to a second namespace that holds 10.9.0.1. Routes to it go by `va` (10.1.0.2, metric 10) and `vb` (10.2.0.2, metric 20). An aioquic HTTP/3 server on 10.9.0.1:P sends 1,200,000 bytes over about 6 seconds.
- **Repro:** `curl -m 12 --cacert ca.pem --http3-only --quic-migrate --connect-to localhost:P:10.9.0.1:P https://localhost:P/ -o out`. After 2 seconds run `ip link set va down`.
- **Expected:** The download finishes over `vb`. Help: "Moves a QUIC transfer to a new local address when its network path is lost after the handshake", and the option text "Keep a QUIC transfer alive across a local address change".
- **Actual:** `curl: (28) Operation timed out after 12000 milliseconds with 120000 out of 1200000 bytes received`. The server log shows no packet from the new address until curl closes the connection at its time limit. Removing the address instead of the link gives the same result. An upload (`-T`, 3 MB) under the same loss completes with 201 in both runs, and stalls without the option, so migration itself works.
- **Likely source:** `Extended/Features/QuicMigration/…/MigratingDatagramChannel.cs` moves only when a send or receive returns a socket error. My inference: a client that is only receiving sends nothing, so no error occurs. A periodic PING or a local address-change event would trigger the move.
- **Acceptance:** The repro exits 0 with 1,200,000 correct bytes, and the server sees 10.2.0.2 during the transfer.

### EXT-273 [Medium] (new): `--dns-over-tls` does not use the proxy, and the help does not say so

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Medium, Confirmed (Win, twice). The port's Backlog already holds this as BL-7094, "not measured"; this is the measurement.
- **Area:** encrypted DNS and `-x`
- **Set-up:** A DoT server on localhost:P (certificate from `ca.pem`) resolving `a.test`. A logging SOCKS5 proxy on S. An HTTP server on H.
- **Repro:** `curl --cacert ca.pem --dns-over-tls localhost:P -x socks5://127.0.0.1:S http://a.test:H/`
- **Expected:** The lookup goes through the proxy, as `--odoh-proxy` lookups do by their help, or the help states that it is direct.
- **Actual:** Exit 0. The DNS server logs the query for `a.test`. The proxy log shows only `127.0.0.1 H` and no connection to P.
- **Likely source:** `Extended/Features/EncryptedDns/…/DnsOverTls/DnsOverTlsResolverHook.cs`
- **Acceptance:** The proxy log shows a connection to port P before the one to H.

### EXT-278 [Medium] (new): A gRPC request over 65,535 bytes hangs when the server sends response headers early

- **Severity / confidence:** Medium, Confirmed. 2x on each platform, against a mock.
- **Area / platforms:** grpc. Windows and Linux.
- **Set-up:**
  - An HTTP/2 mock on P that sends its response HEADERS (`:status 200`, `application/grpc`) as soon as the request HEADERS arrive. It then reads DATA, returns WINDOW_UPDATE for the stream and connection, and replies after END_STREAM.
  - `m.proto` has `message M { string a = 1; }` and `service S { rpc U(M) returns (M); }` in package `p`.
  - `j200k.json` is `{"a":"<200,000 characters>"}`.
- **Repro:** `curl -q -sS -m 6 --grpc-proto m.proto -d @j200k.json grpc://127.0.0.1:P/p.S/U`
- **Expected:** the whole message is sent and the reply is written. HTTP/2 streams are bidirectional, so response headers do not end the request.
- **Actual:** the port sends exactly 65,535 bytes, stops, and waits. `curl: (28) Operation timed out ... with 0 bytes received`. Without `-m` nothing ends the wait.
- **Control:** the same message works when the mock sends its headers last. A 1 KB message works with early headers.
- **Likely source:** `GrpcHttp2Call.SendMessageAsync` returns on the first frame that arrives, which drops the unsent rest of the request.
- **Acceptance check:** the repro prints `"a": "ok"` and exits 0, and the mock counts the whole message.

### EXT-279 [Medium] (new): `dns://` over QUIC does not try a name's next address, and a closed port on Linux is not exit 7

- **Severity / confidence:** Medium, Confirmed. 2x on each platform, against a real server.
- **Area / platforms:** dns with `--dns-transport quic`. Windows and Linux.
- **Set-up:** `adguard/dnsproxy:v0.86.0` with DNS over QUIC on 127.0.0.1:P/udp only, nothing on `::1`.
- **Repro:**
  1. `curl -q -sS -m 20 -k --resolve "mydns:P:[::1],127.0.0.1" --dns-transport quic dns://mydns:P/example.com`
  2. `curl -q -sS -m 45 -k --dns-transport quic dns://127.0.0.1:P2/example.com`, where P2 is a closed port
- **Expected:** the first moves on to 127.0.0.1 and exits 0. The second exits 7 at once. The port's own BL-6668 set this rule: "A refused or unreachable address moves on to the next one", and "a closed UDP port exits 7 for dns and webtransport".
- **Actual:**
  - First: Windows exits 7, `Failed to connect to mydns:P`. Linux exits 55 after about 11 s, `ngtcp2_conn_handle_expiry returned error: ERR_HANDSHAKE_TIMEOUT` (28 with a shorter `-m`).
  - Second: Windows exits 7. Linux exits 55 with the same text.
- **Control:** the first command works with udp, tcp and tls, and for coaps and webtransport. QUIC works when 127.0.0.1 is the only address.
- **Likely source:** `DnsQuicTransport.ExchangeAsync` opens one channel and never walks the addresses. `DnsUdpTransport` and `WebTransportQuicDialer` use `DatagramAddressWalk`.
- **Acceptance check:** the first command exits 0 with the answer, and the second exits 7 promptly, on both platforms.
- **Also seen by a second reviewer** with `localhost` resolving to `::1` first: `curl --cacert ca.pem --dns-transport quic dns://localhost:P/a.test` exits 7 on Windows and 55 on Linux.

### EXT-281 [Medium] (new): A plain Kafka consume fails once the topic's oldest records have been deleted

- **Severity / confidence:** Medium, Confirmed on both platforms. The behaviour follows a documented default, so this is a design gap.
- **Area / platforms:** kafka. Windows and Linux.
- **Set-up:** `apache/kafka:4.4.0`. Publish `r1`, `r2`, `r3` to topic `rl`, then run `kafka-delete-records.sh` to offset 2. Normal retention also moves the log start.
- **Repro:** `curl -q -sS -m 10 kafka://127.0.0.1:P/rl`
- **Expected:** the records still in the topic (`r3`), or a documented way to ask for the earliest offset.
- **Actual:** `curl: (8) Kafka broker answered error 1 (OFFSET_OUT_OF_RANGE) for topic rl partition 0`, nothing written. `?offset=2` works, but the user cannot learn that number from the port. ADR-1076 sets the default to 0.
- **Likely source:** `KafkaAddress.OffsetOf` (returns 0, accepts digits only) and `KafkaClientFlow.ConsumeAsync`.
- **Acceptance check:** the repro prints `r3` and exits 0, or a documented `offset=earliest` does.

### EXT-283 [Medium] (new): An smb download is cut short with exit 0 when the remote file shrinks during the transfer

- **Severity / confidence:** Medium (truncated file reported as success; happens with logs rotated by truncation). Confirmed, Windows twice and Linux once.
- **Area:** smb; smbs shares the code.
- **Set-up:** Samba with NT1 on P, share `share`, user `alice:alice`, 20,000,000-byte file `f`.
- **Repro:** run `curl -sS --limit-rate 4M -u alice:alice smb://127.0.0.1:P/share/f -o out`, and after 2 s run `truncate -s 3000000 f` on the server.
- **Expected:** a partial-file failure. The port knows the expected size from the open response, and its s3 handler gives exit 18 when a body ends early.
- **Actual:** exit 0 and no message. `out` was 9,043,968 bytes on Windows and 6,389,760 on Linux, not 20,000,000.
- **Likely source:** `SmbFileTransfer.ReadWindowAsync`: a short read ends the loop and returns `Success` without comparing `received` with `expected`.
- **Acceptance:** the repro exits 18. A file that does not change still exits 0.

### EXT-284 [Medium] (new): `oci://` cannot push a blob the registry already has when the registry redirects blob requests

- **Severity / confidence:** Medium (re-pushing an existing layer fails). Confirmed on a real registry and a mock. Windows only.
- **Set-up:** `registry:2.8.3` over TLS on P with the `s3` storage driver on MinIO. It redirects blob requests to storage by default.
- **Repro:** run twice: `curl -k -T blob oci://127.0.0.1:P/team/app@sha256:<digest of blob>`
- **Expected:** help says a push is "skipped when the registry has it" and a redirect is followed. The second push exits 0.
- **Actual:** first push exit 0. Second: `curl: (22) The requested URL returned error: 307`. An independent `HEAD /v2/team/app/blobs/<digest>` also gets 307 to storage. With the filesystem driver the second push exits 0.
- **Likely source:** `OciPushFlow.PushBlobAsync` treats any HEAD status other than 200 or 404 as an error.
- **Acceptance:** the second push exits 0 and a pull returns the same bytes.

### EXT-285 [Medium] (new): `--retry` does not retry 503, 429 and the other transient statuses on s3, gs, az and oci

- **Severity / confidence:** Medium. Confirmed: Windows (s3, gs, az, oci), Linux (s3).
- **Set-up:** an HTTP proxy in front of the storage server that answers the first request with 503 and passes the rest.
- **Repro:** `AWS_ENDPOINT_URL=http://127.0.0.1:P AWS_REGION=us-east-1 curl --retry 2 --retry-delay 1 s3://b/k`
- **Expected:** a second request. `http://` through the same proxy retries, with and without `--fail`. s3 reports the status in `%{http_code}` (503), and `SlowDown` 503 is S3's normal throttling answer.
- **Actual:** one request, then `curl: (22) S3 returned error 503: SlowDown: slow`. On s3, 408, 429, 500, 502 and 504 behave the same. `--retry-all-errors` does retry, and the re-sent file uploads were complete.
- **Likely source:** `TransferRetrier.IsTransientHttpError` accepts only http and https URLs.
- **Acceptance:** the repro makes two requests and exits 0 with the object, on s3, gs, az, abfs and oci.

### EXT-290 [Medium] (new): `--cache-dir` empties the output file with exit 0 when a 304 carries a different validator from the stored one

- **Severity / confidence:** Medium, Confirmed (mock). **Platforms:** Windows, Linux.
- **Set-up:** the 200 has `Last-Modified: Thu, 02 Jan 2025 00:00:00 GMT` and no ETag. The conditional request gets 304 with `Last-Modified: Mon, 01 Jan 2024 00:00:00 GMT`. A server that tests "not modified since" does this after a file is rolled back to an older copy. By my knowledge, not tested here, Go's standard file server behaves this way.
- **Repro, twice:** `curl -sS -H 'Cache-Control: no-cache' --cache-dir rc http://127.0.0.1:P/f -o o1 -w '%{http_code} %{size_download}\n'`
- **Expected:** the current file. The user sent no condition, so a 304 must not reach them. RFC 9111 4.3.3 and 4.3.4 forbid using this 304 for the stored response, so the request should be sent again without conditions.
- **Actual:** `200 10`, then `304 0`, `o1` is 0 bytes, exit 0. The same happens with stored `ETag: "a"` and a 304 with `ETag: "b"`, and with a stored weak ETag and a 304 with only another `Last-Modified`.
- **Likely source:** `HttpCacheTransferHook.FetchAsync`, when `SelectsStored` is false after a 304 that the cache's own validators caused.
- **Acceptance:** the second run repeats the request without conditions and gives `200 10`.

### EXT-291 [Medium] (new): `--ws-extended-connect` silently drops `-u`, `-H`, `-b`, `-A` and the bearer token, and connects around `-x`

- **Severity / confidence:** Medium, Confirmed. **Platforms:** Windows. The Linux run lacked Node, but the source is shared.
- **Set-up:** Node `http2` server with `enableConnectProtocol: true`, echoing WebSocket frames and logging request headers.
- **Repro:**
  - `curl -sS --ws-extended-connect h2 -u u:p -H 'X-A: b' -b c=d -A ag -d x ws://127.0.0.1:P/ok`
  - `curl -sS --ws-extended-connect h2 -x http://127.0.0.1:1 -d x ws://127.0.0.1:P/ok`
- **Expected:** the headers are sent, or an error names the option. For the proxy: used, or refused, as the plugin protocol does (exit 97). ADR-1111 lists proxies as left out and says the option "fails rather than downgrading". The help says nothing.
- **Actual:**
  - The server sees only `:method`, `:protocol`, `:scheme`, `:path`, `:authority` and `sec-websocket-version`.
  - With the dead proxy the transfer succeeds directly, exit 0. `ALL_PROXY` is ignored too. A user relying on a proxy exposes their address without warning.
  - `--oauth2-bearer` and `-T` are also ignored without a message.
- **Likely source:** `ExtendedConnectTransferHook.OpenOverHttp2Async` and `OpenOverHttp3Async` pass an empty header list `[]`. `TargetOf` sets no proxy.
- **Acceptance:** the server log shows `authorization`, `x-a`, `cookie` and `user-agent`. The proxy command exits non-zero without contacting the server.

### EXT-292 [Medium] (new): `--ws-extended-connect` reports success for a message cut off by the end of the stream

- **Severity / confidence:** Medium, Confirmed once on Windows, plus source.
- **Repro:** the same kind of server sends a frame header announcing 50 bytes, 1 byte of payload, then ends the stream. `curl -sS --ws-extended-connect h2 -d hello ws://127.0.0.1:P/cut`
- **Expected:** a non-zero exit. EXT-176 established this for `--ws-repl`.
- **Actual:** the partial payload is written, exit 0.
- **Likely source:** `ExtendedConnectSession.RunAsync` returns success whenever `ReceiveAsync` gives null, without checking for an unfinished frame.
- **Acceptance:** exit 56 (or 16), and still 0 when the stream ends between messages.

### EXT-293 [Medium] (new): Plugin and mcp transfers accept `-C` and `-r` and ignore them, corrupting the resumed file

- **Severity / confidence:** Medium, Confirmed. **Platforms:** plugin on Windows and Linux; mcp on Windows.
- **Set-up:** a helper `curl-proto-demo` that answers `get` with `ok` and `BODY`; the MCP "everything" server.
- **Repro:** `printf BO > part; curl -sS -C - -o part demo://h/p; cat part`, and the same with `mcp://127.0.0.1:P/mcp`.
- **Expected:** exit 4 before the helper or server is used, as oci, az and gs do ("only whole blobs and files transfer, so -r and -C ... fail with exit 4").
- **Actual:** `part` holds `BOBODY`, exit 0. For mcp, `BOecho<tab>Echoes back…`. `-r 0-1 demo://h/p` prints the whole `BODY`, exit 0.
- **Likely source:** `HelperProtocolHandler.OptionRefusal`, `McpProtocolHandler`.
- **Acceptance:** both commands exit 4 and `part` still holds `BO`.

### EXT-294 [Medium] (new): `--checksum` stops `--retry` from retrying a 503

- **Severity / confidence:** Medium, Confirmed twice with a control. **Platforms:** Windows.
- **Set-up:** the server answers 503 `busy` first, then 200 with the right file.
- **Repro:** `curl -sS --retry 2 --retry-delay 1 --checksum sha1:<correct> http://127.0.0.1:P/f -o fo -w '%{http_code} r=%{num_retries}\n'`
- **Expected:** `200 r=1`, exit 0, as without `--checksum` (control).
- **Actual:** `curl: (61) checksum mismatch…`, `503 r=0`, exit 61. The error page is hashed as the download, and exit 61 is not retried. Adding `-f` or `--retry-all-errors` makes it work.
- **Likely source:** `ChecksumTransferHook`.
- **Acceptance:** the command gives `200 r=1` and exit 0.

### EXT-295 [Medium] (new): `--openapi` sends the request to another resource when a path parameter is `..` or empty

- **Severity / confidence:** Medium (a DELETE can reach the wrong resource), Confirmed. **Platforms:** Windows (GET), Linux (DELETE).
- **Set-up:** a description with server `http://127.0.0.1:P/echo/v1` and `DELETE /pets/{id}`, operationId `deletePet`, `id` a required path parameter.
- **Repro:** `curl -sS --openapi s.json --operation deletePet id=..`, and the same with `id=` (as from an unset shell variable).
- **Expected:** exit 2. ADR-1083: "A missing required parameter (every path one) fails with exit 2", and values are percent-encoded so they stay one segment.
- **Actual:** `DELETE /echo/v1/` and `DELETE /echo/v1/pets/`, exit 0. `a/b` is encoded correctly; only dot segments and empty values escape.
- **Likely source:** the OpenApi path parameter serializer. curl then removes the dot segment.
- **Acceptance:** `id=..`, `id=.` and `id=` exit 2 and nothing is sent.

### EXT-296 [Medium] (new): `--csharp` and `--powershell` turn a `-T` upload into a program that empties the remote file, with no warning

- **Severity / confidence:** Medium (data loss when the generated program is run), Confirmed on Windows with both languages.
- **Set-up:** dufs v0.47.0 (WebDAV) on P.
- **Repro:** `curl -sS -T f3k http://127.0.0.1:P/dir/keep.bin --csharp u.cs --powershell u.ps1`, then `dotnet run u.cs` or `pwsh -File u.ps1`.
- **Expected:** the code reads the file, or fails, or at least says the body is missing. ADR-1138 records that the body is left out, but the help promises "the HTTP requests of a command line", and neither curl nor the generated file mentions it.
- **Actual:** the program sends a PUT with no body. The remote file goes from 3000 to 0 bytes and the program exits 0. `-b k=v` cookies are also left out without a comment.
- **Likely source:** `GeneratedRequest.cs`, `CSharpProgram.cs`, `PowerShellScript.cs`.
- **Acceptance:** after running either program the file still has 3000 bytes.

### EXT-297 [Medium] (new): `--http-file` resolves a `< ./file` body against the current folder, not the `.http` file's folder

- **Severity / confidence:** Medium, Confirmed on Windows.
- **Repro:** `hf/p.http` holds `PUT http://127.0.0.1:P/echo`, a blank line and `< ./b.txt`. From a folder with another `b.txt` holding `WRONG`: `curl -sS --http-file ../hf/p.http`
- **Expected:** `hf/b.txt`. The REST Client README, which ADR-1073 follows, says the path is "relative to workspace root or current http file". The port already finds `http-client.env.json` beside the `.http` file.
- **Actual:** `WRONG` is sent, exit 0. With no such file in the current folder, exit 26.
- **Likely source:** `HttpFileRequest.cs` line 57, `["--data-binary", "@" + BodyFile]`.
- **Acceptance:** the content of `hf/b.txt` is sent from any current folder.

### EXT-252 [Low] (NOT FIXED): S3 uploads above 78.1 GiB cannot succeed and are not refused up front

- **Severity / confidence:** Low. The fixed part size is Confirmed on Linux; the failure at part 10,001 was not re-run.
- **Repro:** `truncate -s 83886080001 big; curl -v -T big s3://b/k`
- **Expected:** a part size that fits the known length, as Azure uploads use (ADR-1213), or a refusal before sending.
- **Actual:** parts of 8,388,608 bytes, which need 10,001 parts against S3's limit of 10,000.
- **Likely source:** `S3Operations.UploadAsync`, fixed `partSize`.
- **Acceptance:** the first part is large enough for at most 10,000 parts, or curl exits before the first part.

### EXT-253 [Low] (NOT FIXED): `--max-filesize` is ignored by s3, gs, az, abfs and oci

- **Severity / confidence:** Low, Confirmed.
- **Repro:** `curl --max-filesize 2 s3://b/k -o o` on an 8-byte object. The same on gs, az, abfss and oci.
- **Expected:** exit 63, as smb gives, or a refusal with exit 4.
- **Actual:** exit 0, whole object written.
- **Likely source:** the storage handlers never read `MaxFileSize`.
- **Acceptance:** exit 63 on all of them.

### EXT-257 [Low] (NOT FIXED): `--http-file` sends `<@ file` as text

- **Severity / confidence:** Low, Confirmed. **Platforms:** Windows, Linux.
- **Repro:** a `.http` file with `POST http://127.0.0.1:P/echo`, `Content-Type: text/plain`, a blank line and `<@ body.txt`; `curl -sS --http-file r.http`
- **Expected:** the file's content with variables filled in, or an error.
- **Actual:** the server receives `<@ body.txt`, exit 0. A `< ./file` line inside a multipart body is also sent as text. `QUERY url` and `get url` give `(6) Could not resolve host: QUERY`.
- **Source:** the HttpFile parser.
- **Acceptance:** the file's content arrives, or a non-zero exit.

### EXT-258 [Low] (NOT FIXED): `oci://` fails when a registry redirects to itself

- **Severity / confidence:** Low, Confirmed (TLS mock, Windows).
- **Repro:** a blob GET is answered 307 to `/store/x` on the same registry, which also needs the token; `curl -k -u u:p oci://127.0.0.1:P/one@sha256:<digest>`.
- **Expected:** the token is kept on the same origin, or the second 401 is answered.
- **Actual:** the redirected request has no `Authorization`; exit 67.
- **Likely source:** `OciPullFlow.FollowRedirectsAsync` always passes a null authorization.
- **Acceptance:** exit 0 with the blob, and still no token sent to another host.

### EXT-259 [Low] (NOT FIXED): The help does not warn that `--ohttp-relay` without `--ohttp-keys` contacts the target directly

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Low, Confirmed (Win)
- **Area:** Oblivious HTTP help
- **Set-up:** An HTTP server on P that logs requests. Any relay URL R.
- **Repro:** `curl --ohttp-relay R http://127.0.0.1:P/secretpath`, then `curl --extended-help all`
- **Expected:** The help says the key configuration is fetched directly from the target, which shows it the client's address, and that `--ohttp-keys` avoids this.
- **Actual:** P receives `GET /.well-known/ohttp-gateway` directly from the client. The `ohttp-relay` entries in `--extended-help` and `--ai-help` do not mention it.
- **Likely source:** The `ohttp-relay` entry in `ExtensionDescriptionCatalogue`.
- **Acceptance:** Both help outputs contain the warning.

### EXT-260 [Low] (NOT FIXED): `--resumable-upload` reporting and fallback errors

- **Severity / confidence:** Low, Confirmed. **Platforms:** Windows, Linux (307 on Windows only).
- **Repro:** a. creation answered 413 or 307. b. the server closes the OPTIONS connection without answering. Both: `curl -sS --resumable-upload -T f20k URL -w '%{http_code} %{size_upload}\n'`
- **Expected:** a. size 0. b. a plain upload; ADR-1658: "An OPTIONS that fails ... counts as no support".
- **Actual:** a. `413 20000` and `307 20000`. b. `curl: (52) Empty reply from server`.
- **Source:** `ResumableUploadOutcome`, `ResumableUploadTransferHook`.
- **Acceptance:** a prints 0; b stores the file.

### EXT-261 [Low] (NOT FIXED): Amqp1 accepts and discards a message whose body it cannot print

- **Severity / confidence:** Low, Confirmed.
- **Area / platforms:** amqp1. Windows and Linux.
- **Set-up:** a mock sends one unsettled message whose amqp-value body is a map (`{"k1":"val1"}`) or a list.
- **Repro:** `curl -q -sS amqp1://127.0.0.1:P/q -w '%{exitcode} %{size_download}'`
- **Expected:** the value is written, or an error is given and the message is not accepted.
- **Actual:** `0 0`, no output, and an `accepted` disposition.
- **Likely source:** `Amqp1ClientFlow`.
- **Acceptance check:** both bodies are written, or the command exits non-zero and the mock sees no `accepted`.

### EXT-262 [Low] (NOT FIXED): Plugin drops a `-u` or netrc password when the URL names a user

- **Severity / confidence:** Low, Confirmed. **Platforms:** Windows, Linux.
- **Repro:** `curl -sS -u nu:SECRET demo://nu@h/p` and `curl -sS --netrc-file nrc demo://nu@h/p`, with `machine h login nu password SECRET` in `nrc`.
- **Expected:** exit 4 before the helper runs, as happens for `demo://h/p`.
- **Actual:** exit 0. The helper gets `get demo://nu@h/p` and no password.
- **Source:** `HelperProtocolHandler.OptionRefusal`.
- **Acceptance:** both exit 4 and the helper does not start.
- **Note:** use a scheme of two or more letters on Windows. `x://h/p` now exits 3 there, as reference curl 8.24.0 does.

### EXT-263 [Low] (NOT FIXED): Misleading Kafka and plugin-helper errors

- **Severity / confidence:** Low, Confirmed.
- **Area / platforms:** kafka, plugin protocol. Windows and Linux.
- **Refused token:** SASL_PLAINTEXT listener with OAUTHBEARER.
  - Repro: `curl -q -sS --oauth2-bearer garbage kafka://127.0.0.1:P/t -d x`
  - Actual: exit 8, `error 34 (UNNAMED)`. Expected: 67. Source: `KafkaClientFlow.AuthenticateBearerAsync`.
- **Negative metadata port:** a mock broker answers Metadata with a negative port.
  - Repro: `curl -q -sS kafka://127.0.0.1:P/t`
  - Actual: exit 2 with .NET exception text. Expected: 8.
- **Early helper reply:** a helper `curl-proto-xq` on PATH prints `put`, `get`, an empty line and `error denied` without reading its input.
  - Repro: `curl -q -sS -T 3MB.bin xq://h/p`
  - Actual: exit 56, `Failure talking to curl-proto-xq` followed by `The pipe has been ended.` (Windows) or `Broken pipe` (Linux). On Linux a 10-byte upload fails the same way.
  - Expected: `curl-proto-xq: denied`. Source: `HelperExchange.RunAsync` / `WriteUploadAsync`.
- **Acceptance check:** exits 67 and 8 for the Kafka cases, and `denied` in the helper case on both platforms.

### EXT-265 [Low] (NOT FIXED): `%{proxy_used}` is 0 for extended protocols through a proxy

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Low, Confirmed (Win)
- **Area:** `-w`
- **Set-up:** A Redis server on R and an HTTP CONNECT proxy on X.
- **Repro:** `curl -x http://127.0.0.1:X redis://127.0.0.1:R/0/PING -w '%{proxy_used}'`
- **Expected:** `PONG` and `1`, as `http://` through a proxy prints.
- **Actual:** `PONG` and `0`, although the proxy carried the connection. The same for `nats://` and for `socks5h://`.
- **Likely source:** The connection facts that extended protocol handlers report to the write-out.
- **Acceptance:** The repro prints `1`, and prints `0` without `-x`.

### EXT-274 [Low] (new): User name and password in a `--masque` template go into the request line

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Low, Confirmed (Win, twice)
- **Area:** `--masque`
- **Set-up:** A logging CONNECT-UDP proxy (HTTP/1.1 Upgrade over TLS) on localhost:M. An HTTP/3 server on localhost:P.
- **Repro:** `curl --cacert ca.pem --http3-only --masque "https://user:pw@localhost:M/m?h={target_host}&p={target_port}" https://localhost:P/x`
- **Expected:** `Authorization: Basic …` with no userinfo in the target, or a refusal. RFC 9110 section 4.2.4: a sender must not generate the userinfo subcomponent in a target URI.
- **Actual:** The proxy receives `GET https://user:pw@localhost:M/m?h=localhost&p=P HTTP/1.1` with no `Authorization` header. The password lands in access logs, and I found no way to log in to the proxy.
- **Likely source:** The upgrade request writer in `Extended/Features/Masque`.
- **Acceptance:** The request line has no `user:pw@`, and an `Authorization: Basic` header is present.

### EXT-275 [Low] (new): The `--masque` help does not say that only HTTP/1.1 Upgrade proxies work

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Low, Confirmed (Win)
- **Area:** help text
- **Set-up:** None for the help. To see the effect, use Envoy as a CONNECT-UDP proxy with its HTTP/1.1 codec.
- **Repro:** `curl --extended-help all`
- **Expected:** The limit recorded in ADR-1153 appears in the help.
- **Actual:** The help says only "through an HTTP proxy". Envoy answered the upgrade with 200, and curl rightly exits 7. From its documentation, masque-go serves HTTP/3 only, so it cannot be used either.
- **Likely source:** The `masque` entry in `ExtensionDescriptionCatalogue`.
- **Acceptance:** The help entry names HTTP/1.1 Upgrade (status 101) as the only supported proxy form.

### EXT-276 [Low] (new): `--dpop` sends a rejected POST twice when the error is not a nonce error

- **Notation:** `curl` is the .NET build. Win = Windows build (Schannel); Lin = Linux build (OpenSSL).
- **Severity / confidence:** Low, Confirmed (Win, repeated)
- **Area:** `--dpop`
- **Set-up:** An HTTP server on P that answers every POST with `400`, body `bad request`, and a new `DPoP-Nonce` header each time.
- **Repro:** `curl --dpop key.pem -d order=1 http://127.0.0.1:P/bad`
- **Expected:** One request. RFC 9449 sections 8 and 9 tie the retry to the `use_dpop_nonce` error; a `DPoP-Nonce` header alone only supplies the nonce for the next request.
- **Actual:** The server receives the POST twice. Without `--dpop` it receives it once.
- **Likely source:** The nonce retry condition in `Extended/Features/Dpop/…/DpopTransferHook.cs`.
- **Acceptance:** The repro sends one POST. A 401 with `WWW-Authenticate: DPoP error="use_dpop_nonce"` still causes one retry.

### EXT-280 [Low] (new): A failed output file on a nats subscribe is reported as a network error

- **Severity / confidence:** Low, Confirmed (2x).
- **Area / platforms:** nats, Linux.
- **Set-up:** any NATS server on P.
- **Repro:** `(sleep 1; curl -q -sS nats://127.0.0.1:P/ff -d a) & curl -q -sS -m 5 "nats://127.0.0.1:P/ff?count=1" -o /dev/full`
- **Expected:** exit 23, a write error. The same output with `?request` gives 23, `Failed writing body`.
- **Actual:** exit 56, `curl: (56) Recv failure: Connection was reset`. The connection was not reset, and a script that retries on 56 would retry a full disk.
- **Likely source:** `NatsSession.DeliverAsync` lets the output's `IOException` escape to the `catch (IOException)` in `NatsProtocolHandler.ExecuteAsync`.
- **Acceptance check:** the repro exits 23 with a write-error text.

### EXT-286 [Low] (new): `-R` and `--compressed` are silently ignored by storage downloads

- **Severity / confidence:** Low. Confirmed.
- **Platforms:** `-R`: Windows (s3, gs, abfss) and Linux (s3). `--compressed`: s3, Windows. az and oci were not checked for either.
- **Repro:** `curl -R s3://b/k -o f`, where the server sends `Last-Modified: Wed, 01 Jan 2020 00:00:00 GMT`; and `curl --compressed s3://b/k` for an object with `Content-Encoding: gzip`.
- **Expected:** honoured or refused. ADR-1557: "An option a scheme cannot honour is refused, never silently ignored."
- **Actual:** exit 0. `f` has the current time (over `http://` the same option gives 2020-01-01). The gzip bytes are written undecoded.
- **Likely source:** the storage handlers return no remote time and never read the compression option.
- **Acceptance:** `f` has the `Last-Modified` time and the body is decoded, or each option exits 4.

### EXT-287 [Low] (new): An upload whose connection the server closes early exits 2 on s3, gs and az

- **Severity / confidence:** Low. Confirmed: Windows (s3, gs, az), Linux (s3).
- **Set-up:** a server that answers 403 after the request head and closes without reading the body. MinIO did this itself for an 8,388,607-byte `?tagging` upload.
- **Repro:** `AWS_ENDPOINT_URL=http://127.0.0.1:P AWS_REGION=us-east-1 curl -T 7MBfile s3://b/k`
- **Expected:** the server's error with exit 22, or a send/receive failure (55 or 56). `http://` and `oci://` give 56 here.
- **Actual:** `curl: (2) Unable to write data to the transport connection: …`. Exit 2 means failed initialisation, and the server's reason is lost.
- **Likely source:** `S3HttpClientConnection`, `GcsHttpClientConnection` and `AzureStorageHttpClientConnection` appear not to catch the write `IOException`.
- **Acceptance:** exit 22 with the server's message, or 55/56.

### EXT-288 [Low] (new): An smb upload never ends when the local file shrinks during the transfer

- **Severity / confidence:** Low. Confirmed, Windows and Linux.
- **Set-up:** Samba with NT1 on P, 20,000,000-byte local file `f`.
- **Repro:** `curl --limit-rate 4M -T f -u alice:alice smb://127.0.0.1:P/share/f`; after 2 s, truncate `f` to 6,000,000 bytes.
- **Expected:** a prompt read or partial-file error.
- **Actual:** it hangs. Windows ended only at `-m 50` with exit 28; Linux was still running when killed after 20 s.
- **Likely source:** `SmbFileTransfer.WriteFileAsync` announces `dataLength` bytes when fewer were read, so the server waits for the rest.
- **Acceptance:** exits non-zero within 2 s of reaching the end of the file.

### EXT-298 [Low] (new): Mcp never answers a server's `ping`

- **Severity / confidence:** Low, Confirmed for mcp+stdio on Windows and Linux.
- **Repro:** a stdio server that sends `{"jsonrpc":"2.0","id":"s1","method":"ping"}` after `tools/list` and waits for the reply. `curl -sS -m 4 'mcp+stdio://localhost/python3?-I&server.py'`
- **Expected:** MCP 2025-06-18, Ping: the receiver must respond promptly with an empty response.
- **Actual:** no reply, exit 28. ADR-1031 records skipping server requests but not the ping rule.
- **Likely source:** `McpStdioSession.SendRequestAsync`. `McpStreamableHttpTransport` also skips server requests.
- **Acceptance:** the server receives `{"jsonrpc":"2.0","id":"s1","result":{}}` and the tools are listed.

### EXT-299 [Low] (new): Mcp prints nothing, with exit 0, for a tool result that has only `structuredContent`

- **Severity / confidence:** Low, Confirmed once on Windows, plus source.
- **Repro:** a tool answering `{"content":[],"structuredContent":{"v":1},"isError":false}`; call it with `-d '{"name":"t"}'`.
- **Expected:** the JSON, or a message. The server should also send text (MCP, Structured Content), but losing the result silently is wrong.
- **Actual:** empty output, exit 0.
- **Likely source:** `McpCallToolResult` has no such member.
- **Acceptance:** `{"v":1}` is printed.

### EXT-300 [Low] (new): `--connect-rpc stream` hides an HTTP error answer

- **Severity / confidence:** Low, Confirmed once on Windows.
- **Repro:** the server answers 404 with `Content-Type: application/json` and `{"code":"not_found"}`. `curl -sS --connect-rpc stream -d '{}' http://127.0.0.1:P/x`
- **Expected:** the error is shown, as `--connect-rpc unary` and `--grpc-web` do for replies that are not theirs.
- **Actual:** `curl: (8) Connect: the response ends inside an enveloped message`, no body, no status.
- **Likely source:** the ConnectRpc streaming response reader does not check status or content type.
- **Acceptance:** output or message names 404 or `not_found`.

### EXT-301 [Low] (new): Server text reaches the terminal with raw control characters

- **Severity / confidence:** Low, Confirmed on Windows (hex dump for the first two).
- **Repro:** an error message holding `\u001b[31m` from a `--connect-rpc stream` end-of-stream error, a `--graphql` error, or an `mcp+stdio` JSON-RPC error.
- **Expected:** escaped or removed, as EXT-114 asked for NATS and AMQP.
- **Actual:** the ESC byte is written to stderr. In mcp tool lists, a tool name containing a newline makes an extra line that looks like another tool, and ESC in a description is written to stdout.
- **Acceptance:** no bytes below 0x20 from the server appear inside these messages or list fields.

## Appendix — how this run differed

- The test servers used for new reasons are listed in `TestServers.md`, "New uses in the 2026-12-23T0615 review".
- Severity decisions by the orchestrator: EXT-240 raised to High (half the file lost with exit 0). EXT-254 raised to Medium, not to the High its reviewer proposed, because it refuses a good server and never accepts a bad one. STD-610 set to Medium because the header it needs is unusual on a download.
- Two reviewers found the same fault in two cases; each is reported once (STD-607 and EXT-279).
- STD-569: the row about `content-length` in trailers is withdrawn. curl 8.24.0 also exits 0.
