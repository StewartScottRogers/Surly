# Curl Fitness Review — 2026-12-30T1825

An outside fitness review of the .NET curl port. This file is written to be handed to the .NET Curl repository's AI.
Every finding is a self-contained remediation task.

**This was a narrow run.** It re-tests the findings listed in the verdict tables of the 2026-12-27T1135 review and takes
a first look at `memcached`. It is not a full review: most extended protocols were not explored again, and Part A was not run.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2026-12-30T1825 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `f0a37aeeac493760ceac19197b49ba28ddfd2fdf` (tag `v1.0.1`) |
| Binaries tested | Release `v1.0.1`, `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified |
| Target version | curl 8.24.0 (`Gap/Baselines/target.json`) |
| Reference binaries | none: Part A was not run |
| Platforms | Windows 11 x64; Linux x64 (`python:3.13` container) |
| Part A counts | not run |
| Part B counts | 0 Critical, 0 High, 0 Medium, 1 Low |

**Original protocols:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`,
`ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss`,
`ipfs`, `ipns`.

**Extended protocols:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`,
`grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `memcached`, `memcacheds`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`,
`natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`,
`stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and `curl-proto-<scheme>` helpers.

## Release readiness verdict

**Ready for release, within what this run tested:** no Critical, High or data-loss finding in Part B, on Windows or Linux.

**Blockers:** none found.

| ID | Problem |
| --- | --- |
| (none) | |

**Before claiming ready for release:** nothing found.

| ID | Problem |
| --- | --- |
| (none) | |

**The last review's blockers and data-loss findings (22):**

- **Fixed, repro run on Windows and Linux (19):** EXT-302, 303, 304, 305, 306, 307, 310, 312, 314, 315, 316, 319, 321,
  324, 328, 331, 337, 338, 341.
  - 310 was re-run with `s3` only; 312 with `coap`, `mcp`, `grpc` and `amqp` (not `webtransport` or a helper program);
    324 with `amqp` only.
- **Fixed by reading the source, not run (2):** EXT-313 (`Lookup/DaneProxyAccess.cs`, ADR-2004), EXT-320
  (`ConnectionRouteIdentity.cs` now keys on `--npipe` and `--unix-socket`).
- **Not re-tested (1):** EXT-332.

**Strengths:**
- All three High security and data-loss groups of the last review hold on both platforms.
- `memcached` against memcached 1.6.39 and eleven faulty server answers: every failure ended with a non-zero exit and a
  message, and control characters from the server were escaped.

**Limits of this verdict:**
- Only the items above were tested. The other findings of the last report, and every extended protocol other than those
  named, were not re-checked.
- `memcacheds` and a memcached login were not tried. No macOS, no arm64.
- Mocks stand in for S3, WebDAV, OAuth2 and the TLS syslog collector.
- One series of six `syslogs` runs against `openssl s_server` requiring a client certificate, early in the Windows run,
  each ran until a 30 s outer timeout. More than ten later runs against the same setup, and against a Python collector,
  all ended at once with exit 56. Not reproduced, so not a finding.
- The faults named in the v1.0.1 release message (`-w` values after a refused second proxy CONNECT; a lost early reply
  on a TLS 1.2 upload with `--cert` on Windows) were not tested.

**Bar for "ready for release":** 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux build.

## Part A, original C curl protocols

Not run.

## Part B, .NET extended protocols

### EXT-342 [Low] (new): a bad memcached key, query or expiry time is reported as "No memcached command found in the URL"

- Confidence: Confirmed (Windows, memcached 1.6.39)
- Protocol/area: memcached URL parsing
- Repro:
  - `curl -sS -d x "memcached://127.0.0.1:11211/set/a%0d%0adelete%20k"`
  - `curl -sS -d v "memcached://127.0.0.1:11211/set/k?exptime=99999999999"`
  - `curl -sS -d v "memcached://127.0.0.1:11211/set/k?nosuch=1"`
  - `curl -sS "memcached://127.0.0.1:11211/get/k?flags=abc"`
- Expected: exit 3 with a message that names what is wrong (the key, the query key or the value).
- Actual: exit 3, nothing sent, and `curl: (3) No memcached command found in the URL`, although each URL names a command.
- Likely location: `Extended/Protocols/Memcached/Curl.Extended.Protocol.Memcached.UnitLibrary/Client/MemcachedProtocolHandler.cs` (one message for every parse failure).
- Acceptance check: each command still exits 3 with nothing sent, and its message names the bad part.
