# Revise ssh-jump-reach-a-server-through-a-jump-host: curl's --knownhosts now covers the jump host
key: revise-ssh-jump-reach-a-server-through-a-jump-host-knownhosts
kind: revision
recipe: ssh-jump-reach-a-server-through-a-jump-host
depends: []
status: done
## Why
The recipe was written against Curl v0.4.0-preview.17, where the jump host's key was checked only against `$HOME/.ssh/known_hosts`: `--knownhosts` and `--hostpubsha256` had no effect on it, so the recipe sets `HOME` to a folder of its own (`as-home.sh`, `trust.sh`). That was filed as item 3 of `Documentation/Bug-Reports/2026-12-10T2315-Curl-bug-report.md` and done as BL-6718, in v0.4.0-preview.18 and so in preview.19, the book's new pin. Probe what preview.19 does first: whether `--knownhosts <file>` and `--hostpubsha256` now apply to the jump host, and to the inside host, and how a mismatch is reported.

Change only what the fix changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The recipe trusts the jump host with `--knownhosts` (or `--hostpubsha256`) where preview.19 honours it, and the `HOME` workaround and its prose are gone if nothing needs them any more
- [x] A case shows a key that does not match is refused, with the exit code preview.19 gives
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed at the Curl v0.4.0-preview.19 re-pin (`.rel/p34`), for the fixes BL-6717 and BL-6718.
- 2026-12-11 17:03 lane-1: started as author
- 2026-12-11 lane-1 (author): probed preview.19 (`.rel/p34`): `--knownhosts <file>` and `--hostpubsha256` both apply to the jump host. A matching key goes on to exit 7 (forward refused, reason code 1); a mismatched or missing line is exit 60 "SSL peer certificate or SSH remote key was not OK"; a wrong sha256 is exit 60 "Denied establishing ssh session: mismatch SHA256 fingerprint". `-k` now skips the jump-host check (it did not in preview.17): exit 7 with a mismatched file. The `HOME` workaround is gone: `as-home.sh` deleted, `trust.sh` now takes file, port and key, a second key and an empty file are set up, `--knownhosts` is used in every case. Cases: `unknown-key` -> `empty-known-hosts`, new `key-mismatch`, `knownhosts-does-not-reach-jump` removed, `insecure-does-not-help` -> `insecure-skips-the-check` (exit 7). Prose rewritten to match. `--hostpubsha256` not added to the recipe: a case would need the hash computed in the run line, which the schema does not do (default: left out; no inbox question). lint 0 findings; `verify.py` verified (all cases); `build.py --only` clean. Review lane: runner's. No defaults of the policy table taken.
- 2026-12-11 17:05 lane-1: verify ssh-jump-reach-a-server-through-a-jump-host: exit 0: ssh-jump-reach-a-server-through-a-jump-host: verified
- 2026-12-11 17:05 lane-1: review of ssh-jump-reach-a-server-through-a-jump-host: a separate reviewer run started
- 2026-12-11 17:07 lane-1: review of ssh-jump-reach-a-server-through-a-jump-host: the reviewer run ended after 2 min, exit 0
- 2026-12-11 17:07 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 17:07 lane-1: verify ssh-jump-reach-a-server-through-a-jump-host: exit 0: ssh-jump-reach-a-server-through-a-jump-host: verified
- 2026-12-11 17:07 lane-1: gates passed; done
