# Revise quic-migrate-keep-a-download-going-across-networks-in-csharp: pass on every platform, every run
key: revise-quic-migrate-keep-a-download-going-across-networks-in-csharp-either-exit
kind: revision
recipe: quic-migrate-keep-a-download-going-across-networks-in-csharp
depends: [revise-quic-migrate-keep-a-download-going-across-networks-either-exit]
status: done
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Linux and macOS case `server-failure-on-linux-and-macos` printed `CurlException 55 SendError` where it expected `CurlException 7 CouldntConnect` in CI run 48915186341 (branch `verify-run/curl-preview-19`); the console twin got 7 in the same run and 55 in the run before, so the code varies between runs. Claim what is always true, as the console twin does after task 0534. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
- 2026-12-11 21:18 lane-2: started as author
- 2026-12-11 lane-2 author: followed the console twin (task 0534). Program prints `failed before the handshake, CurlException 7|55` for the refused scenario when the code is CouldntConnect or SendError; the Linux/macOS case matches `(7|55)`; Windows case keeps 56 RecvError. Prose in recipe.adoc says which and why. lint 0 findings, verify `verified` (Windows, .rel/p34), build --only clean. First box stays open: Linux/macOS proof is the next CI run. Review.md is left to the runner's review lane (existing one predates this change). No defaults taken; no Curl fault inboxed (7 vs 55 is a race between the OS refusing UDP and the handshake timeout, as in 0534).
- 2026-12-11 21:23 lane-2: verify quic-migrate-keep-a-download-going-across-networks-in-csharp: exit 0: quic-migrate-keep-a-download-going-across-networks-in-csharp: verified
- 2026-12-11 21:23 lane-2: review of quic-migrate-keep-a-download-going-across-networks-in-csharp: a separate reviewer run started
- 2026-12-11 21:25 lane-2: review of quic-migrate-keep-a-download-going-across-networks-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-11 21:25 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 21:27 lane-2: verify quic-migrate-keep-a-download-going-across-networks-in-csharp: exit 0: quic-migrate-keep-a-download-going-across-networks-in-csharp: verified
- 2026-12-11 21:27 lane-2: gates passed; done
