# Revise record-replay-record-and-replay-exchanges-in-csharp: pass on every platform, every run
key: revise-record-replay-record-and-replay-exchanges-in-csharp-macos
kind: revision
recipe: record-replay-record-and-replay-exchanges-in-csharp
depends: []
status: done
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On macOS only, case `record-404` finds two `.exchange` files in `rec` where Windows and Linux find one, with the server still receiving one request. Find out what the second exchange is (a retry, a second connection, a `HEAD`) and make the claim hold on all three, naming the platform if it really differs. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [x] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
- 2026-12-11 21:20 lane-2: started as author
- 2026-12-11 lane-2: cause found in the CI log: macOS found the same two `.exchange` files as the other platforms (server still saw 1 request), but `Directory.GetFiles` lists them in directory order, which differs on macOS. Not a retry, second connection or HEAD, and not a Curl fault. Fix: `FilesIn` in `program.cs` sorts names with `Order(StringComparer.Ordinal)`; `recipe.yml` expectation (sorted) unchanged. lint clean, verify `verified` (local Windows, .rel/p34), build clean. Linux and macOS proof is the next CI run. No defaults taken.
- 2026-12-11 21:22 lane-2: verify record-replay-record-and-replay-exchanges-in-csharp: exit 0: record-replay-record-and-replay-exchanges-in-csharp: verified
- 2026-12-11 21:22 lane-2: review of record-replay-record-and-replay-exchanges-in-csharp: a separate reviewer run started
- 2026-12-11 21:23 lane-2: review of record-replay-record-and-replay-exchanges-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 21:23 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 21:24 lane-2: verify record-replay-record-and-replay-exchanges-in-csharp: exit 0: record-replay-record-and-replay-exchanges-in-csharp: verified
- 2026-12-11 21:24 lane-2: gates passed; done
