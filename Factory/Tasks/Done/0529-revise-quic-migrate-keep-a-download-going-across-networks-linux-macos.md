# Revise quic-migrate-keep-a-download-going-across-networks: pass on Linux and macOS
key: revise-quic-migrate-keep-a-download-going-across-networks-linux-macos
kind: revision
recipe: quic-migrate-keep-a-download-going-across-networks
depends: []
status: done
## Why
In CI run 48896643225 (branch `verify-run/curl-preview-19`), the first runs of this batch-18 recipe on all three platforms, it breaks outside Windows. On Linux and macOS, case `server-failure-on-linux-and-macos` exits 55 (`ngtcp2_conn_handle_expiry returned error: ERR_HANDSHAKE_TIMEOUT`) where it expected 7. The case was written on Windows and never ran on the other two before this batch's first CI run. A Windows lane cannot run it there: read the failing jobs' logs (`gh run view 48896643225 --log-failed`, or `gh api repos/StewartScottRogers/Surly/actions/jobs/<job id>/logs`) for the whole output, and change the recipe so its claims hold on all three platforms, naming the platform where they differ. The next CI run is the proof.

If the difference is a Curl fault rather than a platform difference, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what the platforms need; keep the recipe's task, title and other cases.
## Acceptance
- [x] The claims hold on Linux, macOS and Windows, by the CI log, with any platform difference named in the case id and the prose
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48896643225 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:38 lane-2: started as author
- 2026-12-11 lane-2 author: CI log (ubuntu job 3, macos job 3): both `curl --quic-migrate --http3-only` and `curl --http3-only` against a surl with no UDP listener exit 55 (`ngtcp2_conn_handle_expiry returned error: ERR_HANDSHAKE_TIMEOUT`) on Linux and macOS; Windows gives 56. Changed the two Linux/macOS cases to exit 55, ids `server-failure-exit-55-on-linux-and-macos` and `server-failure-without-the-option-exit-55-on-linux-and-macos`, `exit-codes` to [0, 55, 56], and the Discussion sentence. Lint clean, verify (Windows, .rel/p34) verified, build clean. Linux/macOS proof is the next CI run. default taken: platform difference, not a Curl fault (the option behaves the same with and without; only the backend's error code differs). Not fixed here (other recipe, not mine): the twin `quic-migrate-keep-a-download-going-across-networks-from-an-agent` has the same two cases expecting CurlExit 7; inboxed. review.md still says exit 7 in item 1: reviewer to refresh.
- 2026-12-11 17:40 lane-2: verify quic-migrate-keep-a-download-going-across-networks: exit 0: quic-migrate-keep-a-download-going-across-networks: verified
- 2026-12-11 17:40 lane-2: review of quic-migrate-keep-a-download-going-across-networks: a separate reviewer run started
- 2026-12-11 17:42 lane-2: review of quic-migrate-keep-a-download-going-across-networks: the reviewer run ended after 2 min, exit 0
- 2026-12-11 17:42 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:42 lane-2: verify quic-migrate-keep-a-download-going-across-networks: exit 0: quic-migrate-keep-a-download-going-across-networks: verified
- 2026-12-11 17:42 lane-2: gates passed; done
