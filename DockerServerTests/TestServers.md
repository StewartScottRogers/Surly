# Test servers used by fitness reviews

This file records every Docker image the reviews use as a **test server**, why, and how to run it. Every protocol the
port supports has a row. Keep it current: when a run uses a new image, or uses one for a new reason, update this file
in the same commit as the report.

**State on 2026-11-25:** two rounds of pulling, building and smoke-testing on this machine.
- Round 1 (planned set): 48 servers, 47 pass from the Windows host; `tftpd` passes only from a client container.
- Round 2 (High-priority research candidates): 25 images, all pass (several with limits). IIS was left out: it needs
  Docker Desktop in Windows-containers mode, which stops every Linux server.
- Four images are now superseded (listed at the end). RTMP is out of scope (decided 2026-12-02), so it has no image.
- Smoke checks used reference curl or the protocol's own client, never the .NET port.

**Round 3 (2026-12-02):** research found ~82 new candidates; the 44 High rows (IIS FTP excepted) were pulled or built
and smoke-tested by 5 agents in ~45 minutes: **44 pass, 19 of them with limits, none failed.** They are folded
into the Part A / Part B tables and the pinned-images list; "Round 3 smoke results" near the end keeps the full
proof and limits for each server.

**Medium round (2026-12-04):** the Medium rows of both research lists: 68 rows smoke-tested by 5 agents, **67 Ready
(34 with limits), 1 Deferred (`--npipe`)**. See "Medium smoke results" near the end; the 🔴 markers in the two Medium
lists are historical.

## How Docker is used

- The .NET port under test is **never** run inside Docker. It runs on the Windows host (`curl.exe`) and in WSL Ubuntu
  (the Linux build), next to the reference curls.
- Docker only supplies **real protocol servers**. Python mocks can return any reply, including malformed ones, which is
  needed for edge cases. A real server checks that the port interoperates with real software: real password checking,
  real SASL, real wire formats.
- Each review agent names its containers with its own agent ID prefix (for example `d6-dovecot`), maps ports only inside
  its assigned port range bound to `127.0.0.1`, and removes only its own containers when it finishes, with
  `docker rm -fv <name>` so their anonymous volumes go too (plus any named volume it created). Containers are
  never left running. Images stay cached.
- Both reference clients reach `127.0.0.1`-bound container ports: Git for Windows curl directly, WSL curl too
  (re-checked 2026-11-25: HTTP 200 from WSL).
- Docker Desktop is at `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe`. Start it before launching agents.
  Docker Hub is used anonymously (100 pulls an hour); that was enough for both rounds.
- Configs, Dockerfiles and run notes live in [`docker/`](docker/), one folder per server. TLS keys are never committed:
  run `docker/gen-test-certs.sh` first (it writes the certificates for coredns, unbound, docker-auth, maddy, sftpgo,
  dnsdist/dnsproxy and haproxy).
- Run commands in Git Bash need `MSYS_NO_PATHCONV=1` whenever they mount files or pass `/`-leading arguments. Discard
  output with `-o /dev/null`, never `-o NUL` (Git Bash writes a real file named `nul`). Two more traps (2026-12-02):
  `wsl curl … -o /dev/null` **without** `MSYS_NO_PATHCONV=1` also writes `nul` (Git Bash rewrites the path for
  `wsl.exe`); and Git for Windows curl's `-o /dev/null` **with** `MSYS_NO_PATHCONV=1` exported fails with exit 23. Set
  the variable per command, only for `wsl`/`docker` calls, or use `-o /dev/null` via `wsl -e`.
- `wsl.exe` turns some curl exit codes into its own (curl 67 came back as 127 `WSL_E_USER_NOT_FOUND`). Read the real
  code with `wsl -e sh -c 'curl …; echo rc=$?'`.

## Colour key for images

| Marker | Meaning |
|---|---|
| 🟢 | Downloaded from a registry, pinned, smoke-tested on this machine (2026-11-25 or 2026-12-02). |
| 🔵 | Built locally from `docker/<name>/` (tag `curlreview/<name>:1`), smoke-tested on this machine (2026-11-25 or 2026-12-02). |
| 🔴 | Not downloaded: a candidate a run would have to pull first. |
| ⚪ | Local or unknown origin: on the machine but not pulled by a review. |

Re-check markers with `docker images` whenever this file is updated.

## Status key

| Status | Meaning |
|---|---|
| Ready | Pulled or built, pinned, and smoke-tested. |
| Ready (limits) | Smoke-tested, but with a limitation stated in the comment. |
| Deferred | Deliberately not downloaded; the comment says why. |
| Mock only | A Python mock stays the primary server; the comment says why. |
| No server | The protocol needs no network server. |

## What the reference clients cannot do (learned while smoke-testing)

- **Windows' own curl 8.23.0** (`C:\Windows\System32\curl.exe`, Schannel, WinLDAP, a Unicode build) has been the
  primary Windows reference since the port retargeted to 8.23.0 (ADR-1528; first used 2026-12-04). It has **no brotli,
  zstd, libssh2 (scp/sftp), PSL, NTLM, HTTP/2 or HTTP/3**: use Git for Windows curl for brotli, zstd, scp/sftp, PSL
  and NTLM, and winget curl for HTTP/2 and HTTP/3 (next entries); judge every difference from 8.23 against curl 8.23.0
  in `i81b4u/byo-curl:8.23.0-2026120101`. It also cannot use PFX client
  certificates on this machine (`SEC_E_UNKNOWN_CREDENTIALS`, exit 35).
- **Git for Windows curl 8.22.0** is a debug build (stderr starts with `WARNING: this libcurl is Debug-enabled`; ignore
  it when diffing) and has **no HTTP/2 and no HTTP/3**. HTTP/2 comparisons, and DoH against HTTP/2-only servers
  (unbound, dnsdist), must use WSL curl.
- **winget curl 8.18.0** (`%LOCALAPPDATA%\Microsoft\WinGet\Links\curl.exe`; LibreSSL 4.2.1, nghttp2, ngtcp2, nghttp3)
  is the only Windows curl with **HTTP/2 and HTTP/3** (2026-12-10 review). It is 8.18, so confirm each difference
  against curl 8.23.0 in byo-curl. Windows HTTP/3 errors (e.g. exit 56 for a UDP port with nothing listening) should be
  judged against it, not against Linux curl.
- **byo-curl reaching Windows-host mocks:** `--add-host host.docker.internal:host-gateway` works; `--network host`
  does not (2026-12-10 review).
- **Git for Windows curl cannot do Digest SHA-256** (exit 94): Schannel builds hand Digest to Windows SSPI, which has
  no SHA-256. Use WSL curl as the reference for SHA-256 Digest.
- **Git for Windows curl run from Git Bash sends non-ASCII arguments in the ANSI code page** (`jörg` arrives as
  `j�rg`). Send UTF-8 mail addresses and user names from WSL.
- **`--haproxy-clientip`:** the two reference curls write different destination addresses into the PROXY header
  (Git for Windows: the client IP; WSL: 127.0.0.1). Compare only the source address.
- **WSL curl 8.18** has no HTTP/3. Neither host reference speaks HTTP/3. Since 2026-12-02 two container clients do:
  🟢 `i81b4u/byo-curl:8.23.0-2026120101` (HTTP/3 + ECH) and 🔵 `curlreview/curl-fedora:1` (curl 8.21, HTTP/3, no
  ECH). Run them on the server's Docker network or against `host.docker.internal`.
- **Neither reference curl has FTP Kerberos**: curl 8.17 removed it (`--krb is deprecated and has no function
  anymore`, then 530). Judge the port's `--krb` against MIT `gssftp` and RFC 2228 (`curlreview/gssftpd:1`).
- **Git for Windows NTLM (SSPI) cannot log in to Cyrus or Exim** (0x80090302 / exit 94: their NTLM challenge has no
  target info). Use WSL curl as the NTLM reference for IMAP/POP3/SMTP. C curl has no SCRAM at all.
- **Git for Windows curl (WinLDAP)** needs `-u DN:pw` or `-u ":"` (without it, it tries a Negotiate bind → 38) and has
  no StartTLS (exit 4). Neither reference curl sends the LDAP paged-results control.
- **WSL curl 8.18 treats a mid-body HTTP/2 RST_STREAM(NO_ERROR) as a clean end** (exit 0, truncated body). Compare the
  port's behaviour with that, not with "must fail".
- **Digest `auth-int` with a request body**: C curl hashes an empty body, so the server answers 401. Git for Windows
  curl cannot do `auth-int` at all (exit 94).
- **C curl's command line can only send RTSP OPTIONS** (`-X DESCRIBE` still sends OPTIONS). RTSP comparisons with the
  reference are limited to OPTIONS.
- **curl's SMB is SMB1 only**: Samba needs `server min protocol = NT1` (and `ntlm auth = yes`).
- **libssh2 (both reference curls)** answers a keyboard-interactive round only when it has exactly one prompt; a round
  with two prompts gets empty answers. Git for Windows curl's libssh2 (WinCNG) also cannot negotiate OpenSSH 10's key
  exchanges; the OpenSSH images use `10-wincng-kex.sh` to re-enable the older DH exchange (SFTPGo needs no workaround).
  libssh2 1.10 key logins (SHA-1 signatures) are refused by OpenSSH 10.
- **Schannel** needs `--ssl-no-revoke` for Caddy's internal CA (it publishes no CRL or OCSP).
- **C curl cannot drive the Autobahn WebSocket suite** (it does not echo frames); the full suite is for the port's
  `--ws-repl` (Part B).

## Part A: protocols C curl supports

| Protocol | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| dict | Ready | 🔵 `curlreview/dictd:1` (dictd 1.13.0 + dict-jargon) | `dictd` | `d:`, `m:`, `show:db` pass. The banner includes the hostname: pin `--hostname dictd` before diffing. |
| file | No server | — | — | Local files only. |
| ftp | Ready | 🔵 `curlreview/vsftpd:1`; 🟢 `stilliard/pure-ftpd:bookworm-1.0.50`; 🟢 `drakkan/sftpgo:v2.7.6-alpine` | `vsftpd`, `sftpgo` | Three FTP implementations. vsftpd: passive range must use the same port numbers inside and outside. |
| ftp `--krb` | Ready (limits) | 🔵 `curlreview/gssftpd:1` (MIT krb5-appl 1.0.3) + 🔵 `curlreview/krb5-kdc:1` | `gssftpd` | RFC 2228 ADAT, PROT P/S/C proven with MIT `gssftp`. **No reference curl has `--krb`** (removed in 8.17): judge the port against `gssftp` and RFC 2228. Plain login also works (`FTPD_OPTS="-l -d"`). |
| ftps | Ready | 🔵 `curlreview/vsftpd:1` (`FTPS=required`); 🟢 `drakkan/sftpgo:v2.7.6-alpine` | `vsftpd`, `sftpgo` | vsftpd: explicit AUTH TLS with `require_ssl_reuse=YES` (`--no-sessionid` fails with exit 18). SFTPGo adds **implicit FTPS** (port 990 style). |
| gopher | Ready | 🔵 `curlreview/gopher:1` (Gophernicus 3.1.1); 🔵 `curlreview/geomyidae:1` (geomyidae v0.99) | `gopher`, `geomyidae` | Menu, text and directory selectors pass. `GOPHER_HOST`/`GOPHER_PORT` set the address written in menus. geomyidae adds `.gph` menus and type-7 CGI search; set `GPORT` to the published port. |
| gophers | Ready | 🔵 `curlreview/geomyidae:1` (native TLS, libretls); 🔵 `curlreview/gopher:1` behind 🟢 `haproxy:3.2.27-alpine` | `geomyidae`, `gopher`, `haproxy` | geomyidae serves plain and TLS gopher on one port: `-k gophers://` passes on both reference curls (no `-k` → 60). The HAProxy pairing is not yet smoke-tested. |
| http | Ready | 🟢 `nginx:1.30.8-alpine`; 🟢 `httpd:2.4.71-alpine`; 🟢 `mccutchen/go-httpbin:2.26.0`; 🔵 `curlreview/lighttpd:1`; 🟢 `traefik:v3.8.0` + 🟢 `traefik/whoami:v1.12.0`; 🟢 `sharat87/httpbun:e6260370…` | `nginx`, `lighttpd`, `traefik`, `httpbun` | go-httpbin: Digest SHA-256 (WSL curl only), chunked trailers, `/drip`, redirects, cookie round trips, gzip/deflate; no brotli or zstd. **lighttpd: Digest SHA-512-256, SHA-256 and `userhash`** (several algorithms in one 401), br, zstd, client certs. **traefik: gzip/br/zstd chosen by q-value.** **lighttpd HTTP/2 advertises `MAX_CONCURRENT_STREAMS: 8`**: `-Z` with 9+ URLs over h2 tests stream admission (2026-12-02 review). **httpbun: Digest `auth-int`** (C curl hashes an empty body, so only bodiless requests pass) and `/mix` for scripted status, headers, cookies, redirects. |
| https | Ready | 🟢 `caddy:2.11.9-alpine`; 🔵 `curlreview/lighttpd:1` (mTLS) | `caddy`, `lighttpd` | `tls internal`; HTTP/1.1, HTTP/2 and HTTP/3 pass (HTTP/3 from the container clients below). The site port must equal the published port. Its CA changes each start: copy `/data/caddy/pki/authorities/local/root.crt`. lighttpd: client cert required at the application (401) or at the handshake (refused), on two ports. |
| https with ECH | Ready (limits) | 🔵 `curlreview/ech:1` (Fedora 45, OpenSSL 4.0.3, nginx 1.30.7) | `ech` | `--ech hard` succeeds; a wrong config gets exit 101 with retry_configs; GREASE works. Use nginx mode (`ssl_ech_file`, HTTP/2, parallel); `s_server` mode serves one connection at a time. Neither host reference has ECH: compare with 🟢 `i81b4u/byo-curl` (needs `--ech ecl:`). |
| http(s) via proxy | Ready | 🟢 `ubuntu/squid:6.6-24.04_edge`; 🟢 `gogost/gost:3.3.3`; 🟢 `mitmproxy/mitmproxy:12.3.1` | `squid` | squid: Basic and Digest proxy auth. gost: **HTTPS proxy** (TLS to the proxy, `--proxy-insecure`), **HTTP/2 proxy** (`--proxy-http2`, CONNECT only: use `-p` or an https target), HTTP proxy with auth. mitmproxy: plain HTTP. squid NTLM and CONNECT not yet smoke-tested. |
| PROXY protocol | Ready | 🟢 `haproxy:3.2.27-alpine` | `haproxy` | `bind :80 accept-proxy` echoes the source: `--haproxy-protocol` and `--haproxy-clientip` pass; without the header the connection drops (exit 52). 🟢 `traefik:v3.8.0` also accepts PROXY headers (`X-Real-Ip` echoes the client IP) but does not require them. |
| SOCKS proxies | Ready | 🟢 `serjs/go-socks5-proxy:v0.0.4`; 🟢 `gogost/gost:3.3.3` | — | SOCKS5 user/password (go-socks5-proxy). SOCKS4 and SOCKS4a (gost); SOCKS4 needs an address the client can resolve. |
| ipfs / ipns | Ready | 🟢 `ipfs/kubo:v0.43.2` | — | `daemon --offline`; gateway and `curl --ipfs-gateway ipfs://<cid>` pass. |
| imap / imaps | Ready | 🟢 `dovecot/dovecot:2.4.5`; 🟢 `stalwartlabs/stalwart:v1.2.0`; 🟢 `greenmail/standalone:2.1.2` | `dovecot24`, `stalwart` | **OAuth end to end now works**: Dovecot 2.4 validates Keycloak tokens (OAUTHBEARER, XOAUTH2; userinfo mode, scope `openid`); Stalwart issues its own tokens (`get-token.sh`, no browser). Dovecot 2.4 replaces 2.3.21; its container ports are 31143/31993/31110/31995. Stalwart needs the full address as login and refuses plain AUTH without TLS. Found STD-199 and STD-200 (on 2.3.21). 🔵 `curlreview/cyrus:1` (Cyrus 3.10.2): **AUTH NTLM** (WSL curl only: Git for Windows SSPI is refused), CRAM-MD5, DIGEST-MD5, SCRAM (port only; C curl has none), imaps and STARTTLS. |
| ldap / ldaps | Ready | 🟢 `osixia/openldap:1.5.0`; 🟢 `nowsci/samba-domain:20261101025201`; 🟢 `freeipa/freeipa-server:almalinux-10-4.13.4`; 🟢 `openidentityplatform/opendj:5.2.0` | `freeipa`, `opendj` | OpenLDAP 2.4 for binds/SASL/search; Samba AD DC for Active Directory binds; FreeIPA for LDAP SASL GSSAPI (C curl's LDAP cannot do SASL binds, so GSSAPI is port-only). OpenDJ: StartTLS (`--ssl-reqd`, WSL only), a referral entry (→ exit 39), 250-entry results. WinLDAP needs `-u` and has no StartTLS. |
| mqtt | Ready | 🟢 `eclipse-mosquitto:2.1.2-alpine` | `mosquitto` | Needs `mosquitto.conf` (`listener 1883`, `allow_anonymous true`). Anonymous only so far. |
| mqtts | Ready (limits) | 🟢 `eclipse-mosquitto:2.1.2-alpine` + TLS listener; 🟢 `emqx/emqx:6.3.3` (8883) | `mosquitto` | EMQX's TLS listener uses built-in default certs. The mosquitto TLS listener was written and used on 2026-12-05: `listener 8883` with `certfile`/`keyfile` (self-signed), plus `listener 1883` with a `password_file`. |
| pop3 / pop3s | Ready | 🟢 `dovecot/dovecot:2.4.5`; 🟢 `stalwartlabs/stalwart:v1.2.0`; 🟢 `greenmail/standalone:2.1.2`; 🔵 `curlreview/cyrus:1` | `dovecot24`, `stalwart`, `cyrus` | LIST, RETR, DELE, APOP, SASL, OAuth (both). Dovecot 2.4 needs `protocols = … pop3` added. Cyrus adds **AUTH NTLM** (WSL curl only), CRAM-MD5, DIGEST-MD5, pop3s and STLS. |
| rtmp (all variants) | Out of scope | — | — | Decided 2026-12-02. C curl 8.22 (the port's target, REF1) has no RTMP: curl removed librtmp support, and only the older WSL curl 8.18 lists `rtmp`. The port's `Product-Overview.md` excludes it on purpose. Both builds already agree: `rtmp://…` exits 1 `Protocol "rtmp" not supported`, and `--proto rtmp` / `--proto-redir =rtmp` give the same `unrecognized protocol` error. Never compare against WSL curl's RTMP. |
| rtsp | Ready (limits) | 🟢 `bluenviron/mediamtx:1.21.4-ffmpeg`; 🔵 `curlreview/live555:1` (livemedia-utils 2026.11.22) | `live555` | mediamtx publishes a test stream itself (`runOnInit` ffmpeg). live555 is the second implementation: interleaved RTP over TCP, GET_PARAMETER, RTSP over HTTP (proven with its own `openRTSP`). Reference curl can only send OPTIONS. |
| scp | Ready | 🟢 `linuxserver/openssh-server:10.3_p1-r2-ls244`; 🔵 `curlreview/asyncssh:1` | `openssh-server`, `asyncssh` | Password and key login. Needs `10-wincng-kex.sh` for Git for Windows curl. Run wrong-password checks from a folder with no `./id_rsa`. asyncssh also serves SCP. |
| sftp | Ready | 🟢 `atmoz/sftp:alpine@sha256:c5fb9e4b…`; 🟢 `linuxserver/openssh-server`; 🟢 `drakkan/sftpgo:v2.7.6-alpine`; 🔵 `curlreview/asyncssh:1` (asyncssh 2.24.2) | `atmoz-sftp`, `sftpgo`, `asyncssh` | SFTPGo is a second SSH stack (Go, not OpenSSH) with a keyboard-interactive hook (two rounds of one prompt). Its first connection once failed with libssh2 -8; ~40 later ones passed. asyncssh is a third stack with exact keyboard-interactive control (1 or 2 prompts) and selectable host-key types for `--hostpubsha256`/`--hostpubmd5`. Its full server-sig-algs list crashes WSL libssh2 1.11.1 (`-e SIGALGS=` brings it back as a robustness case); Git for Windows needs `HOSTKEY=rsa`. |
| smtp / smtps | Ready | 🟢 `greenmail/standalone:2.1.2`; 🟢 `axllent/mailpit:v1.34.0`; 🟢 `boky/postfix:5.2.1-alpine`; 🟢 `foxcpp/maddy:0.9.8`; 🟢 `stalwartlabs/stalwart:v1.2.0`; 🔵 `curlreview/exim:1` (Exim 4.98.2) | `postfix`, `maddy`, `stalwart`, `exim` | GreenMail: delivery. mailpit: capture. Postfix: rejects one recipient (`--mail-rcpt-allowfails`). maddy: **SMTPUTF8, CHUNKING, SIZE** (not BINARYMIME); curl sends `SMTPUTF8` for a UTF-8 recipient. Stalwart: submission with OAuth. Exim: **AUTH NTLM** (WSL curl only; Git for Windows → 94), CRAM-MD5, smtps, STARTTLS. Without a URL path curl sends `EHLO <upload file name>`. |
| telnet | Ready | 🔵 `curlreview/telnetd:1` (BusyBox telnetd); 🔵 `curlreview/inetutils-telnetd:1` (inetutils 2.6) | `telnetd`, `inetutils-telnetd` | BusyBox: login mode needs paced input; the no-login variant (`-l /bin/sh`) is deterministic for Windows tests. inetutils: **`-t TTYPE`, `XDISPLOC`, `NEW_ENV` have visible effects** (TERM, DISPLAY, env vars); only variables listed in `ACCEPT_ENV` pass (Debian's CVE-2026-24061 fix). |
| tftp | Ready (limits) | 🔵 `curlreview/tftpd:1` (tftp-hpa) | `tftpd` | Passes only from a client container on the same network: Docker Desktop does not route TFTP's new-port replies back to the Windows host. Keep the Python TFTP server for host tests. |
| ws | Ready | 🟢 `jmalloc/echo-server:v0.3.7`; 🟢 `crossbario/autobahn-testsuite:25.10.1` | `autobahn` | echo-server sends a greeting frame first. **`-T` uploads of 1–5 MB** to echo-server, or to a host Python `websockets` echo, exercise send/receive interleaving under back-pressure (found STD-422 on Windows, 2026-12-10). Autobahn serves ~500 conformance cases (for the port's `--ws-repl`, Part B); its container port must equal the published port. 1.5 GB on disk. |
| wss | Ready | 🟢 `jmalloc/echo-server:v0.3.7` behind 🟢 `haproxy:3.2.27-alpine` | `haproxy` | TLS termination proven with both reference curls (`-k`). |

### Shared infrastructure for Part A

| Purpose | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| Fault injection (any TCP protocol) | Ready (limits) | 🟢 `ghcr.io/shopify/toxiproxy:2.13.0` | — | REST-controlled proxy. `limit_data` → exit 18, `reset_peer` → exit 52, `latency` + `--max-time` → exit 28. A mid-body reset (exit 56) was not reproduced. |
| Kerberos / Negotiate / GSSAPI | Ready | 🟢 `freeipa/freeipa-server:almalinux-10-4.13.4`; 🔵 `curlreview/krb5-kdc:1`; 🟢 `nowsci/samba-domain` | `freeipa`, `krb5-kdc` | FreeIPA: `curl --negotiate -u :` gets 200 + session cookie over SPNEGO, 401 without a ticket; LDAP GSSAPI bind needs `-N`. Needs `--privileged`; first start ~7 min. |
| HTTP NTLM and Negotiate on Linux (IIS stand-in) | Ready (limits) | 🔵 `curlreview/apache-gssapi:1` (Apache + mod_auth_gssapi 1.6.4 + gss-ntlmssp 1.3.2 built from source) with 🔵 `curlreview/krb5-kdc:1` | `apache-gssapi` | Sends both `WWW-Authenticate: Negotiate` and `NTLM`. Kerberos `--negotiate` (Linux curl) 200; **Git for Windows curl `--ntlm` (SSPI) 200**, wrong password 401. Limits: curl's own NTLM (Linux builds) is refused at the type-3 message (gss-ntlmssp decode, undiagnosed; type-1 needed a small source patch); Windows `--negotiate`/`--anyauth` with user:password fail client-side (`SEC_E_NO_CREDENTIALS`, non-domain PC). Details in `docker/apache-gssapi/README.md`. |
| OCSP / CRL / AIA responders | Mock only | — | — | Python responders give exact control over every revocation edge case (found STD-196, STD-197). |
| DNS for `--doh-url`, `--resolve` | Ready | 🟢 `coredns/coredns:1.15.0`; 🟢 `adguard/dnsproxy:v0.86.0`; 🟢 `technitium/dns-server:15.6.2` | `coredns`, `technitium` | All three serve DoH over HTTP/1.1, so they work with Git for Windows curl. Technitium also serves DoH over plain HTTP once `setup.sh` opens its ACL. |
| HTTP/3 and ECH reference clients | Ready | 🟢 `i81b4u/byo-curl:8.23.0-2026120101@sha256:cfbea717…`; 🔵 `curlreview/curl-fedora:1` | `byo-curl`, `curl-fedora` | Container clients, run on the server's network or against `host.docker.internal`. byo-curl: curl 8.23, HTTP/3, ECH, libssh (one-person build). Fedora: curl 8.21, HTTP/3, no ECH. |
| HTTP/2 misbehaviour | Ready (limits) | 🔵 `curlreview/h2-negative:1` (grpc `test/http2_test`) | `h2-negative` | GOAWAY between requests, RST_STREAM after headers or mid-data, MAX_CONCURRENT_STREAMS=1, padding. h2c with a gRPC-framed POST; compare with WSL curl (exit 0 and a truncated body on RST NO_ERROR). |
| Malformed TLS servers | Ready (limits) | 🟢 `ghcr.io/tls-attacker/tlsanvil:v1.7.1@sha256:7137ab5b…` | `tlsanvil` | 452 RFC-derived handshakes. `trigger.sh` calls the host `trigger-listener.py`, which starts the client: run once with reference curl, once with the port, diff `report.json`. A full run is long; stop the listener by PID. |
| `--aws-sigv4` beyond S3 | Ready (limits) | 🟢 `motoserver/moto:5.2.6@sha256:344e076f…` | `moto` | STS and SQS check signatures: wrong secret → 403 `SignatureDoesNotMatch`. Set `INITIAL_NO_AUTH_ACTION_COUNT` to the setup calls. The region is not checked. |

## Part B: extended protocols (only in the .NET port)

| Protocol | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| amqp / amqps | Ready | 🟢 `rabbitmq:4.4.0-alpine` | — | AMQP 0-9-1 and 1.0 share port 5672 in 4.x. Queues must be durable. |
| amqp1 / amqp1s | Ready | 🟢 `rabbitmq:4.4.0-alpine`; 🟢 `apache/activemq-artemis:2.44.0-alpine` | `artemis` | Artemis AMQP smoke uses its own CLI. No TLS configured. |
| az / abfs / abfss | Ready (limits) | 🟢 `mcr.microsoft.com/azure-storage/azurite:3.38.0`; 🟢 `floci/floci-az:0.17.0` | `azurite` | Azurite: blobs with Shared Key. floci-az: the **Data Lake (dfs) endpoint** — filesystem/dir/file create, append, flush, read, list, rename, ACLs — but only with `Host: {account}.dfs.core.windows.net` (path style returns 501), and it **never checks signatures**. Use it for abfs paths, not for signing. The port's abfss is always HTTPS: put 🟢 `ghostunnel/ghostunnel:v1.11.5-alpine` in front of floci-az (2026-12-05). Azurite needs `--cert/--key` for the port's az (always HTTPS). |
| coap / coaps | Ready | 🔵 `curlreview/coap:1` (libcoap 4.3.4) | `coap` | Plain, PSK (`curl`/`secretPSK`) and certificate coaps over UDP and TCP pass. Cert generated at build time. No RPK. |
| dns | Ready | 🟢 `coredns/coredns:1.15.0`; 🟢 `klutchell/unbound:1.26.2`; 🟢 `powerdns/dnsdist-20:2.0.11`; 🟢 `adguard/dnsproxy:v0.86.0`; client 🟢 `cznic/knot:v3.6.2` | `coredns`, `unbound`, `dnsdist`, `dns-review` | **DNS over QUIC now has two servers** (dnsdist, dnsproxy), plus DoH3. dnsdist's DoH is HTTP/2 only (505 for HTTP/1.1) and its backend must be an IP; dnsproxy needs `--entrypoint /opt/dnsproxy/dnsproxy`. `kdig +quic/+tls` is the DoQ/DoT client. 🟢 `technitium/dns-server:15.6.2` (`docker/technitium`, `setup.sh`): DoT, DoQ, DoH over HTTP/1.1 and HTTPS in one server; DoQ from the host needs `--network host`; DoH3 enabled but untested. |
| gs | Ready (limits) | 🟢 `fsouza/fake-gcs-server:1.56.1`; 🟢 `floci/floci-gcp:0.13.0` | — | fake-gcs: JSON API. floci-gcp: **XML API PUT/GET/list/DELETE** (path style; create the bucket via JSON). Neither checks GOOG4-HMAC signatures. |
| grpc / grpcs | Ready | 🟢 `ghcr.io/stefanprodan/podinfo:6.17.0` + client 🟢 `fullstorydev/grpcurl:v1.9.3-alpine` | `podinfo`, `gripmock`, `connect-demo` | **Reflection v1** proven (a hand-built v1 request returns all 12 services), health, any status code (CamelCase names), deadlines, metadata echo. Plaintext only. Replaces grpcbin. **grpcs natively:** 🟢 `ghcr.io/bavix/gripmock:3.23.8` (`docker/gripmock`): TLS and mTLS, reflection v1, YAML-scripted statuses, streams and deadlines; one container is plaintext or TLS, not both. 🔵 `curlreview/connect-demo:1` (`docker/connect-demo`) is a native Connect + gRPC server (see `--connect-rpc`). |
| kafka / kafkas | Ready | 🟢 `apache/kafka:4.4.0`; 🟢 `redpandadata/redpanda:v26.3.1`; 🟢 `apache/kafka:3.9.0` | `kafka`, `kafka-oauth` | Kafka 4.4 dropped Fetch v0–3 (Produce 0–13, Fetch 4–18, Metadata 0–13). Redpanda (C++, BSL) advertises lower maxima (Produce ≤10, Fetch ≤16). `kafka_meta.py` prints a broker's ApiVersions. 🟢 `quay.io/strimzi/kafka:1.3.1-0-kafka-4.3.0` (`docker/kafka-oauth`): **SASL OAUTHBEARER** validated against Keycloak's JWKS; wrong secret and unsecured tokens refused. TLS and SASL_SSL PLAIN tried 2027-01-01; no SCRAM configured yet. |
| mcp / mcps / mcp+stdio | Ready | 🔵 `curlreview/mcp:1` (server-everything 2.3.1); 🟢 `springdocdemos/demo-spring-boot-mcp:fbdd92b9…` + `…-authorization-server:` same SHA; 🔵 `curlreview/mcp-conformance:1` | `mcp`, `spring-mcp`, `mcp-conformance` | server-everything: Streamable HTTP initialize and tools/call pass; non-localhost `Origin` gets 403. Spring (Java SDK): **`/mcp` behind OAuth2** (401 with `resource_metadata`, token → tools/call); fetch the token with `--connect-to` so `iss` matches. Conformance harness (0.1.16): 26 client scenarios incl. OAuth; for the port run it with `npx` on the host. No TLS anywhere. |
| memcached / memcacheds | Ready | 🟢 `memcached:1.6.39` | — | Added 2026-12-30: text protocol commands, storage options, refusals. Run plain only; TLS tried 2027-01-01 (`-Z`); a login not tried. |
| mqtt5 / mqtt5s / mqtt5+ws | Ready | 🟢 `eclipse-mosquitto:2.1.2-alpine`; 🟢 `emqx/emqx:6.3.3` | `mosquitto` | EMQX: MQTT 5 user properties pass; WebSocket upgrade passes, MQTT-over-WS transfer not yet. **mosquitto with `password_file`, an `acl_file` (`topic read ro/#`) and a `protocol websockets` listener** (2026-12-10): a publish to a read-only topic is denied by the broker, which tests refused-publish handling over mqtt5 and mqtt5+ws (EXT-194). |
| nats / natss | Ready | 🟢 `nats:2.15.3-alpine` + client 🟢 `natsio/nats-box:0.20.2` | — | Token auth. |
| oci | Ready | 🟢 `registry:2.8.3`; 🟢 `cesanta/docker_auth:1.14.0` | `docker-auth` | Token auth (`admin`/`reviewpass` all, `reader`/`readpass` pull only). Rewrite the token realm URL in `registry-config.yml` when ports change. Manifest GETs need the OCI media type in `Accept`. Give docker_auth a `server.certificate`: the port refuses to send credentials to an `http://` token realm (exit 67). |
| plugin | No server | — | — | Runs `curl-proto-<scheme>` helpers on PATH. |
| redis / rediss | Ready | 🟢 `redis:7.4.12-alpine` | `redis` | ACL users via `users.acl`. |
| s3 | Ready | 🟢 `chrislusf/seaweedfs:4.54`; 🟢 `pgsty/minio:RELEASE.2026-08-04T00-00-00Z`; 🟢 `andrewgaul/s3proxy:4.3.0` | `seaweedfs`, `s3proxy` | The official MinIO image can no longer be pulled; `pgsty/minio` is a community rebuild. s3proxy: **strict SigV4** (wrong key, anonymous, tampered presigned URL → 403; bad payload hash rejected); the 403 body shows the server's canonical request. `aws-chunked` untested. |
| signalr / signalrs | Ready | 🔵 `curlreview/signalr:1`; 🟢 `mcr.microsoft.com/signalr/signalr-emulator:1.7.2` | `signalr`, `signalr-emulator` | Negotiate, long polling, WebSockets, bearer-protected `/authhub`. JSON protocol only, no TLS. The emulator is a second implementation: JWT negotiate (`jwt.py`), long polling, REST broadcast; WebSockets/SSE/MessagePack offered but untested. |
| smb / smbs | Ready (limits) | 🟢 `servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0` (Samba 4.23.8); 🔵 `curlreview/impacket-smb:1` (impacket 0.13.1) | `samba`, `impacket-smb` | Replaces abandoned `dperson/samba`. SMB1 still works with `SAMBA_GLOBAL_CONFIG_server_SPACE_min_SPACE_protocol=NT1` and `…ntlm_SPACE_auth=yes`. Compare with WSL curl (Git for Windows curl has SMB disabled). impacket is a second SMB1 server; it is patched to check passwords (stock impacket accepts any). smbs needs a TLS front end: 🟢 `ghostunnel/ghostunnel:v1.11.5-alpine` in front of Samba works (2026-12-05 review). **Part B since curl 8.23.0 dropped SMB** (the port keeps smb/smbs as an extended protocol, ADR-1528); WSL curl 8.18 still has SMB and is a useful cross-check. |
| socketio / socketios | Ready | 🔵 `curlreview/socketio:1` (socket.io 4.8.4); 🔵 `curlreview/socketio-py:1` (python-socketio 5.18.1) | `socketio`, `socketio-py` | Events, acks and namespace auth. socketio-py is the second implementation and adds **TLS** (cert for localhost only). |
| stomp / stomps | Ready | 🟢 `rabbitmq:4.4.0-alpine`; 🟢 `apache/activemq-artemis:2.44.0-alpine` | `artemis` | Artemis needs ANYCAST headers for queue behaviour. **STOMP over TLS tested 2026-12-10** (RabbitMQ listener 61614 with a throwaway CA). RabbitMQ `overflow reject-publish` refuses a SEND silently (no RECEIPT, no ERROR). Artemis names destinations without a leading slash (EXT-195); `broker.properties` copied through `etc-override` sets address-full `FAIL`; a `docker restart` checks message durability (EXT-196). |
| webtransport | Ready (limits) | 🔵 `curlreview/webtransport:1` (aioquic 1.9.2); 🟢 `martenseemann/webtransport-go-interop:v0.14.0` | `webtransport`, `webtransport-go` | aioquic: H3 and WebTransport bidi/uni/datagram echo. webtransport-go (second implementation): subprotocol negotiation, bidi/uni/datagram transfers checked by hash; one session per process. Clients are the projects' own (no reference). **Since 2026-12-05 the port refuses the aioquic image** (`curl: (8) The server does not offer WebTransport over HTTP/3`: it follows draft-16 `SETTINGS_WT_ENABLED`); use webtransport-go for positive runs. |
| xmpp / xmpps | Ready | 🟢 `prosodyim/prosody:13.0@sha256:62b053fd67496864a6f8ecebd21cd6f5d3411226546ae5a98875f5fdec7205eb`; 🟢 `ghcr.io/processone/ejabberd:26.09.1` | `prosody`, `xmpp` | Prosody 13 replaces 0.11.9 (key-permission defect gone). `13.0` is a rolling nightly: always use the digest. It needs `PROSODY_VIRTUAL_HOSTS`, offers SCRAM-SHA-256 only with `password_hash = "SHA-256"` (then not SHA-1), and direct TLS only with `c2s_direct_tls_ports`. ejabberd offers SCRAM-1/256/512 (+PLUS), DIGEST-MD5, PLAIN, X-OAUTH2 with no config (on 2026-12-05 it failed to start once: ctl_over_http socket `enoent`). `xmpp_smoke.py` logs in with any SCRAM. |

### Shared infrastructure for Part B extension options

| Purpose | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| OAuth2 device flow, PKCE, DPoP | Ready (limits) | 🟢 `quay.io/keycloak/keycloak:26.8.2` | `keycloak` | Realm `curlreview`. Device code and client credentials pass; approving a device code needs a browser login. Introspection fails on audience: validate via userinfo. |
| OAuth2 error paths, token expiry | Ready (limits) | 🟢 `ghcr.io/navikt/mock-oauth2-server:7.0.2` | `mock-oauth2` | client_credentials, password, auth code, a 5-second-expiry issuer, `invalid_client`. No device flow: use oidc-provider. |
| OAuth2 device-flow errors, DPoP nonce | Ready (limits) | 🔵 `curlreview/oidc-provider:1` (oidc-provider 9.16.0) | `oidc-provider` | `authorization_pending`, `slow_down` (added by the wrapper on a re-poll within 5 s), scripted approve (no browser), `access_denied`, `expired_token`; DPoP `use_dpop_nonce` + `DPoP-Nonce`, replay and wrong `htu` refused. No `interval` in the device response. |
| `--resumable-upload` | Ready | 🟢 `tusproject/tusd:v2.10.3` | — | tus 1.0 (create, PATCH, HEAD, 409, resume). The IETF draft needs `-enable-experimental-protocol` (interop versions 3–6; 412 for 7+). |
| `--grpc-web`, `--connect-rpc`, `--ws-extended-connect` | Ready (limits) | 🟢 `envoyproxy/envoy:distroless-v1.39.6` | `envoy` | gRPC-Web (binary and text, trailers-only errors) and Connect with proto pass in front of podinfo; Connect JSON fails there (podinfo has no JSON codec): **use 🔵 `curlreview/connect-demo:1`** (`docker/connect-demo`, native Connect: JSON 200, bad JSON 400, unknown 501, GET, h2c; no TLS). RFC 8441 extended CONNECT passes, but Envoy adds no `Sec-WebSocket-Key` on the upgrade, so a strict client gets 400 from echo-server. |
| `--graphql`, `--ws-subprotocol graphql-*` | Ready | 🟢 `hasura/graphql-engine:v2.51.9-ce.ubuntu` + 🟢 `postgres:19.0-alpine` | `hasura` | Query, 200 with `errors`, introspection, `operationName`, WebSocket 101 for `graphql-transport-ws` and `graphql-ws` (handshake only). Admin secret `smokeadmin`. |
| `--openapi` | Ready | 🟢 `stoplight/prism:5.15.10` | `prism` | Needs `mock -m false` (else it crashes). Valid request 200; invalid 422 with each validation reason. |
| `--otel-endpoint` | Ready | 🟢 `otel/opentelemetry-collector-contrib:0.166.0` | `otel` | `/v1/traces` 200, malformed 400, wrong Content-Type 415; the debug exporter prints the span. |
| HTTP/3 | Ready | 🟢 `caddy:2.11.9-alpine`; 🟢 `traefik:v3.8.0`; 🔵 `curlreview/webtransport:1` | — | Container reference clients (byo-curl, curl-fedora) now prove HTTP/3 200 from caddy and traefik. **Large bodies (2026-12-02 review):** give Caddy `root * /srv` + `file_server` and mount a 1 MB file; HTTP/3 downloads over ~128 KB (and Traefik `/data?size=200000`) expose QUIC receive flow-control bugs that small bodies hide. **Uploads (2026-12-05 review):** a Caddy route `reverse_proxy whoami:80` (🟢 `traefik/whoami:v1.12.0`) or to go-httpbin is an HTTP/3 echo and sink; 5 MB uploads from the Windows host expose STD-301 (oversized QUIC resends). A host-native aioquic 1.2.0 sink that logs datagram sizes proves it. |
| `--content-digest`, `--segments`, `--checksum` | Ready | 🔵 `curlreview/geminabox:1` (geminabox 4.1.1) | `geminabox` | `Repr-Digest: sha-256=:…:` equals the full body's SHA-256, also on 206. No `Content-Digest`; bad ranges get 200, never 416. |
| `--privacy-pass` | Ready (limits) | 🔵 `curlreview/privacypass:1` (Cloudflare issuer + origin) | `privacypass` | 401 `PrivateToken` challenge, issuer directory, issue → redeem 200 (`redeem.mjs`), tampered token 400. No attester. 1.65 GB. |
| `--masque` | Ready (limits) | 🔵 `curlreview/masque-udp:1` (masque-go v0.6.0); 🔵 `curlreview/connect-ip:1` (connect-ip-go v0.8.0) | `masque-udp`, `connect-ip` | CONNECT-UDP: HTTP/3 to Caddy through the proxy. CONNECT-IP: upstream integration (ping, HTTP, HTTP/3, 1 MiB) via `docker compose`; needs NET_ADMIN + `/dev/net/tun`, one copy at a time. Only quic-go clients. |
| `--odoh-proxy`, `--odoh-target` | Ready | 🟢 `jqtype/modoh-server@sha256:42bad512…` (0.3.3) + 🔵 `curlreview/odoh-client:1` | `modoh` | Relay and target behind Caddy TLS with CoreDNS upstream: a full client → relay → target query answers. |
| `--ohttp-relay`, `--ohttp-keys` | Ready | 🔵 `curlreview/ohttp-gateway:1` (oblivious-gateway-rs v0.3.1) | `ohttp-gateway` | `/ohttp-keys` (X25519 + X-Wing); round trips with martinthomson `ohttp-client`. Keys change per start. A gateway, not a relay. |
| `--wireguard` | Ready | 🔵 `curlreview/wireproxy:1` (wireproxy v1.1.3) | `wireproxy` | Userspace WireGuard server peer forwarding to HTTP; both reference curls fetch through a wireproxy client. Keys from env. |
| `--httpsig-*` | Ready | 🔵 `curlreview/httpsig-verify:1` (yaronf/httpsign v0.6.5) | `httpsig-verify` | Verifies RFC 9421 hmac-sha256 and ed25519 (published test keys): valid → 200, tampered or unsigned → 401. `sign` subcommand makes test requests. |
| `--ratelimit-pace`, `--structured-fields` | Ready | 🔵 `curlreview/ratelimit:1` (express-rate-limit 8.7.5) | `ratelimit` | `RateLimit` / `RateLimit-Policy` in draft-8 and draft-7 shapes, old draft-6 headers, 429 + `Retry-After`. |
| `--cache-dir` | Ready (limits) | 🟢 `varnish:9.1.0`; 🟢 `darkweak/souin:v1.7.10` (both in front of go-httpbin) | `varnish`, `souin` | Varnish: `Age`, HIT, 304 on INM/IMS, `Vary`. Souin: RFC 9211 `Cache-Status`; its `key=` is invalid as a structured field when the URL has a query. |
| `--sse` | Ready (limits) | 🔵 `curlreview/nchan:1` (Nchan 1.3.8) | `nchan` | Publish by POST; `Last-Event-ID` resume returns only later messages. No `retry:` field; the stream never ends (use `-m`). |
| `--jsonrpc` | Ready | 🟢 `ghcr.io/foundry-rs/foundry:v1.10.1` (`--entrypoint anvil`) | — | Batch pairing, -32601/-32602/-32700/-32600, notification → 204. |
| `--webdav-list` | Ready (limits) | 🟢 `sigoden/dufs:v0.47.0`; 🟢 `ghcr.io/hacdias/webdav:v5.18.0` | `webdav` | PROPFIND depth 1 (hacdias also infinity), MKCOL, PUT, ETag, ranges. No dead properties and no `sync-collection` (`--webdav-sync` still needs a server). |

`docker/extension-option-servers.md` has the full run and smoke commands for the extension-option servers.

## Pinned images and helpers

Floating tags pulled earlier (`latest`, `2`, `4-alpine` …) are still cached and point at the same image IDs as the
pins below; always name the pin in a repro. Sizes are on disk.

| Image (pinned) | Size | Notes |
|---|---|---|
| 🟢 `osixia/openldap:1.5.0` | 373 MB | Use `--entrypoint ldapsearch` to run it as a client. |
| 🟢 `dovecot/dovecot:2.4.5` | 256 MB | Replaces 2.3.21. |
| 🟢 `greenmail/standalone:2.1.2` | 451 MB | |
| 🟢 `servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0` | 98 MB | Replaces `dperson/samba`. |
| 🟢 `eclipse-mosquitto:2.1.2-alpine` | 42 MB | |
| 🟢 `rabbitmq:4.4.0-alpine` | 282 MB | |
| 🟢 `nats:2.15.3-alpine`, 🟢 `natsio/nats-box:0.20.2` | 43 MB, 141 MB | |
| 🟢 `redis:7.4.12-alpine` | 59 MB | |
| 🟢 `apache/kafka:3.9.0`, 🟢 `apache/kafka:4.4.0`, 🟢 `redpandadata/redpanda:v26.3.1` | 627, 705, 536 MB | |
| 🟢 `prosodyim/prosody:13.0@sha256:62b053fd…`, 🟢 `ghcr.io/processone/ejabberd:26.09.1` | 261, 137 MB | |
| 🟢 `registry:2.8.3`, 🟢 `cesanta/docker_auth:1.14.0` | 37, 79 MB | |
| 🟢 `chrislusf/seaweedfs:4.54`, 🟢 `pgsty/minio:RELEASE.2026-08-04T00-00-00Z` | 1.08 GB, 216 MB | |
| 🟢 `mcr.microsoft.com/azure-storage/azurite:3.38.0`, 🟢 `floci/floci-az:0.17.0` | 509, 194 MB | 3.38.0 replaces 3.37.0 (2026-12-02). `docker/azurite/azsk.py` signs Shared Key requests. |
| 🟢 `fsouza/fake-gcs-server:1.56.1`, 🟢 `floci/floci-gcp:0.13.0` | 84, 286 MB | |
| 🟢 `nginx:1.30.8-alpine`, 🟢 `httpd:2.4.71-alpine`, 🟢 `caddy:2.11.9-alpine`, 🟢 `mccutchen/go-httpbin:2.26.0` | 101, 96, 92, 21 MB | |
| 🟢 `ubuntu/squid:6.6-24.04_edge`, 🟢 `mitmproxy/mitmproxy:12.3.1`, 🟢 `gogost/gost:3.3.3`, 🟢 `haproxy:3.2.27-alpine` | 337, 355, 87, 58 MB | |
| 🟢 `serjs/go-socks5-proxy:v0.0.4`, 🟢 `ghcr.io/shopify/toxiproxy:2.13.0` | 10, 33 MB | |
| 🟢 `ipfs/kubo:v0.43.2`, 🟢 `jmalloc/echo-server:v0.3.7`, 🟢 `crossbario/autobahn-testsuite:25.10.1`, 🟢 `bluenviron/mediamtx:1.21.4-ffmpeg` | 195, 10, 1510, 286 MB | |
| 🟢 `stilliard/pure-ftpd:bookworm-1.0.50`, 🟢 `drakkan/sftpgo:v2.7.6-alpine` | 244, 112 MB | |
| 🟢 `linuxserver/openssh-server:10.3_p1-r2-ls244`, 🟢 `atmoz/sftp:alpine@sha256:c5fb9e4b…` | 58, 24 MB | |
| 🟢 `axllent/mailpit:v1.34.0`, 🟢 `boky/postfix:5.2.1-alpine`, 🟢 `foxcpp/maddy:0.9.8`, 🟢 `stalwartlabs/stalwart:v1.2.0` | 53, 358, 97, 570 MB | |
| 🟢 `nowsci/samba-domain:20261101025201`, 🟢 `freeipa/freeipa-server:almalinux-10-4.13.4` | 715 MB, 1.27 GB | Both need `--privileged`. |
| 🟢 `coredns/coredns:1.15.0`, 🟢 `klutchell/unbound:1.26.2`, 🟢 `powerdns/dnsdist-20:2.0.11`, 🟢 `adguard/dnsproxy:v0.86.0`, 🟢 `cznic/knot:v3.6.2` | 109, 22, 409, 50, 204 MB | |
| 🟢 `ghcr.io/stefanprodan/podinfo:6.17.0`, 🟢 `fullstorydev/grpcurl:v1.9.3-alpine` | 131 MB, — | |
| 🟢 `emqx/emqx:6.3.3`, 🟢 `apache/activemq-artemis:2.44.0-alpine` | 473, 404 MB | |
| 🟢 `quay.io/keycloak/keycloak:26.8.2`, 🟢 `ghcr.io/navikt/mock-oauth2-server:7.0.2` | 750, 501 MB | |
| 🟢 `tusproject/tusd:v2.10.3`, 🟢 `envoyproxy/envoy:distroless-v1.39.6` | 139, 168 MB | `envoyproxy/envoy:v1.39.6` (non-distroless, 283 MB) is also cached. |
| 🟢 `hasura/graphql-engine:v2.51.9-ce.ubuntu`, 🟢 `postgres:19.0-alpine`, 🟢 `stoplight/prism:5.15.10`, 🟢 `otel/opentelemetry-collector-contrib:0.166.0` | 622, 446, 293, 529 MB | |
| 🔵 `curlreview/vsftpd:1`, `telnetd:1`, `tftpd:1`, `dictd:1`, `gopher:1`, `krb5-kdc:1` | 132, 12, 13, 183, 127, 193 MB | Built from `docker/<name>/`. |
| 🔵 `curlreview/socketio:1`, `mcp:1`, `signalr:1`, `coap:1`, `webtransport:1` | 250, 277, 1270, 13, 220 MB | Built from `docker/<name>/`. |
| 🟢 `traefik:v3.8.0@sha256:00c97349…`, 🟢 `traefik/whoami:v1.12.0@sha256:c4717a8d…`, 🟢 `sharat87/httpbun:e6260370…@sha256:f1e54135…`, 🟢 `motoserver/moto:5.2.6@sha256:344e076f…` | 293, 19, 23, 575 MB | Round 3. |
| 🟢 `i81b4u/byo-curl:8.23.0-2026120101@sha256:cfbea717…`, 🟢 `ghcr.io/tls-attacker/tlsanvil:v1.7.1@sha256:7137ab5b…`, 🟢 `fedora:45@sha256:a7d72ba2…` | 123 MB, 1.02 GB, 287 MB | Round 3. |
| 🟢 `openidentityplatform/opendj:5.2.0@sha256:111f7270…`, 🟢 `debian:sid-20261123-slim@sha256:221cb167…` | 611, 125 MB | Round 3. |
| 🟢 `technitium/dns-server:15.6.2`, 🟢 `ghcr.io/bavix/gripmock:3.23.8`, 🟢 `quay.io/strimzi/kafka:1.3.1-0-kafka-4.3.0` | 405, 89 MB, 1.15 GB | Round 3. |
| 🟢 `springdocdemos/demo-spring-boot-mcp:fbdd92b9…`, 🟢 `…-authorization-server:fbdd92b9…`, 🟢 `mcr.microsoft.com/signalr/signalr-emulator:1.7.2` | 778, 738, 332 MB | Round 3. Pin the full commit SHA tags. |
| 🟢 `martenseemann/webtransport-go-interop:v0.14.0`, 🟢 `andrewgaul/s3proxy:4.3.0`, 🟢 `jqtype/modoh-server@sha256:42bad512…` | 274 MB, 1.5 GB, 42 MB | Round 3. modoh has no version tag: always use the digest. |
| 🟢 `varnish:9.1.0`, 🟢 `darkweak/souin:v1.7.10`, 🟢 `ghcr.io/foundry-rs/foundry:v1.10.1`, 🟢 `sigoden/dufs:v0.47.0`, 🟢 `ghcr.io/hacdias/webdav:v5.18.0` | 502, 112, 899, 6, 19 MB | Round 3. |
| 🔵 `curlreview/lighttpd:1`, `curl-fedora:1`, `ech:1`, `h2-negative:1` | 34, 300, 336, 248 MB | Round 3, Part A HTTP/TLS. |
| 🔵 `curlreview/asyncssh:1`, `impacket-smb:1`, `inetutils-telnetd:1`, `geomyidae:1`, `cyrus:1`, `exim:1`, `live555:1`, `gssftpd:1` | 221, 274, 192, 21, 361, 238, 126, 193 MB | Round 3, other Part A protocols. |
| 🔵 `curlreview/connect-demo:1`, `mcp-conformance:1`, `socketio-py:1` | 35, 302, 212 MB | Round 3, Part B protocols. |
| 🔵 `curlreview/geminabox:1`, `privacypass:1`, `masque-udp:1`, `connect-ip:1`, `odoh-client:1`, `ohttp-gateway:1`, `wireproxy:1` | 149 MB, 1.65 GB, 58, 199, 34, 155, 28 MB | Round 3, extension options. |
| 🔵 `curlreview/httpsig-verify:1`, `ratelimit:1`, `nchan:1`, `oidc-provider:1` | 25, 248, 17, 246 MB | Round 3, extension options. |
| Build bases | — | `alpine:3.20.9`, `alpine:3.24.4`, `debian:bookworm-slim`, `debian:trixie-slim`, `debian:sid-20261123-slim`, `fedora:45`, `node:22.23.5-alpine`, `node:22.23.5-bookworm-slim`, `python:3.12.16-slim`, `python:3.12.16-alpine`, `ruby:3.4.13-alpine3.24`, `golang:1.26.11-alpine3.24`, `golang:1.27.4-alpine3.24`, `mcr.microsoft.com/dotnet/sdk:11.0`. |

## Superseded images (still cached; do not use in new repros)

| Image | Replaced by | Why |
|---|---|---|
| `dovecot/dovecot:2.3.21` | `dovecot/dovecot:2.4.5` | Old branch; 2.4 proves OAuth end to end. Earlier findings (STD-199, STD-200) were found on 2.3.21. |
| `dperson/samba@sha256:66088b78…` | `servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0` | Abandoned (Samba 4.12, no tags). |
| `moul/grpcbin@sha256:bd8f2ffd…` | `ghcr.io/stefanprodan/podinfo:6.17.0` | Abandoned; reflection v1alpha only. |
| `prosody/prosody:0.11.9` | `prosodyim/prosody:13.0@sha256:62b053fd…` | End-of-life, expired cert, unreadable key. |

## Images on this machine that the reviews did not create

⚪ `a6-img`, ⚪ `darkfactory-cell` and an untagged ⚪ `alpine` are on the machine. No review run is recorded as creating
them. Do not remove them as review clean-up.

## Researched candidates still to pull (2026-11-25)

The High-priority candidates are all pulled and listed above, except IIS. Tags were verified against the registries;
nothing below has been pulled yet.

### Needs a separate session

| Area | Image (verified tag) | Size | Why it waits |
|---|---|---|---|
| HTTP NTLM/Negotiate (IIS) | 🔴 `mcr.microsoft.com/windows/servercore/iis:20261110-windowsservercore-ltsc2025` → 🔵 `curlreview/iis:1` (draft) | 2–3 GB | Optional now: `curlreview/apache-gssapi:1` covers Windows-curl NTLM and Linux Kerberos. IIS would add exact Microsoft behaviour and might accept curl's own NTLM. Needs Docker Desktop in **Windows-containers mode**, which stops all Linux test servers. Plan, steps and draft Dockerfile: `docker/iis/`. |

### Medium priority: second implementations and wider coverage

| Area | Images (verified tags) |
|---|---|
| HTTP/TLS | 🔴 `mendhak/http-https-echo:43` (echoes the client cert), 🔴 `ghostunnel/ghostunnel:v1.11.5-alpine` (mTLS terminator), 🔴 `wiremock/wiremock:3.13.2-alpine`, 🔴 `litespeedtech/openlitespeed:1.9.4-lsphp82` (HTTP/3 lsquic, 0-RTT), 🔴 `ghcr.io/tls-attacker/tlsattacker` (digest pin; malformed TLS server), build 🔵 `apache-gssapi` (Negotiate + NTLM on Linux) |
| Proxies | 🔴 `3proxy/3proxy:0.9.9.4`, 🔴 `bykva/dante:1.4.4-trixie` (SOCKS5 GSSAPI) |
| Mail | 🔴 `apache/james:memory-3.9.1`, 🔴 `mailserver/docker-mailserver:17.0.0` (Postfix submission with AUTH), 🔴 `wodby/opensmtpd:7.8.0-r19` |
| FTP / SSH | 🔴 `instantlinux/proftpd:1.3.9e-r1` (MLSD, mod_sftp), 🔴 `hectorm/dropbear:v39` |
| MQTT / MQTT 5 | 🔴 `hivemq/hivemq-ce:2026.5`, 🔴 `emqx/nanomq:0.25.7-full`; RabbitMQ `rabbitmq_mqtt` plugin (no download) |
| LDAP | 🔴 `glauth/glauth:v2.5.5`, 🔴 `lldap/lldap:2026-09-22-alpine`; build 🔵 `openldap` 2.6 to replace osixia (OpenLDAP 2.4) |
| Redis | 🔴 `valkey/valkey:9.2.0-alpine`, 🔴 `redis:8.8.4-alpine` (RESP3 types), 🔴 `ghcr.io/dragonflydb/dragonfly:v2.1.0` (BSL) |
| OCI | 🔴 `ghcr.io/project-zot/zot-linux-amd64:v2.1.23` (referrers), 🔴 `registry:3.1.2` |
| AMQP / STOMP | 🔴 `apache/activemq-classic:6.2.0`, 🔴 `apache/qpid-broker-j:10.1.1-alpine` (AMQP 0-9-1 and 1.0), 🔴 `cloudamqp/lavinmq:2.11.2`; RabbitMQ `rabbitmq_web_stomp` (no download) |
| DNS | 🔴 `internetsystemsconsortium/bind9:9.20` (DNSSEC; digest pin), 🔴 `cznic/knot-resolver:v6.5.1`, 🔴 `adguard/adguardhome:v0.107.80` |
| S3 | 🔴 `dxflrs/garage:v2.6.0` (AGPL), 🔴 `versity/versitygw:v1.11.0` (streaming SigV4) |
| gs | 🔴 `linuxuser586/gcpemu:0.17.0` (claims HMAC checking; very new, unproven) |
| OAuth2 / WebDAV / SSE / JSON-RPC | 🔴 `ghcr.io/dexidp/dex:v2.46.1`, 🔴 `rclone/rclone:1.76.0` (WebDAV), 🔴 `dunglas/mercure:v1.1.6` (SSE replay; AGPL), 🔴 `ethereum/client-go:v1.17.10` (`geth --dev` JSON-RPC) |
| WireGuard | 🔴 `linuxserver/wireguard:1.0.20260223-r0-ls130` (needs `NET_ADMIN`; UDP from the host untested) |
| ODoH / OHTTP / sigstore | build 🔵 ODoH from DNSCrypt/doh-server 0.11.1; build 🔵 OHTTP gateway from cloudflare/privacy-gateway-server-go v0.0.4; 🔴 sigstore stack (`fulcio:v1.8.4`, `rekor-server:v1.6.5`, `cosign:v3.0.2`; heavy) |
| OAuth2 device-flow errors | build 🔵 `oauth-device` (mock-oauth2-server has no device flow) |
| gRPC Connect JSON | an upstream with a JSON codec behind Envoy (podinfo has none) |

### Low priority

🔴 `kalaksi/tinyproxy:1.7`, 🔴 `gaiaadm/pumba:1.6.0` (UDP loss), 🔴 `mockserver/mockserver:9.4.0-http3`, build badssl.com
locally (the published image's certificates have aged), 🔴 `389ds/dirsrv:3.1` (stale), 🔴 `rustfs/rustfs:1.0.6`,
🔴 `floci/floci:2.5.0`, 🔴 `adobe/s3mock:5.2.3`, 🔴 `quay.io/skupper/skupper-router:3.5.4`, 🔴 `moqdev/moq-relay:0.17.18`,
🔴 `ghcr.io/igniterealtime/openfire:v5.1.2`, Californium plugtest (build; stale), Harbor (heavy),
🔴 `openquantumsafe/nginx` (ML-DSA; digest pin), 🔴 `ghcr.io/transparency-dev/tesseract/posix:v0.2.0` (CT log),
QUIC interop endpoints for `--quic-migrate`.

### Rejected

LocalStack (needs an account token since 2026-03), KeyDB and zenko/cloudserver (stale since 2023), `ceph/demo`
(deprecated), VerneMQ (EULA, paid commercial use), Solace (proprietary), old Openfire images, `shopify/toxiproxy` on
Docker Hub (stale; use ghcr), the published badssl.com image (aged certificates).

### No image exists: keep a mock or build one

As of 2026-11-25. Round 3 (next section) found a server or a build for most of these; its "Still no image" list is
the current one.

ECH server (needs nginx + OpenSSL 4.0), Digest `userhash`/SHA-512-256, HTTP/2 push and scripted GOAWAY, RTSP second
implementation (build live555), FTP IIS-style LIST, FTP `--krb`, smbs natively, MASQUE (CONNECT-UDP/IP), Privacy Pass
issuer, Compression Dictionary Transport, Certificate Transparency end to end, positive DANE (needs public DNSSEC),
WAMP router, Content-Digest from a real server, native ConnectRPC server, second WebTransport echo, second SignalR /
Socket.IO / MCP implementations (would be local builds), an HTTP/3 reference client, brotli/zstd from go-httpbin.

### Config-only upgrades (no new image)

Mosquitto TLS listener with client certificates (bump to `2.1.4-alpine`); Dovecot SASL GSSAPI with a keytab from
`curlreview/krb5-kdc:1` or FreeIPA; Dovecot SCRAM; Keycloak audience mapper (to test expired, revoked and
wrong-audience tokens through Dovecot); `--ssh-jump` via openssh-server with `AllowTcpForwarding yes`; nginx HTTP/3,
TLS 1.0/1.1-only, OCSP stapling and early data; Apache `mod_dav` on the pinned httpd for WebDAV.

## Researched candidates, round 3 (2026-12-02)

Goal: find servers not yet known, above all for the "No image exists" gaps. Four research agents (r1 HTTP/TLS/proxy,
r2 other original protocols, r3 extended protocols, r4 extension options) checked every tag against its registry API
(Docker Hub, ghcr, quay, MCR) or the GitHub/package index on 2026-12-02. **Nothing was pulled or run.** "Build" rows
are small `curlreview/*` images to write in `docker/`; many use Debian trixie or Alpine packages. The extended
protocol list was re-read from .NET commit `19d21f2`: the same 20 libraries as before.

### Gaps now filled (by a candidate below)

| Gap | Candidate |
|---|---|
| Digest SHA-512-256 and `userhash` | build lighttpd (Alpine 1.4.85) |
| brotli/zstd from a real server | build lighttpd; `traefik:v3.8.0` |
| HTTP/3 reference client (and ECH client) | `i81b4u/byo-curl:8.23.0-2026120101`; build Fedora 45 curl |
| ECH server | build OpenSSL 4.0 `s_server` on `fedora:45`; nginx `ssl_ech_file` there also works (confirmed in round 3) |
| Scripted HTTP/2 GOAWAY / RST_STREAM | build gRPC `test/http2_test` negative server |
| RTSP second implementation | build live555 (Debian sid `livemedia-utils` 2026.11.22) |
| FTP `--krb` | build MIT krb5-appl `gssftpd` with `curlreview/krb5-kdc:1` (WSL curl only) |
| FTP IIS-style LIST | add the FTP role to the IIS draft (Windows containers only) |
| MASQUE CONNECT-UDP / CONNECT-IP | build quic-go `masque-go` / `connect-ip-go` |
| Privacy Pass issuer | build `cloudflare/privacypass-config` (issuer + origin + attester) |
| Content-Digest / Repr-Digest from a real server | build geminabox 4.1.1 |
| Certificate Transparency end to end | Let's Encrypt Boulder dev stack (heavy) |
| OAuth2 device-flow errors, DPoP nonce | build `panva/node-oidc-provider` 9.16.0 |
| Native ConnectRPC server (Connect JSON) | build `connectrpc/examples-go` demoserver |
| Second WebTransport / SignalR / Socket.IO / MCP | `martenseemann/webtransport-go-interop:v0.14.0`; `mcr.microsoft.com/signalr/signalr-emulator:1.7.2`; build python-socketio 5.18.1; Spring AI MCP demo + MCP conformance harness |

### High priority

All rows below except IIS FTP were pulled or built and smoke-tested on 2026-12-02: see "Round 3 smoke results". The
🔴/🔵 markers in this table are as researched.

| Area | Image (verified tag) | What it adds |
|---|---|---|
| HTTP Digest, encodings, TLS | build 🔵 `curlreview/lighttpd` (`apk add lighttpd lighttpd-mod_auth`, 1.4.85) | Digest SHA-256 / SHA-512-256 / `userhash`, several algorithm challenges in one 401, `stale=true`, `nextnonce`; brotli and zstd; client certs, CRL file, OCSP staple file. No `auth-int`. |
| HTTP encodings, PROXY protocol | 🔴 `traefik:v3.8.0` + 🔴 `traefik/whoami:v1.12.0` | Second gzip/br/zstd implementation with priorities; `proxyProtocol`; HTTP/3. Use the file provider, not the Docker socket. |
| HTTP/3 + ECH reference client | 🔴 `i81b4u/byo-curl:8.23.0-2026120101` | curl 8.23 with ngtcp2/nghttp3, OpenSSL 4.1.1, `--ech`, libssh. Run as a client container on the server's network. One-person project: pin the dated tag. |
| HTTP/3 reference client (distro) | build 🔵 `curlreview/curl-fedora` from 🔴 `fedora:45` | Fedora curl 8.21 with HTTP/3 on OpenSSL 4.0.3. Check `curl -V` lists HTTP3 (and whether ECH is on). |
| ECH server | build 🔵 `curlreview/ech` from 🔴 `fedora:45` | `openssl s_server -ech_key … -WWW`: accept, retry_configs, GREASE, for `--ech true/hard/false`. Needs an ECH client (byo-curl) for the reference side. |
| HTTP/2 misbehaviour | build 🔵 `curlreview/h2-negative` from `grpc/grpc` `test/http2_test/` | GOAWAY between requests, RST_STREAM after headers/data, MAX_CONCURRENT_STREAMS=1, PING, heavy padding. h2c prior knowledge; gRPC-framed POSTs. |
| Malformed TLS servers | 🔴 `ghcr.io/tls-attacker/tlsanvil:v1.7.1` | ~408 RFC-derived tests; in client mode it is the TLS server and runs a trigger script that must start the port on the host. |
| HTTP scripted replies, Digest `auth-int` | 🔴 `sharat87/httpbun:e6260370f331ac1a5c150ff6aa516a9ca1ca34c8` | Digest `qop=auth-int`; `/mix` builds status, headers, cookies, redirects and body from the URL. Tags are commit SHAs. |
| `--aws-sigv4` beyond S3 | 🔴 `motoserver/moto:5.2.6` | Checks SigV4 for STS, SQS, DynamoDB, IAM (`SignatureDoesNotMatch`). Set `INITIAL_NO_AUTH_ACTION_COUNT` to the number of setup calls. |
| SFTP / SCP auth and host keys | build 🔵 on `python:3.12.16-slim` + `asyncssh==2.24.2` | Third SSH stack: exact keyboard-interactive rounds, partial-success chains, banners, every host-key type for `--hostpubsha256`/`--hostpubmd5`. EPL-2.0. |
| SMB1 second server | build 🔵 on `python:3.12.16-slim` + `impacket==0.13.1` (`smbserver.py`) | NT LM 0.12 with NTLM user/password; `-smb2support` gives a "server prefers SMB2" negative case. WSL curl only. |
| TELNET options | build 🔵 Debian trixie `inetutils-telnetd` 2.6 | Real TTYPE, XDISPLOC, NEW-ENVIRON, so `-t TTYPE=`, `-t XDISPLOC=`, `-t NEW_ENV=` have visible effects (BusyBox ignores them). |
| Native gophers | build 🔵 geomyidae (source, with libretls) | Gopher over TLS without HAProxy, plus a second gopher stack (`.gph`, CGI). The Alpine package has no TLS. |
| LDAP referrals, paged results | 🔴 `openidentityplatform/opendj:5.2.0` | StartTLS, LDAPS, paged results, referrals, SASL (DIGEST-MD5, EXTERNAL, GSSAPI, PLAIN). CDDL. ~1 min start. |
| IMAP / POP3 `AUTH NTLM` | build 🔵 Debian trixie `cyrus-imapd` 3.10.2 + `libsasl2-modules` + sasldb | NTLM, CRAM-MD5, DIGEST-MD5, SCRAM from a real server; third IMAP/POP3 stack. Dovecot removed NTLM in 2.3.13. |
| SMTP `AUTH NTLM` | build 🔵 Debian trixie `exim4-daemon-heavy` (`spa` authenticator) | SMTP NTLM, CRAM-MD5; a fourth SMTP stack. Check `exim -bV` lists `spa`. |
| RTSP second implementation | build 🔵 `curlreview/live555` on `debian:sid-slim` (`livemedia-utils` 2026.11.22) | Interleaved RTP over TCP (`--rtsp-transport`), GET_PARAMETER, `--rtsp-session-id`, RTSP over HTTP. |
| FTP `--krb` | build 🔵 `curlreview/gssftpd` from MIT `krb5-appl` 1.0.3 + OpenMandriva patches | RFC 2228 AUTH GSSAPI / ADAT / PROT / PBSZ for `--krb clear/safe/confidential/private`. Compare with WSL curl only. |
| FTP IIS-style LIST | IIS draft (Needs a separate session) + `Install-WindowsFeature Web-Ftp-Server` | MS-DOS listing style, IIS FTPS, IIS reply texts. No Linux server emits DOS-style LIST. |
| dns | 🔴 `technitium/dns-server:15.6.2` | DoT, DoQ, DNSSEC signing, DoH over HTTP/1.1, /2 and /3 in one server; HTTP/1.1 DoH works with Git for Windows curl. GPL-3.0. Certs set in its web console. |
| grpc / grpcs | 🔴 `ghcr.io/bavix/gripmock:3.23.8` | Native TLS and mTLS (no proxy in front), reflection v1, all four streaming kinds, YAML-scripted status/trailers/delays. |
| `--connect-rpc` (JSON) | build 🔵 from `connectrpc/examples-go` (`cmd/demoserver`, own Dockerfile) | Native Connect server with JSON and proto codecs, gRPC-Web, reflection v1, health, streaming. Plaintext h2c; HAProxy for TLS. |
| kafka OAUTHBEARER | 🔴 `quay.io/strimzi/kafka:1.3.1-0-kafka-4.3.0` | strimzi-kafka-oauth validates real JWTs from our Keycloak; also SCRAM and TLS. Run with your own `server.properties`. |
| mcp (OAuth-protected) | 🔴 `springdocdemos/demo-spring-boot-mcp:fbdd92b97265424f9db85b1a59749b6cdb198b6d` + `…-authorization-server:` same SHA | Second MCP implementation (Java SDK), Streamable HTTP, `/mcp` protected by OAuth2. Pin the SHA. |
| mcp client conformance | npm `@modelcontextprotocol/conformance@0.1.16` on cached `node:22.23.5-alpine` | The official harness acting as an MCP server: `core`, `auth` (discovery, DCR, PKCE, client_credentials), `backcompat`. Needs a wrapper script that runs the port. |
| signalr | 🔴 `mcr.microsoft.com/signalr/signalr-emulator:1.7.2` | Second SignalR server: JWT access token, JSON and MessagePack, REST push. Serverless mode only. |
| socketio / socketios | build 🔵 python-socketio 5.18.1 on `python:3.12.16-slim` | Second Socket.IO server (EIO4/v5): acks, namespaces, auth, native TLS. ~20 lines. |
| webtransport | 🔴 `martenseemann/webtransport-go-interop:v0.14.0` | Second WebTransport server (quic-go): handshake, transfer, uni/bidi/datagram, subprotocols. Interop endpoint, run with `ROLE=server TESTCASE=…`; may need `NET_ADMIN`. |
| s3 | 🔴 `andrewgaul/s3proxy:4.3.0` | Strict SigV4 including `aws-chunked` streaming, presigned URLs, SigV2. `S3PROXY_AUTHORIZATION=aws-v2-or-v4`. |
| `--content-digest`, `--segments`, `--checksum` | build 🔵 geminabox 4.1.1 on a Ruby Alpine base | The only real RFC 9530 `Repr-Digest` server found; on 206 the digest covers the whole file. rubygems.org sends a non-conformant quoted form (tolerance test, no image). |
| `--privacy-pass` | build 🔵 `cloudflare/privacypass-config` on cached `node:22.23.5-alpine` | Real `PrivateToken` 401 challenge, issuer directory, Blind RSA type 2 issuance and redemption. Check the licence file. |
| `--masque` CONNECT-UDP | build 🔵 `quic-go/masque-go` v0.6.0 `cmd/proxy` | RFC 9298 proxy over HTTP/3 with a URI template; Caddy as the QUIC target. |
| `--masque` CONNECT-IP | build 🔵 `quic-go/connect-ip-go` v0.8.0 `integration/proxy` | RFC 9484: address assignment, routes, capsules. Needs `NET_ADMIN` and `/dev/net/tun`. |
| `--odoh-proxy`, `--odoh-target` | 🔴 `jqtype/modoh-server:latest-slim` (= 0.3.3; pin the digest) | First real ODoH relay; two containers give a true relay → target chain. |
| `--ohttp-relay`, `--ohttp-keys` | build 🔵 `worldcoin/oblivious-gateway-rs` v0.3.1 | Second OHTTP gateway with RFC 9540 `/ohttp-keys`. Needs `OBLIVIOUS_GATEWAY_SEED`. |
| `--httpsig-*` | build 🔵 Go verifier on `yaronf/httpsign` v0.6.5 `WrapHandler` | A server that verifies RFC 9421 signatures (hmac-sha256, ed25519): 200 valid, 401 wrong key / tampered / missing component. |
| `--ratelimit-pace`, `--structured-fields` | build 🔵 Node + `express-rate-limit` 8.7.5 (`standardHeaders: 'draft-8'`) | Real `RateLimit` / `RateLimit-Policy` structured fields and 429; `draft-6` gives the old headers as a negative case. |
| `--cache-dir` | 🔴 `varnish:9.1.0`; 🔴 `darkweak/souin:v1.7.10` | Real shared caches: `Age`, revalidation, 304, `Vary`; Souin sends RFC 9211 `Cache-Status` (a structured field). |
| `--sse` | build 🔵 Alpine `nginx` + `nginx-mod-http-nchan` 1.3.9 | Second SSE server (besides Mercure, AGPL): `Last-Event-ID` resume, `retry:`, publish by POST. |
| `--jsonrpc` | 🔴 `ghcr.io/foundry-rs/foundry:v1.10.1` (`anvil`) | Strict JSON-RPC 2.0: batches, error codes -32601/-32602/-32700, id pairing. Starts instantly. |
| `--webdav-list`, `--webdav-sync` | 🔴 `sigoden/dufs:v0.47.0`; 🔴 `ghcr.io/hacdias/webdav:v5.18.0` | Two independent WebDAV servers: PROPFIND depth 1 / infinity, ETags, ranges. |
| `--oauth2-*` device flow, `--dpop` | build 🔵 `panva/node-oidc-provider` 9.16.0 on cached `node:22.23.5-alpine` | Device flow `authorization_pending`, `slow_down`, `expired_token`, `access_denied`; `DPoP-Nonce` challenges; scripted approval (no browser). |
| `--wireguard` | build 🔵 `windtf/wireproxy` v1.1.3 | Userspace WireGuard peer forwarding to an HTTP server; no `NET_ADMIN`, UDP published to the host. |

### Medium priority

- **HTTP/TLS:** 🔴 `jitesoft/lighttpd:1.4.85` (prebuilt Digest, no zstd); 🔴 `debian:sid-20261123` curl (GnuTLS HTTP/3 flavour); build nghttp2 1.71.0 `nghttpd`/`nghttpx` (tiny windows, HPACK size, trailers); 🔴 `alpine/openssl:3.5.9` `s_server` (TLS 1.0/1.1-only, fixed OCSP staple, 0-RTT, tickets) and `openssl ocsp -port` as a real responder; 🔴 `smallstep/step-ca:0.30.2` (client certs, CRL over HTTP); 🔴 `ghcr.io/psf/httpbin:0.10.4` (`/brotli`, Digest SHA-512, `stale_after`).
- **FTP / SSH:** 🔴 `fclairamb/ftpserver:0.16.9` (Go FTP, MLSD, implicit TLS); build pyftpdlib 2.2.0 (scriptable: ACCT `332`, custom LIST); 🔴 `erlang:29.1.3-alpine` `ssh:daemon` (4th SSH stack, SFTP only); build wolfSSH 1.6.0 `wolfsshd` (GPLv3).
- **Other original:** build GNU Dico 2.12 `dicod` (second DICT); build `atftpd` 0.8.0 (blksize/tsize/windowsize); 🔴 `r.xmox.nl/mox:v0.0.17` (IMAP4rev2, SCRAM-PLUS); 🔴 `ghcr.io/cyrusimap/cyrus-docker-test-server` (digest pin; any password accepted, `/` separator); 🔴 `privatecoder/flashmq:v1.27.4` (third MQTT 3.1.1 broker); Artemis MQTT acceptor (config only); 🔴 `ossrs/srs:v7.0.218` (third RTSP implementation; its RTMP side is not needed); 🔴 `ghcr.io/ipfs/rainbow:v1.24.1` (subdomain gateway, trustless formats; back it with the offline kubo).
- **Extended protocols:** 🔴 `folbricht/routedns:v1.0.4` (every DNS transport); 🔴 `mcr.microsoft.com/azure-messaging/eventhubs-emulator:2.2.1` (third Kafka wire implementation, SASL PLAIN; needs Azurite; EULA); build MCP Python SDK v2.3.0 `everything-server` / `simple-auth`; build `philippseith/signalr` (Go, MessagePack, SSE); 🔴 `ghcr.io/microsoft/garnet:2.2.14` (RESP3, TLS, cluster MOVED/ASK); 🔴 `apache/kvrocks:2.17.0`; 🔴 `apache/bifromq:4.0.1-incubating` (MQTT 5); 🔴 `ghcr.io/olareg/olareg:v0.2.2` (referrers); 🔴 `tigase/tigase-xmpp-server:8.4.3` (AGPL).
- **Extension options:** build `cloudflare/pat-app` (second Privacy Pass; pre-RFC directory path); Envoy CONNECT-UDP on the cached image (config only, Probable); build `kpcyrd/ocloak` or `thibmeu/ohttp-relay` (a real OHTTP **relay**); build `martinthomson/ohttp` `ohttp-server`; build Caddy + `cloudflare/web-bot-auth` plugin (ed25519 signatures); 🔴 `fanout/pushpin:1.42.0-1` (GRIP SSE); 🔴 `bitcoin/bitcoin:32.1-alpine` (JSON-RPC notifications get 204; unofficial image); 🔴 `ghcr.io/jelmer/xandikos:v0.4.11` (PROPPATCH, sync-collection; GPL-3.0); 🔴 `oryd/hydra:v26.2.0` (device flow, admin-API approval); Let's Encrypt Boulder (`letsencrypt/boulder-tools:go1.27.4_2026-11-10`, embedded SCTs, ready v3 log list; heavy); ML-DSA CA chain on cached nginx (config only; check its OpenSSL is ≥ 3.5); build `zsync` 0.6.2 + nginx (the port's delta download is zsync, not RFC 3229); `--npipe` against Docker Desktop's `\\.\pipe\docker_engine` (GET `/_ping` only, no image).

### Low priority

🔴 `1kamran/curl-http3-ech:sha-fead837`, 🔴 `keyfactor/ejbca-ce:9.6.3` (heavy OCSP/CRL), build Caddy `forwardproxy`,
🔴 `curlimages/curl:8.23.0` (third reference, no HTTP/3), build Debian `tinysshd` (ed25519-only, key-only), build
`pygopherd` 3.0.1, 🔴 `kanidm/server:1.12.2` (LDAPS-only), 🔴 `rnwood/smtp4dev:3.16.1`, 🔴 `inbucket/inbucket:3.2.0`,
🔴 `spx01/blocky:v0.37.0`, 🔴 `mcr.microsoft.com/azure-messaging/servicebus-emulator:2.0.1` (needs MS SQL),
`cloudamqp/amqproxy` (only PR tags), 🔴 `ghcr.io/sparfenyuk/mcp-proxy:v0.15.2`, build socketioxide 0.18.9,
🔴 `grokzen/redis-cluster:7.2.5` (stale), 🔴 `rmqtt/rmqtt:0.24.0`, 🔴 `erlangsolutions/mongooseim:6.6.0`.

Rejected this round: `mochimqtt/server`, `bytebeamio/rumqttd`, `helia-http-gateway`, `vimagick/live555` (all stale),
`bufbuild/bufstream` (licence), `tansu` (no release image), Centrifugo for SSE (no `Last-Event-ID` on uni-SSE),
`connect-conformance-dockerimage` (runner only, not a server).

### Pin upgrades for images already in use

- `mcr.microsoft.com/azure-storage/azurite:3.37.0` → `3.38.0`: fixes Shared Key checking when both `Date` and
  `x-ms-date` are sent. **Done 2026-12-02** (smoke-tested; 3.37.0 stays cached).

### Still no image (current list)

- **HTTP/2 server push:** C curl always sends ENABLE_PUSH=0 and compliant servers obey it. Keep a mock.
- **Compression Dictionary Transport (`dcb`/`dcz`):** no server module. Hand-build nginx `map` rules over files made
  by `pmeenan/compdict`, or keep a mock.
- **Positive DANE locally:** impossible while the port hard-codes root trust anchors
  (`RootTrustAnchors.DelegationSigners`). Use public DNSSEC sites with TLSA records (`www.huque.com`,
  `www.freebsd.org`, `fedoraproject.org`, `www.debian.org`, `nlnetlabs.nl`), or ask for a trust-anchor override.
- **smbs natively:** no server. Keep HAProxy/stunnel, or wrap impacket's socket in TLS.
- **FTP IIS-style LIST on Linux and FTP ACCT (`332`):** none; use pyftpdlib with a custom handler, or IIS.
- **Signature-checking Data Lake (dfs) and GCS emulators:** none (Azurite has no dfs; floci and fake-gcs don't check).
- **CoAP with RPK, block-wise, observe:** nothing maintained; rebuild `curlreview/coap` on libcoap 4.3.5 with GnuTLS.
- **STOMP 1.0/1.1-only server, scriptable malformed HTTP/3 server, RFC 3229 server, vsock endpoint:** none found.
- **WAMP router:** not searched (Crossbar is the obvious candidate).
- **`--webdav-sync` (RFC 6578 `sync-collection`):** neither dufs nor hacdias/webdav supports it (found in round 3
  smoke tests). Pull the Medium candidate `ghcr.io/jelmer/xandikos:v0.4.11`, or keep a mock.
- **A real OHTTP relay:** only gateways are smoke-tested; relays (`kpcyrd/ocloak`, `thibmeu/ohttp-relay`) are Medium.
- **A reference client for MASQUE, ODoH, OHTTP and Privacy Pass:** none; round 3 used each project's own client.

### Config-only additions (no new image)

nginx `early_hints` (103) and `keepalive_requests N` (HTTP/2 GOAWAY after N requests); Mosquitto `protocol websockets`
listener (MQTT over WS without EMQX); NATS JetStream, NKey/JWT and TLS on the pinned image; `apache/kafka` SASL
PLAIN/SCRAM and TLS; RabbitMQ STOMP over TLS and STOMP 1.0/1.1 negotiation.

## Round 3 smoke results (2026-12-02)

Five agents (h1 HTTP/TLS, h2 other original, h3 extended protocols, h4 privacy/tunnel options, h5 HTTP extension
options) pulled or built every High row except IIS FTP, and smoke-tested each with reference curl or the project's own
client, never the port. Each folder's `README.md` has the run and smoke commands. 🟢 = pulled and pinned, 🔵 = built.
Keys, keytabs and seeds are generated at build or start time and never committed (the RFC 9421 test keys in
`httpsig-verify` and Azurite's dev key in `azurite/azsk.py` are published test values).

### Part A (original protocols)

| Area | Status | Image as pinned | `docker/` | Proven | Limits |
|---|---|---|---|---|---|
| HTTP Digest SHA-512-256 / userhash, br, zstd, mTLS | Ready (limits) | 🔵 `curlreview/lighttpd:1` (lighttpd 1.4.85 source + Nettle, `alpine:3.24.4`) | `lighttpd` | WSL `--digest` picks SHA-512-256 from a 3-algorithm 401; SHA-256, userhash pass; br/zstd/gzip; h2; client certs (401 vs handshake refusal on two ports) | Alpine's package cannot do SHA-512-256, hence the source build. No `auth-int`. `stale`/`nextnonce` untested. Git for Windows Digest fails (SSPI). |
| HTTP encodings, PROXY protocol, HTTP/3 | Ready (limits) | 🟢 `traefik:v3.8.0@sha256:00c97349…`, 🟢 `traefik/whoami:v1.12.0@sha256:c4717a8d…` | `traefik` | zstd/br/gzip by q-value, server preference zstd; `--haproxy-clientip` → `X-Real-Ip`; HTTP/3 200 | PROXY header is optional (no "required" test). Self-signed default cert. |
| HTTP/3 + ECH reference client | Ready | 🟢 `i81b4u/byo-curl:8.23.0-2026120101@sha256:cfbea717…` | `byo-curl` | curl 8.23, OpenSSL 4.1.1, ngtcp2 1.26; `--http3-only` 200 | One-person build: cross-check with Fedora curl. |
| HTTP/3 reference client (distro) | Ready (limits) | 🔵 `curlreview/curl-fedora:1` (`fedora:45@sha256:a7d72ba2…`, curl-8.21.0-9.fc45) | `curl-fedora` | HTTP/3 200 from caddy, traefik, `host.docker.internal` | No ECH (`--ech` exit 2). |
| ECH server | Ready (limits) | 🔵 `curlreview/ech:1` (fedora:45, openssl-4.0.3, nginx-1.30.7) | `ech` | `--ech hard` succeeds; wrong config → exit 101 with retry_configs; GREASE; **nginx `ssl_ech_file` works** (HTTP/2) | `s_server` mode is one connection at a time; use nginx mode. curl 8.23 does not retry with retry_configs. Clients need `--ech ecl:`. |
| HTTP/2 GOAWAY / RST_STREAM / max streams / padding | Ready (limits) | 🔵 `curlreview/h2-negative:1` (grpc `4d052614`, h2 2.6.1, `python:3.12.16-slim`) | `h2-negative` | GOAWAY → new connection for request 2; max_streams; padding | Upstream Python 2 code, patched. RST is NO_ERROR, and WSL curl exits 0 with a truncated body. gRPC-framed POST, h2c only. |
| Malformed TLS servers | Ready (limits) | 🟢 `ghcr.io/tls-attacker/tlsanvil:v1.7.1@sha256:7137ab5b…` | `tlsanvil` | Client mode with `trigger.sh` → host `trigger-listener.py` → curl; feature extraction and 44/452 tests ran | A full run is long. Point the listener at the port's `curl.exe` and diff `report.json` with a reference run. Stop the listener by PID. |
| HTTP Digest `auth-int`, scripted replies | Ready (limits) | 🟢 `sharat87/httpbun:e6260370…@sha256:f1e54135…` | `httpbun` | `auth-int` 200 (no body); `/mix` status, headers, cookies, body, redirect, delay | `auth-int` with a body → 401 (C curl hashes an empty body). Absolute `r=` → 403. Use `wsl -e curl` (bash splits at `&`). |
| `--aws-sigv4` for STS / SQS | Ready (limits) | 🟢 `motoserver/moto:5.2.6@sha256:344e076f…` | `moto` | Good key 200; wrong secret 403 `SignatureDoesNotMatch`; unknown key 403 `InvalidClientTokenId` | `INITIAL_NO_AUTH_ACTION_COUNT=3`. Region in the scope is not checked. No Authorization → 500. |
| SFTP / SCP third stack | Ready | 🔵 `curlreview/asyncssh:1` (asyncssh 2.24.2) | `asyncssh` | Password, key, kbd 1 prompt; 2 prompts → 67; `--hostpubsha256`/`--hostpubmd5`; wrong host key → 60 | Full server-sig-algs list crashes WSL libssh2 1.11.1 ("double free"): default `SIGALGS` is short; `-e SIGALGS=` restores the crash as a robustness case. Git for Windows needs `HOSTKEY=rsa` and a PEM key. |
| SMB1 second server | Ready | 🔵 `curlreview/impacket-smb:1` (impacket 0.13.1, patched) | `impacket-smb` | WSL download, upload; wrong password 67; missing file 78 | Stock impacket accepts any password on curl's login path: `patch_basic_auth.py` adds the check (build fails if upstream changes). `-smb2support` still falls back to SMB1. |
| TELNET options | Ready | 🔵 `curlreview/inetutils-telnetd:1` (inetutils 2:2.6-3+deb13u3) | `inetutils-telnetd` | `-t TTYPE`, `XDISPLOC`, `NEW_ENV` arrive as TERM, DISPLAY, USER, FOO (both curls); `NEW_ENV=USER,x` skips login | Debian's CVE-2026-24061 fix drops env vars not named in `ACCEPT_ENV`. Syntax is `NEW_ENV=name,value`. |
| gopher + native gophers | Ready | 🔵 `curlreview/geomyidae:1` (v0.99 @ `a50f344d`, libretls) | `geomyidae` | Menus, text, type-7 search, `-k gophers://` (one port for both) | Set `GPORT` to the published port. Build needs outbound git:// (9418). |
| LDAP referrals, StartTLS, large results | Ready | 🟢 `openidentityplatform/opendj:5.2.0@sha256:111f7270…` | `opendj` | WSL search, ldaps, `--ssl-reqd` StartTLS, 250 entries, referral → 39, wrong bind → 67 | WinLDAP needs `-u`, has no StartTLS. No reference sends paged results. 611 MB. |
| IMAP / POP3 SASL incl. NTLM | Ready (limits) | 🔵 `curlreview/cyrus:1` (cyrus-imapd 3.10.2-1+deb13u2) | `cyrus` | PLAIN, LOGIN, CRAM-MD5, DIGEST-MD5 (both curls); NTLM (WSL); imaps, pop3s, STARTTLS/STLS | Git for Windows NTLM fails (SSPI). SCRAM testable for the port only. |
| SMTP SASL incl. NTLM | Ready (limits) | 🔵 `curlreview/exim:1` (exim4-daemon-heavy 4.98.2-1+deb13u6) | `exim` | NTLM (WSL), PLAIN, LOGIN, CRAM-MD5 (both); smtps, STARTTLS; no auth → 55 | Git for Windows NTLM → 94. Without a URL path curl sends `EHLO <upload file name>`. |
| RTSP second implementation | Ready | 🔵 `curlreview/live555:1` (`debian:sid-20261123-slim`, livemedia-utils 2026.11.22-1) | `live555` | OPTIONS (both curls); `openRTSP` DESCRIBE, interleaved SETUP, PLAY, RTSP over HTTP | References send only OPTIONS. If sid drops the version, use snapshot.debian.org. |
| FTP `--krb` | Ready (limits) | 🔵 `curlreview/gssftpd:1` (krb5-appl 1.0.3 + OpenMandriva patches) + 🔵 `curlreview/krb5-kdc:1` | `gssftpd` | `gssftp` ADAT, PROT P/S/C, get/ls/put; plain login with both curls (`FTPD_OPTS="-l -d"`) | No reference curl has `--krb` (removed in 8.17). Keytab copied in at run time. |

### Part B (extended protocols and extension options)

| Area | Status | Image as pinned | `docker/` | Proven | Limits |
|---|---|---|---|---|---|
| dns: DoH (HTTP/1.1, HTTPS), DoT, DoQ | Ready | 🟢 `technitium/dns-server:15.6.2` | `technitium` (`setup.sh`) | Git for Windows `--doh-url` http and https; kdig UDP, `+tls`, `+quic` | Plain-HTTP DoH needs the ACL `setup.sh` sets. DoQ via `host.docker.internal` fails (`--network host` works). DoH3 untested. No JSON API. |
| grpcs native TLS / mTLS | Ready | 🟢 `ghcr.io/bavix/gripmock:3.23.8` | `gripmock` | reflection v1, statuses, server stream, deadline; TLS and mTLS refusal | One container is plaintext **or** TLS. Wrong mode shows only as a timeout. Key files need `chmod 644`. |
| `--connect-rpc` JSON | Ready | 🔵 `curlreview/connect-demo:1` (examples-go `3fcc9258`) | `connect-demo` | Connect JSON 200; bad JSON 400; unknown 501; GET; h2c; grpcurl reflection and stream | No TLS. No health service. Replies are random text. |
| kafka OAUTHBEARER | Ready | 🟢 `quay.io/strimzi/kafka:1.3.1-0-kafka-4.3.0` + cached Keycloak | `kafka-oauth` | Produce/consume with client credentials (inside and via host listener); wrong secret and unsecured token refused | `KC_HOSTNAME` must fix `iss`. JAAS needs `unsecuredLoginStringClaim_sub`. No SASL_SSL/SCRAM. 1.15 GB. |
| mcp with OAuth (second implementation) | Ready | 🟢 `springdocdemos/demo-spring-boot-mcp:fbdd92b9…` + `…-authorization-server:` same | `spring-mcp` | 401 + `resource_metadata`; token → initialize, tools/list (SSE), tools/call; bad token 401 | `iss` must equal `OAUTH2_ISSUER_URI` (fetch with `--connect-to`). No TLS. One tool calls the internet. |
| mcp client conformance | Ready (limits) | 🔵 `curlreview/mcp-conformance:1` (`@modelcontextprotocol/conformance@0.1.16`) | `mcp-conformance` | 32 server + 26 client scenarios; initialize and tools_call PASS; auth negative control FAILs as it should | Client must run beside the harness: for the port, run with `npx` on the host. |
| signalr second implementation | Ready | 🟢 `mcr.microsoft.com/signalr/signalr-emulator:1.7.2` | `signalr-emulator` (`jwt.py`) | JWT negotiate (401 without/wrong); long polling; REST broadcast and user send | WebSockets, SSE, MessagePack offered but untested. Serverless only. |
| socketio second implementation | Ready | 🔵 `curlreview/socketio-py:1` (python-socketio 5.18.1) | `socketio-py` | EIO4 polling, echo + ack, `/admin` auth, TLS; websocket via python client | Cert names localhost only. Git for Windows `--cacert` needs a relative path. |
| webtransport second implementation | Ready | 🟢 `martenseemann/webtransport-go-interop:v0.14.0` | `webtransport-go` (`wt-get.py`) | Subprotocol negotiation; bidi, uni, datagram hashes match; aioquic client via host UDP | One session per process. `transfer` on both sides deadlocks. |
| s3 strict SigV4 | Ready | 🟢 `andrewgaul/s3proxy:4.3.0` | `s3proxy` (`presign.py`) | `--aws-sigv4` PUT/GET/list; wrong key, anonymous, tampered presign → 403; bad payload hash rejected | `aws-chunked` untested (no reference sends it). 1.5 GB. |
| az (pin bump) | Ready | 🟢 `mcr.microsoft.com/azure-storage/azurite:3.38.0` | `azurite` (`azsk.py`) | Shared Key 201/200; `Date` + `x-ms-date` → 200; bad signature 403 | Container names ≥ 3 characters. |
| `--content-digest`, `--segments`, `--checksum` | Ready | 🔵 `curlreview/geminabox:1` (geminabox 4.1.1, `ruby:3.4.13-alpine3.24`) | `geminabox` | `Repr-Digest` equals SHA-256 of the full body, also on 206 | No `Content-Digest`, no `Want-*`. Bad ranges → 200, never 416. |
| `--privacy-pass` | Ready (limits) | 🔵 `curlreview/privacypass:1` (privacypass-config `fbed718`, `node:22.23.5-bookworm-slim`) | `privacypass` | 401 `PrivateToken` challenge; directory; issue → redeem 200 (`redeem.mjs`); tampered token 400 | No attester. 1.65 GB (workerd needs glibc). Same host and container port numbers. |
| `--masque` CONNECT-UDP | Ready (limits) | 🔵 `curlreview/masque-udp:1` (masque-go v0.6.0) | `masque-udp` | HTTP/3 to Caddy through CONNECT-UDP, in-network and via udp/39600 | Only quic-go's own client. Needs Go 1.26. |
| `--masque` CONNECT-IP | Ready (limits) | 🔵 `curlreview/connect-ip:1` (connect-ip-go v0.8.0) | `connect-ip` | Upstream integration: ping, http, http3, 1 MiB transfer, TCP filter | NET_ADMIN + `/dev/net/tun`. Fixed subnets: one copy at a time. IPv4 only. |
| `--odoh-proxy`, `--odoh-target` | Ready | 🟢 `jqtype/modoh-server@sha256:42bad512…` (0.3.3) + 🔵 `curlreview/odoh-client:1` | `modoh` | Client → relay → target answers; `/.well-known/odohconfigs` 200 | Relay forwards only over https: Caddy TLS front end, upstream as IP:port. |
| `--ohttp-relay`, `--ohttp-keys` | Ready | 🔵 `curlreview/ohttp-gateway:1` (oblivious-gateway-rs v0.3.1; ohttp-client v0.8.0) | `ohttp-gateway` | `/ohttp-keys` (X25519 + X-Wing); round trip with both; garbage → 400 | Keys change per start. A gateway, not a relay. |
| `--wireguard` | Ready | 🔵 `curlreview/wireproxy:1` (wireproxy v1.1.3) | `wireproxy` | Both reference curls fetch through a wireproxy client peer (tunnel and HTTP proxy) | Keys from env (`wg genkey`). One peer. |
| `--httpsig-*` | Ready | 🔵 `curlreview/httpsig-verify:1` (yaronf/httpsign v0.6.5, Go 1.27.4) | `httpsig-verify` | hmac-sha256 and ed25519 valid → 200; changed header/path/method or unsigned → 401 | Needs `@method @authority @path` and `created` within 300 s. Built-in `sign` subcommand makes test requests. |
| `--ratelimit-pace`, `--structured-fields` | Ready | 🔵 `curlreview/ratelimit:1` (express-rate-limit 8.7.5) | `ratelimit` | draft-8, draft-7 and draft-6 header shapes; 429 + `Retry-After` | `pk` hashes the client IP (differs host vs WSL). |
| `--cache-dir` | Ready | 🟢 `varnish:9.1.0` + go-httpbin | `varnish` | MISS/HIT with `Age`; 304 on INM and IMS; `Vary` | go-httpbin `/cache` sends `… UTC` dates, so IMS is ignored there. |
| `--cache-dir` with RFC 9211 `Cache-Status` | Ready (limits) | 🟢 `darkweak/souin:v1.7.10` + go-httpbin | `souin` | `Cache-Status` miss/stored then hit with ttl; 304; `no-store` detail | `key=` holds the URL as a bare token, invalid when the URL has a query: strict SF checks on `/cache/N` only. |
| `--sse` | Ready (limits) | 🔵 `curlreview/nchan:1` (nginx 1.30.8-r1 + nchan 1.30.8-r1 = Nchan 1.3.8) | `nchan` | Publish by POST; subscribe; `Last-Event-ID` resume returns only later messages; `event:` lines | No `retry:` field. The stream never ends: use `-m`. Ids are time-based. |
| `--jsonrpc` | Ready | 🟢 `ghcr.io/foundry-rs/foundry:v1.10.1` (`--entrypoint anvil`) | — | Single, batch, -32601, -32602, -32700, -32600; notification → 204 empty | Errors come as HTTP 200. 899 MB. |
| `--webdav-list` | Ready (limits) | 🟢 `sigoden/dufs:v0.47.0`; 🟢 `ghcr.io/hacdias/webdav:v5.18.0` | `webdav` | MKCOL, PUT, ETag 304, range 206, PROPFIND depth 1; hacdias depth infinity 207 | dufs: depth infinity 400, no `getetag`, empty PROPPATCH prop. Neither stores dead properties nor does `sync-collection`. |
| `--oauth2-*` device flow, `--dpop` | Ready (limits) | 🔵 `curlreview/oidc-provider:1` (oidc-provider 9.16.0) | `oidc-provider` | `authorization_pending`, `slow_down`, scripted approve → token, `access_denied`, `expired_token`; `use_dpop_nonce` + `DPoP-Nonce`, replay and wrong htu refused | `slow_down` is added by the wrapper (re-poll within 5 s). No `interval` in the device response. `ISSUER` must equal the published URL. |

## Medium smoke results (2026-12-04)

An interrupted session on 2026-12-02 pulled or built most Medium rows (both lists) and left 51 `docker/` folders,
committed unverified in `173345d`. On 2026-12-04 five agents (m1 HTTP/TLS/proxy, m2 FTP/SSH/mail, m3 LDAP/DNS/MQTT,
m4 extended protocols, m5 extension options) re-checked every folder that had smoke notes, finished the 18 without a
README, and smoke-tested every cached Medium image that had no folder. **68 rows (some cover several images): 67 Ready (34 with limits),
1 Deferred, none failed.** Each folder's `README.md` has the run command, smoke commands, results and digest.
Fixed on the way: `docker/wolfssh/Dockerfile` copied the libtool wrapper instead of the binary (rebuilt).

### Part A (original protocols)

| Area | Status | Image as pinned | `docker/` | Proven | Limits |
|---|---|---|---|---|---|
| HTTP echo + client cert | Ready | 🟢 `mendhak/http-https-echo@sha256:c4a81744…` | `http-https-echo` | Client-cert CN echoed; `{}` without `--cert` | Optional cert only (no refusal); Schannel can't present PFX |
| TLS mTLS terminator | Ready | 🟢 `ghostunnel/ghostunnel@sha256:65c4e34e…` | `ghostunnel` | `--allow-cn alice` → 200; no cert → 56 | Refusal is a handshake alert only; use WSL curl |
| HTTP faults / stubs | Ready | 🟢 `wiremock/wiremock@sha256:f8c42a38…` | `wiremock` | Faults → 52/52/56/1 | Docker Desktop turns a reset into a clean close |
| TLS CRL / revocation | Ready | 🟢 `smallstep/step-ca@sha256:a2b17872…` | `step-ca` | CRL 200; revoked → 60, good → 200 (both curls) | Schannel ignores `--crlfile` |
| HTTP Digest SHA-512, brotli | Ready (limits) | 🟢 `ghcr.io/psf/httpbin@sha256:c0a0cc39…` | `psf-httpbin` | MD5/SHA-256 200, SHA-512 401, wrong pw 401, br decoded | Needs the gthread command override; `stale` unreachable |
| HTTP/2 tiny windows, HPACK, trailers | Ready | 🔵 `curlreview/nghttp2:1` (`debian:sid-20261123-slim`, nghttp2 1.71.0) | `nghttp2` | 15-byte windows (hashes match); HPACK 64; trailers; h2c; nghttpx | No HTTP/1.1 (Git curl → 52) |
| TLS 1.0/1.1-only, OCSP staple + responder | Ready (limits) | 🔵 `curlreview/openssl-tls:1` (`alpine/openssl:3.5.9`) | `openssl-tls` | Legacy TLS only when forced (default → 35); `--cert-status` good 0, revoked 91, none 91; Schannel online OCSP revoked → 60 | 0-RTT and tickets not configured |
| HTTP/3 reference client (OpenSSL + GnuTLS) | Ready | 🔵 `curlreview/debian-curl:1` (`debian:sid-20261123-slim`, curl 8.24.0~rc2) | `debian-curl` | h3 200 with both; GnuTLS 300 KB hash matches; no `-k` → 60 | rc build; GnuTLS side is a small libcurl program (`h3get.c`) |
| Malformed TLS server | Ready (limits) | 🟢 `ghcr.io/tls-attacker/tlsattacker@sha256:9452c5a9…` | `tlsattacker` | Alert, bad cert length, bad Finished → 35 (both curls); good handshake → GET | One connection per container; TLS 1.2 RSA only |
| ML-DSA certificates (also Part B) | Ready (limits) | 🔵 `curlreview/nginx-mldsa:1` (`nginx:1.30.8-alpine`, OpenSSL 3.5.10) | `nginx-mldsa` | WSL curl verifies 4 chains; wrong anchor → 60 | Schannel can't verify ML-DSA (35) |
| HTTP/3 (lsquic) | Ready (limits) | 🟢 `litespeedtech/openlitespeed@sha256:65b65949…` | `openlitespeed` | h3 200, hash matches, alt-svc, QUIC ticket resumption | 0-RTT not proven; cert has no SAN (`-k`) |
| HTTP / SOCKS proxy with auth | Ready | 🟢 `3proxy/3proxy@sha256:3594ce85…` | `3proxy` | HTTP + CONNECT 200; bad/no pw 407; socks5h 200, bad → 97 | Basic proxy auth only |
| SOCKS5 (Dante) | Ready (limits) | 🟢 `bykva/dante@sha256:cdd0dbc7…` | `dante` | Username auth 200 (both curls); bad/no pw → 97 | `/init` broken (entrypoint overridden); **no GSSAPI** in this build |
| TFTP blksize/tsize/windowsize | Ready (limits) | 🔵 `curlreview/atftpd:1` (`debian:trixie-slim`, atftpd 0.8.0-8) | `atftpd` | Fedora curl on the network: md5 matches; missing → 68 | Container network only (Windows host times out) |
| DICT second server | Ready | 🔵 `curlreview/dico:1` (dicod 2.12) | `dico` | `d:hacker:jargon` → 150/151; unknown db → 550 | Drop the banner line before diffing |
| SMTP / IMAP (James) | Ready (limits) | 🟢 `apache/james@sha256:093b35e8…` | `james` | 587 STARTTLS+AUTH 0; wrong pw 67; imaps SEARCH | No reference logs in to its POP3 (APOP); From must match the user |
| SMTP / IMAP / POP3 (docker-mailserver) | Ready | 🟢 `mailserver/docker-mailserver@sha256:95c25391…` | `docker-mailserver` | 587 AUTH 0; wrong pw 67; pop3s list | 1 GB; ~40 s start |
| SMTP (OpenSMTPD) | Ready | 🔵 `curlreview/opensmtpd:1` (from `wodby/opensmtpd@sha256:577c523d…`) | `opensmtpd` | 587 AUTH 0; wrong pw 67; relay on 25 → 55 | AUTH user is `test`, not an address |
| IMAP / SMTP (mox) | Ready (limits) | 🟢 `r.xmox.nl/mox@sha256:8889e7b4…` | `mox` | imaps APPEND + FETCH; smtps wrong pw 67 | Submitted mail never reaches the Inbox (use APPEND) |
| IMAP / POP3 / SMTP (Cyrus test server) | Ready (limits) | 🟢 `ghcr.io/cyrusimap/cyrus-docker-test-server@sha256:41454bbd…` | `cyrus-docker-test-server` | LIST 6 folders; SMTP 0; SEARCH; POP3 list | **Accepts any password**; no TLS |
| FTP / FTPS / SFTP (ProFTPD) | Ready | 🔵 `curlreview/proftpd:1` (from `instantlinux/proftpd@sha256:4db4eed5…` + mod_tls) | `proftpd` | MLSD, explicit + implicit FTPS, upload, SFTP; wrong pw 67 (FTP and SFTP) | Passive ports must map P:P |
| FTP / FTPS (Go) | Ready | 🟢 `fclairamb/ftpserver@sha256:2f03de01…` | `ftpserver` | MLSD, explicit + implicit FTPS, read-only upload → 25, wrong pw 67 | Copy the JSON with ports moved into the agent's range |
| FTP ACCT and MS-DOS LIST | Ready (limits) | 🔵 `curlreview/pyftpdlib:1` (`python:3.12.16-slim`, pyftpdlib 2.2.0) | `pyftpdlib` | `--ftp-account` → 0; none → 67; wrong → 11; MS-DOS LIST served | No TLS; C curl never parses LIST |
| SFTP (Erlang ssh) | Ready (limits) | 🟢 `erlang@sha256:3dafa493…` (OTP 29, ssh 6.0.8) | `erlang-ssh` | GET, upload, rename, list; wrong pw 67 (both curls) | No SCP (exec off: curl exits 0 with 0 bytes); blank line after each list entry |
| SFTP (wolfSSH) | Ready (limits) | 🔵 `curlreview/wolfssh:1` (`debian:trixie-slim`, wolfSSH 1.6.0) | `wolfssh` | WSL: GET, upload, list; wrong pw 67 | Git curl can't exchange keys (2); SCP fails (78/25) |
| SFTP (Dropbear) | Ready (limits) | 🟢 `hectorm/dropbear@sha256:b7115a77…` (2025.88) | `dropbear` | Both curls: GET, upload, list; wrong pw 67; missing → 78 | SCP broken (78 / 25) |
| LDAP (glauth) | Ready (limits) | 🟢 `glauth/glauth:v2.5.5` | `glauth` | WSL search; wrong pw 67; anonymous 39; ldaps | No StartTLS |
| LDAP (lldap) | Ready (limits) | 🟢 `lldap/lldap:2026-09-22-alpine` | `lldap` | WSL search; wrong pw 67; ldaps; Git search | No StartTLS; anonymous refused at bind (38) |
| LDAP (OpenLDAP 2.6) | Ready | 🔵 `curlreview/openldap26:1` (`alpine:3.24.4`, OpenLDAP 2.6.15) | `openldap26` | Anonymous search; wrong pw 67; `--ssl-reqd` StartTLS; Git ldaps | WinLDAP has no StartTLS |
| `--doh-url` (BIND, DNSSEC) | Ready (limits) | 🟢 `internetsystemsconsortium/bind9:9.20@sha256:978201d9…` | `bind9` | kdig `+dnssec` A + RRSIG; WSL DoH | DoH is HTTP/2 only; intermittent exit 6 (retry) |
| `--doh-url` (Knot Resolver) | Ready | 🟢 `cznic/knot-resolver:v6.5.1@sha256:4dc5df42…` | `knot-resolver` | Git DoH (legacy), WSL doh2; `dnssec-failed.org` SERVFAIL EDE 9 | Recursion needs internet |
| `--doh-url` (AdGuard Home) | Ready | 🟢 `adguard/adguardhome:v0.107.80@sha256:e2e1b48c…` | `adguardhome` | DoH over https and http (Git), https (WSL) | Run `setup.sh` first |
| MQTT (NanoMQ) | Ready (limits) | 🟢 `emqx/nanomq:0.25.7-full@sha256:d70de1ed…` | `nanomq` | Both curls publish to 3.1.1 and v5 subscribers; retained; mqtts | Anonymous only; WSL curl has no mqtts |
| MQTT (RabbitMQ plugin) | Ready | 🟢 `rabbitmq:4.4.0-alpine@sha256:7b77c3d3…` | `rabbitmq-mqtt` | Publish, retained; wrong pw → 8 (CONNACK 4) | No TLS |
| MQTT (FlashMQ) | Ready | 🟢 `privatecoder/flashmq:v1.27.4@sha256:65a8c504…` | `flashmq` | Publish anon and with user; retained; wrong pw → 8 (CONNACK 5) | No TLS; password file made at run time |
| MQTT (HiveMQ CE) | Ready (limits) | 🟢 `hivemq/hivemq-ce:2026.5@sha256:bac6d4d1…` | `hivemq` | Publish to 3.1.1 and v5; retained; deny-all → 8 (CONNACK 5) | No password store in CE; no TLS |
| MQTT (Artemis acceptor) | Ready | 🟢 `apache/activemq-artemis:2.44.0-alpine@sha256:1bce124d…` | `artemis-mqtt` | Publish with user; retained; no/wrong pw → 8 (CONNACK 5) | No TLS |
| RTSP third implementation | Ready (limits) | 🟢 `ossrs/srs:v7.0.218@sha256:36c11cac…` | `srs` | OPTIONS 200 (both); ffprobe DESCRIBE/SETUP/PLAY; missing → 404 | References send only OPTIONS; needs an ffmpeg RTMP feed |
| IPFS gateway | Ready | 🟢 `ghcr.io/ipfs/rainbow:v1.24.1@sha256:4456aefb…` + `ipfs/kubo:v0.43.2` | `rainbow` | `--ipfs-gateway` ipfs:// (both); CAR 200; bad CID 400; missing 404 | Neither curl follows the subdomain gateway's 301 |

### Part B (extended protocols and extension options)

| Area | Status | Image as pinned | `docker/` | Proven | Limits |
|---|---|---|---|---|---|
| dns (every transport) | Ready | 🔵 `curlreview/routedns:1` (routedns v1.0.4) | `routedns` | kdig TCP A, NXDOMAIN; Git `--doh-url` | DTLS untested; DoH3 only by direct GET |
| redis / rediss (5 servers) | Ready | 🟢 valkey 9.2.0, redis 8.8.4, dragonfly v2.1.0, kvrocks 2.17.0, garnet 2.2.14 | `garnet` | `resp-smoke.sh`: NOAUTH, WRONGPASS, SET/GET, RESP3 types | Garnet has no requirepass; TLS/cluster not re-run |
| oci referrers | Ready | 🟢 zot v2.1.23, olareg v0.2.2, `registry:3.1.2` | `oci-referrers` | Referrers index with `OCI-Subject` (zot, olareg); registry 3 → 404 (fallback case) | No auth |
| amqp / amqp1 / stomp clients + brokers | Ready | 🟢 qpid-broker-j 10.1.1, lavinmq 2.11.2, rabbitmq 4.4.0 + web_stomp | `mq-clients` | 0-9-1 and 1.0 send/receive; wrong pw refused; web-stomp | Qpid AMQP 1.0 needs an existing queue; LavinMQ has no 1.0 |
| stomp / amqp1 (ActiveMQ Classic) | Ready | 🟢 `apache/activemq-classic:6.2.0` | `activemq-classic` | STOMP 1.2, AMQP 1.0; wrong pw refused | Any password accepted unless `ACTIVEMQ_CONNECTION_*` is set |
| mcp (Python SDK) | Ready | 🔵 `curlreview/mcp-python:1` (SDK v2.3.0) | `mcp-python` | initialize (SSE + session), tools/call; unknown session 404 | Auth mode not re-run; no TLS |
| signalr (Go) | Ready (limits) | 🔵 `curlreview/signalr-go:1` | `signalr-go` | negotiate; JSON and MessagePack invocation + stream | No long polling, auth or TLS |
| s3 (Garage) | Ready | 🟢 `dxflrs/garage:v2.6.0@sha256:4b5a318f…` | `garage` | `--aws-sigv4` PUT/GET/list; wrong secret 403; presign; aws-chunked, tampered chunk 400 | Region must be `garage`; no TLS |
| s3 (versitygw, streaming SigV4) | Ready | 🟢 `versity/versitygw:v1.11.0@sha256:8319a530…` | `versitygw` | aws-chunked PUT byte-exact; tampered chunk 403; presign; wrong secret 403 | Refuses SigV2; no TLS |
| gs (gcpemu) | Ready (limits) | 🟢 `linuxuser586/gcpemu:0.17.0@sha256:d892a243…` | `gcpemu` | **HMAC checked**: wrong secret 403, unknown id, inactive key refused; bad Bearer 401 | **Anonymous requests act as owner**; GOOG4 needs `x-goog-content-sha256`; no TLS |
| mqtt5 (BifroMQ) | Ready | 🟢 `apache/bifromq:4.0.1-incubating@sha256:4f1e0f61…` | `bifromq` | paho v5 properties, QoS 1, retained; wrong pw CONNACK 0x86 via `authhook.py` | Any login without the webhook; ~30 s warm-up; no TLS |
| xmpp (Tigase) | Ready | 🟢 `tigase/tigase-xmpp-server:8.4.3@sha256:6ac163d0…` (AGPL) | `tigase` | STARTTLS; SCRAM-SHA-256/-1, PLAIN; wrong pw not-authorized; BOSH 200, WS 101 | Self-signed cert; 7 volumes (`rm -fv`) |
| kafka (Event Hubs emulator) | Ready (limits) | 🟢 `mcr.microsoft.com/azure-messaging/eventhubs-emulator:2.2.1@sha256:be413f0d…` + Azurite 3.38.0 | `eventhubs-emulator` | SASL PLAIN produce/consume with keys + headers; malformed pw refused | **Wrong SharedAccessKey accepted**; `ACCEPT_EULA=Y`; advertises `localhost:9092`; no TLS |
| `--sse` (GRIP) | Ready (limits) | 🟢 `fanout/pushpin:1.42.0-1` | `pushpin` | Event delivered; `close` action ends the stream | No history (origin decides replay) |
| `--oauth2-*` device flow (Hydra) | Ready (limits) | 🟢 `oryd/hydra:v26.2.0` | `hydra` | Client credentials 200; bad secret 401; pending → approve → token | No `slow_down`, `access_denied`, `expired_token` |
| `--oauth2-*` device flow (Dex) | Ready | 🟢 `ghcr.io/dexidp/dex:v2.46.1` | `dex` | Client credentials; bad secret 401; pending, `slow_down`, approve → token | Rejection never reaches the poll |
| `--sse` (replay) | Ready | 🟢 `dunglas/mercure:v1.1.6` (AGPL) | `mercure` | Publish 200; no token 401; `Last-Event-ID: earliest` replays | Stream never ends (use `-m`) |
| `--httpsig` web-bot-auth | Ready (limits) | 🔵 `curlreview/caddy-webbotauth:1` (Caddy 2.11.9 + plugin `6762be2`) | `caddy-webbotauth` | `sign.sh` headers → 200; none, tampered, wrong authority/tag, expired → 401 | Needs 2 containers (key directory); ed25519 only |
| `--privacy-pass` (second issuer) | Ready (limits) | 🔵 `curlreview/pat-app:1` (`c614c06`, `alpine:3.24.4`) | `pat-app` | Directory; type-2/3 challenges; bogus token 400; Go client tokens → 200 | Pre-RFC directory path; ports map P:P |
| `--masque` CONNECT-UDP (Envoy) | Ready (limits) | 🟢 `envoyproxy/envoy:v1.39.6` | `envoy-connect-udp` | masque-go → Envoy → Caddy HTTP/3 200; wrong template 404 | Only quic-go's client; no auth |
| `--ohttp-*` second gateway | Ready (limits) | 🔵 `curlreview/ohttp-server:1` (ohttp v0.8.0) | `ohttp-server` | Encapsulated echo 200; wrong key / garbage → 422 | Echo only; keys served as `text/plain` |
| `--ohttp-relay` (real relay) | Ready (limits) | 🔵 `curlreview/ohttp-relay:1` (thibmeu `ccefb8f`) | `ohttp-relay` | Client → relay → ohttp-server and → ohttp-gateway 200; wrong type 415; GET 405 | Header stripping read from source, not observed |
| zsync delta download | Ready (limits) | 🔵 `curlreview/zsync:1` (zsync 0.6.2 + nginx) | `zsync` | SHA-1 match, 1 MB local / 13 KB fetched; bad SHA-1 → 2; Git multipart 206 | zsync client runs in the container |
| `--webdav-*` PROPPATCH, sync-collection | Ready (limits) | 🟢 `ghcr.io/jelmer/xandikos:v0.4.11@sha256:8a5f350e…` (GPL-3.0) | `xandikos` | PROPPATCH read back; REPORT sync delta; bogus token 412 | Arbitrary dead props 403; no auth on HTTP; XML Content-Type required |
| `--webdav-*` second server | Ready (limits) | 🟢 `rclone/rclone:1.76.0@sha256:7cbeec24…` | `rclone` | Basic 401; MKCOL/PUT/COPY/MOVE; `Overwrite: F` 412; LOCK/UNLOCK | PROPPATCH stores nothing; no sync REPORT |
| `--jsonrpc` (bitcoind) | Ready | 🟢 `bitcoin/bitcoin:32.1-alpine@sha256:84e306bd…` | `bitcoin` | Notification → **204**; batch drops notifications; wrong pw 401 | 1.0-style errors use 404/500 |
| `--jsonrpc` (geth) | Ready | 🟢 `ethereum/client-go:v1.17.10@sha256:5015dcab…` | `geth` | Notification → **200 empty body**; empty batch -32600; errors | All errors HTTP 200; no auth |
| `--wireguard` (kernel WireGuard) | Ready (limits) | 🟢 `linuxserver/wireguard:1.0.20260223-r0-ls130@sha256:10db56ad…` | `wireguard` | Peer container via host UDP: handshake, HTTP 200; wrong key → 28 | NET_ADMIN; a Windows host peer is Probable |
| `--npipe` | Deferred | none (`\\.\pipe\docker_engine`) | `npipe` | PowerShell pipe client and `docker` → `/_ping` 200 | Git curl cannot open a named pipe (7 / 28); waits for a port run |

### Reference-client lessons from this round

- Schannel cannot verify ML-DSA certificates (35); it checks OCSP online through AIA, not the staple.
- OpenSSL curl needs `--ciphers DEFAULT@SECLEVEL=0` plus `--tlsv1.x --tls-max 1.x` for TLS 1.0/1.1.
- No reference client shows HTTP/3 0-RTT (no `--ssl-sessions` in the container curls); a packet capture is needed.
- libssh2 SCP fails against wolfsshd 1.6.0 and the Dropbear image; against an exec-disabled server (Erlang) both
  curls exit 0 with 0 bytes. Git curl (WinCNG) cannot exchange keys with wolfSSH 1.6.0. Dropbear 2025.88 needs no
  key-exchange workaround.
- C curl has no FTP wildcard option, so it never parses LIST output: judge the port's LIST parsing against
  `ftplistparser` rules.
- C curl reports any refused MQTT CONNACK as exit 8; compare the code in the message (RabbitMQ 4, others 5). After a
  QoS 0 publish it exits 0 without waiting, so a broker dropping the connection is not seen.
- Git curl cannot open Windows named pipes; use PowerShell `NamedPipeClientStream`.
- No reference can make Privacy Pass tokens, OHTTP encapsulation, CONNECT-UDP or WireGuard: only project clients prove
  the positive path.
- C curl GOOG4 is `--aws-sigv4 goog:goog:auto:storage` (curl adds the 4). C curl cannot send streaming aws-chunked:
  `docker/garage/s3-chunked.py` is the reference. boto3 presigned URLs default to SigV2 on custom endpoints.
- Servers unfit for "wrong key is refused" tests: Event Hubs emulator, gcpemu (anonymous), Cyrus test server.
- (2026-12-05) Container reference clients (byo-curl) cannot reach mocks on the Windows host's loopback, and WSL (NAT
  mode) cannot reach Windows-side mocks either. Run the mock in 🟢 `python:3.12.16-slim` on the Docker network instead
  (for HTTP/2 misbehaviour, `pip install h2==4.3.0` for a hyper-h2 h2c mock). WSL's port relay also binds Windows
  `127.0.0.1`: give WSL mocks their own ports.
- (2026-12-05) byo-curl's bundled MIT `kinit`/`kvno` make the Kerberos ccache for Negotiate tests on the KDC network,
  and its bundled `openssl s_server` (entrypoint overridden to `sleep`, PKI mounted) gives curl 8.23.0/OpenSSL 4.1.1
  reference results for CRL and TLS cases.
- (2026-12-05) Schannel's reference curl cannot use any P12 client certificate on this machine (RSA:
  `SEC_E_ALGORITHM_MISMATCH`/`SEC_E_INTERNAL_ERROR`; EC: `SEC_E_UNKNOWN_CREDENTIALS`), so Windows client-certificate
  success paths have no reference.

## New uses in the 2026-12-07 review

No new images were pulled. Images already listed were used for these new reasons:

- 🟢 `nginx:1.30.8-alpine` with `auth_basic` in front of 🟢 `mccutchen/go-httpbin:2.26.0` (env `MAX_BODY_SIZE=20000000`)
  on one Docker network: a real origin that answers 401 early and discards the declared body, which exposes the
  `--anyauth` + `Expect: 100-continue` desync (STD-328) and the stdin retry (STD-333). nginx logs the upload bytes as a
  request line when the client reuses the connection.
- 🟢 `ubuntu/squid:6.6-24.04_edge`: a 407 to an upload over 1 MiB with `Expect` (STD-328, `--proxy-anyauth`).
- 🟢 `caddy:2.11.9-alpine` (`protocols h1 h2 h3`, `file_server`) behind a Python UDP loss/reorder proxy
  (`udploss.py LPORT HOST PORT loss reorder`): the reproducer for HTTP/3 stalls under loss (STD-329). Compare with
  byo-curl through the same kind of proxy.
- 🟢 `python:3.12.16-slim`: runs aioquic, hyper-h2 and raw WebSocket mocks, a QUIC Version Negotiation responder, and
  mocks on a Docker network so byo-curl can reach them; also generates brotli test bytes.
- 🟢 `eclipse-mosquitto` with a self-made TLS listener and self-signed certificate: MQTTS certificate checks.
- 🔵 `curlreview/coap:1` (libcoap) as the target behind mock CONNECT-UDP (RFC 9298) and SOCKS5 UDP ASSOCIATE proxies;
  🟢 `martenseemann/webtransport-go-interop:v0.14.0` through the same proxies. No reference curl can do CONNECT-UDP,
  so these are judged against RFC 9297/9298 and the port's ADR-1546.
- 🟢 `apache/kafka:4.4.0` with SASL PLAIN and SCRAM listeners (SCRAM users could not be created: only refusals tested).
- 🟢 `i81b4u/byo-curl:8.23.0-2026120101` as the curl 8.23.0 reference for SFTP `--crlf`, `known_hosts` and RTSP `-L`,
  and as a GSS-API reference client on the KDC network (`--negotiate`, `--service-name`, cross-host redirects).
- 🔵 `curlreview/krb5-kdc:1` with `SERVICE_PRINCS="HTTP/web.test.local HTTP/evil.test.local"` and Python mocks that
  log `Authorization`: Negotiate tokens after redirects (STD-327); `kadmin.local -q "modprinc +ok_as_delegate …"` for
  `--delegation policy` (STD-332). Docker is not reachable from inside WSL: start the KDC from Windows, publish it on
  `127.0.0.1`, run `kinit` inside the KDC container and copy the ccache out.

## New uses in the 2026-12-08 review

No new images were pulled. Images already listed were used for these new reasons:

- 🔵 `curlreview/debian-curl:1` (curl 8.24.0-rc2) and 🔵 `curlreview/curl-fedora:1` (curl 8.21) as extra RTSP
  references: curl 8.23.0 changed how the tool's `OPTIONS *` handles a reply body and a short reply, so 8.21/8.22
  and 8.23+ differ (System32 curl has RTSP turned off at runtime, so byo-curl 8.23.0 is the RTSP reference).
- 🟢 `eclipse-mosquitto:2.1.2-alpine` with a password listener beside the anonymous one: needs
  `per_listener_settings true`, otherwise the anonymous listener refuses every client with CONNACK code 5.
- 🔵 `curlreview/apache-gssapi:1` with `GssapiDelegCcacheDir /tmp/deleg` in `<Location /negotiate>` (then
  `apache2ctl graceful`): stores each client's delegated TGT, so `klist -f`, `kinit -R` and `kvno` inside the container
  prove `--delegation` end to end.
- 🔵 `curlreview/krb5-kdc:1` with a KEYRING ccache (`KEYRING:session:<name>`, filled from a FILE ccache with
  `krb5_cc_copy_creds`, as WSL has no `kinit`): `--delegation policy` per ccache type.
- 🟢 `ubuntu/squid:6.6-24.04_edge`: CONNECT now smoke-tested with Basic, Digest and anyauth 407 retries and a 2 MB upload
  through the tunnel (NTLM still untested).
- 🟢 `rabbitmq:4.4.0-alpine` with a `max-length 1` / `overflow reject-publish` policy (`rabbitmqctl set_policy lim '^lim$'
  '{"max-length":1,"overflow":"reject-publish"}' --apply-to queues`) and the STOMP plugin: proves whether amqp, amqp1
  and stomp report a publish the broker refuses.
- 🟢 `mcr.microsoft.com/azure-storage/azurite:3.38.0` (started with `--cert`/`--key`) and 🟢 `andrewgaul/s3proxy:4.3.0`:
  listing pagination with `maxresults=2`/`max-keys=2` and keys holding `+ & = % ~ é`.
- Windows host mocks for UDP: run asyncio servers and loss proxies on `SelectorEventLoop` and turn off
  `SIO_UDP_CONNRESET`, or an ICMP port-unreachable silently stops the proxy. A container reference client cannot show
  "nothing listening on UDP" (Docker's NAT swallows the ICMP): run it against the container's own `127.0.0.1`.

## New uses in the 2026-12-10T2143 review

No new images were pulled. Images already listed were used for these new reasons:

- 🟢 `rabbitmq:4.4.0-alpine` and 🟢 `apache/activemq-artemis:2.44.0-alpine` restarted with `docker restart` mid-test:
  `rabbitmqctl list_queues name messages messages_persistent` before and after proves which amqp, amqp1 and stomp
  messages survive a broker restart. Writing a received message to an unwritable `-o` path (or `/dev/full`) and listing
  the queue again proves whether a failed write consumed it.
- 🟢 `ghostunnel/ghostunnel:v1.11.5-alpine` as the TLS front of 🟢 `apache/kafka:4.4.0` (advertised listener set to the
  ghostunnel address): a working `kafkas://` target. Also in front of samba, signalr, socketio and mcp for their TLS variants.
- 🟢 `eclipse-mosquitto:2.1.2-alpine` with `max_packet_size`: an mqtt5 publish the client must refuse before sending.
- 🟢 `nats:2.15.3-alpine` with per-user publish/subscribe permissions: a refused publish and `%{size_upload}`.
- 🟢 `prosodyim/prosody:13.0` with `c2s_direct_tls_ports = { 5223 }` and a mounted localhost certificate: `xmpps://`
  (direct TLS); a message to `unreachable.invalid` shows the asynchronous bounce in the Prosody log.
- 🟢 `i81b4u/byo-curl:8.23.0-2026120101` as the `openssl s_server` 4.1.1 host for the Linux TLS trace comparisons, with
  its ports published to the host (results equal WSL OpenSSL 3.5.5 servers).
- Docker Desktop's engine stopped once during this run (it takes every container down with exit 255): reviewers had to
  restart it and re-run interrupted batches. Check `docker ps` before trusting a "connection refused".

## New uses in the 2026-12-18T1524 review

The port's target moved to **curl 8.24.0** (its ADR-1641), so the references moved with it:

- **Windows primary reference:** the official curl 8.24.0 build from curl.se (`curl-8.24.0_1-win64-mingw`, LibreSSL,
  brotli, zstd, libpsl, libssh2, nghttp2, ngtcp2/nghttp3, WinLDAP). Not a Docker image; it replaces System32 curl as
  the primary and covers what used to need Git for Windows and winget curl. System32 8.23.0 stays the reference for
  Schannel-only text (no Schannel build of 8.24.0 exists). Its limits: it is not a Unicode build (give non-ASCII URLs
  through a UTF-8 `-K` file); it cannot download FTPS from vsftpd (exit 18 every time; compare Windows FTPS against
  ProFTPD); `--hostpubmd5` says "MD5 fingerprint not available".
- 🟢 `i81b4u/byo-curl:8.24.0-2026121601` (OpenSSL 4.1.1, libssh, HTTP/3, GSS-API, OpenLDAP 2.7) and 🟢
  `curlimages/curl:8.24.0` (OpenSSL 3.5.10, libssh2) are the Linux 8.24.0 references. Prefer curlimages for OpenSSL
  error text (the port follows OpenSSL 3) and for SSH (libssh2). Keep 🟢 `i81b4u/byo-curl:8.23.0-2026120101` only to tell
  an 8.23→8.24 change apart. byo-curl is Alpine (musl): the glibc Linux port does not run in it.
- 🔵 `curlreview/debian-curl:1` as the glibc host that runs the **Linux port** inside a server network (binary mounted
  read-only, `--entrypoint` set to it). Needed when WSL cannot reach mocks bound to Windows `127.0.0.1`; results
  matched WSL where both worked.
- Reference containers can share the server's network namespace (`--network container:<server>`), so `localhost` is
  the same address for reference and port.
- 🟢 `alpine/openssl:3.5.9` as a multi-port `openssl s_server` host (18 instances) and 🟢 `python:3.12-alpine` as the
  mock host for the Linux TLS, STARTTLS and DoH comparisons.
- 🟢 `caddy:2.11.9-alpine` with `file_server` and the client's `--alt-svc` file: proves whether the port moves to h3 on
  its own (found STD-479 on Windows).
- 🟢 `apache/kafka:4.4.0`: **SCRAM users can now be created**: `kafka-storage.sh format … --add-scram
  "SCRAM-SHA-256=[name=bob,password=bpw]" --add-scram "SCRAM-SHA-512=[name=carol,password=cpw]"`, with listener JAAS
  `ScramLoginModule required;`. SSL works with `ssl.keystore.type=PEM` and `ssl.keystore.location` pointing at a file
  holding the certificate and key.
- 🟢 `coredns/coredns:1.15.0` with a zone holding a large TXT set: forces UDP truncation and the dns:// TCP retry.
- 🟢 `sigoden/dufs:v0.47.0` (WebDAV) as the **negative server** for `--resumable-upload` (no tus, no IETF draft): found
  EXT-215. 🟢 `floci/floci-gcp:0.13.0` as the gs server for the port's XML API.
- 🟢 `mcr.microsoft.com/azure-storage/azurite:3.38.0` over HTTPS: Shared Key from `azsk.py` gets 403 on container
  create; a SAS with `spr=https,http` works.
- 🔵 `curlreview/webtransport:1` (aioquic, draft-02 settings) is now **refused by the port**, which speaks WebTransport
  draft-16 only (`SETTINGS_WT_ENABLED` 0x2c7cf000). Use 🟢 `martenseemann/webtransport-go-interop:v0.14.0`.
- 🔵 `curlreview/exim:1`: empty `/var/mail/<user>` with `rm -f`, not `: >` (that leaves a root-owned file and Exim then
  refuses delivery).
- Python UDP loss proxy on Windows: `socket.ioctl` rejects `SIO_UDP_CONNRESET`; returning from `error_received` is enough.

## New uses in the 2026-12-21T1902 review

No new images were pulled or built. Images already listed were used for these new reasons:

- 🟢 `nginx:1.30.8-alpine` with `http2 on`, `keepalive_requests 5` and `limit_rate 200k`: sends GOAWAY while `-Z`
  streams are active, which exposes truncated files.
- 🟢 `caddy:2.11.9-alpine` with h3 and Alt-Svc: shows whether the certificate-check options (`--require-sct`,
  `--mldsa-verify`, `--dane`) apply over QUIC. Publish TCP and UDP on the same port number inside and outside.
- 🟢 `python:3.12.16-alpine` with `python -m http.server`: a real server whose 304 repeats no validator (`--cache-dir`).
- 🟢 `versity/versitygw:v1.11.0` and 🟢 `pgsty/minio`: `?tagging` sub-resource uploads.
- 🟢 `tusproject/tusd:v2.10.3` behind a Python TCP proxy that breaks one connection after about 100 KB. Use the upload URL
  `/files` without a trailing slash: with one, the file name is appended and tusd answers 405.
- 🔵 `curlreview/privacypass:1` with a logging proxy: shows whether issuer requests bypass the proxy. Its two workers
  sometimes clash on port 9229 at start; restart until `privacypass ready`.
- 🔵 `curlreview/openldap26:1` with a certificate that does not name the host, for Windows `-k`. `--resolve` is useless for
  WinLDAP name tests, because WinLDAP resolves names itself (this made STD-472 wrong).
- 🔵 `curlreview/apache-gssapi:1` as a Negotiate **proxy** (`proxy`, `proxy_http`, `proxy_connect`, a `ProxyRequests On` vhost);
  `/both/` proves connection-bound authentication.
- 🔵 `curlreview/webtransport:1` as the host for a raw aioquic HTTP/3 mock that sends malformed frames.
- 🔵 `curlreview/pyftpdlib:1` stands for a pyftpdlib with `use_sendfile=False` serving `/proc`: the only real FTP server found
  that answers `SIZE` 0 and then sends data (installed with pip in a Python container this time).
- 🟢 `servercontainers/samba` with several `smbd` instances in one container: NTLMv1 allowed, NTLMv2 only, signing
  mandatory, SMB2 minimum, guest mapping, NTLM disabled.
- 🟢 `apache/kafka:4.4.0` with a `consumer_byte_rate` quota (throttled fetches) and with OAUTHBEARER's unsecured validator.
- 🟢 `nats:2.15.3-alpine` with JetStream: request/reply status headers. 🟢 `emqx/emqx:6.3.3`: a second MQTT 5 broker with TLS and
  WebSocket. 🟢 Spring's MCP demo with its authorization server: an MCP server that requires OAuth.
- 🟢 RabbitMQ, Artemis and ActiveMQ classic: redelivery after a failed write to **stdout** (`| true`, `> /dev/full`), with
  bodies under and over 4096 bytes. Mount `enabled_plugins`; running `rabbitmq-plugins` as root first leaves a cookie
  file the server cannot read, and it stops at start.
- 🟢 `python:3.12-slim` as a Linux lab that holds scripted mocks, both 8.24.0 references and the port together.
- 🟢 `linuxserver/openssh-server`: `--ssh-jump` needs `AllowTcpForwarding yes`; parallel runs need
  `MaxStartups 300:30:400` and `PerSourcePenalties no`.
- 🟢 `jqtype/modoh-server`: the port needs the path in `--odoh-target https://host/dns-query`.

## New uses in the 2026-12-23T0615 review

No image was pulled or built. Images already on this machine were used for these new reasons:

- 🟢 `httpd:2.4.71-alpine` with `SSLProtocol TLSv1.2` and `SSLVerifyClient require` inside a `<Location>`: asks for the client
  certificate by TLS 1.2 renegotiation, which hangs the Linux port.
- 🟢 `pgsty/minio`: real check of `--aws-sigv4` path signing with names holding `= ( ) + : ' @ , ; & $ !`.
- 🟢 `registry:2.8.3` with the `s3` storage driver on MinIO (`REGISTRY_STORAGE=s3`): a real registry that answers blob HEAD
  and GET with a 307 to storage.
- 🟢 Azurite 3.38.0 over TLS (`--cert`, `--key`; `az://` speaks only TLS): sub-resource PUTs with and without
  `x-ms-blob-type`. 🟢 `floci/floci-az:0.17.0` behind a TLS proxy gives the second opinion: it routes on the query.
- 🔵 `curlreview/openldap26:1` with an entry whose `description` holds line breaks: forged entries in LDAP output.
- 🟢 `nginx:1.30.8-alpine` with `http2 on` and a static file: answers uploads with 405 before reading them, which stops a
  whole `-Z` run. With one TLS 1.2 cipher suite, it shows which suites the port's default list lacks.
- 🟢 `servercontainers/samba` with a file truncated during the transfer: short downloads reported as success.
- 🟢 `sigoden/dufs:v0.47.0`: names with `%`, `#`, `+` and accents for `--webdav-sync`, and the target for generated upload code.
- 🟢 `adguard/dnsproxy:v0.86.0`: DoT, DoQ, DoH and UDP on one resolver with private names and our own certificate.
- 🟢 `apache/activemq-artemis:2.44.0-alpine`: second AMQP 1.0 broker for acknowledgement tests. 🟢 `gogost/gost:3.3.3`: messaging
  schemes through HTTP CONNECT and SOCKS5 with a login, and a SOCKS5 UDP relay for coap and dns.
- 🟢 `linuxserver/openssh-server` with a changed host key for `known_hosts` tests.
- 🟢 `envoyproxy/envoy:v1.39.6`: a real HTTP/2 CONNECT proxy for large uploads. It is no use for `--masque`: it answers the
  HTTP/1.1 upgrade with 200, and the port needs 101.
- 🟢 `crossbario/autobahn-testsuite:25.10.1`: 243 WebSocket cases, port against curl 8.24.0.

Methods worth keeping:

- To reach a container from WSL, publish its port on the Windows address of the WSL switch (`ip route show default` in WSL) as
  well as on `127.0.0.1`.
- `curlimages/curl:8.24.0`, exported and run through its own musl loader, gives a native curl 8.24.0 in WSL, on the same files
  and user as the port.
- `wsl -- bash -c "..."` loses `$VAR`; put the commands in a script file and run that.
- The Windows HTTP/2 upload hang shows in about 1 of 10 single 3 MB uploads to a raw-frame mock, but rarely with Node's server.

## New uses in the 2026-12-27 review

This run was on a machine with no cached `curlreview/*` images and no WSL Ubuntu.

- 🟢 `balabit/syslog-ng:latest` (new, not pinned): `syslog` and `syslogs` collector over UDP, TCP and TLS, with mutual TLS.
  A collector that requires a client certificate shows whether a rejected sender is told.
- 🟢 `ubuntu:26.04` with apt `rsyslog` and `rsyslog-gnutls`: a second syslog collector. With apt `curl` (8.18) it is also
  an SMB reference.
- 🟢 `python:3.14-trixie` with pip `python-qpid-proton`: an AMQP 1.0 server for aborted deliveries and map or list bodies.
- 🟢 `nginx:1.30.8-alpine` and `nginx:1.28.3-alpine` with `http2 on`, a static file, `keepalive_timeout 0` and
  `lingering_close off`: an early answer to an HTTP/2 upload followed by a close.
- 🟢 `linuxserver/openssh-server`: add `PerSourcePenalties no`, or repeated failed logins get the client blocked.
- 🟢 `curlimages/curl:8.24.0`: the Linux reference, run directly or as a root filesystem under `chroot` in WSL.

Method: without a WSL Ubuntu, `docker create ubuntu:26.04`, `docker export` it and `wsl --import` the file as a temporary
distro. It reaches containers published on `127.0.0.1`. Remove it with `wsl --unregister` when the run ends.

## New uses in the 2027-01-01 review

No new image. The run stopped pulling images part way (disk and memory short).

| Image | New reason |
| --- | --- |
| `nginx:1.30.8-alpine` | Early answers and repeated `-d`/`-T` uploads over HTTP/2; `-Z` connection reuse over HTTP/1.1 and HTTP/2 against curl 8.24.0. |
| `linuxserver/openssh-server:10.3_p1-r2-ls244` | SFTP and SCP differential cases, bad password and unknown host key, from Windows. |
| `ubuntu:26.04` | Exported and imported as a temporary WSL distro, with its own `sshd`, to run the Linux build where no distro was installed. |
| `curlimages/curl:8.24.0` | Exported root file system run inside that distro as the Linux reference. Rewrite its absolute library symlinks and start it through its `ld-musl` with `--library-path`. |

On this machine `docker run` with a bind mount of a scratchpad folder hung; `docker create`, `docker cp`, `docker start`
worked.

## New uses in the 2027-01-01T0647 review (narrow)

Each image was pulled, used and removed before the next. Certificates were a throwaway CA and one server certificate
(SAN `localhost`, `127.0.0.1`, the WSL gateway address), copied in with `docker cp`.

| Image | New use |
|---|---|
| `rabbitmq:4.4.0-alpine` | TLS on 5671 (`amqps`, `amqp1s`) and STOMP TLS on 61614, through `conf.d` and `enabled_plugins`. |
| `mcr.microsoft.com/azure-storage/azurite:3.38.0` | HTTPS (`--cert`, `--key`) for `az://`. Container names need 3 characters. |
| `floci/floci-az:0.17.0` | `abfs://` redirected with `--connect-to ::127.0.0.1:P`; `abfss://` through a small Python TLS front end. |
| `greenmail/standalone:2.1.2` | `imaps`, `pop3s`, `smtps` with our own keystore (`-Dgreenmail.tls.keystore.file`, PKCS12). |
| `osixia/openldap:1.5.0` | `ldaps` with our certificate in `/container/service/slapd/assets/certs/`. |
| `eclipse-mosquitto:2.1.2-alpine` | `mqtts`, `mqtt5s`, `mqtt5+ws` with a password file. |
| `redis:7.4.12-alpine`, `memcached:1.6.39`, `nats:2.15.3-alpine` | TLS listeners (`rediss`, `memcacheds` with `-Z`, `natss`). |
| `mccutchen/go-httpbin:2.26.0` | `wss` echo (`HTTPS_CERT_FILE`, `HTTPS_KEY_FILE`). |
| `apache/kafka:4.4.0` | `kafkas` and SASL_SSL PLAIN: PEM keystore in a `server.properties`, started with `kafka-storage.sh` and `kafka-server-start.sh` (the image's own configure script fails on SSL listeners). |
| `prosodyim/prosody:13.0` | `xmpp`, `xmpps`. |
| `ghcr.io/bavix/gripmock:3.23.8` | `grpcs`. |
| `servercontainers/samba` | `smbs` through a Python TLS front end. |

- `server-everything` also runs straight on the host with `npm install` (no image), over Streamable HTTP and stdio.
- A freshly imported WSL distro (NAT) cannot reach Windows loopback, and Docker's publish on the WSL gateway address
  timed out. A Python TCP forwarder on the gateway address worked.
- Run process-start tests with `NoDefaultCurrentDirectoryInExePath` unset: the review shell sets it, which hides
  current-directory program searches.

## Open follow-ups

- Smoke-test still-untested pairings: gophers and smbs behind HAProxy, squid NTLM,
  MQTT over WebSocket on EMQX, STOMP over TLS, Kerberos from the Windows host, kafkas with SASL (SCRAM users now work, see 2026-12-18T1524).
- A real MASQUE (CONNECT-UDP) proxy to replace the mocks.
- Decide whether to run IIS in a Windows-containers session (now also covers FTP MS-DOS LIST).
- Medium rows still not done (heavy or a build nobody started): sigstore stack, Let's Encrypt Boulder,
  `oauth-device` build, a gRPC Connect JSON upstream behind Envoy, Dante with GSSAPI, HTTP/3 0-RTT proof.
- `--npipe`: run the port against `\\.\pipe\docker_engine` (see `docker/npipe/`).

## New uses in the 2027-01-01T1739 review

No new image in the tables. `curlreview/signalr:1` and `curlreview/socketio:1` were built and removed after the run.

| Image | New use |
|---|---|
| `martenseemann/webtransport-go-interop:v0.14.0` | Also serves plain HTTP/3, so the port's `--http3-only` is the comparison for `webtransport` TLS options. Run `while true; do ./server; done` for one session after another. |
| `linuxserver/openssh-server:10.3_p1-r2-ls244` | Jump host for `--ssh-jump` (set `AllowTcpForwarding yes`, restart); host-key and `--hostpubsha256` checks. |

- From WSL, reach a UDP container through a small Python UDP forwarder on the Windows address of the WSL switch.
