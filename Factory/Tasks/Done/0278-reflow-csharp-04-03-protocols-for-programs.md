# Reflow the C# of part 4, protocols for programs, for readability (3 recipes)
key: reflow-csharp-04-03-protocols-for-programs
kind: reflow
recipes: [http-port-a-c-program-with-libcurl, rtsp-play-a-stream-with-libcurl, ws-echo-messages-with-libcurl]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/03-protocols-for-programs`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 04:38 lane-1: started as author
- 2026-12-07 lane-1 (author): rewrote fetch.cs, rtsp-play.cs and ws-echo.cs under human-readable-csharp. fetch.cs: `res`/`curl`/`stdout` named `result`/`easyHandle`/`standardOutput`, the if/else turned into a guard clause, the boxed response code unboxed on its own line; the C-call comments kept. rtsp-play.cs: magic numbers named (StatusOk, TransferFailed, ExitCodeForRefusal, RtpChannel, header lengths, the default transport), the two callback lambdas extracted to local functions `SaveSessionDescription` and `ReceiveInterleavedFrame` (guard for the RTCP channel), the SDP media-line one-liner split into `FindMediaLine`, `Request`/`Fail` renamed `SendRequest`/`ReportTransferFailure`; the callbacks return `long`, the delegates' return type. ws-echo.cs: closing handshake extracted to `CloseNormally` (removing the nested ifs and the final ternary), `CloseLine` renamed `DescribeClose` with a guard, named booleans in `ReceiveMessage` (name kept, the prose cites it), constants for CONNECT_ONLY 2, 1000 and exit 1. recipe.adoc: only http-port-a-c-program-with-libcurl changed, `(int)res` to `(int)result`; the other two name nothing that was renamed. recipe.yml untouched. Gates: `lint.py` 0 findings; `verify.py` all three `verified` (first run caught CS0407, callbacks returning int, fixed and re-verified: .rel/verify-0278.log, .rel/verify-0278-b.log); `build.py --only` the three keys clean. Fresh review (Factory/Reviews/reflow-csharp-04-03-protocols-for-programs.md) left to the runner's review lane; that half of the gates box is not ticked. No defaults taken. Nothing staged or committed.
- 2026-12-07 04:45 lane-1: verify 3 recipes: 3 verified
- 2026-12-07 04:45 lane-1: reflow review of 3 recipes: a separate reviewer run started
- 2026-12-07 04:49 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 04:50 lane-1: verify 3 recipes: 3 verified
- 2026-12-07 04:50 lane-1: gates passed; done
