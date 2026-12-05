# Windows named pipe (no image): `\.\pipe\docker_engine`

The port's `--npipe` option (Part B, port-only: C curl has no named-pipe transport) needs no container. Docker Desktop
already serves its Engine API (plain HTTP/1.1) on the named pipe `\.\pipe\docker_engine` (and on
`\.\pipe\dockerDesktopLinuxEngine`, the pipe the default `docker` context uses). `GET /_ping` answers `OK`.

Prerequisite: Docker Desktop running. Nothing to start or clean up. Read-only requests only (`/_ping`, `/version`);
never send POST/DELETE to the Engine API from a test.

## Smoke results (2026-12-04, Docker Desktop Engine 29.10.1, API 1.57)

| Client | Command | Result |
|---|---|---|
| `docker` CLI | `DOCKER_HOST=npipe:////./pipe/docker_engine docker system info --format '{{.ServerVersion}}'` | `29.10.1` |
| PowerShell `NamedPipeClientStream(".","docker_engine")` | write `GET /_ping HTTP/1.1` / `Host: docker` / `Connection: close` | `HTTP/1.1 200 OK`, `Api-Version: 1.57`, `Server: Docker/29.10.1 (linux)`, chunked body `OK` |
| Git for Windows curl 8.22 | `--help all` | only `--unix-socket` and `--abstract-unix-socket`; no named-pipe option |
| Git for Windows curl 8.22 | `--unix-socket '\.\pipe\docker_engine' http://localhost/_ping` | exit 7 (a pipe is not an AF_UNIX socket) |
| Git for Windows curl 8.22 | `--abstract-unix-socket docker_engine http://localhost/_ping` | exit 7 |
| Git for Windows curl 8.22 | `-m 5 file:////./pipe/docker_engine` | exit 28 (opens the pipe as a file and waits; no HTTP) |

Expected port behaviour (judge against the port's own help/docs): `curl --npipe '\.\pipe\docker_engine'
http://localhost/_ping` → `OK`, exit 0; `http://localhost/version` → JSON with `"ApiVersion":"1.57"`. Negative: a
pipe name that does not exist (`\.\pipe\m5-nosuch`) must fail with a connect error, not hang.

Limits: the only server is Docker's own (Go `net/http` over `go-winio`); no TLS, no auth. The PowerShell probe is the
reference client, since no curl build can open a named pipe.
