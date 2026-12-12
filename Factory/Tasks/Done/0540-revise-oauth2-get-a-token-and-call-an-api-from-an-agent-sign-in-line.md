# Revise oauth2-get-a-token-and-call-an-api-from-an-agent: the sign-in line now reaches standardError
key: revise-oauth2-get-a-token-and-call-an-api-from-an-agent-sign-in-line
kind: revision
recipe: oauth2-get-a-token-and-call-an-api-from-an-agent
depends: []
status: done
## Why
Curl v0.4.0-preview.22 (BL-6737, Curl ADR-1635; the book's report 2026-12-11T2110) sends the device flow's sign-in line to the `curl` tool's `standardError`, as the console sends it to standard error. Case `device-sign-in`, which claimed that, now passes. But cases `device` and `device-expired` were written while the line was missing, and now print `standardError: To sign in, open https://login.example/device and enter the code WDJB-MJHT` where they expected nothing: verify with `.rel/p36` gives broken on those two.

Update their claims to show the line, and the prose: remove what says the line goes to the host's log (preview.17 to .20) and say instead that the agent reads it from `standardError` and passes it to its user. Keep the recipe's task, title and other cases.
## Acceptance
- [x] `device` and `device-expired` claim the sign-in line in `standardError`; no prose says it is lost
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p36/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-12 04:55 planner (interactive): filed at the Curl v0.4.0-preview.22 re-pin (`.rel/p36`).
- 2026-12-12 05:00 lane-1: started as author
- 2026-12-12 05:10 lane-1 (author): `device` and `device-expired` now expect `standardError: To sign in, ...` (the program already prints it); claims and the adoc prose updated: the preview.19 "host log / fails until" paragraph is replaced by the agent reading the line in `standardError`. lint 0 findings; verify with `.rel/p36`: verified; build --only clean. Defaults taken: none. The fresh review is the runner's.
- 2026-12-12 05:06 lane-1: verify oauth2-get-a-token-and-call-an-api-from-an-agent: exit 0: oauth2-get-a-token-and-call-an-api-from-an-agent: verified
- 2026-12-12 05:06 lane-1: review of oauth2-get-a-token-and-call-an-api-from-an-agent: a separate reviewer run started
- 2026-12-12 05:08 lane-1: review of oauth2-get-a-token-and-call-an-api-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-12 05:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-12 05:08 lane-1: verify oauth2-get-a-token-and-call-an-api-from-an-agent: exit 0: oauth2-get-a-token-and-call-an-api-from-an-agent: verified
- 2026-12-12 05:08 lane-1: gates passed; done
