# Revise record-replay-record-and-replay-exchanges-in-csharp: pass on every platform, every run
key: revise-record-replay-record-and-replay-exchanges-in-csharp-macos
kind: revision
recipe: record-replay-record-and-replay-exchanges-in-csharp
depends: []
status: ready
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On macOS only, case `record-404` finds two `.exchange` files in `rec` where Windows and Linux find one, with the server still receiving one request. Find out what the second exchange is (a retry, a second connection, a `HEAD`) and make the claim hold on all three, naming the platform if it really differs. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
