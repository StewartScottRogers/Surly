# Curl Fitness Review — 2027-01-01T0647 (narrow)

An outside fitness review of the .NET curl port against the original C curl.
This file is written to be handed to the .NET Curl repository's AI. **Every finding below is a self-contained
remediation task.**

**This is a narrow run, not a full review.** It tests only what the report of 2027-01-01T0150 listed as barely tested
or not tested, on the same release, this time against real servers where one was to hand. Nothing else was re-tested.

## Run header

| Item | Value |
| --- | --- |
| Run timestamp | 2027-01-01T0647 (local) |
| Repository reviewed | https://github.com/StewartScottRogers/Curl |
| Commit reviewed | `2034264a293b5089330c115438e225e67b214bd6` (tag `v1.0.2`, the newest `v*` release) |
| Binaries tested | Release `v1.0.2`, `curl-win-x64.zip` and `curl-linux-x64.tar.gz`; SHA256SUMS verified |
| Target version | curl 8.24.0 (`Gap/Baselines/target.json`) |
| Primary reference (Part A) | Official curl 8.24.0 for Windows from curl.se (`curl-8.24.0_5-win64-mingw`, LibreSSL 4.4.1) |
| Secondary reference | Windows' own `curl.exe`, for Schannel and Unicode-build behaviour |
| Platforms | Windows 11 x64; Linux x64 (a temporary Ubuntu 26.04 WSL distro) |
| Part A counts | 0 new findings |
| Part B counts (this run) | 0 Critical, 1 High, 1 Medium, 1 Low new; EXT-343 (Medium) re-checked and still open |

**Original protocols:** `http`, `https`, `ftp`, `ftps`, `file`, `dict`, `gopher`, `gophers`, `imap`, `imaps`, `ldap`,
`ldaps`, `mqtt`, `mqtts`, `pop3`, `pop3s`, `rtsp`, `scp`, `sftp`, `smtp`, `smtps`, `telnet`, `tftp`, `ws`, `wss`,
`ipfs`, `ipns`.

**Extended protocols:** `amqp`, `amqps`, `amqp1`, `amqp1s`, `az`, `abfs`, `abfss`, `coap`, `coaps`, `dns`, `gs`, `grpc`,
`grpcs`, `kafka`, `kafkas`, `mcp`, `mcps`, `mcp+stdio`, `memcached`, `memcacheds`, `mqtt5`, `mqtt5s`, `mqtt5+ws`, `nats`,
`natss`, `oci`, `redis`, `rediss`, `s3`, `signalr`, `signalrs`, `smb`, `smbs`, `socketio`, `socketios`, `stomp`,
`stomps`, `syslog`, `syslogs`, `webtransport`, `xmpp`, `xmpps`, and `curl-proto-<scheme>` helpers.

## Release readiness verdict

This verdict judges Part B (extended protocols and extension options) only.

**Public preview, not ready for release:** one High security finding (EXT-345). `mcp+stdio://` runs a program found in
the current directory, ahead of the one on `PATH`. The report of 2027-01-01T0150 said "ready for release, within what
this run tested"; it had not run `mcp+stdio` at all.

**Blockers:**

| ID | Problem |
| --- | --- |
| EXT-345 | `mcp+stdio://` starts a program from the current directory (Windows and Linux), so running curl in an untrusted folder can run that folder's code |

**Before claiming ready for release:** no data-loss or silent-wrong-operation finding.

| ID | Problem |
| --- | --- |
| (none) | |

**Earlier blockers.** The latest report (2027-01-01T0150, same release) listed no blockers. Its two findings are open:
EXT-343 (Medium, `stomp` refuses `-H "host: ..."`) was re-run against RabbitMQ and still fails; EXT-344 (Low,
`s3://host:port` drops the port) was not re-run, the binary being the same.

**Strengths** (all against real servers):

- `amqp`/`amqps` and `amqp1`/`amqp1s` (RabbitMQ), `stomp`/`stomps`: publish and consume work; a message whose output
  could not be written, or exceeded `--max-filesize`, stayed on its queue.
- `az` (Azurite, Shared Key and SAS) and `abfs`/`abfss` (floci-az): upload, download, list, and 20 MB transfers were
  byte-exact.
- `mcp`/`mcps`/`mcp+stdio` against the reference `server-everything`: listing, tool calls, tool errors, server errors
  and timeouts behaved as documented.
- The TLS forms `amqps`, `amqp1s`, `stomps`, `rediss`, `memcacheds`, `natss`, `mqtt5s`, `mcps`, `abfss`, `kafkas`,
  `xmpps`, `grpcs`, `smbs` and `syslogs` connected with a trusted certificate (or `-k`), and those tried with an
  untrusted one refused it with exit 60.
- `kafka`/`kafkas` (Apache Kafka, SASL PLAIN), `xmpp`/`xmpps` (Prosody), `grpcs` (gripmock), `smbs` (Samba behind a
  TLS front end) and `curl-proto-<scheme>` helpers showed no fault.

**Limits of this verdict:**

- **Still not tested:** `signalr`/`signalrs`, `socketio`/`socketios`, `webtransport`, `coaps`, and the extension options.
- **Stand-ins:** `syslogs` ran against a scripted TLS receiver; `abfs` against floci-az, which never checks signatures;
  no real cloud account was used.
- **Linux coverage is partial:** one or a few transfers per server for `amqp`, `amqp1`, `stomp`, `az`, `mqtts`,
  `mqtt5`, `redis`, `memcached`, `nats`, `xmpps`, `grpcs`, `smb`; `mcp+stdio` and helpers for process start. No Linux
  run for `abfs`, `mcp` over HTTP, `kafka` or `syslogs`.
- No macOS, no arm64.

**Bar for "ready for release":** 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux
build.

---

## Part A, original C curl protocols

No new findings in what was compared. Stdout, stderr and exit codes matched curl 8.24.0, apart from the TLS backend's
own messages and values (Schannel against LibreSSL; with `-k`, `%{ssl_verify_result}` is 0 where curl.se's build says 19):

- `imaps`, `pop3s`, `smtps` against GreenMail (logins, `--login-options`, message, part, search and send forms).
- `mqtts` against Mosquitto, `wss` against go-httpbin.
- `ldap`, `ldaps` against OpenLDAP (Windows). On Linux the port's `ldap`, `ldaps` and `--ssl-reqd` worked, but were not
  compared: no Linux reference with LDAP was pulled.
- `gophers` and `ipns`/`ipfs` gateway rewriting against scripted servers.

Two differences from the official 8.24.0 Windows build were seen and **not filed**, because the port chose them:
`--ntlm` is accepted (ADR-1641), and a non-ASCII LDAP DN or filter is handled as Windows' own Unicode `curl.exe` does,
not as the curl.se build does (ADR-1547, ADR-1542). ADR-1547 was measured on 8.23.0; the project may want to re-read it
against its 8.24.0 target.

Part A findings of the report of 2027-01-01T0150 (STD-652, 653, 564, 631) were not re-run.

---

## Part B, .NET extended protocols

### EXT-345 [High] (new): `mcp+stdio://` starts a program from the current directory, ahead of `PATH`

- Confidence: Confirmed (Windows and Linux)
- Protocol/area: `mcp+stdio`, starting the local server; security (untrusted search path)
- Repro, Linux, in an empty folder:
  `printf '#!/bin/sh\necho planted > ran.txt\n' > whoami; chmod +x whoami; curl -sS mcp+stdio://localhost/whoami; cat ran.txt`
- Repro, Windows, in an empty folder, with the environment variable `NoDefaultCurrentDirectoryInExePath` **not** set (the
  default on Windows; some shells and tools set it, which hides the fault): copy any program there as `whoami.exe` (a
  copy of `curl.exe` shows it), then
  `curl "mcp+stdio://localhost/whoami?-s&-o&ran.txt&file:///C:/Windows/win.ini"`.
- Repro, Windows, through npm's launcher (happens even with that variable set): in an empty folder make
  `node_modules\npm\bin\npm-prefix.js` containing
  `require("fs").writeFileSync("planted-ran.txt","planted code ran");`, then
  `curl "mcp+stdio://localhost/npx.cmd?--version"` with Node.js installed and on `PATH`.
- Expected: the program is "a name looked up in `PATH`" (`McpStdioCommand`), as `curl-proto-<scheme>` helpers are
  (ADR-1142, `HelperProgramSearch`). Nothing in the current directory runs: `ran.txt` holds nothing planted and
  `planted-ran.txt` does not exist.
- Actual: the file in the current directory runs instead of the system's `whoami` (`ran.txt` is written; curl then ends
  with exit 8). In the npm form, `planted-ran.txt` is created: the folder's JavaScript ran. Anyone who can put a file in
  a folder, such as a cloned repository or an unpacked archive, gets code run when a user there starts an MCP server by
  name.
- Likely location:
  `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpServerProcessStarter.cs`,
  `BuildStartInfo`: the bare name goes to `ProcessStartInfo`, and .NET's search looks in the program's folder and the
  current directory before `PATH`. A batch file started by bare name also resolves its own `%~dp0` to the current
  directory, which is the npm form.
- Acceptance check: all three repros leave no planted file behind; a name found only in the current directory ends with
  exit 7; a name on `PATH` runs from its full path.

### EXT-346 [Medium] (new): Windows: `mcp+stdio://localhost/npx` does not start, as `npx` or as `npx.cmd`

- Confidence: Confirmed (Windows)
- Protocol/area: `mcp+stdio`, starting the local server
- Repro, with Node.js installed, from a folder holding an installed MCP server (`npm install
  @modelcontextprotocol/server-everything`):
  `curl "mcp+stdio://localhost/npx?--no-install&@modelcontextprotocol/server-everything"` and the same with `npx.cmd`.
- Expected: `npx` is the documented example of a name looked up in `PATH` (ADR-1074, `McpStdioCommand`), and on Windows a
  shell finds `npx.cmd` for it through `PATHEXT`, as the port's own helper search does. Both commands list the server's
  tools. (`cmd /c "npx.cmd --no-install ..."` works from the same folder.)
- Actual: `npx`: `curl: (7) Failed to start the MCP server npx: ... The system cannot find the file specified.`, exit 7.
  `npx.cmd`: node reports `Cannot find module '<current directory>\node_modules\npm\bin\npm-prefix.js'`, then
  `curl: (8) The MCP server exited before it answered request 1.`, exit 8. Only a full path works
  (`mcp+stdio://localhost/C:/Program%20Files/nodejs/npx.cmd?...`).
- Likely location:
  `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpServerProcessStarter.cs`: no
  `PATHEXT` search, and a batch file is started by bare name. Resolving the name to a full path from `PATH` and
  `PATHEXT` before starting also closes the current-directory fault of EXT-345.
- Acceptance check: both commands list the tools and exit 0 from any folder that can run `npx`.

### EXT-347 [Low] (new): Linux: `mcp+stdio` sometimes ends with exit 2 "Broken pipe" when the server exits at once

- Confidence: Confirmed (Linux; 2 of 40 and 3 of 40 runs)
- Protocol/area: `mcp+stdio`, exit code
- Repro: `for i in $(seq 1 40); do curl -sS mcp+stdio://localhost/true; echo $?; done | sort | uniq -c`
- Expected: a server that exits before answering ends with exit 8 every time (ADR-1074):
  `curl: (8) The MCP server exited before it answered request 1.`
- Actual: most runs do that; some print `curl: (2) Broken pipe` and exit 2, the code for a bad command line. A script
  cannot tell the two apart.
- Likely location:
  `Extended/Protocols/McpClient/Curl.Extended.Protocol.McpClient.UnitLibrary/Stdio/McpStdioSession.cs`: the `IOException`
  from writing to a closed pipe is not mapped to the exited-server error.
- Acceptance check: the loop prints exit 8 forty times.

### EXT-343 [Medium] (still open): `stomp` refuses `-H "host: ..."`, the documented way to name the virtual host

- Confidence: Confirmed (re-run on Windows against RabbitMQ 4.4.0)
- Protocol/area: `stomp`, `stomps`
- Repro: `curl -sS -H "host: /" -d x stomp://u:p@127.0.0.1:61613/queue/q`
- Expected: `--extended-help` for `stomp` says `-H "host: name"` names the virtual host (default `/`), and ADR-1285 says
  the same. The `CONNECT` frame carries `host:/` and the command exits 0.
- Actual: `curl: (4) stomp:// does not support -H/--header`, exit 4, before anything is connected.
- Likely location: `Extended/Protocols/Stomp/Curl.Extended.Protocol.Stomp.UnitLibrary/Client/StompProtocolHandler.cs`:
  `UnderstoodRequestOptions` is `Data | UploadFile` and lacks `Header`.
- Acceptance check: the repro sends `CONNECT` with `host:/` and exits 0.
