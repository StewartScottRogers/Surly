# Test servers used by fitness reviews

This file records every Docker image the reviews use as a **test server**, why, and how to run it. Every protocol the
port supports has a row. Keep it current: when a run uses a new image, or uses one for a new reason, update this file
in the same commit as the report.

**State on 2026-11-25:** every planned image was pulled (or built from `docker/`), pinned to an exact tag or digest,
and smoke-tested on this machine: 48 servers, 47 pass from the Windows host, and `tftpd` passes only from a client
container. Only RTMP is deliberately not downloaded. Smoke checks used reference curl or the protocol's own client,
never the .NET port.

## How Docker is used

- The .NET port under test is **never** run inside Docker. It runs on the Windows host (`curl.exe`) and in WSL Ubuntu
  (the Linux build), next to the reference curls.
- Docker only supplies **real protocol servers**. Python mocks can return any reply, including malformed ones, which is
  needed for edge cases. A real server checks that the port interoperates with real software: real password checking,
  real SASL, real wire formats.
- Each review agent names its containers with its own agent ID prefix (for example `d6-dovecot`), maps ports only inside
  its assigned port range bound to `127.0.0.1`, and removes only its own containers when it finishes. Containers are
  never left running. Images stay cached.
- Both reference clients reach `127.0.0.1`-bound container ports: Git for Windows curl directly, WSL curl too
  (re-checked 2026-11-25: HTTP 200 from WSL).
- Docker Desktop is at `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe`. Start it before launching agents.
- Configs, Dockerfiles and run notes live in [`docker/`](docker/), one folder per server, each with a README where it
  was built. TLS keys are never committed: run `docker/gen-test-certs.sh` before starting coredns, unbound or docker-auth.
- Run commands in Git Bash need `MSYS_NO_PATHCONV=1` whenever they mount files or pass `/`-leading arguments.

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
  (unbound), must use WSL curl.
- **WSL curl 8.18** has no HTTP/3. No reference client here speaks HTTP/3; only aioquic was used.
- **C curl's command line can only send RTSP OPTIONS** (`-X DESCRIBE` still sends OPTIONS). RTSP comparisons with the
  reference are limited to OPTIONS.
- **curl's SMB is SMB1 only**: Samba needs `server min protocol = NT1` (and `ntlm auth = yes`).
- **Git for Windows curl's libssh2 (WinCNG)** cannot negotiate OpenSSH 10's key exchanges; the SSH images use an init
  script (`10-wincng-kex.sh`) that re-enables the older DH exchange. libssh2 1.10 key logins (SHA-1 signatures) are
  refused by OpenSSH 10.
- **Schannel** needs `--ssl-no-revoke` for Caddy's internal CA (it publishes no CRL or OCSP).

## Part A: protocols C curl supports

| Protocol | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| dict | Ready | 🔵 `curlreview/dictd:1` (dictd 1.13.0 + dict-jargon) | `dictd` | `d:`, `m:`, `show:db` pass. The banner includes the hostname: pin `--hostname dictd` before diffing. |
| file | No server | — | — | Local files only. |
| ftp | Ready | 🔵 `curlreview/vsftpd:1`; 🟢 `stilliard/pure-ftpd:bookworm-1.0.50` | `vsftpd` | vsftpd replaces `fauria/vsftpd` (only `latest`, abandoned 2023). Passive range must use the same port numbers inside and outside. pure-ftpd is a second implementation. |
| ftps | Ready | 🔵 `curlreview/vsftpd:1` (`FTPS=required`) | `vsftpd` | Explicit AUTH TLS with `require_ssl_reuse=YES`: `--no-sessionid` fails with exit 18, proving reuse is enforced. Uses tini as PID 1 (vsftpd as PID 1 segfaults after FTPS transfers). |
| gopher | Ready | 🔵 `curlreview/gopher:1` (Gophernicus 3.1.1) | `gopher` | Menu, text and directory selectors pass. `GOPHER_HOST`/`GOPHER_PORT` set the address written in menus. |
| gophers | Ready (limits) | 🔵 `curlreview/gopher:1` behind a TLS terminator | `gopher` | No TLS in the image; put 🟢 `caddy` (or a socat TLS forwarder) in front. Not yet smoke-tested over TLS. |
| http | Ready | 🟢 `nginx:1.30.8-alpine`; 🟢 `httpd:2.4.71-alpine` | `nginx` | nginx: ranges and gzip (needs `gzip.conf`). httpd: keep-alive reuse, stock config (no gzip). |
| https | Ready | 🟢 `caddy:2.11.9-alpine` | `caddy` | `tls internal`; HTTP/1.1 and HTTP/2 pass; HTTP/3 is advertised (`Alt-Svc`) but untested (no client). The site port must equal the published port. Its CA changes each start: copy `/data/caddy/pki/authorities/local/root.crt`. |
| http(s) via proxy | Ready (limits) | 🟢 `ubuntu/squid:6.6-24.04_edge` (Squid 6.14); 🟢 `mitmproxy/mitmproxy:12.3.1` | `squid` | squid: Basic and Digest proxy auth pass (user `proxyuser`/`proxypass`); NTLM and CONNECT not yet smoke-tested. Read its log at `/var/log/squid/access.log` (stdout logging is fatal). mitmproxy: plain HTTP passes; HTTPS interception needs its CA. |
| SOCKS proxies | Ready | 🟢 `serjs/go-socks5-proxy:v0.0.4` | — | SOCKS5 user/password: good, wrong and missing credentials all behave. One user only. |
| ipfs / ipns | Ready | 🟢 `ipfs/kubo:v0.43.2` | — | `daemon --offline`; gateway and `curl --ipfs-gateway ipfs://<cid>` pass. |
| imap / imaps | Ready | 🟢 `dovecot/dovecot:2.3.21`; 🟢 `greenmail/standalone:2.1.2` | `dovecot` | dovecot needs `conf.d/10-plaintext.conf` for plaintext login (else `LOGINDISABLED`, exit 67); static passdb password `pass`. Found STD-199 and STD-200. |
| ldap / ldaps | Ready | 🟢 `osixia/openldap:1.5.0`; 🟢 `nowsci/samba-domain:20261101025201` | — | OpenLDAP for binds/SASL/search. Samba AD DC (Samba 4.15, needs `--privileged`, domain `TEST.LOCAL`) for Active Directory binds: LDAP bind and SMB share listing pass. Its KDC (port 88) is untested. |
| mqtt | Ready | 🟢 `eclipse-mosquitto:2.1.2-alpine` | `mosquitto` | Needs `mosquitto.conf` (`listener 1883`, `allow_anonymous true`). Anonymous only so far. |
| mqtts | Ready (limits) | 🟢 `eclipse-mosquitto:2.1.2-alpine` + TLS listener; 🟢 `emqx/emqx:6.3.3` (8883) | `mosquitto` | EMQX's TLS listener uses built-in default certs; a mosquitto TLS listener config is still to write. |
| pop3 / pop3s | Ready | 🟢 `dovecot/dovecot:2.3.21`; 🟢 `greenmail/standalone:2.1.2` | `dovecot` | LIST, RETR, DELE, APOP, SASL. |
| rtmp (all variants) | Deferred | 🔴 `tiangolo/nginx-rtmp` | — | C curl has RTMP only with librtmp (WSL curl yes, Git for Windows no); the port does not list it. Decide whether it belongs in Part A first. |
| rtsp | Ready (limits) | 🟢 `bluenviron/mediamtx:1.21.4-ffmpeg` | — | Publishes a test stream itself (`runOnInit` ffmpeg). OPTIONS and DESCRIBE pass; reference curl can only send OPTIONS. |
| scp | Ready | 🟢 `linuxserver/openssh-server:10.3_p1-r2-ls244` | `openssh-server` | Password and key login. Needs the `10-wincng-kex.sh` init script for Git for Windows curl. Run wrong-password checks from a folder with no `./id_rsa`. |
| sftp | Ready | 🟢 `atmoz/sftp:alpine@sha256:c5fb9e4b…`; 🟢 `linuxserver/openssh-server` | `atmoz-sftp` | atmoz has no version tags (digest pin), chroot sftp only (no scp), same kex script. |
| smb / smbs | Ready (limits) | 🟢 `dperson/samba@sha256:66088b78…` (smbd 4.12.2) | — | No version tags and abandoned: pinned by digest. Needs `-g "server min protocol = NT1" -g "ntlm auth = yes"`. Compare with WSL curl (Git for Windows curl has SMB disabled). smbs needs a TLS forwarder. |
| smtp / smtps | Ready | 🟢 `greenmail/standalone:2.1.2`; 🟢 `axllent/mailpit:v1.34.0`; 🟢 `boky/postfix:5.2.1-alpine` | `postfix` | GreenMail: end-to-end delivery. mailpit: capture + HTTP API. Postfix rejects `bad@test.local` with 554 so `--mail-rcpt-allowfails` can be tested; accepted mail is discarded, never relayed. |
| telnet | Ready | 🔵 `curlreview/telnetd:1` (BusyBox telnetd) | `telnetd` | Login mode needs paced input; the no-login variant (`-l /bin/sh`) is deterministic for Windows tests. |
| tftp | Ready (limits) | 🔵 `curlreview/tftpd:1` (tftp-hpa) | `tftpd` | Passes only from a client container on the same network: Docker Desktop does not route TFTP's new-port replies back to the Windows host. Keep the Python TFTP server for host tests. |
| ws | Ready | 🟢 `jmalloc/echo-server:v0.3.7` | — | Echo works; the server sends a greeting frame first. |
| wss | Ready (limits) | 🟢 `jmalloc/echo-server:v0.3.7` behind 🟢 `caddy:2.11.9-alpine` | `caddy` | Not yet smoke-tested as a pair. |

### Shared infrastructure for Part A

| Purpose | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| Kerberos / Negotiate / GSSAPI | Ready (limits) | 🔵 `curlreview/krb5-kdc:1` (MIT, realm `TEST.LOCAL`); 🟢 `nowsci/samba-domain` | `krb5-kdc` | kinit and kvno pass from a Linux client container; not yet from the Windows host or WSL. |
| OCSP / CRL / AIA responders | Mock only | — | — | Python responders give exact control over every revocation edge case (found STD-196, STD-197). |
| DNS for `--doh-url`, `--resolve` | Ready | 🟢 `coredns/coredns:1.15.0` | `coredns` | Serves DoH over HTTP/1.1, so it works with Git for Windows curl. |

## Part B: extended protocols (only in the .NET port)

| Protocol | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| amqp / amqps | Ready | 🟢 `rabbitmq:4.4.0-alpine` | — | AMQP 0-9-1 and 1.0 share port 5672 in 4.x. Queues must be durable. |
| amqp1 / amqp1s | Ready | 🟢 `rabbitmq:4.4.0-alpine`; 🟢 `apache/activemq-artemis:2.44.0-alpine` | `artemis` | Artemis AMQP smoke uses its own CLI (no python-qpid-proton wheel for 3.12). No TLS configured. |
| az / abfs / abfss | Ready | 🟢 `mcr.microsoft.com/azure-storage/azurite:3.37.0` | `azurite` | `azsas.py` makes an account SAS. Data Lake features Azurite lacks stay untested. |
| coap / coaps | Ready | 🔵 `curlreview/coap:1` (libcoap 4.3.4) | `coap` | Plain, PSK (`curl`/`secretPSK`) and certificate coaps over UDP and TCP pass. Cert generated at build time. No RPK. |
| dns | Ready | 🟢 `coredns/coredns:1.15.0`; 🟢 `klutchell/unbound:1.26.2` | `coredns`, `unbound` | Both serve UDP, TCP, DoT and DoH. unbound replaces `mvance/unbound` (stale since 2024-10); its DoH is HTTP/2 only (use WSL curl). |
| gs | Ready (limits) | 🟢 `fsouza/fake-gcs-server:1.56.1` | — | JSON API upload/download pass; XML-API PUT is rejected, so the port's gs uploads stay untested. No auth. |
| grpc / grpcs | Ready (limits) | 🟢 `moul/grpcbin@sha256:bd8f2ffd…` + client 🟢 `fullstorydev/grpcurl:v1.9.3-alpine` | — | Abandoned (only `latest`, digest pin). **Offers reflection v1alpha only, not v1**, so it does not close the port's v1-reflection gap. |
| kafka / kafkas | Ready | 🟢 `apache/kafka:3.9.0` | — | KRaft single node. A remapped host port needs `KAFKA_ADVERTISED_LISTENERS` and the KRaft env. |
| mcp / mcps / mcp+stdio | Ready | 🔵 `curlreview/mcp:1` (server-everything 2.3.1) | `mcp` | Streamable HTTP initialize and tools/call pass. Non-localhost `Origin` gets 403. No TLS. |
| mqtt5 / mqtt5s / mqtt5+ws | Ready | 🟢 `eclipse-mosquitto:2.1.2-alpine`; 🟢 `emqx/emqx:6.3.3` | `mosquitto` | EMQX: MQTT 5 user properties pass; WebSocket upgrade passes, MQTT-over-WS transfer not yet. |
| nats / natss | Ready | 🟢 `nats:2.15.3-alpine` + client 🟢 `natsio/nats-box:0.20.2` | — | Token auth. |
| oci | Ready | 🟢 `registry:2.8.3`; 🟢 `cesanta/docker_auth:1.14.0` | `docker-auth` | Token auth (`admin`/`reviewpass` all, `reader`/`readpass` pull only). The token realm URL is fixed in `registry-config.yml`: rewrite it when ports change. Manifest GETs need the OCI media type in `Accept`. |
| plugin | No server | — | — | Runs `curl-proto-<scheme>` helpers on PATH. |
| redis / rediss | Ready | 🟢 `redis:7.4.12-alpine` | `redis` | ACL users via `users.acl` (inline `--user` fails). |
| s3 | Ready | 🟢 `chrislusf/seaweedfs:4.54`; 🟢 `pgsty/minio:RELEASE.2026-08-04T00-00-00Z` | `seaweedfs` | The official MinIO image can no longer be pulled (`minio/minio` gone, quay 401); `pgsty/minio` is a community rebuild. |
| signalr / signalrs | Ready | 🔵 `curlreview/signalr:1` (ASP.NET Core on .NET 11 SDK) | `signalr` | Negotiate, long polling, WebSockets, and a bearer-protected `/authhub` pass. JSON protocol only, no TLS. |
| socketio / socketios | Ready | 🔵 `curlreview/socketio:1` (socket.io 4.8.4) | `socketio` | Events, acks and namespace auth pass. No TLS (`socketios` needs a proxy). |
| stomp / stomps | Ready | 🟢 `rabbitmq:4.4.0-alpine`; 🟢 `apache/activemq-artemis:2.44.0-alpine` | `artemis` | Artemis needs ANYCAST headers for queue behaviour. STOMP over TLS not yet tested. |
| webtransport | Ready (limits) | 🔵 `curlreview/webtransport:1` (aioquic 1.9.2) | `webtransport` | H3 GET/POST and WebTransport bidi, uni and datagram echo pass, but only with aioquic as client; UDP mapping from the Windows host not tested. Fresh 10-day cert each start (SHA-256 in the log). |
| xmpp / xmpps | Ready (limits) | 🟢 `prosody/prosody:0.11.9` | — | End-of-life. Its key file is unreadable until `chown prosody /etc/prosody/certs/localhost.key` + restart; bundled cert expired. Candidate replacement: a Prosody 13.x tag. |

### Shared infrastructure for Part B extension options

| Purpose | Status | Image | `docker/` | Comment |
|---|---|---|---|---|
| OAuth2 device flow, PKCE, DPoP | Ready (limits) | 🟢 `quay.io/keycloak/keycloak:26.8.2` | `keycloak` | Realm `curlreview` (`curl-device` public client with device grant + PKCE S256; `curl-confidential`/`curl-secret`; user `alice`/`alice`). Device code and client credentials pass; approving a device code needs a browser login. About 26 s to start. |
| HTTP/3 | Ready (limits) | 🟢 `caddy:2.11.9-alpine`; 🔵 `curlreview/webtransport:1` | — | No HTTP/3-capable reference client on this machine. |

## Pinned images and helpers

Floating tags pulled earlier (`latest`, `2`, `4-alpine` …) are still cached and point at the same image IDs as the
pins below; always name the pin in a repro.

| Image (pinned) | Size | Notes |
|---|---|---|
| 🟢 `osixia/openldap:1.5.0` | 373 MB | Use `--entrypoint ldapsearch` to run it as a client. |
| 🟢 `dovecot/dovecot:2.3.21` | 172 MB | |
| 🟢 `greenmail/standalone:2.1.2` | 451 MB | |
| 🟢 `dperson/samba@sha256:66088b78a19810dd1457a8f39340e95e663c728083efa5fe7dc0d40b2478e869` | 76 MB | Abandoned; digest pin. |
| 🟢 `eclipse-mosquitto:2.1.2-alpine` | 42 MB | |
| 🟢 `rabbitmq:4.4.0-alpine` | 282 MB | |
| 🟢 `nats:2.15.3-alpine`, 🟢 `natsio/nats-box:0.20.2` | 43 MB, 141 MB | |
| 🟢 `redis:7.4.12-alpine` | 59 MB | |
| 🟢 `apache/kafka:3.9.0` | 627 MB | |
| 🟢 `prosody/prosody:0.11.9` | 260 MB | End-of-life. |
| 🟢 `registry:2.8.3` | 37 MB | |
| 🟢 `chrislusf/seaweedfs:4.54` | 1.08 GB | |
| 🟢 `mcr.microsoft.com/azure-storage/azurite:3.37.0` | 596 MB | |
| 🟢 `fsouza/fake-gcs-server:1.56.1` | 84 MB | |
| 🟢 `nginx:1.30.8-alpine`, 🟢 `httpd:2.4.71-alpine`, 🟢 `caddy:2.11.9-alpine` | 101, 96, 92 MB | |
| 🟢 `ubuntu/squid:6.6-24.04_edge`, 🟢 `mitmproxy/mitmproxy:12.3.1`, 🟢 `serjs/go-socks5-proxy:v0.0.4` | 337, 355, 10 MB | |
| 🟢 `ipfs/kubo:v0.43.2`, 🟢 `jmalloc/echo-server:v0.3.7`, 🟢 `bluenviron/mediamtx:1.21.4-ffmpeg` | 195, 10, 286 MB | |
| 🟢 `stilliard/pure-ftpd:bookworm-1.0.50`, 🟢 `linuxserver/openssh-server:10.3_p1-r2-ls244`, 🟢 `atmoz/sftp:alpine@sha256:c5fb9e4b…` | 244, 58, 24 MB | |
| 🟢 `axllent/mailpit:v1.34.0`, 🟢 `boky/postfix:5.2.1-alpine`, 🟢 `nowsci/samba-domain:20261101025201` | 53, 358, 715 MB | |
| 🟢 `coredns/coredns:1.15.0`, 🟢 `klutchell/unbound:1.26.2` | 109, 22 MB | |
| 🟢 `moul/grpcbin@sha256:bd8f2ffd…`, 🟢 `fullstorydev/grpcurl:v1.9.3-alpine` | 35 MB, — | grpcbin abandoned; digest pin. |
| 🟢 `emqx/emqx:6.3.3`, 🟢 `apache/activemq-artemis:2.44.0-alpine` | 473, 404 MB | |
| 🟢 `pgsty/minio:RELEASE.2026-08-04T00-00-00Z`, 🟢 `quay.io/keycloak/keycloak:26.8.2`, 🟢 `cesanta/docker_auth:1.14.0` | 216, 750, 79 MB | |
| 🔵 `curlreview/vsftpd:1`, `telnetd:1`, `tftpd:1`, `dictd:1`, `gopher:1`, `krb5-kdc:1` | 132, 12, 13, 183, 127, 193 MB | Built from `docker/<name>/`. |
| 🔵 `curlreview/socketio:1`, `mcp:1`, `signalr:1`, `coap:1`, `webtransport:1` | 250, 277, 1270, 13, 220 MB | Built from `docker/<name>/`. |
| Build bases | — | `alpine:3.20.9`, `debian:bookworm-slim`, `node:22.23.5-alpine`, `python:3.12.16-slim`, `python:3.12.16-alpine`, `mcr.microsoft.com/dotnet/sdk:11.0`. |

## Images on this machine that the reviews did not create

⚪ `a6-img`, ⚪ `darkfactory-cell` and an untagged ⚪ `alpine` are on the machine. No review run is recorded as creating
them. Do not remove them as review clean-up.

## Researched candidates (2026-11-25, not yet downloaded)

Found by four research passes (HTTP/TLS/proxies, other original protocols, extended protocols, extension options).
Tags were verified against the registries; nothing here has been pulled or smoke-tested yet, so every image is 🔴.
Docker Hub rate-limits anonymous pulls: run `docker login` before pulling these.

### High priority: closes a gap we cannot test today

| Area | Image (verified tag) | Size | What it lets a review find |
|---|---|---|---|
| Fault injection, every TCP protocol | 🔴 `ghcr.io/shopify/toxiproxy:2.13.0` | 15 MB | Resets, truncation, stalls, tiny TCP segments in front of any real server: wrong exit codes (18/28/52/56), `--retry` and `-C -` after a cut, framing bugs that assume one read = one frame. |
| HTTP features | 🔴 `mccutchen/go-httpbin:2.26.0` | 5 MB | Digest SHA-256, trailers, SSE, slow and flaky bodies, every compression, redirects, cookies, ETag/cache, ranges, header echo. Serves about 10 extension options too. |
| Proxies | 🔴 `gogost/gost:3.3.3` | 22 MB | HTTPS proxy (TLS to the proxy), HTTP/2 proxy, SOCKS4/4a: none covered today. |
| PROXY protocol, TLS front end | 🔴 `haproxy:3.2.27-alpine` | 18 MB | `--haproxy-protocol`/`--haproxy-clientip`; TLS terminator for wss, gophers, smbs; a third HTTP server. |
| WebSocket conformance | 🔴 `crossbario/autobahn-testsuite:25.10.1` | 389 MB | About 500 frame/UTF-8/close/deflate cases (full run needs the port's `--ws-repl`, so Part B). |
| Kerberos end to end | 🔴 `freeipa/freeipa-server:almalinux-10-4.13.4` | 332 MB (~1.5 GB installed) | KDC + SPNEGO HTTPS + LDAP SASL GSSAPI + CA in one: real `--negotiate`, `--delegation`, Kerberos LDAP binds. Needs `--privileged`; 5–10 min first start. |
| SSH/FTP second stack | 🔴 `drakkan/sftpgo:v2.7.6-alpine` | 28 MB | Go SSH (not OpenSSH), multi-prompt keyboard-interactive, implicit FTPS on 990, WebDAV. AGPL. |
| Mail with OAuth | 🔴 `stalwartlabs/stalwart:v1.2.0` | 146 MB | OAUTHBEARER/XOAUTH2 on IMAP, POP3, SMTP: `--oauth2-bearer` end to end (STD-199 area). AGPL. |
| Mail, current Dovecot | 🔴 `dovecot/dovecot:2.4.5` | 66 MB | Replaces 2.3.21; OAuth against our Keycloak (expired/revoked/wrong-audience tokens). New config syntax. |
| SMTP extensions | 🔴 `foxcpp/maddy:0.9.8` | 31 MB | SMTPUTF8, CHUNKING, BINARYMIME, SIZE. |
| SMB, maintained | 🔴 `servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0` | 26 MB | Samba 4.23 to replace abandoned `dperson/samba`; confirm SMB1 (NT1) still works. |
| gRPC reflection v1 | 🔴 `ghcr.io/stefanprodan/podinfo:6.17.0` | 35 MB | Reflection v1 + health, any status code, deadlines, metadata echo. Replaces grpcbin. |
| XMPP, current | 🔴 `prosodyim/prosody:13.0` (digest pin) | 64 MB | Official image moved namespace; replaces end-of-life 0.11.9. SCRAM-SHA-256(-PLUS). |
| XMPP second stack | 🔴 `ghcr.io/processone/ejabberd:26.09.1` | ~120 MB | Erlang server, SCRAM-1/256/512, different XML serialization. |
| Kafka 4.x | 🔴 `apache/kafka:4.4.0` | 240 MB | Kafka 4 removed old API versions; the port sends versions near the new minimum. |
| Kafka second stack | 🔴 `redpandadata/redpanda:v26.3.1` | 124 MB | C++ broker, different ApiVersions/Metadata replies. BSL licence. |
| DNS over QUIC | 🔴 `powerdns/dnsdist-20:2.0.11`; 🔴 `adguard/dnsproxy:v0.86.0` | 102 MB, 13 MB | DoQ (no server today), DoH h1+h2, DoH3, rule-based truncation. |
| abfs (Data Lake) | 🔴 `floci/floci-az:0.17.0` | 50 MB | First ADLS Gen2 DFS endpoint (Azurite has none). Young, unofficial. |
| gs uploads | 🔴 `floci/floci-gcp:0.13.0` | 69 MB | GCS XML API PUT (fake-gcs rejects it). No HMAC check. |
| Resumable upload | 🔴 `tusproject/tusd:v2.10.3` | 41 MB | Reference tus server, also the IETF draft. |
| gRPC-Web, Connect, extended CONNECT | 🔴 `envoyproxy/envoy:v1.39.6` (distroless) | 43 MB | Real gRPC-Web and Connect translation, RFC 8441 extended CONNECT, grpcs with trailers-only replies, HTTP/2 CONNECT proxy. |
| GraphQL | 🔴 `hasura/graphql-engine:v2.51.9-ce.ubuntu` + 🔴 `postgres:19.0-alpine` | 176 + 123 MB | Errors with 200, partial data, operationName, introspection, `graphql-transport-ws` and `graphql-ws`. |
| OpenAPI | 🔴 `stoplight/prism:5.15.10` | 65 MB | Validates every request against the spec (422 with reason): wrong parameter serialization. |
| OpenTelemetry | 🔴 `otel/opentelemetry-collector-contrib:0.166.0` | 96 MB | Real OTLP/HTTP receiver rejects malformed exports. |
| OAuth2 error paths | 🔴 `ghcr.io/navikt/mock-oauth2-server:7.0.2` | ~250 MB | Scriptable `slow_down`, `authorization_pending`, `invalid_client`, `expires_in` for token-cache expiry. |
| HTTP NTLM/Negotiate (IIS) | 🔴 `mcr.microsoft.com/windows/servercore/iis:20261110-windowsservercore-ltsc2025` | 2–3 GB | The server Schannel/SSPI curl targets. **Needs Docker Desktop in Windows-containers mode, which stops all Linux test servers**: run in a separate session. |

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

ECH server (needs nginx + OpenSSL 4.0), Digest `userhash`/SHA-512-256, HTTP/2 push and scripted GOAWAY, RTSP second
implementation (build live555), FTP IIS-style LIST, FTP `--krb`, smbs natively, MASQUE (CONNECT-UDP/IP), Privacy Pass
issuer, Compression Dictionary Transport, Certificate Transparency end to end, positive DANE (needs public DNSSEC),
WAMP router, Content-Digest from a real server, native ConnectRPC server, second WebTransport echo, second SignalR /
Socket.IO / MCP implementations (would be local builds), an HTTP/3 reference client.

### Config-only upgrades (no new image)

Mosquitto TLS listener with client certificates (bump to `2.1.4-alpine`); Dovecot SASL GSSAPI with a keytab from
`curlreview/krb5-kdc:1`; Dovecot SCRAM; `--ssh-jump` via openssh-server with `AllowTcpForwarding yes`; nginx HTTP/3,
TLS 1.0/1.1-only, OCSP stapling and early data; Apache `mod_dav` on the pinned httpd for WebDAV.

## Open follow-ups

- Replace `prosody/prosody:0.11.9` (end-of-life) with `prosodyim/prosody:13.0` (researched above).
- Replace grpcbin with `podinfo` for reflection **v1** (researched above).
- Smoke-test still-untested pairings: wss (echo-server behind caddy), gophers and smbs behind a TLS forwarder,
  squid NTLM and CONNECT, mosquitto TLS listener, MQTT over WebSocket on EMQX, STOMP over TLS, Kerberos from the host.
- Pull and smoke-test the researched candidates above, High priority first.
