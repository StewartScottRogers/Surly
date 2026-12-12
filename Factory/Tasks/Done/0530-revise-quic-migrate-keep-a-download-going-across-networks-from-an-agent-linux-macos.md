# Revise quic-migrate-keep-a-download-going-across-networks-from-an-agent: pass on Linux and macOS
key: revise-quic-migrate-keep-a-download-going-across-networks-from-an-agent-linux-macos
kind: revision
recipe: quic-migrate-keep-a-download-going-across-networks-from-an-agent
depends: [revise-quic-migrate-keep-a-download-going-across-networks-linux-macos]
status: done
## Why
In CI run 48896643225 (branch `verify-run/curl-preview-19`), the first runs of this batch-18 recipe on all three platforms, it breaks outside Windows. On Linux and macOS, case `server-failure-on-linux-and-macos` gets `failure: CurlExit 55` (handshake timeout) where it expected `CurlExit 7`. Revise after the console twin (task 0529). A Windows lane cannot run it there: read the failing jobs' logs (`gh run view 48896643225 --log-failed`, or `gh api repos/StewartScottRogers/Surly/actions/jobs/<job id>/logs`) for the whole output, and change the recipe so its claims hold on all three platforms, naming the platform where they differ. The next CI run is the proof.

If the difference is a Curl fault rather than a platform difference, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what the platforms need; keep the recipe's task, title and other cases.
## Acceptance
- [x] The claims hold on Linux, macOS and Windows, by the CI log, with any platform difference named in the case id and the prose
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48896643225 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:42 lane-1: started as author
- 2026-12-11 lane author: followed the console twin (task 0529). CI log showed CurlExit 7 expected, CurlExit 55 (handshake timeout) on Linux and macOS; Windows stays 56. Cases renamed `server-failure-exit-55-on-linux-and-macos` and `server-failure-without-the-option-exit-55-on-linux-and-macos`, expect `CurlExit 55`, exit-codes [0, 1, 55, 56], Discussion sentence updated, stale review.md item 4 refreshed. Lint clean, verify (Windows, .rel/p34) verified, build --only clean. Linux/macOS proof is the next CI run. default taken: platform difference, not a Curl fault (same with and without the option).
- 2026-12-11 17:46 lane-1: verify quic-migrate-keep-a-download-going-across-networks-from-an-agent: exit 0: quic-migrate-keep-a-download-going-across-networks-from-an-agent: verified
- 2026-12-11 17:46 lane-1: review of quic-migrate-keep-a-download-going-across-networks-from-an-agent: a separate reviewer run started
- 2026-12-11 17:48 lane-1: review of quic-migrate-keep-a-download-going-across-networks-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 17:48 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:48 lane-1: verify quic-migrate-keep-a-download-going-across-networks-from-an-agent: exit 0: quic-migrate-keep-a-download-going-across-networks-from-an-agent: verified
- 2026-12-11 17:48 lane-1: gates passed; done
