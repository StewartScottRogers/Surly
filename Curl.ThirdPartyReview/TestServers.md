# Test servers used by fitness reviews

This file records every Docker image the reviews use as a **test server**, and why. It also plans ahead: every
protocol the port supports has a row, with the image in use or the image planned for it.
Keep it current. When a run uses a new image, or uses an image for a new reason, update this file in the same commit
as the report and move the image from **Planned** to **In use**.

## How Docker is used

- The .NET port under test is **never** run inside Docker. It runs on the Windows host (`curl.exe`) and in WSL Ubuntu
  (the Linux build), next to the reference curls.
- Docker only supplies **real protocol servers**. Python mocks can return any reply, including malformed ones, which is
  needed for edge cases. A real server checks that the port interoperates with real software: real password checking,
  real SASL, real wire formats.
- Each review agent names its containers with its own agent ID prefix (for example `d6-dovecot`), maps ports only inside
  its assigned port range, and removes only its own containers when it finishes. Containers are never left running.
  Images stay cached so the next run can reuse them.
- Docker Desktop is at `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe`. Start it before launching agents.
- Planned images are candidates, not commitments. When one is first used, pin an exact tag (never `latest` in a repro),
  record it in **Images in use**, and note anything it cannot do.

## Colour key for images

Every image name in the tables carries a colour marker, so downloaded images stand out from the rest.

| Marker | Meaning |
|---|---|
| 🟢 | Downloaded: the image is already in this machine's Docker cache (checked with `docker images` on 2026-11-25). |
| 🔴 | Not downloaded: a planned candidate that a run would have to `docker pull` first. |
| ⚪ | Local or unknown origin: on the machine but not pulled by a review (`a6-img`, `darkfactory-cell`, the untagged `alpine`). |

Re-check the markers with `docker images` whenever this file is updated; pulling or removing an image changes its colour.

## Status key

| Status | Meaning |
|---|---|
| In use | A review has run this image; it is listed under **Images in use**. |
| Planned | Not yet run. The image named is the intended candidate; the comment says what gap it closes. |
| Mock only | A Python mock is enough or no usable server image exists; the comment says why. |
| No server | The protocol needs no network server. |

## Part A: protocols C curl supports

| Protocol | Status | Image (in use or planned) | Comment |
|---|---|---|---|
| dict | Planned | 🔴 Debian/Ubuntu base + `dictd` package (build a small local image) | Mock covers `d:`/`m:` today. A real dictd checks multi-database answers, `SHOW` commands and status codes. |
| file | No server | — | Local files only. Tested on the host and in WSL. |
| ftp | Planned | 🔴 `fauria/vsftpd`; 🔴 `stilliard/pure-ftpd` as second implementation | pyftpdlib and mocks cover most cases. Real vsftpd closes the open gap of `require_ssl_reuse` and real server listing formats. |
| ftps | Planned | 🔴 `fauria/vsftpd` (with TLS) | FTPS data-channel TLS session reuse is only tested against a Python mock. |
| gopher | Mock only | 🔴 candidate: local image with `gophernicus` | Mock covers item types, search (`%09`) and CR/LF rejection. A real server is low priority. |
| gophers | Mock only | same as gopher, behind TLS | As gopher. |
| http | Planned | 🔴 `nginx:alpine`, 🔴 `httpd:2.4-alpine` | Mocks cover HTTP/1.1 edge cases. Real servers check keep-alive, chunked, range and compression behaviour of common servers. |
| https | Planned | 🔴 `caddy` (HTTP/1.1, HTTP/2, HTTP/3) | HTTP/2 is tested only with a Python mock and HTTP/3 not at all for original curl behaviour. |
| http(s) via proxy | Planned | 🔴 `ubuntu/squid` (Basic, Digest, NTLM helper), 🔴 `mitmproxy/mitmproxy` | Real HTTPS proxies needing Digest or NTLM, and HTTP/2 through proxies, are untested. |
| SOCKS proxies | Planned | 🔴 `serjs/go-socks5-proxy` | SOCKS5 username/password auth is untested (`ssh -D` has no auth). |
| ipfs / ipns | Planned | 🔴 `ipfs/kubo` | The port rewrites to a gateway. A local kubo gateway checks real gateway responses and `IPFS_GATEWAY` handling. |
| imap | In use | 🟢 `dovecot/dovecot:2.3.21`, 🟢 `greenmail/standalone:2.1.2` | Real SASL and end-to-end delivery. Found STD-199 and STD-200. |
| imaps | In use | 🟢 `dovecot/dovecot:2.3.21`, 🟢 `greenmail/standalone:2.1.2` | Implicit TLS and STARTTLS with `--ssl-reqd`. |
| ldap | In use | 🟢 `osixia/openldap:1.5.0` | Binds, SASL, StartTLS, search output. Active Directory is untested: planned 🔴 `nowsci/samba-domain` (Samba AD DC) for NTLM/Negotiate binds. |
| ldaps | In use | 🟢 `osixia/openldap:1.5.0` | ldaps client certificates are still untested. |
| mqtt | In use | 🟢 `eclipse-mosquitto:2` | Publish/subscribe, retained messages, credentials. |
| mqtts | Planned | 🟢 `eclipse-mosquitto:2` with a TLS listener | MQTTS was not tested; same image, add a TLS listener config. |
| pop3 | In use | 🟢 `dovecot/dovecot:2.3.21`, 🟢 `greenmail/standalone:2.1.2` | LIST, RETR, DELE state, APOP, SASL. |
| pop3s | In use | 🟢 `dovecot/dovecot:2.3.21`, 🟢 `greenmail/standalone:2.1.2` | Implicit TLS and STLS. |
| rtmp (rtmpe, rtmps, rtmpt, rtmpte, rtmpts) | Planned | 🔴 `tiangolo/nginx-rtmp` | C curl supports these only when built with librtmp (WSL curl 8.18 has it; Git for Windows curl does not). The port does not list rtmp. A run should first confirm whether rtmp belongs in Part A at all. |
| rtsp | Planned | 🔴 `bluenviron/mediamtx` | Mock covers request methods and CSeq. A real server is needed for PLAY, RECEIVE and interleaved RTP over a session. |
| scp | Planned | 🔴 `linuxserver/openssh-server`, 🔴 `atmoz/sftp` | Tested against WSL sshd and asyncssh. An image gives a reproducible server with fixed host keys on both platforms. |
| sftp | Planned | 🔴 `atmoz/sftp` | As scp. Also useful for IPv6 SSH and jump-host (`--ssh-jump`-style) setups. |
| smb | In use | 🟢 `dperson/samba` | Real Samba 4 with NTLM password checking. |
| smbs | In use | 🟢 `dperson/samba` behind a TLS terminator | Tested through a local TLS forwarder. |
| smtp | In use | 🟢 `greenmail/standalone:2.1.2` | End-to-end delivery. Planned additions: 🔴 `axllent/mailpit` (capture), and a Postfix image (for example 🔴 `boky/postfix`) that rejects recipients, to test `--mail-rcpt-allowfails` and SMTP DIGEST-MD5. |
| smtps | In use | 🟢 `greenmail/standalone:2.1.2` | Implicit TLS and STARTTLS. |
| telnet | Planned | 🔴 `alpine` with BusyBox `telnetd` | Mock covers negotiation edge cases (found STD-201). A real telnetd checks normal login sessions. |
| tftp | Planned | 🔴 `alpine` with `tftp-hpa` | Python TFTP server covers block-size and wrap cases. A real tftpd checks option negotiation of a common server. |
| ws | Planned | 🔴 `jmalloc/echo-server` | Mocks cover frame errors. A real server checks normal upgrade, ping/pong and close handshakes. |
| wss | Planned | 🔴 `jmalloc/echo-server` behind 🔴 `caddy` for TLS | As ws, over TLS. |

### Shared infrastructure for Part A

| Purpose | Status | Image | Comment |
|---|---|---|---|
| Kerberos / Negotiate / GSSAPI | Planned | 🔴 candidate MIT KDC image (choose and pin), or 🔴 `nowsci/samba-domain` | Kerberos, Active Directory, SOCKS GSSAPI and SASL GSSAPI are all untested. |
| OCSP / CRL / AIA responders | Mock only | — | Python responders give exact control over every revocation edge case (found STD-196, STD-197). |
| DNS for `--doh-url`, `--resolve` checks | Planned | 🔴 `coredns/coredns` | Shared with Part B `dns`. |

## Part B: extension protocols (only in the .NET port)

| Protocol | Status | Image (in use or planned) | Comment |
|---|---|---|---|
| amqp / amqps | In use | 🟢 `rabbitmq:4-alpine` | AMQP 0-9-1. |
| amqp1 / amqp1s | In use | 🟢 `rabbitmq:4-alpine` | Native AMQP 1.0. Planned second implementation: 🔴 `apache/activemq-artemis`. |
| az / abfs / abfss | In use | 🟢 `mcr.microsoft.com/azure-storage/azurite` | Block blobs over TLS with Shared Key. abfs/abfss (Data Lake) features Azurite lacks stay untested. |
| coap / coaps | Planned | 🔴 candidate: Eclipse Californium server image (choose and pin) | coaps tested only against an OpenSSL DTLS server; coaps from the Windows build is untested. |
| dns | Planned | 🔴 `coredns/coredns`; 🔴 `mvance/unbound` for DoT/DoH | Tested against a Python dnslib server. Real resolvers close the DoT/DoH gap. |
| gs | In use | 🟢 `fsouza/fake-gcs-server` | Reads and listing only: it rejects XML-API PUT, so uploads stay untested. |
| grpc / grpcs | Planned | 🔴 `moul/grpcbin` | Tested against a Python grpcio server in a venv. grpcbin supports reflection v1, which grpcio's v1alpha does not. |
| kafka / kafkas | In use | 🟢 `apache/kafka:3.9.0` | PLAINTEXT, SCRAM and SASL_SSL listeners. |
| mcp / mcps / mcp+stdio | Planned | 🔴 `node:22-alpine` running a reference MCP server (for example `@modelcontextprotocol/server-everything`) | Tested against a Python mock. |
| mqtt5 / mqtt5s / mqtt5+ws | In use | 🟢 `eclipse-mosquitto:2` | Planned second broker: 🔴 `emqx/emqx` for MQTT 5 properties and WebSocket listeners. |
| nats / natss | In use | 🟢 `nats:2-alpine` | Token auth and `tls_required`. |
| oci | In use | 🟢 `registry:2` | Push/pull and blob redirects. Planned: 🔴 `cesanta/docker_auth` for token auth, scopes and manifest lists. |
| plugin | No server | — | Runs `curl-proto-<scheme>` helpers on PATH. Tested with local scripts. |
| redis / rediss | In use | 🟢 `redis:7-alpine` | ACL users and TLS port. |
| s3 | In use | 🟢 `chrislusf/seaweedfs` | SigV4 and multipart. Planned second implementation: 🔴 `minio/minio`. |
| signalr / signalrs | Planned | 🟢 `mcr.microsoft.com/dotnet/sdk` (already on the machine) building a small ASP.NET Core SignalR hub | Tested against Python mocks. A real hub checks negotiate, transports and reconnect. |
| socketio / socketios | Planned | 🔴 `node:22-alpine` running a `socket.io` server | Tested against python-socketio. A Node server is the reference implementation. |
| stomp / stomps | In use | 🟢 `rabbitmq:4-alpine` with the STOMP plugin | Planned second implementation: 🔴 `apache/activemq-artemis`. STOMP over TLS against RabbitMQ is untested. |
| webtransport | Planned | 🔴 candidate: an HTTP/3 server with WebTransport (choose and pin) | Tested against aioquic only. |
| xmpp / xmpps | In use | 🟢 `prosody/prosody` | Planned second implementation: 🔴 `ejabberd/ecs`. |

### Shared infrastructure for Part B extension options

| Purpose | Status | Image | Comment |
|---|---|---|---|
| OAuth2 device flow, PKCE, DPoP-bound tokens | Planned | 🔴 `quay.io/keycloak/keycloak` | Tested against a Python mock (found EXT-123). A real authorisation server checks token types and DPoP binding. |
| HTTP/3 for extension options | Planned | 🔴 `caddy` | Shared with Part A https. |

## Images in use

| Image | Part | Protocols tested | Why a real server | First used |
|---|---|---|---|---|
| 🟢 `osixia/openldap:1.5.0` | A | ldap, ldaps | Real OpenLDAP for binds, SASL (DIGEST-MD5, PLAIN), StartTLS and search output, compared with WinLDAP and OpenLDAP curl | 2026-11 (early runs) |
| 🟢 `dovecot/dovecot:2.3.21` | A | imap, pop3 (plain, STARTTLS, imaps, pop3s) | Real SASL: PLAIN, LOGIN, CRAM-MD5, DIGEST-MD5, SCRAM, APOP. Its quoted DIGEST-MD5 challenge found STD-200; its lack of OAuth found STD-199 | 2026-11-24T1358 |
| 🟢 `greenmail/standalone:2.1.2` | A | imap, pop3, smtp (and imaps, pop3s, smtps) | Mail delivery is verified end to end: send with SMTP, read back with IMAP/POP3. Covers dot-stuffing, MIME `-F`, APPEND, DELE | 2026-11-24T1358 |
| 🟢 `dperson/samba` | A | smb, smbs | Real Samba 4 with real NTLM password checking (impacket, used before, accepts any password). Byte-identical upload/download checks on both port builds | 2026-11-24T1358 |
| 🟢 `eclipse-mosquitto:2` | A, B | mqtt, mqtt5, mqtt5+ws | Real broker for publish/subscribe, retained messages, credentials | 2026-11 (early runs) |
| 🟢 `rabbitmq:4-alpine` | B | amqp, amqp1, stomp | Real AMQP 0-9-1, native AMQP 1.0 and STOMP plugin | 2026-11 (early runs) |
| 🟢 `nats:2-alpine` | B | nats, natss | Real NATS with token auth and `tls_required` | 2026-11 (early runs) |
| 🟢 `redis:7-alpine` | B | redis, rediss | Real Redis with ACL users and a TLS port | 2026-11 (early runs) |
| 🟢 `apache/kafka:3.9.0` | B | kafka, kafkas | Real KRaft broker with PLAINTEXT, SCRAM-only and SASL_SSL listeners | 2026-11 (early runs) |
| 🟢 `prosody/prosody` | B | xmpp, xmpps | Real XMPP server: STARTTLS required, SASL login, offline message storage to check the delivered body (found EXT-124) | 2026-11 (early runs) |
| 🟢 `registry:2` | B | oci | Real OCI registry for push/pull, digests, blob redirects | 2026-11 (early runs) |
| 🟢 `chrislusf/seaweedfs` | B | s3 | Real S3-compatible server with SigV4 identities: multipart uploads, special-character keys, error codes (found EXT-122) | 2026-11 (early runs) |
| 🟢 `mcr.microsoft.com/azure-storage/azurite` | B | az, abfs, abfss | Azure Storage emulator with Shared Key auth over TLS: block-list uploads, listing | 2026-11 (early runs) |
| 🟢 `fsouza/fake-gcs-server` | B | gs | GCS emulator for reads and listing. It rejects XML-API PUT, so gs uploads stay untested | 2026-11 (early runs) |

## Images on this machine that the reviews did not create

⚪ `a6-img`, ⚪ `darkfactory-cell`, 🟢 `mcr.microsoft.com/dotnet/sdk:11.0` and an untagged ⚪ `alpine` are on the machine. No review
run is recorded as creating them. Do not remove them as review clean-up. (`mcr.microsoft.com/dotnet/sdk` is still the
planned base for a SignalR hub; reuse it rather than pulling another SDK image.)
