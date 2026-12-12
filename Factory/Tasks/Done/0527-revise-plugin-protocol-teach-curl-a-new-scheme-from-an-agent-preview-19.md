# Revise plugin-protocol-teach-curl-a-new-scheme-from-an-agent: curl's helper refusals changed
key: revise-plugin-protocol-teach-curl-a-new-scheme-from-an-agent-preview-19
kind: revision
recipe: plugin-protocol-teach-curl-a-new-scheme-from-an-agent
depends: [revise-plugin-protocol-teach-curl-a-new-scheme-preview-19]
status: done
## Why
The recipe breaks on Curl v0.4.0-preview.19, the book's new pin. On every platform in CI run 48881570861 (branch `verify-run/curl-preview-19`), case `no-credentials-for-a-helper` gets the new refusal text `the curl-proto helper protocol has no channel for them`. Revise after the console twin (task 0526), which probes the change.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The agent's cases match preview.19's refusal text, as the revised console twin does
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass (the runner's review lane still owes the fresh review)
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:38 lane-2: started as author
- 2026-12-11 lane-2 author: changed only the no-credentials-for-a-helper case (stdout and claim) to preview.19 text "the curl-proto helper protocol has no channel for them", and the recipe.adoc sentence that promised "put them in the URL". lint 0 findings; verify: verified (p34); build --only clean. No defaults taken. Review lane to follow.
- 2026-12-11 17:41 lane-2: verify plugin-protocol-teach-curl-a-new-scheme-from-an-agent: exit 0: plugin-protocol-teach-curl-a-new-scheme-from-an-agent: verified
- 2026-12-11 17:41 lane-2: review of plugin-protocol-teach-curl-a-new-scheme-from-an-agent: a separate reviewer run started
- 2026-12-11 17:43 lane-2: review of plugin-protocol-teach-curl-a-new-scheme-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 17:43 lane-2: gates passed; done
