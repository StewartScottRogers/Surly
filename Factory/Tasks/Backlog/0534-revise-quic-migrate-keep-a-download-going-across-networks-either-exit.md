# Revise quic-migrate-keep-a-download-going-across-networks: pass on every platform, every run
key: revise-quic-migrate-keep-a-download-going-across-networks-either-exit
kind: revision
recipe: quic-migrate-keep-a-download-going-across-networks
depends: []
status: ready
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Linux and macOS the server-failure case exits 7 in one run and 55 in the next: task 0529 changed the claim from 7 to 55 after run 48896643225 gave 55, and CI run 48915186341 (branch `verify-run/curl-preview-19`) gave 7. Which one comes depends on whether curl's QUIC handshake times out (55, `ERR_HANDSHAKE_TIMEOUT`) or the port is refused first (7). A claim of one code is then a coin toss. Make the case claim what is always true there (for example run it so the case passes on either code and prints which, or claim the stderr shared by both), and say in the prose why it varies. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
