# Revise oauth2-get-a-token-and-call-an-api-from-an-agent: the device sign-in line moved
key: revise-oauth2-get-a-token-and-call-an-api-from-an-agent-device-sign-in
kind: revision
recipe: oauth2-get-a-token-and-call-an-api-from-an-agent
depends: []
status: done
## Why
The recipe breaks on Curl v0.4.0-preview.19, the book's new pin. Case `device-sign-in` prints `sign-in line in standardError: no` where it expected `yes`, on Windows and Linux in CI run 48881570861 (branch `verify-run/curl-preview-19`) and on Windows locally with `.rel/p34`. Probe where curl preview.19 now writes the device flow's "open this URL and enter this code" line through curl-mcp's `curl` tool (standard output, standard error, or not at all), and whether that is what the Curl docs for `--oauth2-device` say. If curl now does what its docs say, revise the claim; if not, write the Curl fault in `Factory/Decisions-Inbox.md` and leave the claim.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The case claims where preview.19 puts the sign-in line, with the reason in the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:30 lane-1: started as author
- 2026-12-11 lane-1 (author): probed with a copy of call-the-api.cs against `.rel/p34` (curl-mcp 0.4.0-preview.19) on Windows. The sign-in line is in neither `standardOutput` nor `standardError` of the `curl` tool's answer; curl-mcp writes it to its own process standard error (the host log). Console `curl` still writes it to standard error (`console-sign-in` passes), as ADR-1045 says. So it is not a preview.19 change: it is the known Curl fault from 0502 (preview.17). Default taken: the program is wrong, the claim stays (policy: program if its docs agree with the claim); Curl fault written in `Factory/Decisions-Inbox.md`. Changed only recipe.adoc line 40 (preview.17 -> preview.19, where the line goes). lint clean, build --only clean, verify.py: broken, 9 of 10 pass, `device-sign-in` fails by the fault. Second Acceptance box left unticked: verify cannot pass until curl-mcp is fixed; the review lane's accept of a recipe broken by a documented program fault is its call (as at 0502). No other defaults taken.
- 2026-12-11 17:36 lane-1: verify oauth2-get-a-token-and-call-an-api-from-an-agent: exit 1:   case device-sign-in: stdout 'exitCode 0, sign-in line in standardError: no\n', expected 'exitCode 0, sign-in line in standardError: yes\n'
- 2026-12-11 17:36 lane-1: review of oauth2-get-a-token-and-call-an-api-from-an-agent: a separate reviewer run started
- 2026-12-11 17:38 lane-1: review of oauth2-get-a-token-and-call-an-api-from-an-agent: the reviewer run ended after 3 min, exit 0
- 2026-12-11 17:38 lane-1: gates passed; done
