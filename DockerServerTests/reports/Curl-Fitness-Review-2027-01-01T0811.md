# Curl Fitness Review — 2027-01-01T0811 (narrow, stopped early)

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a self-contained
remediation task.**

**This is a narrow run, and it was cut short.** It was meant to cover `signalr`, `socketio`, `webtransport`, `coap`/`coaps`
and the extension options, which no report had covered on this release. **Only `coap` and `coaps` were tested.** The
review computer's free disk space fell below the 15 GB limit while the SignalR test server was being built, so testing
stopped there. Everything else listed above is still untested.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2027-01-01T0811 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Release tested | tag `v1.0.2` (the newest `v*` release) |
| Source read | default branch at `7b87e425` (newer than the tag; used only to locate code and read the port's documents) |
| Binaries tested | Release `v1.0.2`, `curl-win-x64.zip`; SHA256SUMS verified |
| Target version | curl 8.24.0 (`Gap/Baselines/target.json`) |
| Reference (Part A) | none used: no original protocol was tested |
| Platforms | Windows 11 x64 only |
| Server | libcoap 4.3.4a `coap-server-openssl` in Docker (`docker/coap`) |
| Part A counts | not tested |
| Part B counts (this run) | 0 Critical, 0 High, 3 Medium, 1 Low new |

**Original protocols:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`,
`ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss`,
`ipfs`, `ipns`.

**Extended protocols:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`,
`grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `memcached`, `memcacheds`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`,
`natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`,
`stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and `curl-proto-<scheme>` helpers.

## Release readiness verdict

This verdict judges Part B (extended protocols and extension options) only.

**Public preview, not ready for release.** The High security finding EXT-345 of the report of 2027-01-01T0647 stands (same
release; not re-run here), and `coaps` drops the user's TLS version and cipher restrictions (EXT-348).

**Blockers:**

| ID | Problem |
| --- | --- |
| EXT-345 (earlier, not re-run) | `mcp+stdio://` starts a program from the current directory |
| EXT-348 | `coaps` ignores `--tls-max`, `--tlsv1.3` and `--ciphers` and connects anyway |

**Before claiming ready for release:**

| ID | Problem |
| --- | --- |
| EXT-349 | `coaps` ignores `--cert`: the transfer runs without the client certificate the user named, exit 0 |

**Earlier blockers.** The latest report (2027-01-01T0647, same release) listed one, EXT-345. Not re-run.

**Strengths** (`coap`/`coaps` against libcoap):

- GET, PUT, POST and DELETE worked; `-i` showed the response code; `-f` and `--fail-with-body` ended with exit 22.
- A 300,000-byte block-wise upload and download were byte-exact over both `coap` and `coaps`.
- `--coap-observe` wrote each notification on its own line until `-m` ended it.
- `coaps` refused an untrusted certificate and a wrong host name (exit 60) and a wrong `--pinnedpubkey` (exit 90).
- `-I`, `-H`, `-r`, `-C`, `-b`, `-F` were refused with exit 4, `--max-filesize` ended with 63, `--ssl-reqd` on `coap://`
  with 64.
- With `-x` naming an HTTP proxy, the port asked it for CONNECT-UDP and did not go direct.

**Limits of this verdict:**

- **Not tested at all:** `signalr`/`signalrs`, `socketio`/`socketios`, `webtransport`, every extension option
  (`Curl.Extension.*`, as listed by `curl --extended-help`) apart from `--coap-observe`.
- **Not tested for `coap`/`coaps`:** Linux (no build was run there), IPv6 (the test server was published on IPv4 only),
  a server that requires a client certificate, SOCKS5 UDP relay, a working CONNECT-UDP proxy.
- No macOS, no arm64.

**Bar for "ready for release":** 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux
build.

---

## Part A, original C curl protocols

Not tested in this run.

---

## Part B, .NET extended protocols

All repros below are for a POSIX shell (Git Bash on Windows). The `coaps` server for them:

```
docker build -t curlreview/coap:1 DockerServerTests/docker/coap      # from the Surly repository
docker run -d --name coap -p 127.0.0.1:28002:5684/udp curlreview/coap:1
```

The silent server (a UDP port that reads nothing and answers nothing):

```
python -c "import socket,time; s=socket.socket(socket.AF_INET,socket.SOCK_DGRAM); s.bind(('127.0.0.1',28010)); time.sleep(900)" &
```

### EXT-348 [Medium] (new): `coaps` ignores `--tls-max`, `--tlsv1.3` and `--ciphers`

- Confidence: Confirmed (Windows)
- Protocol/area: `coaps`, TLS options; security
- Repro, each with the `coaps` server above:
  `curl -sS -k --tls-max 1.1 coaps://127.0.0.1:28002/; echo $?`
  `curl -sS -k --tlsv1.3 coaps://127.0.0.1:28002/; echo $?`
  `curl -sS -k --ciphers NOPE coaps://127.0.0.1:28002/; echo $?`
- Expected: a restriction that cannot be met fails the transfer, as for `https://` in the same binary:
  `--tls-max 1.1` exits 35 and `--ciphers NOPE` exits 59 there. `coaps` speaks only DTLS 1.2 (ADR-1042), so
  `--tlsv1.3` cannot be met and must fail too.
- Actual: all three print the server's resource and exit 0. `-v` shows `DTLSv1.2`.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Dtls/DtlsClientSession.cs` and
  `Secure/`: no TLS version or cipher setting is read anywhere in the library.
- Acceptance check: all three repros print nothing on stdout and exit non-zero; `curl -sS -k --tlsv1.2
  coaps://127.0.0.1:28002/` still exits 0.

### EXT-349 [Medium] (new): `coaps` ignores `--cert`, even a file that does not exist

- Confidence: Confirmed for the ignored option (Windows). That a valid certificate is not sent either is Probable: read
  from the source, which takes no client certificate, and not tried against a server that demands one.
- Protocol/area: `coaps`, client authentication
- Repro: `curl -sS -k --cert nosuch.pem coaps://127.0.0.1:28002/; echo $?`
- Expected: as for `https://` in the same binary, exit 58 (`Failed to get certificate location or file for nosuch.pem`).
  A valid `--cert`/`--key` is offered when the server asks for a certificate, or the transfer is refused as unsupported.
- Actual: the resource is printed, exit 0, no message.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Dtls/DtlsClientSession.cs`
  (no client certificate in the handshake).
- Acceptance check: the repro exits non-zero and prints nothing on stdout.

### EXT-350 [Medium] (new): `coaps` ignores `--connect-timeout` during the DTLS handshake

- Confidence: Confirmed (Windows)
- Protocol/area: `coaps`, timeouts
- Repro, with the silent server:
  `curl -sS -m 20 --connect-timeout 2 -w '%{time_total}\n' coaps://127.0.0.1:28010/; echo $?`
- Expected: `--connect-timeout` covers the handshake, as for `https://` and `syslogs://`: exit 28 after about 2 seconds.
- Actual: `curl: (28) Connection timed out after 20003 milliseconds`: only `-m` ends it. With neither option, the command
  was still running after 420 seconds, when it was killed: longer than curl's default connect timeout of 300 seconds,
  while plain `coap://` gives up by itself after four retransmissions.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary`: the handler never reads the
  context's `ConnectTimeout` (`Observe/CoapObserveContext.cs` only forwards it).
- Acceptance check: the repro exits 28 with a `time_total` under 5.

### EXT-351 [Low] (new): `coap` and `coaps` accept `-u` and silently drop it

- Confidence: Confirmed (Windows, `coap`)
- Protocol/area: `coap`, `coaps`, unsupported options
- Repro: with `-p 127.0.0.1:28001:5683/udp` added to the server:
  `curl -sS -u user:secret coap://127.0.0.1:28001/; echo $?`
- Expected: as for `-H`, `-b` and `-F` on the same scheme, and `-u` for `curl-proto-<scheme>` helpers: exit 4 with a
  message saying the scheme does not support it.
- Actual: the resource is printed, exit 0. The user may believe the request was authenticated.
- Likely location: `Extended/Protocols/Coap/Curl.Extended.Protocol.Coap.UnitLibrary/Client/CoapProtocolHandler.cs`, the
  set of request options it declares as understood.
- Acceptance check: the repro exits 4 and prints nothing on stdout.

## Upstream curl defect candidates

None: no original protocol was compared.
