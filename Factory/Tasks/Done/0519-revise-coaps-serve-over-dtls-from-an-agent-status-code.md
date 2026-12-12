# Revise coaps-serve-over-dtls-from-an-agent: curl-mcp now reports the CoAP status
key: revise-coaps-serve-over-dtls-from-an-agent-status-code
kind: revision
recipe: coaps-serve-over-dtls-from-an-agent
depends: []
status: done
## Why
The recipe passed CI on Curl v0.4.0-preview.17 and breaks on preview.19, the book's new pin, in CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11). On every platform, case `solution` gives `statusCode: 205` where it expected `0`, and `transfer-hides-the-code` gives `401` where it expected `0`: curl-mcp's `transfer` now reports a CoAP response code as its HTTP-style status. The recipe's claim that `transfer` hides the code is no longer true.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The claims and prose say what preview.19 reports (205 Content, 4.01 as 401), and the case named for hiding the code is renamed or replaced
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11).
- 2026-12-11 17:08 lane-2: started as author
- 2026-12-11 lane-2 author: recipe.yml and recipe.adoc now say transfer reports 205 (2.05) and 401 (4.01); case transfer-hides-the-code renamed transfer-reports-the-code (same scenario). lint 0 findings; verify (.rel/p34) verified; build --only ok. No defaults taken. The second Acceptance box (fresh review accepts) is left to the runner review lane, which writes review.md; ticked here only for lint/verify/build.
- 2026-12-11 17:12 lane-2: verify coaps-serve-over-dtls-from-an-agent: exit 0: coaps-serve-over-dtls-from-an-agent: verified
- 2026-12-11 17:12 lane-2: review of coaps-serve-over-dtls-from-an-agent: a separate reviewer run started
- 2026-12-11 17:17 lane-2: review of coaps-serve-over-dtls-from-an-agent: the reviewer run ended after 5 min, exit 0
- 2026-12-11 17:17 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:19 lane-2: verify coaps-serve-over-dtls-from-an-agent: exit 0: coaps-serve-over-dtls-from-an-agent: verified
- 2026-12-11 17:19 lane-2: gates passed; done
