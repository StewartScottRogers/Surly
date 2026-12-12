# Revise ws-repl-try-a-websocket-server-by-hand-in-csharp: feed the REPL through Curl.Api's own input
key: revise-ws-repl-try-a-websocket-server-by-hand-in-csharp-standard-input
kind: revision
recipe: ws-repl-try-a-websocket-server-by-hand-in-csharp
depends: []
status: done
## Why
The recipe verified on Curl.Api 0.4.0-preview.19, where the `ws-repl` extension read the process's standard input, so the program started a copy of itself as the client and wrote each line to that copy's stdin. Curl ADR-1633 (BL-6735, preview.20) made extensions read the transfer's own standard input and gave Curl.Api requests none (`Stream.Null`), so on preview.20 every case gets an empty reply and the client exits with an unhandled exception (CI run 48944375801). Filed as `Documentation/Bug-Reports/2026-12-12T0110-Curl-bug-report.md`: a `CurlRequest` member for the standard input, and a clean end with no input.

When a Curl.Api release has the member: drive the session through it in one process (the second copy of the program is then not needed), and keep the five scenarios and their claims.
## Acceptance
- [x] The program feeds the REPL through the new Curl.Api member, with no second process
- [ ] `recipe.yml` claims match the program; lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-12 01:15 planner (interactive): filed parked, waiting on the Curl report 2026-12-12T0110.
- 2026-12-12 02:00 planner: the crash was this program's own: the parent's IOException 'The pipe is being closed' writing to a client copy that had already ended its session (Curl ADR-1633: no input through Curl.Api). preview.22 (BL-6738, Curl ADR-1636) adds CurlRequest.StandardInput (Stream?) and CurlRequest.StandardError (TextWriter?); drive the session through StandardInput in one process. Back to Backlog at the preview.22 re-pin.
- 2026-12-12 04:55 planner: back to Backlog at the re-pin to Curl v0.4.0-preview.22 (`.rel/p36`), which has `CurlRequest.StandardInput` (`Stream?`) and `CurlRequest.StandardError` (`TextWriter?`) (BL-6738, Curl ADR-1636). Source `.rel/p36/env.sh`.
- 2026-12-12 05:00 lane-1: started as author
- 2026-12-12 05:20 lane-1 author: program.cs now runs in one process: an AnonymousPipe pair, the read end as CurlRequest.StandardInput, lines written to the other end, replies read from the response body. SendAsync returns only at the first reply, so it is started first and awaited after the first line typed. The second-copy client mode is gone. recipe.yml header comment and recipe.adoc prose updated; claims and expected output unchanged. lint clean; verify.py: verified (all 7 cases, p36); build --only clean. No defaults taken. Review gate left to the runner's review lane.
- 2026-12-12 05:08 lane-1: verify ws-repl-try-a-websocket-server-by-hand-in-csharp: exit 0: ws-repl-try-a-websocket-server-by-hand-in-csharp: verified
- 2026-12-12 05:08 lane-1: review of ws-repl-try-a-websocket-server-by-hand-in-csharp: a separate reviewer run started
- 2026-12-12 05:09 lane-1: review of ws-repl-try-a-websocket-server-by-hand-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-12 05:09 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-12 05:09 lane-1: verify ws-repl-try-a-websocket-server-by-hand-in-csharp: exit 0: ws-repl-try-a-websocket-server-by-hand-in-csharp: verified
- 2026-12-12 05:09 lane-1: gates passed; done
