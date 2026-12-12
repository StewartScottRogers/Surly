# Revise plugin-protocol-teach-curl-a-new-scheme: curl's helper refusals changed
key: revise-plugin-protocol-teach-curl-a-new-scheme-preview-19
kind: revision
recipe: plugin-protocol-teach-curl-a-new-scheme
depends: []
status: done
## Why
The recipe breaks on Curl v0.4.0-preview.19, the book's new pin. On Windows and Linux in CI run 48881570861 (branch `verify-run/curl-preview-19`): `no-credentials-for-a-helper` now says `vault:// cannot take -u credentials: the curl-proto helper protocol has no channel for them` (the expected text was `a curl-proto helper cannot be handed them`), and `headers-are-dropped-quietly` now exits 4 with no output where it expected exit 0 and `quarterly figures`: preview.19 refuses `-H` with a helper scheme instead of dropping it. Probe both and say what the helper protocol carries.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The refusal text and the `-H` behaviour are what preview.19 does, and the case named for dropping headers quietly is renamed or replaced
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts (the review is the runner's reviewer lane, started after this run)
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:31 lane-1: started as author
- 2026-12-11 lane-1 author: probed preview.19 (p34). `-u` now says `vault:// cannot take -u credentials: the curl-proto helper protocol has no channel for them` (exit 4); case text and claim updated. `-H`: curl refuses every header except `Accept` and `Accept-Language` with exit 4 (`vault:// cannot take -H "X-Vault-Tag: ...": a curl-proto helper cannot be handed an authorization`); `-A` and `-e` pass, `-b` is refused ("cannot be handed cookies"). Replaced `headers-are-dropped-quietly` with `no-headers-for-a-helper` (exit 4) and `accept-header-is-let-through` (exit 0); Discussion rewritten to match. verify: verified; lint 0 findings; build --only clean. No defaults taken beyond: the book follows the program (preview.19 is the pin). Observation, not filed: the `-H` refusal says "an authorization" even for Content-Type and Cookie, which is misleading wording; the case pins only the X-Vault-Tag text. review.md not rewritten here: the runner's review lane does that.
- 2026-12-11 17:36 lane-1: verify plugin-protocol-teach-curl-a-new-scheme: exit 0: plugin-protocol-teach-curl-a-new-scheme: verified
- 2026-12-11 17:36 lane-1: review of plugin-protocol-teach-curl-a-new-scheme: a separate reviewer run started
- 2026-12-11 17:37 lane-1: review of plugin-protocol-teach-curl-a-new-scheme: the reviewer run ended after 1 min, exit 0
- 2026-12-11 17:37 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:38 lane-1: verify plugin-protocol-teach-curl-a-new-scheme: exit 0: plugin-protocol-teach-curl-a-new-scheme: verified
- 2026-12-11 17:38 lane-1: gates passed; done
