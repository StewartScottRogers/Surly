# Revise quic-migrate-keep-a-download-going-across-networks-in-csharp: pass on every platform, every run
key: revise-quic-migrate-keep-a-download-going-across-networks-in-csharp-either-exit
kind: revision
recipe: quic-migrate-keep-a-download-going-across-networks-in-csharp
depends: [revise-quic-migrate-keep-a-download-going-across-networks-either-exit]
status: ready
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Linux and macOS case `server-failure-on-linux-and-macos` printed `CurlException 55 SendError` where it expected `CurlException 7 CouldntConnect` in CI run 48915186341 (branch `verify-run/curl-preview-19`); the console twin got 7 in the same run and 55 in the run before, so the code varies between runs. Claim what is always true, as the console twin does after task 0534. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
