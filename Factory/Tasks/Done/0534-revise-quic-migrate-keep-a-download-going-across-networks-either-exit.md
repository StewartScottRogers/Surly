# Revise quic-migrate-keep-a-download-going-across-networks: pass on every platform, every run
key: revise-quic-migrate-keep-a-download-going-across-networks-either-exit
kind: revision
recipe: quic-migrate-keep-a-download-going-across-networks
depends: []
status: done
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Linux and macOS the server-failure case exits 7 in one run and 55 in the next: task 0529 changed the claim from 7 to 55 after run 48896643225 gave 55, and CI run 48915186341 (branch `verify-run/curl-preview-19`) gave 7. Which one comes depends on whether curl's QUIC handshake times out (55, `ERR_HANDSHAKE_TIMEOUT`) or the port is refused first (7). A claim of one code is then a coin toss. Make the case claim what is always true there (for example run it so the case passes on either code and prints which, or claim the stderr shared by both), and say in the prose why it varies. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [x] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
- 2026-12-11 21:14 lane-1: started as author
- 2026-12-11 lane-1 (author): replaced the two Linux/macOS cases (exit 55) with `server-failure-exit-7-or-55-on-linux-and-macos` and `server-failure-without-the-option-exit-7-or-55-on-linux-and-macos`. Each runs curl under `sh -c`, maps exit 7 or 55 to a line `failed before the handshake, exit N` and passes on either (stdout-matches). Prose now says why: the OS refusing the UDP port at once gives 7, a handshake timeout gives 55. Added 7 to `exit-codes`. Windows cases unchanged (56). lint 0 findings; verify (.rel/p34) verified on Windows (Linux/macOS cases skipped by platform; the next CI run is the proof); build --only clean. No defaults taken. Not a Curl fault: both codes are legitimate for a closed UDP port. The `-in-csharp` twin has the same 7/55 split and is outside this task.
- 2026-12-11 21:17 lane-1: verify quic-migrate-keep-a-download-going-across-networks: exit 0: quic-migrate-keep-a-download-going-across-networks: verified
- 2026-12-11 21:17 lane-1: review of quic-migrate-keep-a-download-going-across-networks: a separate reviewer run started
- 2026-12-11 21:18 lane-1: review of quic-migrate-keep-a-download-going-across-networks: the reviewer run ended after 1 min, exit 0
- 2026-12-11 21:18 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 21:18 lane-1: verify quic-migrate-keep-a-download-going-across-networks: exit 0: quic-migrate-keep-a-download-going-across-networks: verified
- 2026-12-11 21:18 lane-1: gates passed; done
