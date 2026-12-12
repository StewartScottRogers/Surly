# Curl bug report, 2026-12-12 01:10

Found by the book's CI on **Curl.Api 0.4.0-preview.20** from nuget.org (Curl 702468ac14), on Linux, macOS and Windows (Surly CI run 48944375801), in `ws-repl-try-a-websocket-server-by-hand-in-csharp`, which verified on preview.19. Follows the report of 2026-12-11T1800 (BL-6735, Curl ADR-1633). Earlier reports this batch: 2026-12-10T2315, 2026-12-11T0530, 0920, 1720, 1800 and 2110.

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | Curl.Api, `ws-repl` extension option | Since ADR-1633, Curl.Api gives the REPL no standard input (`Stream.Null`) and `CurlRequest` has no member for one, so a C# program cannot send the REPL a line; the book's program, which fed it through its own process's stdin, now exits with an unhandled exception after the upgrade | High: `--ws-repl` is unusable from Curl.Api, and it worked on preview.19 |

## 1. No way to give a Curl.Api request its standard input

ADR-1633 fixed curl-mcp by having extensions read `TransferHookServices.StandardInput`, and decided: "`Curl.Api` gives its hooks no standard input (`Stream.Null`): a `CurlRequest` has no stdin, and reading the host process's would be the same defect. A `--ws-repl` request through the API therefore ends its session at once." The curl-mcp half is right (the book's agent recipe passes on preview.20). But the Curl.Api half took away the only way a C# program had to drive the REPL, and put nothing in its place.

The book's C# twin starts a copy of itself as the client and writes each line to that copy's standard input; the client sends `new CurlRequest(HttpMethod.Get, "ws://127.0.0.1:<port>/chat") { ExtensionOptions = [new("ws-repl", null)] }` and copies `response.Body` to its output. On preview.19 it typed `hello` and read `hello` back, then a binary line, a ping and a close. On preview.20, every scenario prints the first `typed:` line and an empty `reply:`, and the client process exits 3762504530 (0xE0434352, an unhandled .NET exception), not with a `CurlException` and not with the session simply ended. Repro: the recipe's `program.cs` (scenario `session`) against `surl --ws-echo ws://127.0.0.1:<port>/`.

Asked:
1. A `CurlRequest` member for the transfer's standard input, for example `CurlRequest.StandardInput` (a `Stream`, default empty), passed to the hooks' `TransferHookServices.StandardInput`, so a program can feed `ws-repl` (and `-d @-`-like uses) as curl-mcp's tool `stdin` does.
2. Whatever the hooks get, a REPL session with no input ends cleanly (the close, then the response), not with an unhandled exception in the caller's process.

Book task that waits on this: the C# twin's revision (filed on the book's board when this report is filed). The recipe stays as it is meanwhile, broken in CI, so the regression stays visible.

## Filed

2026-12-12, by the Curl session: item 1 as BL-6738 (High), being worked, for v0.4.0-preview.22 (preview.21 was already tagged with BL-6737). Planned: `CurlRequest.StandardInput` (`Stream?`) and, for the same gap on the output side that BL-6737 left, `CurlRequest.StandardError` (`TextWriter?`), both reaching `TransferHookServices`, with `null` keeping today's empty defaults; and a clean `ws-repl` end on empty input on every host, with the crash reproduced by a test first.

## Correction, 2026-12-12 02:00

Ask 2 was wrong: the unhandled exception is in the book's program, not in Curl. Captured on preview.20, it is the parent process's `System.IO.IOException: The pipe is being closed`, thrown in `TypeAsync` when it writes the next line to the client copy's standard input: the client had already ended its session and exited, as ADR-1633 says a `ws-repl` request through Curl.Api does with no input. Curl's lane could not reproduce a crash in Curl, rightly. Ask 1, the `CurlRequest.StandardInput` member, stands; the book's revision (task 0539) drives the session through it in one process, which removes the pipe altogether.
