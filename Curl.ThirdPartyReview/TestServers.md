# Test servers used by fitness reviews

This file records every Docker image the reviews use as a **test server**, why, and how to run it. Every protocol the
port supports has a row. Keep it current: when a run uses a new image, or uses one for a new reason, update this file
in the same commit as the report.

**State on 2026-11-25:** two rounds of pulling, building and smoke-testing on this machine.
- Round 1 (planned set): 48 servers, 47 pass from the Windows host; `tftpd` passes only from a client container.
- Round 2 (High-priority research candidates): 25 images, all pass (several with limits). IIS was left out: it needs
  Docker Desktop in Windows-containers mode, which stops every Linux server.
- Four images are now superseded (listed at the end). Only RTMP is deliberately not downloaded.
- Smoke checks used reference curl or the protocol's own client, never the .NET port.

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
  output with `-o /dev/null`, never `-o NUL` (Git Bash writes a real file named `nul`).

## Colour key for images

| Marker | Meaning |
|---|---|
| 🟢 | Downloaded from a registry, pinned, smoke-tested on this machine (2026-11-25). |
| 🔵 | Built locally from `docker/<name>/` (tag `curlreview/<name>:1`), smoke-tested on this machine (2026-11-25). |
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

- **Git for Windows curl 8.22.0** is a debug build (stderr starts with `WARNING: this libcurl is Debug-enabled`; ignore
  it when diffing) and has **no HTTP/2 and no HTTP/3**. HTTP/2 comparisons, and DoH against HTTP/2-only servers
  (unbound, dnsdist), must use WSL curl.
- **Git for Windows curl cannot do Digest SHA-256** (exit 94): Schannel builds hand Digest to Windows SSPI, which has
  no SHA-256. Use WSL curl as the reference for SHA-256 Digest.
- **Git for Windows curl run from Git Bash sends non-ASCII arguments in the ANSI code page** (`jörg` arrives as
  `j�rg`). Send UTF-8 mail addresses and user names from WSL.
- **`--haproxy-clientip`:** the two reference curls write different destination addresses into the PROXY header
  (Git for Windows: the client IP; WSL: 127.0.0.1). Compare only the source address.
- **WSL curl 8.18** has no HTTP/3. No reference client here speaks HTTP/3; only aioquic was used.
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
| ftps | Ready | 🔵 `curlreview/vsftpd:1` (`FTPS=required`); 🟢 `drakkan/sftpgo:v2.7.6-alpine` | `vsftpd`, `sftpgo` | vsftpd: explicit AUTH TLS with `require_ssl_reuse=YES` (`--no-sessionid` fails with exit 18). SFTPGo adds **implicit FTPS** (port 990 style). |
| gopher | Ready | 🔵 `curlreview/gopher:1` (Gophernicus 3.1.1) | `gopher` | Menu, text and directory selectors pass. `GOPHER_HOST`/`GOPHER_PORT` set the address written in menus. |
| gophers | Ready (limits) | 🔵 `curlreview/gopher:1` behind 🟢 `haproxy:3.2.27-alpine` | `gopher`, `haproxy` | No TLS in the image; HAProxy is the TLS front end (proven for wss). Not yet smoke-tested as a gopher pair. |
| http | Ready | 🟢 `nginx:1.30.8-alpine`; 🟢 `httpd:2.4.71-alpine`; 🟢 `mccutchen/go-httpbin:2.26.0` | `nginx` | go-httpbin: Digest SHA-256 (WSL curl only), chunked trailers, `/drip`, redirects, cookie round trips, gzip/deflate. **No brotli or zstd** (`/brotli` 501, `/zstd` 404). |
| https | Ready | 🟢 `caddy:2.11.9-alpine` | `caddy` | `tls internal`; HTTP/1.1 and HTTP/2 pass; HTTP/3 advertised but untested (no client). The site port must equal the published port. Its CA changes each start: copy `/data/caddy/pki/authorities/local/root.crt`. |
| http(s) via proxy | Ready | 🟢 `ubuntu/squid:6.6-24.04_edge`; 🟢 `gogost/gost:3.3.3`; 🟢 `mitmproxy/mitmproxy:12.3.1` | `squid` | squid: Basic and Digest proxy auth. gost: **HTTPS proxy** (TLS to the proxy, `--proxy-insecure`), **HTTP/2 proxy** (`--proxy-http2`, CONNECT only: use `-p` or an https target), HTTP proxy with auth. mitmproxy: plain HTTP. squid NTLM and CONNECT not yet smoke-tested. |
| PROXY protocol | Ready | 🟢 `haproxy:3.2.27-alpine` | `haproxy` | `bind :80 accept-proxy` echoes the source: `--haproxy-protocol` and `--haproxy-clientip` pass; without the header the connection drops (exit 52). |
| SOCKS proxies | Ready | 🟢 `serjs/go-socks5-proxy:v0.0.4`; 🟢 `gogost/gost:3.3.3` | — | SOCKS5 user/password (go-socks5-proxy). SOCKS4 and SOCKS4a (gost); SOCKS4 needs an address the client can resolve. |
| ipfs / ipns | Ready | 🟢 `ipfs/kubo:v0.43.2` | — | `daemon --offline`; gateway and `curl --ipfs-gateway ipfs://<cid>` pass. |
| imap / imaps | Ready | 🟢 `dovecot/dovecot:2.4.5`; 🟢 `stalwartlabs/stalwart:v1.2.0`; 🟢 `greenmail/standalone:2.1.2` | `dovecot24`, `stalwart` | **OAuth end to end now works**: Dovecot 2.4 validates Keycloak tokens (OAUTHBEARER, XOAUTH2; userinfo mode, scope `openid`); Stalwart issues its own tokens (`get-token.sh`, no browser). Dovecot 2.4 replaces 2.3.21; its container ports are 31143/31993/31110/31995. Stalwart needs the full address as login and refuses plain AUTH without TLS. Found STD-199 and STD-200 (on 2.3.21). |
| ldap / ldaps | Ready | 🟢 `osixia/openldap:1.5.0`; 🟢 `nowsci/samba-domain:20261101025201`; 🟢 `freeipa/freeipa-server:almalinux-10-4.13.4` | `freeipa` | OpenLDAP 2.4 for binds/SASL/search; Samba AD DC for Active Directory binds; FreeIPA for LDAP SASL GSSAPI (C curl's LDAP cannot do SASL binds, so GSSAPI is port-only). |
| mqtt | Ready | 🟢 `eclipse-mosquitto:2.1.2-alpine` | `mosquitto` | Needs `mosquitto.conf` (`listener 1883`, `allow_anonymous true`). Anonymous only so far. |
| mqtts | Ready (limits) | 🟢 `eclipse-mosquitto:2.1.2-alpine` + TLS listener; 🟢 `emqx/emqx:6.3.3` (8883) | `mosquitto` | EMQX's TLS listener uses built-in default certs; a mosquitto TLS listener config is still to write. |
| pop3 / pop3s | Ready | 🟢 `dovecot/dovecot:2.4.5`; 🟢 `stalwartlabs/stalwart:v1.2.0`; 🟢 `greenmail/standalone:2.1.2` | `dovecot24`, `stalwart` | LIST, RETR, DELE, APOP, SASL, OAuth (both). Dovecot 2.4 needs `protocols = … pop3` added. |
| rtmp (all variants) | Deferred | 🔴 `tiangolo/nginx-rtmp` | — | C curl has RTMP only with librtmp (WSL curl yes, Git for Windows no); the port does not list it. Decide whether it belongs in Part A first. |
| rtsp | Ready (limits) | 🟢 `bluenviron/mediamtx:1.21.4-ffmpeg` | — | Publishes a test stream itself (`runOnInit` ffmpeg). OPTIONS and DESCRIBE pass; reference curl can only send OPTIONS. |
| scp | Ready | 🟢 `linuxserver/openssh-server:10.3_p1-r2-ls244` | `openssh-server` | Password and key login. Needs `10-wincng-kex.sh` for Git for Windows curl. Run wrong-password checks from a folder with no `./id_rsa`. |
| sftp | Ready | 🟢 `atmoz/sftp:alpine@sha256:c5fb9e4b…`; 🟢 `linuxserver/openssh-server`; 🟢 `drakkan/sftpgo:v2.7.6-alpine` | `atmoz-sftp`, `sftpgo` | SFTPGo is a second SSH stack (Go, not OpenSSH) with a keyboard-interactive hook (two rounds of one prompt). Its first connection once failed with libssh2 -8; ~40 later ones passed. |
| smb / smbs | Ready (limits) | 🟢 `servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0` (Samba 4.23.8) | `samba` | Replaces abandoned `dperson/samba`. SMB1 still works with `SAMBA_GLOBAL_CONFIG_server_SPACE_min_SPACE_protocol=NT1` and `…ntlm_SPACE_auth=yes`. Compare with WSL curl (Git for Windows curl has SMB disabled). smbs needs a TLS front end. |
| smtp / smtps | Ready | 🟢 `greenmail/standalone:2.1.2`; 🟢 `axllent/mailpit:v1.34.0`; 🟢 `boky/postfix:5.2.1-alpine`; 🟢 `foxcpp/maddy:0.9.8`; 🟢 `stalwartlabs/stalwart:v1.2.0` | `postfix`, `maddy`, `stalwart` | GreenMail: delivery. mailpit: capture. Postfix: rejects one recipient (`--mail-rcpt-allowfails`). maddy: **SMTPUTF8, CHUNKING, SIZE** (not BINARYMIME); curl sends `SMTPUTF8` for a UTF-8 recipient. Stalwart: submission with OAuth. |
| telnet | Ready | 🔵 `curlreview/telnetd:1` (BusyBox telnetd) | `telnetd` | Login mode needs paced input; the no-login variant (`-l /bin/sh`) is deterministic for Windows tests. |
| tftp | Ready (limits) | 🔵 `curlreview/tftpd:1` (tftp-hpa) | `tftpd` | Passes only from a client container on the same network: Docker Desktop does not route TFTP's new-port replies back to the Windows host. Keep the Python TFTP server for host tests. |
| ws | Ready | 🟢 `jmalloc/echo-server:v0.3.7`; 🟢 `crossbario/autobahn-testsuite:25.10.1` | `autobahn` | echo-server sends a greeting frame first. Autobahn serves ~500 conformance cases (for the port's `--ws-repl`, Part B); its container port must equal the published port. 1.5 GB on disk. |
| wss | Ready | 🟢 `jmalloc/echo-server:v0.3.7` behind 🟢 `haproxy:3.2.27-alpine` | `haproxy` | TLS termination proven with both reference curls (`-k`). |

### Shared infrastructure for Part A

| Purpose | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| Fault injection (any TCP protocol) | Ready (limits) | 🟢 `ghcr.io/shopify/toxiproxy:2.13.0` | — | REST-controlled proxy. `limit_data` → exit 18, `reset_peer` → exit 52, `latency` + `--max-time` → exit 28. A mid-body reset (exit 56) was not reproduced. |
| Kerberos / Negotiate / GSSAPI | Ready | 🟢 `freeipa/freeipa-server:almalinux-10-4.13.4`; 🔵 `curlreview/krb5-kdc:1`; 🟢 `nowsci/samba-domain` | `freeipa`, `krb5-kdc` | FreeIPA: `curl --negotiate -u :` gets 200 + session cookie over SPNEGO, 401 without a ticket; LDAP GSSAPI bind needs `-N`. Needs `--privileged`; first start ~7 min. |
| HTTP NTLM and Negotiate on Linux (IIS stand-in) | Ready (limits) | 🔵 `curlreview/apache-gssapi:1` (Apache + mod_auth_gssapi 1.6.4 + gss-ntlmssp 1.3.2 built from source) with 🔵 `curlreview/krb5-kdc:1` | `apache-gssapi` | Sends both `WWW-Authenticate: Negotiate` and `NTLM`. Kerberos `--negotiate` (Linux curl) 200; **Git for Windows curl `--ntlm` (SSPI) 200**, wrong password 401. Limits: curl's own NTLM (Linux builds) is refused at the type-3 message (gss-ntlmssp decode, undiagnosed; type-1 needed a small source patch); Windows `--negotiate`/`--anyauth` with user:password fail client-side (`SEC_E_NO_CREDENTIALS`, non-domain PC). Details in `docker/apache-gssapi/README.md`. |
| OCSP / CRL / AIA responders | Mock only | — | — | Python responders give exact control over every revocation edge case (found STD-196, STD-197). |
| DNS for `--doh-url`, `--resolve` | Ready | 🟢 `coredns/coredns:1.15.0`; 🟢 `adguard/dnsproxy:v0.86.0` | `coredns` | Both serve DoH over HTTP/1.1, so they work with Git for Windows curl. |

## Part B: extended protocols (only in the .NET port)

| Protocol | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| amqp / amqps | Ready | 🟢 `rabbitmq:4.4.0-alpine` | — | AMQP 0-9-1 and 1.0 share port 5672 in 4.x. Queues must be durable. |
| amqp1 / amqp1s | Ready | 🟢 `rabbitmq:4.4.0-alpine`; 🟢 `apache/activemq-artemis:2.44.0-alpine` | `artemis` | Artemis AMQP smoke uses its own CLI. No TLS configured. |
| az / abfs / abfss | Ready (limits) | 🟢 `mcr.microsoft.com/azure-storage/azurite:3.37.0`; 🟢 `floci/floci-az:0.17.0` | `azurite` | Azurite: blobs with Shared Key. floci-az: the **Data Lake (dfs) endpoint** — filesystem/dir/file create, append, flush, read, list, rename, ACLs — but only with `Host: {account}.dfs.core.windows.net` (path style returns 501), and it **never checks signatures**. Use it for abfs paths, not for signing. |
| coap / coaps | Ready | 🔵 `curlreview/coap:1` (libcoap 4.3.4) | `coap` | Plain, PSK (`curl`/`secretPSK`) and certificate coaps over UDP and TCP pass. Cert generated at build time. No RPK. |
| dns | Ready | 🟢 `coredns/coredns:1.15.0`; 🟢 `klutchell/unbound:1.26.2`; 🟢 `powerdns/dnsdist-20:2.0.11`; 🟢 `adguard/dnsproxy:v0.86.0`; client 🟢 `cznic/knot:v3.6.2` | `coredns`, `unbound`, `dnsdist`, `dns-review` | **DNS over QUIC now has two servers** (dnsdist, dnsproxy), plus DoH3. dnsdist's DoH is HTTP/2 only (505 for HTTP/1.1) and its backend must be an IP; dnsproxy needs `--entrypoint /opt/dnsproxy/dnsproxy`. `kdig +quic/+tls` is the DoQ/DoT client. |
| gs | Ready (limits) | 🟢 `fsouza/fake-gcs-server:1.56.1`; 🟢 `floci/floci-gcp:0.13.0` | — | fake-gcs: JSON API. floci-gcp: **XML API PUT/GET/list/DELETE** (path style; create the bucket via JSON). Neither checks GOOG4-HMAC signatures. |
| grpc / grpcs | Ready | 🟢 `ghcr.io/stefanprodan/podinfo:6.17.0` + client 🟢 `fullstorydev/grpcurl:v1.9.3-alpine` | `podinfo` | **Reflection v1** proven (a hand-built v1 request returns all 12 services), health, any status code (CamelCase names), deadlines, metadata echo. Plaintext only: put Envoy or HAProxy in front for grpcs. Replaces grpcbin. |
| kafka / kafkas | Ready | 🟢 `apache/kafka:4.4.0`; 🟢 `redpandadata/redpanda:v26.3.1`; 🟢 `apache/kafka:3.9.0` | `kafka` | Kafka 4.4 dropped Fetch v0–3 (Produce 0–13, Fetch 4–18, Metadata 0–13). Redpanda (C++, BSL) advertises lower maxima (Produce ≤10, Fetch ≤16). `kafka_meta.py` prints a broker's ApiVersions. Plaintext only so far. |
| mcp / mcps / mcp+stdio | Ready | 🔵 `curlreview/mcp:1` (server-everything 2.3.1) | `mcp` | Streamable HTTP initialize and tools/call pass. Non-localhost `Origin` gets 403. No TLS. |
| mqtt5 / mqtt5s / mqtt5+ws | Ready | 🟢 `eclipse-mosquitto:2.1.2-alpine`; 🟢 `emqx/emqx:6.3.3` | `mosquitto` | EMQX: MQTT 5 user properties pass; WebSocket upgrade passes, MQTT-over-WS transfer not yet. |
| nats / natss | Ready | 🟢 `nats:2.15.3-alpine` + client 🟢 `natsio/nats-box:0.20.2` | — | Token auth. |
| oci | Ready | 🟢 `registry:2.8.3`; 🟢 `cesanta/docker_auth:1.14.0` | `docker-auth` | Token auth (`admin`/`reviewpass` all, `reader`/`readpass` pull only). Rewrite the token realm URL in `registry-config.yml` when ports change. Manifest GETs need the OCI media type in `Accept`. |
| plugin | No server | — | — | Runs `curl-proto-<scheme>` helpers on PATH. |
| redis / rediss | Ready | 🟢 `redis:7.4.12-alpine` | `redis` | ACL users via `users.acl`. |
| s3 | Ready | 🟢 `chrislusf/seaweedfs:4.54`; 🟢 `pgsty/minio:RELEASE.2026-08-04T00-00-00Z` | `seaweedfs` | The official MinIO image can no longer be pulled; `pgsty/minio` is a community rebuild. |
| signalr / signalrs | Ready | 🔵 `curlreview/signalr:1` | `signalr` | Negotiate, long polling, WebSockets, bearer-protected `/authhub`. JSON protocol only, no TLS. |
| socketio / socketios | Ready | 🔵 `curlreview/socketio:1` (socket.io 4.8.4) | `socketio` | Events, acks and namespace auth. No TLS. |
| stomp / stomps | Ready | 🟢 `rabbitmq:4.4.0-alpine`; 🟢 `apache/activemq-artemis:2.44.0-alpine` | `artemis` | Artemis needs ANYCAST headers for queue behaviour. STOMP over TLS not yet tested. |
| webtransport | Ready (limits) | 🔵 `curlreview/webtransport:1` (aioquic 1.9.2) | `webtransport` | H3 and WebTransport bidi/uni/datagram echo pass with aioquic as client only. |
| xmpp / xmpps | Ready | 🟢 `prosodyim/prosody:13.0@sha256:62b053fd67496864a6f8ecebd21cd6f5d3411226546ae5a98875f5fdec7205eb`; 🟢 `ghcr.io/processone/ejabberd:26.09.1` | `prosody`, `xmpp` | Prosody 13 replaces 0.11.9 (key-permission defect gone). `13.0` is a rolling nightly: always use the digest. It needs `PROSODY_VIRTUAL_HOSTS`, offers SCRAM-SHA-256 only with `password_hash = "SHA-256"` (then not SHA-1), and direct TLS only with `c2s_direct_tls_ports`. ejabberd offers SCRAM-1/256/512 (+PLUS), DIGEST-MD5, PLAIN, X-OAUTH2 with no config. `xmpp_smoke.py` logs in with any SCRAM. |

### Shared infrastructure for Part B extension options

| Purpose | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| OAuth2 device flow, PKCE, DPoP | Ready (limits) | 🟢 `quay.io/keycloak/keycloak:26.8.2` | `keycloak` | Realm `curlreview`. Device code and client credentials pass; approving a device code needs a browser login. Introspection fails on audience: validate via userinfo. |
| OAuth2 error paths, token expiry | Ready (limits) | 🟢 `ghcr.io/navikt/mock-oauth2-server:7.0.2` | `mock-oauth2` | client_credentials, password, auth code, a 5-second-expiry issuer, `invalid_client`. **No device flow** (no `authorization_pending`/`slow_down`): use Keycloak for that. |
| `--resumable-upload` | Ready | 🟢 `tusproject/tusd:v2.10.3` | — | tus 1.0 (create, PATCH, HEAD, 409, resume). The IETF draft needs `-enable-experimental-protocol` (interop versions 3–6; 412 for 7+). |
| `--grpc-web`, `--connect-rpc`, `--ws-extended-connect` | Ready (limits) | 🟢 `envoyproxy/envoy:distroless-v1.39.6` | `envoy` | gRPC-Web (binary and text, trailers-only errors) and Connect with proto pass in front of podinfo; **Connect JSON fails** (podinfo has no JSON codec). RFC 8441 extended CONNECT passes, but Envoy adds no `Sec-WebSocket-Key` on the upgrade, so a strict client gets 400 from echo-server. |
| `--graphql`, `--ws-subprotocol graphql-*` | Ready | 🟢 `hasura/graphql-engine:v2.51.9-ce.ubuntu` + 🟢 `postgres:19.0-alpine` | `hasura` | Query, 200 with `errors`, introspection, `operationName`, WebSocket 101 for `graphql-transport-ws` and `graphql-ws` (handshake only). Admin secret `smokeadmin`. |
| `--openapi` | Ready | 🟢 `stoplight/prism:5.15.10` | `prism` | Needs `mock -m false` (else it crashes). Valid request 200; invalid 422 with each validation reason. |
| `--otel-endpoint` | Ready | 🟢 `otel/opentelemetry-collector-contrib:0.166.0` | `otel` | `/v1/traces` 200, malformed 400, wrong Content-Type 415; the debug exporter prints the span. |
| HTTP/3 | Ready (limits) | 🟢 `caddy:2.11.9-alpine`; 🔵 `curlreview/webtransport:1` | — | No HTTP/3-capable reference client on this machine. |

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
| 🟢 `mcr.microsoft.com/azure-storage/azurite:3.37.0`, 🟢 `floci/floci-az:0.17.0` | 596, 194 MB | |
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
| Build bases | — | `alpine:3.20.9`, `debian:bookworm-slim`, `node:22.23.5-alpine`, `python:3.12.16-slim`, `python:3.12.16-alpine`, `mcr.microsoft.com/dotnet/sdk:11.0`. |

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
| ECH server | build OpenSSL 4.0 `s_server` on `fedora:45` (nginx `ssl_ech_file` there is Probable) |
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
- **Other original:** build GNU Dico 2.12 `dicod` (second DICT); build `atftpd` 0.8.0 (blksize/tsize/windowsize); 🔴 `r.xmox.nl/mox:v0.0.17` (IMAP4rev2, SCRAM-PLUS); 🔴 `ghcr.io/cyrusimap/cyrus-docker-test-server` (digest pin; any password accepted, `/` separator); 🔴 `privatecoder/flashmq:v1.27.4` (third MQTT 3.1.1 broker); Artemis MQTT acceptor (config only); 🔴 `ossrs/srs:v7.0.218` (RTSP third implementation **and** an RTMP server, for the RTMP decision); 🔴 `ghcr.io/ipfs/rainbow:v1.24.1` (subdomain gateway, trustless formats; back it with the offline kubo).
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
  `x-ms-date` are sent.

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

### Config-only additions (no new image)

nginx `early_hints` (103) and `keepalive_requests N` (HTTP/2 GOAWAY after N requests); Mosquitto `protocol websockets`
listener (MQTT over WS without EMQX); NATS JetStream, NKey/JWT and TLS on the pinned image; `apache/kafka` SASL
PLAIN/SCRAM and TLS; RabbitMQ STOMP over TLS and STOMP 1.0/1.1 negotiation.

## Open follow-ups

- Smoke-test still-untested pairings: gophers and smbs behind HAProxy, squid NTLM and CONNECT, mosquitto TLS listener,
  MQTT over WebSocket on EMQX, STOMP over TLS, Kerberos from the Windows host, Kafka with SASL/TLS.
- Decide whether to run IIS in a Windows-containers session (now also covers FTP MS-DOS LIST).
- Pull, build and smoke-test the round 3 High candidates (43 rows), then the 2026-11-25 Medium list.
- Decide RTMP: `ossrs/srs:v7.0.218` is a maintained alternative to `tiangolo/nginx-rtmp`.
