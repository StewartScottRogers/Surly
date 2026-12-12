# Revise webtransport-open-a-stream: HTTP/3 to a closed port now exits 7 everywhere
key: revise-webtransport-open-a-stream-nothing-listening
kind: revision
recipe: webtransport-open-a-stream
depends: []
status: done
## Why
The recipe passed CI on Curl v0.4.0-preview.17 and breaks on preview.19, the book's new pin, in CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11). Case `nothing-listening` (Windows) exits 7 where it expected 56, and `nothing-listening-on-linux-and-macos` exits 7 where it expected 55. In preview.16 to .17 the exit was 56 on Windows and 7 on Linux and macOS (Curl BL-6576); in this CI run it is 7 on Windows and Linux, so check what each platform gives and whether one case now covers all three.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The cases claim the exit codes preview.19 gives on each platform (one case if all agree), and the prose about platform differences matches
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11).
- 2026-12-11 17:25 lane-2: started as author
- 2026-12-11 lane-2 author: preview.19 exits 7 for HTTP/3 to a closed UDP port on Windows (verify run here, `.rel/p34`) and Linux (CI run 48881570861); macOS had no line for this recipe in that run, so I took the task title ("exits 7 everywhere") and wrote one case for all three platforms. default taken: macOS follows Windows and Linux, unverified on macOS; the next CI run will show it. Replaced `nothing-listening` (exit 7, no platform filter), removed `nothing-listening-on-linux-and-macos`, dropped 55 and 56 from `exit-codes`, rewrote the sentence in the Discussion. lint clean, verify: verified (Windows), build --only clean. Review lane: runner's.
- 2026-12-11 17:28 lane-2: verify webtransport-open-a-stream: exit 0: webtransport-open-a-stream: verified
- 2026-12-11 17:28 lane-2: review of webtransport-open-a-stream: a separate reviewer run started
- 2026-12-11 17:30 lane-2: review of webtransport-open-a-stream: the reviewer run ended after 2 min, exit 0
- 2026-12-11 17:30 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:31 lane-2: verify webtransport-open-a-stream: exit 0: webtransport-open-a-stream: verified
- 2026-12-11 17:31 lane-2: gates passed; done
