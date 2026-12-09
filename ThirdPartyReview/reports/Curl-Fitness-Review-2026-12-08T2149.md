# Curl Fitness Review — 2026-12-08T2149

An outside fitness review of the .NET curl port against the original C curl, run as a deep, adversarial pass.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a
self-contained remediation task**: it has the repro, expected and actual behavior, likely location, and an acceptance check.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-08 21:49 (local); testing ran 2026-12-08 afternoon to evening |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `d0dfcd3bfe84ae13c5b955558cf45385b95638ba` (merge of PR #477, 2026-12-07 23:40 -0700), 186 commits after `7eb34c1` (report 2026-12-07T0124). `master` had moved on to `160742f` by the time of the clone; the clone was pinned to `d0dfcd3` so the source matches the binaries. |
| Binaries tested | Official `preview` release `curl-win-x64.zip` and `curl-linux-x64.tar.gz` (SHA256SUMS verified; release `targetCommitish` = `d0dfcd3`). Windows `-V`: `curl 8.23.0 (Windows) libcurl/8.23.0 Schannel zlib/1.3.2 WinIDN WinLDAP`. Linux `-V`: `curl 8.23.0 (x86_64-pc-linux-gnu) libcurl/8.23.0 OpenSSL`. |
| Target version | curl 8.23.0 (ADR-1528, `Gap/Baselines/target.json`), unchanged. |
| Primary reference (Part A) | Windows' own `C:\Windows\System32\curl.exe` 8.23.0 (Schannel, WinLDAP, WinIDN). It has no brotli, zstd, scp/sftp, PSL, NTLM, HTTP/2 or HTTP/3, and RTSP is off at runtime. |
| Secondary references | Git for Windows `curl.exe` 8.22.0 (Schannel, Debug build) only where the primary lacks the feature (SFTP/SCP, NTLM). WSL Ubuntu curl 8.18.0 (OpenSSL 3.5.5, nghttp2, OpenLDAP, libssh2, MIT krb5 1.22) for the Linux build. Every 8.18-vs-8.23 difference was checked against curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`, which is also the HTTP/2, HTTP/3, RTSP and GSS-API reference. `curlreview/debian-curl:1` (8.24.0-rc2) and `curlreview/curl-fedora:1` (8.21) were extra RTSP references. |
| Platforms | Windows 11 x64 (all areas). Linux x64 under WSL Ubuntu: TLS, LDAP, Kerberos/Negotiate with a real MIT KDC, DoH, HTTP/1.1 and proxies, HTTP/2, HTTP/3 (with packet loss), WebSocket, FTP/SFTP/SCP/TFTP, gopher, RTSP, mail. **Part B was tested on Windows only this run** (see the limits of the verdict). |
| Test servers | Pinned real servers from the review workspace's `TestServers.md` (OpenLDAP, MIT KDC + apache-gssapi, nginx, go-httpbin, squid, gost, go-socks5-proxy, vsftpd, asyncssh, mosquitto, dictd, Gophernicus, telnetd, Dovecot 2.4.5, Cyrus 3.10.2, Exim 4.98.2, s3proxy, Azurite, a TLS `registry:2.8.3`, RabbitMQ 4.4 (AMQP 0-9-1, AMQP 1.0 via Artemis, STOMP), Kafka 4.4, NATS, Redis, libcoap, Samba), plus Python mocks: OCSP/CRL PKIs and malformed-record TLS servers (`openssl s_server` 3.5.9), aioquic 1.9.3 HTTP/3 servers, a UDP loss/reorder proxy, raw HTTP/2 and WebSocket servers, raw mail/FTP/RTSP/TFTP/gopher servers, hostile CONNECT proxies, CONNECT-UDP and SOCKS5 UDP proxies, cloud-storage, OCI and OTLP mocks. |
| Scope | Functional behavior only. Speed, memory and binary size are never reported. |

### Counts

| Part | Critical | High | Medium | Low | Total |
| --- | --- | --- | --- | --- | --- |
| A — Original C curl protocols (`STD-`) | 0 | 0 | 7 | 26 | 33 |
| B — .NET extended protocols and extension options (`EXT-`) | 0 | 0 | 6 | 6 | 12 |

Part A counts include six earlier findings that are only partly fixed or not fixed (STD-339, STD-343, STD-359, STD-360, STD-361, STD-362), now all Low.

About 2,900 differential and spec cases were run by 8 parallel reviewers (Windows TLS ~450, Linux TLS/LDAP/Kerberos/DoH ~230, HTTP/1.1/CLI/proxies ~420, HTTP/2/HTTP/3/WebSocket ~260, file transfer and simple protocols ~450, mail ~330, cloud storage and extension options ~260, messaging and UDP extended protocols ~260). Every finding of report 2026-12-07T0124 was re-checked. All findings are **Confirmed** (reproduced at least twice) unless a finding says Probable.
The orchestrator independently re-reproduced the Part B credential finding EXT-177 (the client secret reached a plain-HTTP logger as `Authorization: Basic Y2lkOkNTRUNSRVQx`).

### Release readiness verdict

This verdict judges the .NET release on **Part B (extended protocols and extension options) only**. Part A is a comparison with C curl: it is reported in full below but is not part of the verdict.

**Not ready for release: three Medium security blockers in Part B. Fix them and the port is fit for a public preview.** Part B has no Critical or High finding. Every Part B finding of report 2026-12-07T0124 is fixed (16 of 16), including its four Part B blockers.

**Blockers — fix before any release (security):**

| ID | Severity | Problem |
| --- | --- | --- |
| EXT-177 | Medium | `--oauth2-client-credentials` and `--oauth2-device` send the client secret over plain `http://` token and device endpoints, in cleartext |
| EXT-178 | Medium | `--cache-dir` serves a response fetched with `-k` (no certificate check) to a later request that verifies TLS: one `-k` run poisons the cache for verified runs |
| EXT-179 | Medium | `--cache-dir` reuses a response fetched with one API-key header (`X-Api-Key`, `Ocp-Apim-Subscription-Key`, …) for a request with another key or a wrong key |

**Before claiming ready for release — data loss or silent wrong operation:**

| ID | Problem |
| --- | --- |
| EXT-180 | s3, gs, az and abfss downloads ignore the service's declared MD5/CRC/SHA and save tampered content with exit 0 |
| EXT-181 | amqp:// publish that the broker refuses (queue full, `reject-publish`) exits 0 and the message is lost |
| EXT-182 | stomp:// SEND that the broker refuses exits 0 and the message is lost |

**Earlier reports, status now:**
- Report 2026-12-07T0124 (`reports/Done/`). Its Part B blockers EXT-163, EXT-164, EXT-165 and EXT-169 are **all FIXED**, and so are its Part B "before release" items EXT-161, EXT-162 and EXT-170. Its Part A blockers STD-325, STD-326, STD-327, STD-328 and STD-330 are FIXED (STD-326 and STD-332 each leave a narrower gap, filed as STD-363 and STD-364); STD-362 is partly fixed.
- Reports 2026-12-05T1410 and earlier: their blockers stayed fixed in the 2026-12-07 run, and the areas touching them (redirect credentials, OCSP, cache keys, CONNECT-UDP) were re-exercised here without regressions.

**Strengths:**
- **Part B, fixes held up:** all 16 Part B findings of the last report are fixed. `--cache-dir` now keys on the TLS client certificate; oci honours `--proto-redir` and `--max-redirs`; `--otel-endpoint` redacts `X-Amz-Signature`, `X-Amz-Credential`, `sig`, `X-Goog-Signature`, `Signature`, `AWSAccessKeyId` and `X-Amz-Security-Token` (also after `-L`); the plugin protocol refuses `-x`, `ALL_PROXY`, `--preproxy`, SOCKS and `-u` with clear messages (ADR-1552); storage listings stop on a repeated continuation token.
- **Part B, security:** TLS verification works on every TLS-capable extended protocol (rediss, amqps, amqp1s, kafkas, mqtt5s, stomps, xmpps, signalrs, socketios, smbs, grpcs, mcps, natss, coaps over DTLS, s3, gs, az, abfss, oci, its token realm and blob redirects, the OAuth2 token endpoint, the OTLP export). No storage secret reached `--log-file`, OTLP headers or a redirect target. nats, stomp, redis, xmpp, mqtt5, mcp+stdio and plugin resist injection. CONNECT-UDP and SOCKS5 UDP ASSOCIATE drop spoofed and malformed datagrams and capsules and never fall back to a direct connection.
- **Part B, data:** 0.5–1 MB binary payloads come back byte for byte on redis, nats, amqp, amqp1, stomp, mqtt5, mqtt5+ws, kafka and smb; s3 multipart (20 MB, exactly 16 MiB, empty, stdin), az blocks, abfss append/flush and gs uploads are byte-exact on mocks and on s3proxy/Azurite; oci refuses tampered blobs and manifests with no file written.
- **Part A:** all five High findings of the last report are fixed, including HTTP/3 under packet loss (34/34 downloads of 20–200 MB at 0.5–10% loss, with reordering, hash-correct on Windows and Linux) and the hand-built `--cacert` OCSP and MD5 checks. 34 of the last report's 40 Part A findings are fixed.

**Limits of this verdict:**
- **Part B was tested on Windows x64 only.** The reviewers' WSL instances could not reach the Windows-loopback mocks, so no Part B case ran on the Linux build in this run. The bar below needs Windows and at least one Linux build, so a Linux Part B pass is still owed before "ready for release" can be claimed.
- **Not tested in Part B:** gs and abfss against real servers (mocks only); a real registry behind docker_auth; graphql, jsonrpc, connect-rpc, openapi, ohttp, Privacy Pass and wireguard data paths; grpc against gripmock, socket.io and xmpp against real servers, live webtransport-go sessions (TLS and redirect behaviour of grpc, socketio and signalr were covered with mocks); a signalrs negotiate redirect that downgrades to `http://`; real MASQUE proxies (CONNECT-UDP was tested against mocks).
- **Not tested in Part A:** Windows `--negotiate` with a real KDC (non-domain PC); KCM ccaches; NTLM against a real HTTP server; MQTTS; proftpd/sftpgo; HTTP/3 GOAWAY and STOP_SENDING during uploads; successful Schannel PFX client authentication (the reference itself fails it; ADR-0794/ADR-1240).
- **Observed, not reported:**
  - The plugin protocol silently ignores `--oauth2-bearer` while it refuses `-u` (exit 4), and the `-u` refusal message suggests putting credentials in the URL, which then goes on the helper's command line (ADR-1552 says credentials never should).
  - `-T` over HTTP/2 under a slowly re-credited window is split into 1-byte DATA frames (data correct; performance only).
  - `--tls13-ciphers TLS_AES_128_CCM_8_SHA256` exits 59 on the port and 55 on curl 8.23.0: backend-dependent.
  - A PING flood is always refused by the port (exit 56); curl 8.23.0 refuses it only sometimes (timing-dependent).
  - WSL curl 8.18 hangs past `-m` on an encrypted-key passphrase prompt; the port obeys `-m` (exit 28).

**Bar for "ready for release":** 0 Critical, 0 High and no data-loss findings in Part B, on Windows and at least one Linux build. Today: 0 Critical, 0 High, three data-loss/silent-wrong findings (EXT-180, EXT-181, EXT-182), Windows only.

### Previous findings, status

**Report 2026-12-07T0124 (56 findings):**
- **FIXED (50):** STD-253, STD-301, STD-325, STD-326, STD-327, STD-328, STD-329, STD-330, STD-331, STD-332, STD-333, STD-334, STD-335, STD-336, STD-337, STD-338, STD-340, STD-341, STD-342, STD-344, STD-345, STD-346, STD-347, STD-348, STD-349, STD-350, STD-351, STD-352, STD-353, STD-354, STD-355, STD-356, STD-357, STD-358, and all 16 Part B findings EXT-161 to EXT-176.
- **Narrower gaps left by a fix, filed as new findings:** STD-326 → STD-363 (an MD5 certificate named like its issuer); STD-332 → STD-364 (KEYRING ccaches); STD-333 → STD-382 (body already read at the 401); STD-348 → STD-380 (`%{url_effective}` and `-v`); STD-319 (fixed in an earlier run) → STD-387 (`%{method}` on failures).
- **PARTLY FIXED (5):** STD-339, STD-343, STD-359, STD-361, STD-362. Updated below.
- **NOT FIXED (1):** STD-360. Updated below.
- **Correction to the last report:** STD-359's expected text for `SETTINGS_INITIAL_WINDOW_SIZE = 2^31` was wrong. curl 8.23.0 reports `error 3: FLOW_CONTROL_ERROR` (RFC 9113 §6.5.2), not PROTOCOL_ERROR; the port appears to have followed the wrong text. See STD-359 below.

### Protocol classification (read from `Documentation/Protocols.md` at this commit)

- **Original (Part A):** dict, file, ftp/ftps, gopher/gophers, http/https (plus ipfs/ipns gateway rewrite), imap/imaps, ldap/ldaps, mqtt/mqtts, pop3/pop3s, rtsp, smtp/smtps, scp/sftp, telnet, tftp, ws/wss. Unchanged.
- **Extended (Part B):** amqp/amqps, amqp1/amqp1s, az/abfs/abfss, coap/coaps, dns, gs, grpc/grpcs, kafka/kafkas, mcp/mcps/mcp+stdio, mqtt5/mqtt5s/mqtt5+ws, nats/natss, oci, plugin (`curl-proto-<scheme>` helpers on PATH), redis/rediss, s3, signalr/signalrs, smb/smbs, socketio/socketios, stomp/stomps, webtransport, xmpp/xmpps. Unchanged.
- **Extension options (Part B):** the options listed by `curl --extended-help` (`Curl.Extension.*` libraries), plus the port-only `--ai-help`, `--extended-help`, `--log-level` and `--log-file`.

---

## Part A — Original C curl protocols

Judged against reference curl (System32 curl 8.23.0 unless a finding names another). Not part of the release verdict.

### STD-363: Windows: an MD5-signed certificate whose subject equals its issuer's name is accepted (gap in the STD-326 fix)

- **Severity:** Medium (weakens security) · **Confidence:** Confirmed · **Area:** TLS, Windows build: HTTPS, HTTPS proxy, imaps/ftps/smtps/pop3s/ldaps
- **Setup (OpenSSL 3.x):**
  - `root.pem`: a self-signed RSA root. `intOK.pem` (subject `CN=R1 Int OK, O=R1 Review`): an intermediate issued by the root, with an empty CRL served over HTTP.
  - A server certificate whose subject is the intermediate's own name, signed with MD5:
    - `openssl req -new -key leaf.key -subj "/CN=R1 Int OK/O=R1 Review" -out selfname.csr`
    - `openssl x509 -req -in selfname.csr -CA intOK.pem -CAkey intOK.key -md5 -days 30 -extfile ext.cnf -extensions v3 -out md5selfname.pem`
    - `ext.cnf` section `[v3]`: `basicConstraints=critical,CA:FALSE`, `keyUsage=critical,digitalSignature,keyEncipherment`, `extendedKeyUsage=serverAuth`, `subjectAltName=DNS:localhost,IP:127.0.0.1`, `crlDistributionPoints=URI:<the intermediate's empty CRL>`.
  - Server: `openssl s_server -quiet -www -accept 127.0.0.1:41220 -cipher DEFAULT@SECLEVEL=0 -cert md5selfname.pem -key leaf.key -cert_chain intOK.pem`
- **Repro (in the PKI folder):**
  - `curl -sS -o NUL --cacert root.pem https://localhost:41220/`
  - `curl -sS -o NUL --proxy-cacert root.pem -x https://localhost:41220 http://t.invalid/`
  - `curl -sS -o NUL -k --curves X25519 https://localhost:41220/`
  - `curl -sS -o NUL --cacert root.pem --ssl-no-revoke --curves X25519 https://localhost:41220/`
  - `curl -sS -o NUL --cacert root.pem --ssl-revoke-best-effort https://localhost:41220/`
  - `curl -sS -o NUL -m 5 --cacert root.pem imaps://localhost:41220/` (and the same with ftps, smtps, pop3s, ldaps)
- **Expected (System32 curl 8.23.0):** every command exits 35 with `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_INVALID_TOKEN (0x80090308) - The token supplied to the function is invalid`.
- **Actual (.NET):** the https and proxy forms exit 0 and deliver the page. imaps, ftps, smtps and pop3s complete the TLS handshake and then time out (exit 28); ldaps exits 38 `bind via ldap_win_bind Server Down`. Only the SslStream route (`-k` alone, or `--cacert --ssl-no-revoke` without `--curves`) refuses with exit 35.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/SchannelBrokenDigestSignature.cs`, `IsRefused`: it exempts any certificate whose SubjectName bytes equal its IssuerName bytes as a "self-signed root". A non-root certificate can carry its issuer's name. Exempt a certificate only when it is truly self-signed (its own key verifies its signature), or only the trust anchor. An intermediate named like its root probably passes the same way (not tested).
- **Acceptance check:** every repro above exits 35 with the SEC_E_INVALID_TOKEN line; a genuinely self-signed MD5 root sent in the chain (`-cert_chain` = intOK.pem plus an MD5 self-signed copy of root.pem) still exits 0, as on curl.

### STD-364: Linux `--delegation policy` does not delegate when the Kerberos credentials are in a KEYRING ccache

- **Severity:** Medium (silent wrong operation: delegation quietly skipped, exit 0) · **Confidence:** Confirmed (2 fresh keyrings × 2 runs) · **Area:** HTTP Negotiate, Linux build
- **Setup:**
  - KDC: `curlreview/krb5-kdc:1` with `-e SERVICE_PRINCS="HTTP/evil.test.local"`, published on `127.0.0.1:42088` (TCP and UDP). Inside it: `kadmin.local -q "modprinc +ok_as_delegate HTTP/evil.test.local"`.
  - Client `krb5.conf`: `default_realm = TEST.LOCAL`, `forwardable = true`, realm `kdc = 127.0.0.1:42088`, `[domain_realm] .test.local = TEST.LOCAL`.
  - Get a forwardable TGT for `test@TEST.LOCAL` (password `test`) with `kinit -f` into a FILE ccache, copy it into `KEYRING:session:r2k` (`krb5_cc_initialize` + `krb5_cc_copy_creds`), then `export KRB5CCNAME=KEYRING:session:r2k`.
  - Mock on 42091: `/chal` answers `401` + `WWW-Authenticate: Negotiate` until any `Authorization: Negotiate` arrives, then `200 got-auth`; it logs the length of the `Authorization` header.
- **Repro:** `curl -s --resolve evil.test.local:42091:127.0.0.1 --negotiate -u : --delegation policy -o /dev/null -w "%{http_code}\n" http://evil.test.local:42091/chal`, then read the token length in the mock's log.
- **Expected (WSL curl 8.18 with MIT krb5 1.22):** a delegated token, `Negotiate YIIGJQ…` (about 2,114 characters, carrying a KRB-CRED). curl delegates with KEYRING, DIR and FILE ccaches alike.
- **Actual (.NET Linux):** `200`, exit 0, with an undelegated token `YIIDCQ…` (1,054 characters), the same as `--delegation none`. With a DIR or FILE ccache the port does delegate (2,046 or 2,022 characters). `--delegation always` delegates with every ccache type.
- **Likely location:** `Security/Authentication/Curl.Authentication.UnitLibrary/RoutingSecurityContextFactory.cs`, lines 40–47. Under `Policy` the hand-built route goes first; it reads only FILE and DIR caches and answers `NoCredentials` for KEYRING (and probably KCM), and the fallback system GSS-API context is built without delegation. ADR-1554 says this matches curl "when its GSS-API cannot delegate by policy", but MIT GSS-API can. Fix: teach the hand-built ccache reader KEYRING and KCM, or in the fallback read the ticket's ok-as-delegate flag and ask the system context for delegation when it is set.
- **Acceptance check:** with `KRB5CCNAME=KEYRING:session:<name>` and `+ok_as_delegate`, the repro's token is the size of the `--delegation always` token (about 2 KB); without the flag it stays about 1 KB.

### STD-365: `--noproxy` / `NO_PROXY` with an IDN host is matched against the Unicode name; curl matches the punycode name

- **Severity:** Medium (traffic goes through the proxy where curl goes direct, and the reverse) · **Confidence:** Confirmed · **Area:** proxies, Windows and Linux
- **Setup:** any HTTP server on `127.0.0.1:P` that answers proxy-form requests with 200 (it plays the proxy).
- **Repro:**
  - `curl -sS -m 5 --noproxy xn--bcher-kva.example -x http://127.0.0.1:P http://bücher.example/x -o NUL -w "[%{http_code} %{exitcode}]\n"`
  - The same with `--noproxy bücher.example`.
  - `NO_PROXY=xn--bcher-kva.example curl -sS -m 5 -x http://127.0.0.1:1 http://bücher.example/ -o NUL -w "[%{exitcode}]\n"`
- **Expected (System32 curl 8.23.0; WSL curl 8.18 agrees):** the punycode entry exempts the host, so the request goes direct: `curl: (6) Could not resolve host: xn--bcher-kva.example`, `[000 6]`. The Unicode entry does not exempt it: proxied, `[200 0]`. The env form exits 6.
- **Actual (.NET, both builds):** the reverse: punycode entry `[200 0]` (proxied), Unicode entry `[000 6]` (direct), env form exit 7 (proxy used).
- **Likely location:** `Transfer/Core/Curl.Core.UnitLibrary/NoProxyMatcher.cs` and `ProxySelector.cs` (`HostName`/`EffectiveHost` use `url.Host`, the Unicode form). Compare against the IDN-converted (ACE) host.
- **Acceptance check:** the punycode entry exits 6, the Unicode entry gives `[200 0]`, and the env form exits 6, on Windows and Linux.

### STD-366: `-Z`: a request dropped by a reused connection is retried once, on another reused connection, and fails with exit 52/56; curl retries until it succeeds

- **Severity:** Medium (a transfer fails that curl completes) · **Confidence:** Confirmed (Windows 4 of 4 runs at `--parallel-max 4`; Linux 1 of 5) · **Area:** HTTP/1.1 connection reuse with `-Z`
- **Mock:** a keep-alive HTTP/1.1 server on `127.0.0.1:P`. It answers `200` with `Content-Length` to the first 3 requests on each connection; on the 4th it reads the request and closes without answering (a variant resets instead).
- **Repro:** `curl -sS -m 30 -Z --parallel-max 4 -o NUL "http://127.0.0.1:P/dropreq/3/[1-20]" -w "%{url} %{exitcode}\n"`, run 5 times; also with `--parallel-max 8`, `--parallel-max 2` and `--parallel-immediate`.
- **Expected (System32 curl 8.23.0: 0 failures in about 40 runs; WSL 8.18: 0 in 5):** all 20 transfers exit 0; `-v` sometimes shows `Connection died, retrying a fresh connect (retry count: 2)`.
- **Actual (.NET):** in most runs one or two transfers fail with `curl: (52) Empty reply from server` (or `(56) Recv failure: Connection was reset`). The server log shows the retry of, for example, `/15` going to another pooled connection, which then also drops it.
- **Likely location:** `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/HttpProtocolHandler.ConnectionReuse.cs` (`DiedBeforeResponse` / `CanSendAgainOnFreshConnection`: only one resend allowed) and `HttpProtocolHandler.Connecting.cs`. Make the resend take a fresh connection rather than a pooled one, or allow further retries as libcurl does (up to 5).
- **Acceptance check:** 10 runs of the repro on Windows and Linux show no non-zero `%{exitcode}`.

### STD-367: Windows maps IDNA deviation characters (`ß`, `ς`) non-transitionally; curl 8.23.0 (WinIDN) maps them transitionally, so a different host is contacted

- **Severity:** Medium (a different registrable domain is contacted, exit 0) · **Confidence:** Confirmed · **Area:** URL host names, Windows build only (Linux curl uses libidn2's non-transitional form, which the Linux build matches)
- **Repro:** `curl -sS -m 5 --connect-to ::127.0.0.1:P -o NUL http://straße.example/`, then the same with `faß.de.example` and `ςa.example`, and with `-x http://127.0.0.1:P` instead of `--connect-to`; read the `Host:` header a logging server on `127.0.0.1:P` receives.
- **Expected (System32 curl 8.23.0):** `Host: strasse.example`, `Host: fass.de.example`, `Host: xn--a-zmb.example`.
- **Actual (.NET Windows, exit 0):** `Host: xn--strae-oqa.example`, `Host: xn--fa-hia.de.example`, `Host: xn--a-xmb.example`.
- **Likely location:** `Protocols/Abstractions/Curl.Protocol.Abstractions.UnitLibrary/CurlUrlHostNameMapping.cs`. Its doc comment says "ß and final sigma (deviations) … stay as they are, as libidn2 2.3.8 does for curl 8.22.0", but the Windows target is curl 8.23.0 with WinIDN. Same family as the fixed STD-334.
- **Acceptance check:** on Windows the three repros log `strasse.example`, `fass.de.example` and `xn--a-zmb.example`; the Linux build is unchanged.

### STD-368: Gopher keeps percent-encoded dot segments (`%2e%2e`) that curl removes, so the server receives a different selector with exit 0

- **Severity:** Medium (silent wrong request; a `..` path reaches the server where curl resolves it) · **Confidence:** Confirmed (Windows, 14 URLs, twice; Linux once) · **Area:** gopher and gophers (shared `GopherSelector`)
- **Mock** (`sel.py`, logs the selector it receives; run `python sel.py <port>`):
  ```python
  import socket,sys
  s=socket.socket(); s.setsockopt(socket.SOL_SOCKET,socket.SO_REUSEADDR,1); s.bind(('127.0.0.1',int(sys.argv[1]))); s.listen(5)
  while True:
      c,_=s.accept(); c.settimeout(2); d=b''
      while not d.endswith(b'\r\n'):
          x=c.recv(4096)
          if not x: break
          d+=x
      print(repr(d),flush=True); c.sendall(b'ok\r\n'); c.close()
  ```
- **Repro:** `curl -sS -m 3 "gopher://127.0.0.1:<port>/1/a/%2e%2e/b"`; also `/1/%2e%2e/`, `/1/a/.%2e/b`, `/1/a/%2e./b`, `/1/a/b/%2e%2e` and `/1/%2E%2e/%2e/x`.
- **Expected (System32 8.23.0, Git for Windows 8.22.0, WSL 8.18.0 and byo-curl 8.23.0 all agree):** the mock logs `/b\r\n`; `\r\n` for `/1/%2e%2e/`; `/b\r\n` for both `.%2e` and `%2e.`; `/a/\r\n` for `/1/a/b/%2e%2e`; `\r\n` for `/1/%2E%2e/%2e/x`.
- **Actual (.NET, Windows and Linux, exit 0 each):** `/a/../b\r\n`, `/../\r\n`, `/a/../b\r\n`, `/a/b/..\r\n`, `/.././x\r\n`. `%{url_effective}` shows the normalised `gopher://…/1/b`, which is not what was sent. Against the real Gophernicus server (`curlreview/gopher:1`), `gopher://<host>/1/%2e%2e/` returns the root menu (129 bytes) to curl but `Error: Access denied! Refusing to serve out dotfiles` (54 bytes) to the port. Literal dots, `--path-as-is`, HTTP and FTP already match curl.
- **Likely location:** `Original/Protocols/Gopher/Curl.Original.Protocol.Gopher.UnitLibrary/GopherSelector.cs`, `ReadPathAndQuery` / `RemoveDotSegments`. Its documentation says "Only literal dots count; `%2e` is left for the decoder" and cites curl 8.21.0 (CGR-105); every reference curl tested treats `%2e`/`%2E` as a dot when removing dot segments.
- **Acceptance check:** `curl -sS "gopher://127.0.0.1:<port>/1/a/%2e%2e/b"` makes the mock log `b'/b\r\n'`, `/1/%2e%2e/` logs `b'\r\n'`, and with `--path-as-is` the first URL still logs `b'/a/../b\r\n'`.

### STD-369: RTSP (the tool's `OPTIONS *`): the reply body is thrown away, and a reply cut short by a closed connection exits 0 where curl 8.23.0 exits 18

- **Severity:** Medium (a short reply is reported as success, body dropped) · **Confidence:** Confirmed (Windows 2 runs, Linux 1) · **Area:** RTSP
- **Version note:** curl 8.18, 8.21 and 8.22 behave like the port; the change came with 8.23.0, the port's target (byo-curl 8.23.0; Debian curl 8.24.0-rc2 agrees). System32 curl has RTSP off at runtime, so byo-curl 8.23.0 is the reference.
- **Mocks** (each answers after reading one request):
  - (a) `RTSP/1.0 200 OK\r\nCSeq: 1\r\nContent-Length: 5\r\n\r\nhello`, connection kept open;
  - (b) `RTSP/1.0 200 OK\r\nCSeq: 1\r\nContent-Length: 50\r\n\r\nshort`, then the TCP connection closes;
  - (c) the same as (b) but the connection stays open.
- **Repro:** `curl -sS -m 3 rtsp://127.0.0.1:<port>/x -o o.bin -w "[%{exitcode} %{size_download} %{response_code}]\n"` against each mock.
- **Expected (curl 8.23.0, byo-curl) and actual (.NET):**

| Case | curl 8.23.0 | .NET |
| --- | --- | --- |
| (a) complete | `[0 5 200]`, `o.bin` = `hello` | `[0 0 200]`, `o.bin` empty |
| (b) closed | `curl: (18) transfer closed with 45 bytes remaining to read`, `[18 5 200]`, `o.bin` = `short` | `[0 0 200]`, `o.bin` empty |
| (c) held | `curl: (28) Operation timed out after 3001 milliseconds with 5 out of 50 bytes received`, `[28 5 200]`, `o.bin` = `short` | same message and exit 28, but `[28 5 000]` and no `o.bin` |

  With `-i`, both write headers and body.
- **Likely location:** `Original/Protocols/Rtsp/Curl.Original.Protocol.Rtsp.UnitLibrary/RtspRequestPlan.cs`, `WritesReplyBody` (`!IsToolTransfer && …`; its comment says the tool's `OPTIONS *` reads and discards the body, BL-2789, BL-6293, ADR-0169 — 8.22 behaviour). The early-EOF check belongs in `RtspReplyReader.ReadBodyAsync`; the response code on timeout is set in `RtspProtocolHandler.cs`.
- **Acceptance check:** (a) `[0 5 200]` and `o.bin` = `hello`; (b) exit 18 with `transfer closed with 45 bytes remaining to read` and `o.bin` = `short`; (c) `[28 5 200]` and `o.bin` = `short`. Alternatively, an ADR records keeping 8.22's behaviour as a deviation.

### STD-343 (PARTLY FIXED): Windows `-v` on the `--cacert` revocation path prints the close_notify line after the body

- **Severity:** Low · **Confidence:** Confirmed (3 runs) · **Area:** `-v` diagnostics, Windows build
- **Status:** the close_notify lines now appear on TLS 1.2, with `-k` and with `--ssl-no-revoke`. Only the `--cacert` revocation path still differs.
- **Server:** `openssl s_server -quiet -www -tls1_2 -accept 127.0.0.1:41302 -cert ok.pem -key leaf.key -cert_chain intOK.pem` (leaf with a reachable empty CRL); a TLS 1.3 server shows the same.
- **Repro:** `curl -sv -o NUL --cacert root.pem https://localhost:41302/`
- **Expected (System32 curl 8.23.0):** `* schannel: server close notification received (close_notify)` comes right after `* Request completely sent off` and before `< HTTP/1.0 200 ok`; later come `* schannel: server indicated shutdown in a prior call` and `{ [0 bytes data]`.
- **Actual (.NET):** the close_notify line comes after `{ [4534 bytes data]`, just before "server indicated shutdown". With `-k` or `--ssl-no-revoke` the order matches.
- **Likely location:** the hand-built TLS read path (`HandBuiltTlsProvider`): it logs close_notify when the application reads past the body, not when the record carrying it is decrypted.
- **Acceptance check:** in the repro's `-v`, the close_notify line sits between `Request completely sent off` and `< HTTP/1.0 200 ok`.

### STD-370: Windows `--cacert` (hand-built route): some malformed server records are reported with the wrong Schannel status

- **Severity:** Low (error text) · **Confidence:** Confirmed · **Area:** TLS error text, Windows build
- **Server (mock):** reads the ClientHello, sends the hex bytes in the table, closes (Python: accept, `recv`, `sendall(bytes.fromhex(HEX))`, close).
- **Repro:** `curl -sS -o NUL --cacert root.pem https://localhost:<p>/`; also `--proxy-cacert root.pem -x https://localhost:<p> http://t.invalid/` and `-k --curves X25519 https://localhost:<p>/`.
- **Expected (System32 curl 8.23.0) and actual (.NET):**

| Server sends (hex) | curl 8.23.0 | .NET |
| --- | --- | --- |
| `1703030005aabbccddee` (application data before the handshake) | exit 35 `curl: (35) schannel: failed to receive handshake, SSL/TLS connection failed` | exit 35 `…SEC_E_ILLEGAL_MESSAGE (0x80090326)…` |
| `16030348000200` (record length 0x4800, over the limit) | the same "failed to receive handshake" line | `…SEC_E_ILLEGAL_MESSAGE (0x80090326)…` |
| `1503030003020a00` and `150303000102` (alert record of the wrong length) | `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_INVALID_TOKEN (0x80090308) - The token supplied to the function is invalid` | `…SEC_E_ILLEGAL_MESSAGE…` |
| `16090900040200000000` (record version 0x0909) | `…SEC_E_INVALID_PARAMETER (0x8009035d) - One or more of the parameters passed to the function was invalid.` | `…SEC_E_INVALID_TOKEN (0x80090308)…` (also with plain `-k`) |

  The other rows match with plain `-k` (the SslStream route).
- **Likely location:** `TlsFailureMessages.SchannelHandBuiltHandshakeFailure` and its `ReceivedMalformedRecord` / `TransportClosed` classification in the hand-built record layer; the SslStream-route mapping (`SchannelSecurityStatusFailure`) lacks SEC_E_INVALID_PARAMETER.
- **Acceptance check:** each row of the table prints the curl 8.23.0 line.

### STD-371: Windows `--tlsv1.0` with a ceiling of TLS 1.2 or above: a protocol_version alert prints SEC_E_UNSUPPORTED_FUNCTION; curl prints SEC_E_ILLEGAL_MESSAGE

- **Severity:** Low (error text) · **Confidence:** Confirmed (4 runs) · **Area:** TLS error text, Windows build
- **Server:** `openssl s_server -quiet -www -tls1_3 -accept 127.0.0.1:41303 -cert ok.pem -key leaf.key -cert_chain intOK.pem`, or a mock that sends `15030300020246` (fatal alert 70) after the ClientHello.
- **Repro:**
  - `curl -sS -o NUL --cacert root.pem --ssl-no-revoke --tlsv1.0 --tls-max 1.2 https://localhost:41303/`
  - `curl -sS -o NUL -k --tlsv1.0 https://localhost:<alert-70 mock>/`
- **Expected (System32 curl 8.23.0):** `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_ILLEGAL_MESSAGE (0x80090326) - This error usually occurs when a fatal SSL/TLS alert is received (e.g. handshake failed). More detail may be available in the Windows System event log.` (A relay showed both clients receive the same `15030300020246`.)
- **Actual (.NET):** `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_UNSUPPORTED_FUNCTION (0x80090302) - The function requested is not supported`. With `--tlsv1.1`, `--tls-max 1.0`, `--tls-max 1.1` or `--tlsv1.2 --tls-max 1.2` both clients print UNSUPPORTED_FUNCTION, so curl's rule is: TLS 1.0 minimum with a ceiling of 1.2 or above gives ILLEGAL_MESSAGE.
- **Likely location:** `TlsFailureMessages.SchannelHandBuiltAlertFailure` and `SchannelReceivedAlertStatuses`: the ProtocolVersion entry ignores the offered range.
- **Acceptance check:** both repros print the SEC_E_ILLEGAL_MESSAGE line; `-k --tlsv1.1` against the alert-70 mock still prints SEC_E_UNSUPPORTED_FUNCTION.

### STD-372: Linux `-v` (OpenSSL path) leaves out curl's `Cipher selection`, received-alert and `TLS connect error` lines

- **Severity:** Low (`-v` text) · **Confidence:** Confirmed (2 runs; checked against curl 8.23.0 in byo-curl) · **Area:** TLS verbose output, Linux build
- **Server:** `openssl s_server -accept 42443 -cert leaf.pem -key leaf.key -www -quiet` (RSA certificate for `localhost` signed by `ca.pem`).
- **Repro:** `curl -v -m10 --cacert ca.pem -o /dev/null --tls-max 1.2 --ciphers ECDHE-ECDSA-AES128-GCM-SHA256 https://localhost:42443/`
- **Expected (curl 8.23.0):** `* Cipher selection: ECDHE-ECDSA-AES128-GCM-SHA256`, then `* TLSv1.2 (IN), TLS alert, handshake failure (552):`, then `* TLS connect error: error:0A000410:SSL routines::tls alert handshake failure`, exit 35. The `Cipher selection:` line also appears on every successful `--ciphers` run.
- **Actual (.NET Linux):** none of the three lines; `-v` goes from `ALPN: curl offers…` straight to `* closing connection #0`. The `curl: (35)` stderr line and the exit code match.
- **Likely location:** the Linux OpenSSL-dialect TLS trace in `Transfer/Networking/Curl.Networking.UnitLibrary/`; `TlsFailureMessages.cs` builds the `TLS connect error:` text only for the final error message. Add an infof for the cipher list, one per received alert, and the connect-error infof.
- **Acceptance check:** the repro's `-v` contains the three lines in curl's order.

### STD-373: Linux `ldap://` with `-I` runs the search (exit 39 when it fails); curl sends no search and exits 0

- **Severity:** Low · **Confidence:** Confirmed (3 runs; curl 8.18 and 8.23.0 agree) · **Area:** LDAP, Linux build (the Windows build matches System32 curl)
- **Server:** `osixia/openldap:1.5.0` on `127.0.0.1:42389`, admin `cn=admin,dc=example,dc=org` / `admin`.
- **Repro:** `curl -sS -m10 -u cn=admin,dc=example,dc=org:admin -I "ldap://127.0.0.1:42389/ou=nonexist,dc=example,dc=org??base"`
- **Expected (curl 8.18 and 8.23.0):** no output, exit 0; `-v` shows `* LDAP local: ldap://…` and `Connection #0 … left intact`, and no search is sent.
- **Actual (.NET Linux):** `curl: (39) LDAP remote: search failed No such object`, exit 39; `-v` has no `LDAP local:` line. Against an existing base it also searches (prints nothing, exit 0).
- **Likely location:** `Original/Protocols/Ldap/Curl.Original.Protocol.Ldap.UnitLibrary/LdapProtocolHandler.cs`, `BindAndSearchAsync` (around line 400): for the OpenLDAP dialect with `context.NoBody`, report the `LDAP local:` line and return OK without calling `LdapSearch.RunAsync`.
- **Acceptance check:** the repro prints nothing, exits 0, and the server log shows no search request.

### STD-374: Linux `--cacert` naming a dangling symlink exits 77; curl gives the "does not exist" usage error, exit 2

- **Severity:** Low · **Confidence:** Confirmed (2 runs; curl 8.23.0 checked) · **Area:** command line, Linux build
- **Repro:** `ln -s /nonexistent/x.pem dangle.pem; curl -sS -m5 --cacert dangle.pem https://localhost:42443/`
- **Expected (curl 8.18 and 8.23.0):** `curl: The file 'dangle.pem' provided to --cacert does not exist`, then `curl: option --cacert: is badly used here`, exit 2.
- **Actual (.NET Linux):** `curl: (77) error adding trust anchors from file: dangle.pem`, exit 77. A missing regular file is handled correctly.
- **Likely location:** `CommandLine/Cli/Curl.Cli.UnitLibrary/CommandLineParser.cs:786`, `PathExistsOnDisk => Path.Exists(path)`: on Unix .NET returns true for a broken symlink. Follow links as `stat()` does. `--crlfile`, `--capath` and other file options probably share it (only `--cacert` was tested).
- **Acceptance check:** the repro prints the two curl lines and exits 2.

### STD-375: Linux TLS name-mismatch message for an IP literal says `ipv4 address` / `ipv6 address`; curl 8.23.0 says `IPv4 address` / `IPv6 address`

- **Severity:** Low (message text) · **Confidence:** Confirmed (2 runs against byo-curl 8.23.0; WSL curl 8.18 uses the lower-case form) · **Area:** TLS error text, Linux build
- **Repro:** `curl -sS -m10 --cacert ca.pem -o /dev/null https://127.0.0.1:<p>/` and `https://[::1]:<p>/`, against an `openssl s_server` whose certificate SAN is only `DNS:web.test.local`.
- **Expected (curl 8.23.0):** `curl: (60) SSL: no alternative certificate subject name matches target IPv4 address '127.0.0.1'`, and `… target IPv6 address '[::1]'`.
- **Actual (.NET Linux):** `… target ipv4 address '127.0.0.1'` and `… target ipv6 address '[::1]'`, exit 60.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/OpenSslHostNameText.cs:86-87` and `Transfer/Networking/Curl.Networking.UnitLibrary/TlsFailureMessages.cs:1194`.
- **Acceptance check:** both repros print `IPv4 address` and `IPv6 address`.

### STD-376: a CONNECT reply whose first line is not a valid HTTP status line exits 7 or 56; curl 8.23.0 exits 8 "Invalid response header"

- **Severity:** Low · **Confidence:** Confirmed (both builds; WSL 8.18 behaves like the port, byo-curl 8.23.0 agrees with System32) · **Area:** HTTP proxy CONNECT
- **Mock proxy:** answers CONNECT with one of: (a) `SSH-2.0-OpenSSH\r\n` then close; (b) `garbage line\r\n\r\n`; (c) `HTTP/2 200\r\n\r\n`; (d) `HTTP/0.9 200 OK\r\n\r\n`; (e) `HTTP/1.1 2000 OK\r\n\r\n`.
- **Repro:** `curl -sS -m 8 -p -x http://127.0.0.1:P http://garbage.example/ -o NUL -w "[%{http_connect} %{exitcode}]\n"`
- **Expected (System32 curl 8.23.0):** `curl: (8) Invalid response header`, `[000 8]` for every mode; with `-v`, `< SSH-2.0-OpenSSH` then `* Invalid response header`.
- **Actual (.NET):** (a) `curl: (56) Proxy CONNECT aborted`, `[000 56]`; (b)–(e) `curl: (7) CONNECT tunnel failed, response 0`, `[000 7]`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/HttpProxyTunnel.cs` (`ParseStatusCode`, and the `Failed("Proxy CONNECT aborted")` path around lines 215–222).
- **Acceptance check:** all five modes print `curl: (8) Invalid response header` and `[000 8]`.

### STD-377: CONNECT 407 with `Connection: close` and a body: `%{num_connects}` is 1 where curl reports 2, and `-v` lacks `* Ignore 3 bytes of response-body`

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** HTTP proxy CONNECT
- **Mock proxy:** a CONNECT without `Proxy-Authorization` gets `HTTP/1.1 407 P\r\nProxy-Authenticate: Basic realm="p"\r\nConnection: close\r\nContent-Length: 3\r\n\r\nabc`, then the connection closes. A CONNECT with auth gets `200 Connection established`, then one request is served inside the tunnel.
- **Repro:** `curl -sS -m 8 -p -x http://127.0.0.1:P -U a:b --proxy-anyauth http://close407.example/ -o NUL -w "[%{num_connects}]\n"`, and the same with `-v`.
- **Expected (System32 and byo-curl 8.23.0, WSL 8.18):** `[2]`, and `* Ignore 3 bytes of response-body` before `* Connect me again please`.
- **Actual (.NET):** `[1]` and no Ignore line, although a second connection is in fact opened.
- **Likely location:** `HttpProxyTunnel.cs` / `ConnectTunnelVerboseLines.ReportIgnoredBody` (the close path skips it), and the connect counter in `TcpConnector.ProxyTunnelFailure.cs`.
- **Acceptance check:** the repro prints `[2]`, and `-v` has the Ignore line.

### STD-378: a chunked CONNECT 407 adds `* CONNECT responded chunked` to `-v`; curl 8.23.0 prints no such line

- **Severity:** Low (`-v` text) · **Confidence:** Confirmed · **Area:** HTTP proxy CONNECT
- **Mock proxy:** answers the unauthenticated CONNECT with `HTTP/1.1 407 P\r\nProxy-Authenticate: Basic realm="p"\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nhello\r\n0\r\n\r\n`.
- **Repro:** `curl -v -sS -m 8 -p -x http://127.0.0.1:P -U a:b --proxy-anyauth http://chunk407.example/ -o NUL`
- **Expected (System32 and byo-curl 8.23.0):** after `< Transfer-Encoding: chunked` and `<`, the lines `* Ignore chunked response-body` and `* chunk reading DONE`. Only the Git for Windows 8.22 Debug build prints `CONNECT responded chunked`.
- **Actual (.NET):** an extra `* CONNECT responded chunked` line before `* Ignore chunked response-body`.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ConnectTunnelVerboseLines.cs` (`RespondedChunked`, line 43).
- **Acceptance check:** the repro's `-v` has no `CONNECT responded chunked` line.

### STD-379: `--connect-to` with a Unicode host matches a URL written in punycode; curl does not

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** `--connect-to`
- **Repro:** `curl -sS -m 5 -o NUL -w "%{http_code} %{exitcode}\n" --connect-to "bücher.example::127.0.0.1:P" http://xn--bcher-kva.example/` with an HTTP server on `127.0.0.1:P`.
- **Expected (System32 8.23.0, WSL 8.18):** `curl: (6) Could not resolve host: xn--bcher-kva.example`, `000 6`.
- **Actual (.NET):** `200 0` on Windows (Linux: exit 7, which also means the entry was used). Two related cases already match curl: `--connect-to xn--bcher-kva.example:80:…` with `http://bücher.example/`, and the fixed STD-353 case.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/ConnectToMappings.cs`, `Map`: its IDN-normalised comparison converts the entry's host; curl compares the entry as written.
- **Acceptance check:** the repro exits 6, and `--connect-to "bücher.example::127.0.0.1:P" http://bücher.example/` still returns 200.

### STD-380: a refused non-UTF-8 `Location`: `%{url_effective}` keeps the original URL and `-v` lacks the "Issue another request" line

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** redirects (what is left of the fixed STD-348)
- **Mock:** answers `HTTP/1.1 302 F\r\nLocation: http://caf\xe9.localhost:P2/\r\nContent-Length: 0\r\n\r\n` (raw byte E9).
- **Repro:** `curl -sS -m 5 -L -o NUL -w "%{url_effective} %{exitcode}\n" http://127.0.0.1:P1/`, and the same with `-v`.
- **Expected (System32 and byo-curl 8.23.0, WSL 8.18):** exit 3, `%{url_effective}` is `http://caf\xe9.localhost:P2/` (raw E9), and `-v` ends with `* Issue another request to this URL: 'http://caf\xe9.localhost:P2/'`.
- **Actual (.NET):** exit 3 (correct), but `%{url_effective}` is `http://127.0.0.1:P1/` and the Issue line is missing.
- **Likely location:** `HttpRedirectLocation.Resolve` / `RedirectFollower`: the refusal happens before the effective URL and the info line are set.
- **Acceptance check:** the repro prints `http://caf\xe9.localhost:P2/ 3`, and `-v` has the Issue line.

### STD-381: Windows `-OJ` with a non-UTF-8 `Content-Disposition` filename writes a file whose name holds a lone surrogate; curl exits 23

- **Severity:** Low · **Confidence:** Confirmed · **Area:** `-J` output naming, Windows build (Linux matches curl)
- **Mock:** answers with `Content-Disposition: attachment; filename="caf\xe9-17.txt"` (raw byte E9) and a 4-byte body.
- **Repro:** in an empty folder, `curl -sS -m 5 -OJ -w "%{filename_effective}|%{exitcode}\n" http://127.0.0.1:P/d/17`
- **Expected (System32 curl 8.23.0):** `curl: (23) client returned ERROR on write of 57 bytes`, exit 23, no file.
- **Actual (.NET):** exit 0, and a file named `caf\uDCE9-17.txt` (UTF-16 code units `99,97,102,56553,…`, a lone surrogate) holding `body`. 29 other odd `Content-Disposition` values (traversal, backslashes, reserved names, `filename*`, 300 characters, duplicates, empty, tab, DEL) match curl exactly.
- **Likely location:** the `-J` filename decoding in the CLI output layer (search for `filename_effective` / `ContentDisposition`).
- **Acceptance check:** the repro exits 23 and creates no file.

### STD-382: `--anyauth -T -` (stdin) when the server reads the whole body before its 401: the port stops at the 401 with exit 0

- **Severity:** Low · **Confidence:** Confirmed (Windows and Linux) · **Area:** HTTP auth retry with a non-rewindable upload (the case where the body is still unread at the 401, STD-333, is fixed)
- **Mock:** reads the full request body (Content-Length or chunked), then answers `401` with `WWW-Authenticate: Basic realm="x"`, keeping the connection open; a request carrying `Authorization` gets `200 ok len=<n>`.
- **Repro:** `type small.txt | curl -sS -m 15 -u u:p --anyauth -T - http://127.0.0.1:P/x -w "[%{http_code} %{num_connects} %{size_upload} %{exitcode}]\n"` (`cat` on Linux); also with a 2,000,000-byte stdin.
- **Expected:**
  - System32 curl 8.23.0 (Windows): `-v` shows `Need to rewind upload for next request`, then a retry with `Authorization: Basic dTpw`; the server logs the 401 PUT, then an authorised PUT with a 0-byte body; output `ok len=0 [200 1 5 0]`.
  - curl 8.23.0 on Linux (byo-curl) and WSL 8.18: `curl: (65) seek callback returned error 2`, `[401 1 25 65]`.
- **Actual (.NET, both builds):** `[401 1 25 0]`: no retry and no error.
- **Likely location:** `HttpContinueWaitConnection.cs` and the auth-retry decision in `HttpProtocolHandler` (the stdin-not-rewindable branch added by "retry an --anyauth stdin upload whose body is still unread at the 401").
- **Acceptance check:** on Linux the repro exits 65 with `seek callback returned error 2`; on Windows it matches System32 curl, unless an ADR records one behaviour for both.

### STD-383: `Expect: 100-continue`: a 102 interim reply ends the wait early, and a 417 to a user-supplied `Expect` is not retried as curl does

- **Severity:** Low · **Confidence:** Confirmed (Windows) · **Area:** HTTP `Expect: 100-continue`
- **Mock:** answers the `Expect` request with `HTTP/1.1 102 Processing\r\n\r\n` (path `/102`) or with `417 Expectation Failed` (path `/417`), then reads the body and answers 200.
- **(a) 102:**
  - Repro: `curl -v -sS -m 15 -d @small.txt -H "Expect: 100-continue" http://127.0.0.1:P/102`, and the same with `--data-binary @big.bin`.
  - Expected (System32 curl 8.23.0): the 102 is ignored, curl waits for the expect timeout and logs `* Done waiting for 100-continue` before sending the body.
  - Actual (.NET): the body is sent as soon as the 102 arrives; that line is missing and the "left intact" line comes in a different order.
- **(b) 417 with a user-supplied header:**
  - Repro: `curl -sS -m 15 -d @small.txt -H "Expect: 100-continue" http://127.0.0.1:P/417 -w "[%{http_code} %{exitcode}]\n"`
  - Expected (System32 and byo-curl 8.23.0): curl resends with the header 50 times and ends `curl: (47) Maximum (50) redirects followed`, `[417 47]`.
  - Actual (.NET): 2 requests, `[417 0]`. The port's result is arguably saner; recording it as a deviation is an acceptable fix.
- **Likely location:** `HttpContinueWaitConnection.cs`.
- **Acceptance check:** (a) the `-v` output has `Done waiting for 100-continue` and the body is sent only after the wait; (b) `[417 47]`, or an ADR records the deviation.

### STD-384: HTTP/3: a RESET_STREAM that arrives together with the headers and body throws away what was received (exit 95, no headers, no body)

- **Severity:** Low (exit is non-zero either way, but received data is lost) · **Confidence:** Confirmed (Windows 4 runs, Linux 1; the delayed-reset control matches curl) · **Area:** HTTP/3
- **Server (aioquic 1.9.3 HTTP/3 mock):** `/reset?n=N&code=C` sends `:status 200` and `content-length: 2N`, then N body bytes, then `quic.reset_stream(sid, C)` in the same flush. With `&delay=1` the reset is sent 1 s later.
- **Repro:** `curl -sSk --http3-only -m 10 "https://127.0.0.1:<p>/reset?n=1000&code=0x10c" -o out.bin -w "[%{exitcode} %{http_code} %{size_download}]\n"`; also `code=0x102`, `code=0x100`, `n=100000`.
- **Expected (curl 8.23.0, byo-curl):** `curl: (18) HTTP/3 stream 0 reset by server (error 0x10c REQUEST_CANCELLED)`, `[18 200 1000]`, `out.bin` holds 1000 bytes. `code=0x100`: `curl: (18) end of response with 1000 bytes missing`, `[18 200 1000]`. `n=100000&code=0x102`: `[18 200 4606]`.
- **Actual (.NET, Windows and Linux):** `curl: (95) HTTP/3 stream 0 reset by server (error 0x10c REQUEST_CANCELLED)`, `[95 000 0]`, no `out.bin`, and `-D -` prints no headers. `code=0x100`: `curl: (95) HTTP/3 stream 0 was closed cleanly, but before getting all response header fields, treated as error`. `code=0x10b`: exit 56 matches but `size_download` is 0 (curl: 1000). With `&delay=1` the port matches curl exactly (`[18 200 1000]`): stream data that is buffered but not yet read is dropped when RESET_STREAM is processed (the fixed STD-338 pattern, now for RESET_STREAM).
- **Likely location:** RESET_STREAM handling in `Wire/Quic/Curl.Quic.UnitLibrary` (`QuicStream` / `QuicConnection`, where the stream's receive buffer is discarded) and `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/Http3StreamConnection.cs`: hand over the HEADERS and DATA already received before raising the reset.
- **Acceptance check:** without a delay, `/reset?n=1000&code=0x10c` prints curl's message and `[18 200 1000]` and `out.bin` holds 1000 bytes, on Windows and Linux; `code=0x100` exits 18 with `end of response with 1000 bytes missing`.

### STD-385: HTTP/3 (`--http3-only`) ignores `--tls-max` and `--curves`

- **Severity:** Low (a TLS restriction the user asked for is silently ignored) · **Confidence:** Confirmed (Windows 2–3 runs, Linux 1; confirmed in the source) · **Area:** HTTP/3 / QUIC TLS options
- **Server:** the aioquic 1.9.3 HTTP/3 mock with a self-signed P-256 certificate (aioquic does not offer secp521r1).
- **Repro:**
  - `curl -sSk --http3-only -m 10 --tls-max 1.2 https://127.0.0.1:<p>/ -o NUL -w "[%{exitcode}]\n"`
  - The same with `--tls-max 1.1`.
  - The same with `--curves secp521r1`.
- **Expected (curl 8.23.0, byo-curl):** `--tls-max 1.2` and `1.1`: `curl: (35) Failed to connect to <host>:<p> after N ms: SSL connect error` (QUIC needs TLS 1.3). `--curves secp521r1`: `curl: (7) Failed to connect to <host>:<p> after N ms: Could not connect to server`. `--curves secp384r1` succeeds on both.
- **Actual (.NET, Windows and Linux):** exit 0 and the body for all three; `-v` shows `TLSv1.3 / TLS_AES_256_GCM_SHA384`. With `--http3` (fallback allowed) and `--tls-max 1.2` both clients use TCP and exit 0, so only `--http3-only` differs.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/QuicDialer.cs`, `PrepareTls`: it applies only `--ciphers`/`--tls13-ciphers` (`SelectCipherSuites`) and the client certificate; `SupportedGroups`/`KeyShareGroups` always come from `QuicClientSettings.CreateOpenSslTlsSettings`/`CreateLibreSslTlsSettings`, and a `--tls-max` below 1.3 is never checked.
- **Acceptance check:** on both builds `--http3-only --tls-max 1.2` exits 35, `--http3-only --curves secp521r1` against aioquic exits 7, and `--curves secp384r1` still exits 0.

### STD-339 (PARTLY FIXED): HTTP/2 WINDOW_UPDATE with increment 0 on a stream exits 16 where curl 8.23.0 exits 92

- **Severity:** Low (was Medium; only this case is left) · **Confidence:** Confirmed (Windows and Linux) · **Area:** HTTP/2
- **Status:** the six malformed-header cases, Content-Length more/less, DATA on 204/304 and PUSH_PROMISE now all exit 92 with curl's text.
- **Server:** a raw-frame HTTP/2 (h2c or TLS) mock that answers the request's HEADERS with a `WINDOW_UPDATE` frame on stream 1 with increment 0.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge http://127.0.0.1:<p>/ -o NUL -w "[%{exitcode}]\n"` (or the TLS form with `-k --http2`).
- **Expected (curl 8.23.0, byo-curl, nghttp2 1.71):** `curl: (92) [HTTP2] [1] received invalid frame: FRAME[WINDOW_UPDATE, incr=0], error -505: Protocol error`, exit 92.
- **Actual (.NET):** `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`, exit 16.
- **Likely location:** the HTTP/2 frame reader in `Wire/Http2/` and its error-to-exit mapping in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/` (the path the STD-339 fix added for the other stream-level violations).
- **Acceptance check:** the repro prints curl's line and exits 92 on Windows and Linux.

### STD-359 (PARTLY FIXED): HTTP/2 `SETTINGS_INITIAL_WINDOW_SIZE = 2^31` is reported as PROTOCOL_ERROR; curl 8.23.0 reports FLOW_CONTROL_ERROR

- **Severity:** Low (message text) · **Confidence:** Confirmed (3 of 3 runs) · **Area:** HTTP/2
- **Status:** `/rst` (`HTTP/2 stream 1 reset by server (error 0x2 INTERNAL_ERROR)`), `/rsthead` (`error 0xb ENHANCE_YOUR_CALM`) and the window-overflow case (FLOW_CONTROL_ERROR) now match. **Correction:** the last report gave PROTOCOL_ERROR as the expected text for this case; that was wrong.
- **Server:** a raw-frame HTTP/2 mock whose SETTINGS frame carries `SETTINGS_INITIAL_WINDOW_SIZE` = 2147483648.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge http://127.0.0.1:<p>/ -o NUL -w "[%{exitcode}]\n"`
- **Expected (curl 8.23.0, byo-curl; RFC 9113 §6.5.2 requires FLOW_CONTROL_ERROR):** `curl: (16) nghttp2 shuts down connection with error 3: FLOW_CONTROL_ERROR`, exit 16.
- **Actual (.NET):** `curl: (16) nghttp2 shuts down connection with error 1: PROTOCOL_ERROR`, exit 16.
- **Likely location:** `Wire/Http2/.../Http2Settings.cs:72` already throws FlowControlError; the mapping from that exception to the error text is the likely culprit.
- **Acceptance check:** the repro prints `error 3: FLOW_CONTROL_ERROR` and exits 16.

### STD-360 (NOT FIXED): HTTP/2 over TLS: GOAWAY(NO_ERROR, last_stream_id=0) is not retried like curl does

- **Severity:** Low · **Confidence:** Confirmed (5 runs; the reference is timing-dependent) · **Area:** HTTP/2 over TLS (h2c already matches)
- **Server:** a TLS HTTP/2 mock (`/goaway0`) that answers each new connection's request with `GOAWAY` (error NO_ERROR, last_stream_id 0) and closes.
- **Repro:** `curl -sSk -m 20 --http2 https://127.0.0.1:<p>/goaway0 -o NUL -w "[%{exitcode}]\n"`, counting the connections the mock logs.
- **Expected (curl 8.23.0, byo-curl):** 6 requests, then `Connection died, tried 5 times before giving up` (4 of 6 runs; in the other 2 it stopped early with an OpenSSL `unexpected eof`).
- **Actual (.NET Windows):** 1–5 requests, then `curl: (56) schannel: server closed abruptly (missing close_notify)`. Over h2c the port matches curl (6 requests).
- **Likely location:** the HTTP/2-over-TLS read path: a TLS close without close_notify right after a GOAWAY should count as "connection died before response" and go through the same retry as h2c, in `HttpProtocolHandler.ConnectionReuse.cs`.
- **Acceptance check:** over 6 runs the mock logs 6 requests in most runs and the port ends with `Connection died, tried 5 times before giving up`.

### STD-361 (PARTLY FIXED): Windows HTTP/3 to a UDP port with nothing listening exits 56; curl exits 7

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/3 connect errors, Windows build
- **Status:** Version Negotiation (case b) is fixed; on Linux case (a) is fixed (exit 7 `Could not connect to server`).
- **Repro:** `curl -sS -m 10 --http3-only https://127.0.0.1:<closed UDP port>/ -o NUL -w "[%{exitcode}]\n"`
- **Expected (curl 8.23.0, run against its own `127.0.0.1` because Docker's NAT swallows the ICMP):** `curl: (7) Failed to connect to 127.0.0.1 port <p> after N ms: Could not connect to server`, exit 7.
- **Actual (.NET Windows):** `curl: (56) QUIC: recvfrom() unexpectedly returned -1 (errno=10054; Connection was reset)`, exit 56.
- **Likely location:** `Transfer/Networking/Curl.Networking.UnitLibrary/QuicDialer.cs`: on Windows a `SocketException` WSAECONNRESET (10054) during the handshake is the ICMP port-unreachable and should map to exit 7, as the Linux build does for ECONNREFUSED.
- **Acceptance check:** the repro exits 7 with curl's message on Windows.

### STD-362 (PARTLY FIXED): HTTP/2 oversized header block: `%{http_code}` is 000 where curl reports 200

- **Severity:** Low · **Confidence:** Confirmed · **Area:** HTTP/2
- **Status:** the CONTINUATION flood now matches exactly and the PING flood is refused; curl 8.23.0 also accepts a 60 KB HTTP/3 header now. Only the `%{http_code}` of the oversized-header case differs.
- **Server:** a raw-frame HTTP/2 mock that answers with `:status 200` followed by a 100 KB header field.
- **Repro:** `curl -sS -m 10 --http2-prior-knowledge http://127.0.0.1:<p>/ -o NUL -w "[%{http_code} %{exitcode}]\n"`
- **Expected (curl 8.23.0, byo-curl):** exit 16 with COMPRESSION_ERROR and `[200 16]`.
- **Actual (.NET):** exit 16 with COMPRESSION_ERROR (matches) and `[000 16]`.
- **Likely location:** the HTTP/2 header decoding in `Original/Protocols/Http/Curl.Original.Protocol.Http.UnitLibrary/`: record the `:status` before the size limit fails the block.
- **Acceptance check:** the repro prints `[200 16]`.

### STD-386: a NUL byte in a mail server's response line prints "Nul byte"; curl 8.23.0 prints "NUL byte"

- **Severity:** Low (message text) · **Confidence:** Confirmed (IMAP, POP3, SMTP, twice each; byo-curl 8.23.0 agrees with System32) · **Area:** IMAP, POP3, SMTP (and FTP by source)
- **Mock:** a TCP server that sends a greeting holding a NUL byte, then waits: `220 mo\x00ck\r\n` (SMTP), `* OK hel\x00lo\r\n` (IMAP), `+OK hel\x00lo\r\n` (POP3).
- **Repro:** `curl -sS --mail-rcpt c@d smtp://127.0.0.1:<p>/h`; `curl -sS -u u:p imap://127.0.0.1:<p>/`; `curl -sS -u u:p pop3://127.0.0.1:<p>/`
- **Expected (System32 curl 8.23.0):** `curl: (8) NUL byte in server response line`, exit 8.
- **Actual (.NET):** `curl: (8) Nul byte in server response line`, exit 8. The port's own copy of curl's `lib/pingpong.c` (`Conformance/.../Original/lib/pingpong.c:305`) already says "NUL byte"; same kind of change as the fixed STD-352.
- **Likely location:** `Original/Protocols/Smtp/Curl.Original.Protocol.Smtp.UnitLibrary/SmtpSessionMessages.cs:52` (`NulByteInResponseLine`), `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapSessionMessages.cs:47` (`NulByteInLine`), `Original/Protocols/Pop3/Curl.Original.Protocol.Pop3.UnitLibrary/Pop3SessionMessages.cs:46`, `Original/Protocols/Ftp/Curl.Original.Protocol.Ftp.UnitLibrary/FtpTransferMessages.cs:46`, and the unit tests that pin the old text.
- **Acceptance check:** each repro prints `curl: (8) NUL byte in server response line` and exits 8.

### STD-387: `%{method}` is GET when an upload, POST or HEAD fails before the request is sent; curl reports PUT, POST or HEAD

- **Severity:** Low (write-out value) · **Confidence:** Confirmed (Windows and Linux; System32 8.23.0 and WSL 8.18 agree) · **Area:** write-out, all protocols (what is left of STD-319, which fixed the success path)
- **Repro (port 1 is closed, so no server is needed):**
  - `curl -s -T mail.txt smtp://127.0.0.1:1/h -w "%{method}/%{exitcode}\n"`, and the same with `smtps://`, `imap://127.0.0.1:1/INBOX`, `imaps://`, `pop3://127.0.0.1:1/1`, `ftp://127.0.0.1:1/x`, `http://127.0.0.1:1/x`, `tftp://127.0.0.1:1/x`, `file:///nonexistent/dir/x`
  - `curl -s -d x http://127.0.0.1:1/ -w "%{method}\n"`
  - `curl -s -I http://127.0.0.1:1/ -w "%{method}\n"`
  - With a server reached: an SMTP mock answering AUTH with `535` (`-u u:p --mail-from a@b --mail-rcpt c@d -T mail.txt smtp://127.0.0.1:<p>/h -w "%{method} %{exitcode}\n"`); an IMAP mock answering APPEND or LOGIN with `NO` (`-u u:p -T mail.txt imap://127.0.0.1:<p>/INBOX`); an IMAP greeting `* BYE`.
- **Expected (System32 curl 8.23.0):** `PUT/7` for every `-T` URL (`PUT/23` for file), `POST`, `HEAD`; the mock failures print `PUT 67`, `PUT 25` and `PUT 8`.
- **Actual (.NET):** `GET/7` (`GET/23`), `GET`, `GET`; `GET 67`, `GET 25`, `GET 8`. Successful uploads (PUT), failures after MAIL FROM (`PUT 55`) and `-X FOO` are already right.
- **Likely location:** `CommandLine/Output/Curl.Output.UnitLibrary/WriteOutTransferInfo.cs:45`, `EffectiveMethod = report.Method ?? "GET"`: a failure report carries no `Method`; derive the fallback from the options (upload → PUT, `-d`/`-F` → POST, `-I` → HEAD, `-X` value).
- **Acceptance check:** the repros print `PUT/7` (`PUT/23` for file), `POST` and `HEAD`, and the mock failures print `PUT 67`, `PUT 25` and `PUT 8`.

### STD-388: IMAP `-T` together with `-X` (for example `-X APPEND` or `-X FOO`) uploads and exits 0; curl never sends the message and times out

- **Severity:** Low · **Confidence:** Confirmed (Dovecot 2.4.5 twice, a mock, WSL 8.18 and byo-curl 8.23.0) · **Area:** IMAP APPEND
- **Server:** `dovecot/dovecot:2.4.5` with `USER_PASSWORD=pass` (user `alice`), after `curl -u alice:pass -X 'CREATE xbox' imap://127.0.0.1:<p>/`.
- **Repro:** `curl -m 8 -sS -u alice:pass -T m1.eml -X FOO imap://127.0.0.1:<p>/xbox -w "%{exitcode} up=%{size_upload}\n"` (also with `-X APPEND`), then `curl -sS -u alice:pass -X 'STATUS xbox (MESSAGES)' imap://127.0.0.1:<p>/`.
- **Expected (System32 8.23.0, Git 8.22, WSL 8.18, byo-curl 8.23.0):** `APPEND xbox (\Seen) {43}` is sent; curl does not act on the server's `+` reply, so `curl: (28) Operation timed out after 8003 milliseconds with 0 bytes received`, `28 up=0`, and the message count does not change.
- **Actual (.NET):** the literal is sent, then LOGOUT; `0 up=43`; the message is stored (the count goes up by one).
- **Note:** this is a curl bug (it ignores `+` when a custom request is set). The port's `Documentation/Reviews/Curl-Gap-Report-2026-10-25.md` calls it "REF itself hangs; a REF fault", but no ADR records the deviation. Recording it in an ADR, as ADR-1549 did for STD-321, is an acceptable fix.
- **Likely location:** `Original/Protocols/Imap/Curl.Original.Protocol.Imap.UnitLibrary/ImapAppend.cs`.
- **Acceptance check:** an ADR records the deviation; or, if the port is made to match, the repro exits 28 with `up=0` and the count does not change.

### STD-389: POP3 URLs for different users: the port QUITs the earlier user's connection; curl keeps it and reuses it

- **Severity:** Low · **Confidence:** Confirmed (Windows twice, Linux once; WSL 8.18 agrees with System32) · **Area:** POP3 connection reuse (IMAP and SMTP already match)
- **Mock:** a POP3 server: greeting `+OK mock <1.2@x>`; CAPA `USER` / `SASL PLAIN LOGIN`; `AUTH PLAIN` answered `+ ` then `+OK`; RETR returns a short message ending `.\r\n`; QUIT answered `+OK`; it logs each connection and its commands.
- **Repro:** `curl -sS "pop3://u:p@127.0.0.1:<p>/1" "pop3://v:q@127.0.0.1:<p>/3" "pop3://u:p@127.0.0.1:<p>/4" -o NUL -o NUL -o NUL -w "%{num_connects} "`
- **Expected (System32 curl 8.23.0):** `1 1 0`. Two connections: conn1 logs in as u (RETR 1, later RETR 4), conn2 as v (RETR 3); both QUIT at exit.
- **Actual (.NET):** `1 1 1`. Three connections: conn1 (u, RETR 1, then QUIT before conn2 opens), conn2 (v, RETR 3, QUIT), conn3 (u again, RETR 4, QUIT). The same with `-u u:p URL1 --next -u v:q URL2`.
- **Likely location:** `Original/Protocols/Pop3/Curl.Original.Protocol.Pop3.UnitLibrary/Pop3ProtocolHandler.cs`, `ConnectAsync` (lines 183–193): the pool hands back the kept connection for the other login and the loop disposes it (sending QUIT) instead of leaving it pooled and opening a new one beside it.
- **Acceptance check:** the repro prints `1 1 0`, the mock sees two connections, and both QUITs come at the end.

---

## Part B — .NET extended protocols and extension options

Judged against the port's own documentation (`Documentation/Protocols.md`, `--extended-help`, ADRs), the relevant specs, and consistency with how the port handles original protocols. Never compared with C curl. All Part B testing in this run was on the Windows x64 build.

### EXT-177: `--oauth2-client-credentials` and `--oauth2-device` send the client secret over plain `http://`

- **Severity:** Medium (credential sent in cleartext) · **Confidence:** Confirmed (client credentials 3 runs plus an independent re-run by the orchestrator; device flow 1 run) · **Area:** extension options `--oauth2-client-credentials`, `--oauth2-device`, `--oauth2-device-url`, `--oauth2-client-secret`
- **Setup:** a plain-HTTP server on `127.0.0.1:47002` that logs each request's method, path, `Authorization` header and body (answering 400 is enough).
- **Repro:**
  - `curl -sS -m 10 --resolve tokenhost.test:47002:127.0.0.1 --oauth2-client-credentials http://tokenhost.test:47002/token --oauth2-client-id cid --oauth2-client-secret CSECRET1 https://example.invalid/x -o out`
  - `curl -sS -m 10 --resolve tokenhost.test:47002:127.0.0.1 --oauth2-device http://tokenhost.test:47002/token --oauth2-device-url http://tokenhost.test:47002/device --oauth2-client-id cid --oauth2-client-secret DEVSECRET https://example.invalid/x -o out`
- **Expected:** RFC 6749 §2.3.1 and §3.2 require TLS for client password authentication and for the token endpoint. The port already refuses to send oci credentials to an `http://` token realm (exit 67). So the port should refuse before sending anything, with exit 2 or 67 and a message such as `--oauth2-client-credentials needs an https URL when a client secret is sent` (allowing a loopback IP literal is a reasonable exception).
- **Actual (.NET Windows):** the logger receives `POST /token` with `Authorization: Basic Y2lkOkNTRUNSRVQx` (`cid:CSECRET1`) and body `grant_type=client_credentials` in cleartext, and `POST /device` with `Authorization: Basic Y2lkOkRFVlNFQ1JFVA==`. The run then exits 8 (`The token endpoint gave an answer curl cannot use: 400 Bad Request`) only because the server sends no token.
- **Likely location:** `Extended/Features/OAuth2/Curl.Extension.OAuth2.UnitLibrary/Options/OAuth2Configuration.cs` (line 73 accepts "an http or https URL"), and the flow clients under `Flows/` and `Http/`. ADR-1075 says nothing about plain-HTTP endpoints.
- **Acceptance check:** both repros exit 2 or 67 before any request, and the logger records nothing; the same commands with `https://` endpoints still send their request.

### EXT-178: `--cache-dir` serves a response fetched with `-k` to a later request that verifies TLS

- **Severity:** Medium (weakens security: one unverified fetch poisons the cache for verified runs) · **Confidence:** Confirmed (2 runs) · **Area:** extension option `--cache-dir`
- **Setup:** an HTTPS server on `127.0.0.1:47001` whose certificate the system does not trust; it answers every GET with 200 and `Cache-Control: max-age=600`.
- **Repro:**
  1. `curl -sS --cache-dir cdk -k https://127.0.0.1:47001/cache/k1 -w " [%{exitcode}]\n"`
  2. `curl -sS --cache-dir cdk https://127.0.0.1:47001/cache/k1 -w " [%{exitcode}]\n"`
  3. Control without the cache: `curl -sS https://127.0.0.1:47001/cache/k1`
- **Expected:** step 2 does not trust the server, so it must not be answered with content fetched over an unverified connection. ADR-1541 keys entries on how a request is authenticated; a response obtained with certificate checking off should not be served to a request that has it on. Step 2 should fail as the control does: `curl: (60) schannel: SEC_E_UNTRUSTED_ROOT`, exit 60.
- **Actual (.NET Windows):** step 2 prints step 1's body, exit 0, and the server is not contacted. A single `-k` run (for example through an attacker's proxy) poisons the cache for later verified runs until `max-age` expires. ADR-1069, ADR-1020 and ADR-1541 do not mention `-k`.
- **Likely location:** `Extended/Features/HttpCache/Curl.Extension.HttpCache.UnitLibrary/HttpCacheTransferHook.cs` and `CacheableRequest.CredentialMaterialOf`: add the TLS trust settings (`-k`/`--insecure`, `--cacert`, `--capath`, `--pinnedpubkey`, `--proxy-insecure`) to the key material, or do not store responses fetched with `-k`.
- **Acceptance check:** step 2 exits 60 and does not print step 1's body; repeating step 1 still hits the cache.

### EXT-179: `--cache-dir` reuses a response fetched with an API-key header for a request with a different key

- **Severity:** Medium (weakens security: a wrong or missing key gets another key's response) · **Confidence:** Confirmed (2 runs) · **Area:** extension option `--cache-dir`
- **Setup:** an HTTPS server on `127.0.0.1:47001` trusted via `--cacert ca.pem` that answers every GET with 200, `Cache-Control: max-age=600` and a body naming a hit counter.
- **Repro:**
  1. `curl -sS --cache-dir cdk --cacert ca.pem --ssl-no-revoke -H "X-Api-Key: alicekey" https://127.0.0.1:47001/cache/a1`
  2. `curl -sS --cache-dir cdk --cacert ca.pem --ssl-no-revoke -H "X-Api-Key: WRONG" https://127.0.0.1:47001/cache/a1`
  The same happens with `Ocp-Apim-Subscription-Key`.
- **Expected:** ADR-1541's stated consequence is that "a response is reused only for a request with the same credentials". An API-key header is the credential for many HTTP APIs, so step 2 should miss the cache and reach the origin (which would refuse the wrong key).
- **Actual (.NET Windows):** step 2 prints step 1's body (the same hit counter), exit 0; the origin never sees the wrong key. ADR-1541 keys only on `-u`, URL user info, `Authorization`, `--oauth2-bearer` and `--aws-sigv4` (cookies are left out by design): this is a gap in that list, not a regression.
- **Likely location:** `CacheableRequest.CredentialMaterialOf` (HttpCache): key on every `-H` request header except a short list of known non-credential headers, or at least on known API-key headers (`X-Api-Key`, `Api-Key`, `Ocp-Apim-Subscription-Key`, `X-Auth-Token`, …). Alternatively ADR-1541 states the limit and `--cache-dir`'s help text warns about it.
- **Acceptance check:** step 2 reaches the origin (its hit counter increases); repeating step 1 hits the cache.

### EXT-180: s3, gs, az and abfss downloads accept content that contradicts the hash the service declares

- **Severity:** Medium (silent wrong result, exit 0) · **Confidence:** Confirmed (2 runs per scheme) · **Area:** s3, gs, az, abfs/abfss downloads
- **Setup:** an HTTPS mock on `127.0.0.1:47001` (trusted via `--cacert ca.pem --ssl-no-revoke`, written below as `TLS`) that answers `GET …/badmd5` with the 17-byte body `tampered-content\n`, while declaring the hash of `original-content\n` in `Content-MD5`, `x-goog-hash: md5=…`, `x-ms-blob-content-md5`, `x-amz-checksum-sha256` and `ETag: "<md5 hex>"`.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:47001 curl -sS TLS s3://bkt/badmd5 -o o.bin -w "%{exitcode}\n"`
  - `STORAGE_EMULATOR_HOST=https://127.0.0.1:47001 curl -sS TLS gs://bkt/badmd5 -o o.bin -w "%{exitcode}\n"`
  - `curl -sS TLS az://127.0.0.1:47001/acct/ctr/badmd5 -o o.bin -w "%{exitcode}\n"`
  - `curl -sS TLS --connect-to acct.dfs.core.windows.net:443:127.0.0.1:47001 abfss://fs@acct/badmd5 -o o.bin -w "%{exitcode}\n"`
- **Expected:** the port refuses mismatched content for oci (ADR-1206: exit 8, `The pulled content does not match its digest`) and for `--checksum` and `--content-digest`. A storage download whose body contradicts the service's own declared MD5, CRC or SHA should fail the same way (exit 8, or 61) and leave no file; these headers are how gsutil, azcopy and the AWS SDKs detect corruption. If not checking is intended, the help text should say that downloads are not verified.
- **Actual (.NET Windows):** exit 0 on all four schemes, and `o.bin` holds the 17 tampered bytes. The storage sources never read these headers.
- **Likely location:** `S3Operations.ReadObjectAsync` / `CopyAsync` (`Extended/Protocols/S3/…/Client/S3Operations.cs`), `GcsOperations.cs`, `AzureBlobOperations.cs`, `AzureDataLakeOperations.cs`.
- **Acceptance check:** each repro exits 8 (or 61) with a message naming the mismatch and leaves no `o.bin`; the same object with a matching header exits 0.

### EXT-181: amqp:// publish that the broker refuses exits 0 and the message is lost

- **Severity:** Medium (silent data loss, exit 0) · **Confidence:** Confirmed (3 runs) · **Area:** amqp/amqps (AMQP 0-9-1)
- **Setup:** `rabbitmq:4.4.0-alpine` with a user `rev`/`revpw` that has full permissions on `/`, and the policy `rabbitmqctl set_policy lim '^lim$' '{"max-length":1,"overflow":"reject-publish"}' --apply-to queues` (queue `lim` declared).
- **Repro:** `for i in 1 2 3; do curl -sS -m 10 -u rev:revpw "amqp://127.0.0.1:5672/%2f/lim" -d m$i -w "[%{exitcode}]\n"; done`, then `rabbitmqctl list_queues name messages`.
- **Expected:** `Documentation/Protocols.md` and `--extended-help` say `-d` publishes the data; a publish the broker rejects is not published and should fail. The port's own amqp1:// does this against the same queue: `curl: (55) AMQP 1.0 message rejected: amqp:resource-limit-exceeded: queue 'lim' exceeded maximum length`, exit 55. AMQP 0-9-1 gives the same information through publisher confirms (`confirm.select`, then `basic.ack` / `basic.nack`) and the `mandatory` flag (`basic.return` for an unroutable message).
- **Actual (.NET Windows):** all three runs print `[0]`; the queue holds 1 message (`m1`); `m2` and `m3` were dropped without any report.
- **Likely location:** `Extended/Protocols/Amqp0/Curl.Extended.Protocol.Amqp0.UnitLibrary/Client/Amqp0ClientFlow.cs` (around line 126, `Amqp0BasicPublish`: nothing confirms the publish). ADR-1060 covers the publish path.
- **Acceptance check:** the repro prints `[0]` for `m1` and exit 55 (or another non-zero code) with a message naming the rejection for `m2` and `m3`; a publish to a queue with room still exits 0.

### EXT-182: stomp:// SEND that the broker refuses exits 0 and the message is lost

- **Severity:** Medium (silent data loss, exit 0) · **Confidence:** Confirmed (3 runs) · **Area:** stomp/stomps
- **Setup:** the RabbitMQ broker and `lim` policy of EXT-181 with the `rabbitmq_stomp` plugin enabled (port 61613); queue `lim` already holds one message.
- **Repro:** `curl -sS -m 10 -u rev:revpw "stomp://127.0.0.1:61613/amq/queue/lim" -d s1 -w "[%{exitcode}]\n"`, three times, then `rabbitmqctl list_queues name messages`.
- **Expected:** `--extended-help` says `-d` SENDs the data. STOMP 1.2 lets a client add a `receipt` header to SEND; RabbitMQ sends the RECEIPT only once the broker has confirmed the message and sends ERROR when it refuses it. The port already turns a server ERROR into a failure (exit 8 for an unknown destination), so a refused SEND should fail the same way.
- **Actual (.NET Windows):** every run prints `[0]`; the queue still holds 1 message. The client asks for a receipt only on DISCONNECT, not on SEND.
- **Likely location:** `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompClientFlow.cs` (lines 8–39). ADR-1059.
- **Acceptance check:** the repro exits non-zero (for example 55 or 8) with the broker's reason; a SEND to a queue with room still exits 0.

### EXT-183: gs exits 2 (FAILED_INIT) with no `-w` output when the server drops TLS mid-body

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** gs
- **Setup:** an HTTPS mock on `127.0.0.1:47001` (trusted via `--cacert ca.pem --ssl-no-revoke`) that answers `GET /bkt/short` with `Content-Length: 1000`, sends 100 bytes, then shuts the socket down without a TLS close_notify.
- **Repro:** `STORAGE_EMULATOR_HOST=https://127.0.0.1:47001 curl -sS --cacert ca.pem --ssl-no-revoke gs://bkt/short -o o.bin -w "rc=%{exitcode}\n"`
- **Expected:** exit 56 with the `-w` line, which is what the port does for https, s3, az and abfss on the same server: `curl: (56) schannel: server closed abruptly (missing close_notify)`, `rc=56`.
- **Actual (.NET Windows):** `curl: (2) schannel: server closed abruptly (missing close_notify)`, exit 2, no `-w` output.
- **Likely location:** `Extended/Protocols/GoogleCloudStorage/…/Client/GcsProtocolHandler.cs` and `Http/GcsHttpBodyStream.cs`: the IOException from the TLS read is not mapped to a receive error.
- **Acceptance check:** the repro prints `curl: (56) …` and `rc=56`.

### EXT-184: storage transfers that fail after writing data report `size_download=0`, and gs, az and abfss use exit 8 for a body that ends short where s3 and https use 18

- **Severity:** Low · **Confidence:** Confirmed (2 runs per scheme) · **Area:** s3, gs, az, abfs/abfss
- **Setup:** an HTTPS mock on `127.0.0.1:47001` (trusted via `--cacert ca.pem --ssl-no-revoke`, written `TLS`) that answers `GET …/shortclean` with `Content-Length: 1000` and 100 bytes, then a clean TLS close; and a listing that repeats the continuation token `same`.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:47001 curl -sS TLS s3://bkt/shortclean -o o.bin -w "rc=%{exitcode} sd=%{size_download}\n"`
  - The same with `STORAGE_EMULATOR_HOST=… gs://bkt/shortclean`, `az://127.0.0.1:47001/acct/ctr/shortclean`, and `--connect-to acct.dfs.core.windows.net:443:127.0.0.1:47001 abfss://fs@acct/shortclean`.
  - `curl -sS TLS az://127.0.0.1:47001/acct/ctr/loop/ -o l.txt -w "rc=%{exitcode} sd=%{size_download}\n"`
  - Control: `curl -sS TLS https://127.0.0.1:47001/bkt/shortclean -o o.bin -w "rc=%{exitcode} sd=%{size_download}\n"` gives `curl: (18) end of response with 900 bytes missing`, `rc=18 sd=100`.
- **Expected:** like the port's https handling, every scheme exits 18 with `sd` equal to the bytes written. The commit that fixed EXT-161 ("listings stop with exit 8 on a repeated continuation token and report written bytes") promises the byte count on the listing's exit-8 path too.
- **Actual (.NET Windows):** s3: `(18) transfer closed with 900 bytes remaining to read`, `sd=0`; gs, az, abfss: `(8) The connection closed before the response body ended.`, `sd=0`; all four leave 100 bytes in `o.bin`. The repeated-token listing gives `rc=8 sd=0` with 6–8 bytes in `l.txt`.
- **Likely location:** `S3ProtocolHandler.cs`, `GcsProtocolHandler.cs`, `AzureStorageProtocolHandler.cs` build the failure result without the bytes already reported to `ITransferProgress`; `GcsHttpBodyStream.cs` and `AzureStorageHttpBodyStream.cs` throw WeirdServerReply where S3's stream uses PartialFile.
- **Acceptance check:** every download repro gives `rc=18 sd=100`, and the listing repro gives `rc=8` with `sd` equal to the size of `l.txt`.

### EXT-185: `--cache-dir` writes s3, gs, az and oci downloads into the cache directory but never serves them

- **Severity:** Low (private object bodies are stored on disk under a key without the storage credentials) · **Confidence:** Confirmed (2 runs) · **Area:** `--cache-dir` with storage schemes
- **Setup:** the S3 mock on `127.0.0.1:47001` (trusted via `--cacert ca.pem --ssl-no-revoke`); objects under `/cc/` carry `Cache-Control: max-age=600`; first upload a 20 MB object with `-T big.bin s3://bkt/up/big`.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:47001 curl -sS --cacert ca.pem --ssl-no-revoke --cache-dir cds s3://bkt/up/big -o g.bin`, then `du -sh cds`.
  - Run `… --cache-dir cds s3://bkt/cc/y -o y.bin` twice and watch the server's request counter.
- **Expected:** ADR-1069 scopes the cache to plain HTTP GET, and the storage schemes sign their own requests outside it: they should store nothing (or, if caching them is wanted, store and serve consistently, keyed on their credentials).
- **Actual (.NET Windows):** `cds` grows by 20 MB: one `.entry` file holding the private object body. The second identical request still reaches the server (its counter goes from 15 to 16), so the entry is never used. gs, az and oci downloads write entries too. The key does not include the storage credentials (`AWS_*` environment, SAS, account key), so a later change that serves these entries would hand them to any caller.
- **Likely location:** `CacheableRequest.TargetUriOf` / `HttpCacheTransferHook.ExecuteAsync` (HttpCache) accept s3, gs, az, abfs, abfss and oci contexts.
- **Acceptance check:** after the repro, `cds` holds no entry for a storage URL; https caching is unchanged.

### EXT-186: OTel spans for storage schemes report the wrong `server.address`, `server.port=-1`, and an abfss `url.full` that drops the filesystem name

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** `--otel-endpoint` with s3 and abfss
- **Setup:** the storage mock on `127.0.0.1:47001` (trusted via `--cacert ca.pem --ssl-no-revoke`) and a plain-HTTP OTLP sink on `127.0.0.1:47002` that logs the span attributes.
- **Repro:**
  - `AWS_ENDPOINT_URL=https://127.0.0.1:47001 curl -sS --cacert ca.pem --ssl-no-revoke --otel-endpoint http://127.0.0.1:47002/v1/traces s3://bkt/k1 -o o.bin`
  - `curl -sS --cacert ca.pem --ssl-no-revoke --otel-endpoint http://127.0.0.1:47002/v1/traces --connect-to acct.dfs.core.windows.net:443:127.0.0.1:47001 abfss://myfilesystem@acct/k1 -o o.bin`
- **Expected (ADR-1134):** `server.address` and `server.port` name the server contacted (`127.0.0.1` and `47001`, or `acct.dfs.core.windows.net` and `443`). `url.full` redacts a user and password; for abfss the user-info position holds the filesystem name, which is not a credential.
- **Actual (.NET Windows):** s3: `server.address=bkt`, `server.port=-1`. abfss: `url.full=abfss://REDACTED:REDACTED@acct/k1` (it invents a password, and two filesystems give the same `url.full`), `server.address=acct`, `server.port=-1`.
- **Likely location:** `Extended/Features/OpenTelemetry/…/Otlp/OtlpHttpClientSpan.cs` (lines 39–40 use `url.Host` and `url.Port`; `RedactedUserInfo`).
- **Acceptance check:** the s3 span shows `server.address=127.0.0.1`, `server.port=47001`; the abfss span shows `server.address=acct.dfs.core.windows.net`, `server.port=443` and `url.full=abfss://myfilesystem@acct/k1`.

### EXT-187: webtransport through an HTTP proxy that resets the CONNECT-UDP tunnel exits 2 with no `-w` output

- **Severity:** Low · **Confidence:** Confirmed (4 runs) · **Area:** webtransport through a CONNECT-UDP (RFC 9298) proxy
- **Setup:** a mock HTTP proxy on `127.0.0.1:48120` that answers the CONNECT-UDP request with `HTTP/1.1 101 Switching Protocols`, `Connection: Upgrade`, `Upgrade: connect-udp`, `Capsule-Protocol: ?1`, waits 0.3 s, then closes the TCP connection with a reset (`SO_LINGER` 0).
- **Repro:** `curl -sS -m 8 -x http://127.0.0.1:48120 webtransport://127.0.0.1:48053/ -d hi -w "[%{exitcode}]\n"`
- **Expected:** exit 56 with `[56]` printed. That is what the EXT-166 fix gives coap and dns on the same reset (`curl: (56) Recv failure: Connection was reset`), and ADR-1546 treats coap, dns and webtransport alike.
- **Actual (.NET Windows):** `-v` shows `CONNECT-UDP tunnel established, response 101`, then `curl: (2) Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..`; exit 2, no `-w` output. The last report recorded exit 56 for webtransport on this reset, so this may be a regression.
- **Likely location:** `Extended/Protocols/WebTransport/Curl.Extended.Protocol.WebTransport.UnitLibrary/WebTransportProtocolHandler.cs` and `Session/WebTransportQuicDialer.cs`: the `SocketException(ConnectionReset)` that `CapsuleDatagramChannel` now raises (around line 354) is not mapped to exit 56.
- **Acceptance check:** the repro prints `curl: (56) …` and `[56]`.

### EXT-188: `--ws-repl` exits 2 with no `-w` output when the server resets the connection

- **Severity:** Low · **Confidence:** Confirmed (2 runs) · **Area:** extension option `--ws-repl`
- **Setup:** a Python WebSocket mock on `127.0.0.1:48200`. On `/rst` it completes the handshake, sends the text frame `81 05 hello`, waits 0.5 s, then closes TCP with a reset (`SO_LINGER` 0). On `/fin` it closes with a FIN instead.
- **Repro:** `(sleep 3) | curl -sS -m 10 --ws-repl "ws://127.0.0.1:48200/rst" -o out.txt -w "rc=%{exitcode}\n"`
- **Expected:** ADR-1081 ("Exit codes"): a session whose connection ends succeeds, and a receive failure is reported as `CURLE_RECV_ERROR` (56). A reset is a receive failure, so exit 56 with `rc=56`. (The `/fin` path gives `rc=0`, as documented.)
- **Actual (.NET Windows):** `curl: (2) Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..`, exit 2, no `rc=` line; `hello` is in `out.txt`.
- **Likely location:** `Extended/Features/WebSocketRepl/Curl.Extension.WebSocketRepl.UnitLibrary/Transfer/WebSocketReplTransferHook.cs` and `Session/WebSocketReplSession.cs`: the IOException from the read is not mapped.
- **Acceptance check:** the repro prints `curl: (56) …` and `rc=56`; the `/fin` path still exits 0.
