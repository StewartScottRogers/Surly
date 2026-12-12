# Revise imap-log-in-with-an-oauth-token: the trace changed on Linux and macOS
key: revise-imap-log-in-with-an-oauth-token-trace
kind: revision
recipe: imap-log-in-with-an-oauth-token
depends: []
status: done
## Why
The recipe passed CI on Curl v0.4.0-preview.17 and breaks on preview.19, the book's new pin, in CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11). On Linux and macOS (not Windows), cases `oauthbearer-by-default` and `xoauth2` break: their stdout is curl's trace of the TLS handshake and the IMAP exchange, which no longer matches. A Windows lane cannot run them there: read the failing jobs' logs (`gh run view 48881570861 --log-failed`, jobs `verify (ubuntu-latest, N)` and `verify (macos-latest, N)`) to see the whole output, and make the expectation match what all three platforms share (for example by checking the IMAP lines only, not the TLS ones).

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The two cases pass on Windows and match the Linux and macOS output in the CI log; the next CI run is the proof
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11).
- 2026-12-11 17:25 lane-2: started as author
- 2026-12-11 lane-2 (author): cause found in the CI log. On Linux and macOS curl -v writes `{ [5 bytes data]` / `} [5 bytes data]` lines between the `> A001 CAPABILITY`, `> A002 AUTHENTICATE` and `< A002 OK` lines, so `\s+` between them no longer matched. Windows prints none. Changed only the `stdout-matches` of `oauthbearer-by-default` and `xoauth2`: an optional `(?:[{}] \[\d+ bytes data\]\s+)?` between the IMAP lines. Claims, task, title and other cases unchanged. The TLS lines are not matched at all.
- Results: `lint.py imap-log-in-with-an-oauth-token` 0 findings; `verify.py` (source .rel/p34/env.sh, Windows) verified; `build.py --only` clean. Linux/macOS match checked against the CI log text by reading, not run; the next CI run is the proof. Review lane not run by me, so both Acceptance boxes stay unticked (CI proof and fresh review pending).
- Defaults taken: program or book -> book (curl's trace format is upstream behaviour, the recipe's pattern was too strict). No author question, nothing added to the Decisions-Inbox.
- 2026-12-11 17:27 lane-2: verify imap-log-in-with-an-oauth-token: exit 0: imap-log-in-with-an-oauth-token: verified
- 2026-12-11 17:27 lane-2: review of imap-log-in-with-an-oauth-token: a separate reviewer run started
- 2026-12-11 17:31 lane-2: review of imap-log-in-with-an-oauth-token: the reviewer run ended after 4 min, exit 0
- 2026-12-11 17:31 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 17:32 lane-2: verify imap-log-in-with-an-oauth-token: exit 0: imap-log-in-with-an-oauth-token: verified
- 2026-12-11 17:32 lane-2: gates passed; done
