# Curl bug report, 2026-12-11 21:10

Found while writing and revising the book's `oauth2-get-a-token-and-call-an-api-from-an-agent` against **curl-mcp 0.4.0-preview.17 and 0.4.0-preview.19** from nuget.org (preview.19 is Curl 9ed47f879c), win-x64. It breaks the recipe on Linux, macOS and Windows in the book's CI (run 48915186341). Found on 2026-12-10 (book task 0502) and not filed then; this report files it. Earlier reports this batch: 2026-12-10T2315, 2026-12-11T0530, 0920, 1720 and 1800.

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | curl-mcp, `curl` tool, `--oauth2-device` | The device flow's sign-in line goes to the curl-mcp host's own standard error (its log), not to the tool's `standardError`, so the agent never sees the URL and code it must show the user | High: an agent cannot complete the device flow |

## 1. The sign-in line goes to the host's stderr

The device flow prints one line for the user, for example `To sign in, open https://login.example/device and enter the code WDJB-MJHT`. The console writes it to standard error, as Curl ADR-1045 and the docs say. Through curl-mcp's `curl` tool, the line is in neither `standardOutput` nor `standardError` of the answer (with and without `-sS`). It appears only on the curl-mcp process's own standard error, which an MCP client sees, if at all, as host log output. The lane's reading of the source: `OAuth2Options` binds `Console.Error` instead of the runner's error writer, so the same likely holds for any extension writing to `Console.Error`. (The `--ws-repl` stdin fault, BL-6735, is the same pattern on the input side.)

Repro: the book's `token-server.py` stand-in (device grant), then the curl-mcp tool `curl` with `args ["-sS", "--oauth2-device", "http://127.0.0.1:<port>/device", "--oauth2-client-id", "app", "http://127.0.0.1:<port2>/hello.txt"]`. Observed: `exitCode` 0, the transfer done, and no sign-in line in `standardError`; the line is on curl-mcp's stderr. The console with the same arguments prints it on standard error.

Expected: the line in the tool's `standardError`, as the console does, so an agent can pass the URL and code to its user.

Book task that waits on this: 0525. Its `device-sign-in` claim stays as the docs say and breaks until a curl-mcp release has the fix.

## Filed

2026-12-11, by the Curl session: item 1 as BL-6737 (High), being worked. Hooks will get the run's standard-error writer through the extension contracts, the output-side twin of BL-6735. A sweep found two hooks binding `Console.Error`, `OAuth2Options` (the device sign-in line) and `GraphQlTransferHook`, and both are routed through it. It goes in v0.4.0-preview.21, after preview.20 (BL-6731 to BL-6735).
