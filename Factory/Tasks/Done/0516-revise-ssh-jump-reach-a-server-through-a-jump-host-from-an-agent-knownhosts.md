# Revise ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: curl's --knownhosts now covers the jump host
key: revise-ssh-jump-reach-a-server-through-a-jump-host-from-an-agent-knownhosts
kind: revision
recipe: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent
depends: [revise-ssh-jump-reach-a-server-through-a-jump-host-knownhosts]
status: done
## Why
The recipe was written against Curl v0.4.0-preview.17, where the jump host's key was checked only against `$HOME/.ssh/known_hosts`: `--knownhosts` and `--hostpubsha256` had no effect on it, so the recipe sets `HOME` to a folder of its own (`as-home.sh`, `trust.sh`). That was filed as item 3 of `Documentation/Bug-Reports/2026-12-10T2315-Curl-bug-report.md` and done as BL-6718, in v0.4.0-preview.18 and so in preview.19, the book's new pin. Probe what preview.19 does first: whether `--knownhosts <file>` and `--hostpubsha256` now apply to the jump host, and to the inside host, and how a mismatch is reported.

Change only what the fix changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The agent's call trusts the jump host the way the revised console twin does (through curl-mcp's `curl` tool or `transfer`, whichever the recipe uses), and the `HOME` workaround is gone if nothing needs it any more
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed at the Curl v0.4.0-preview.19 re-pin (`.rel/p34`), for the fixes BL-6717 and BL-6718.
- 2026-12-11 17:07 lane-2: started as author
- 2026-12-11 lane-2 (author): probed with .rel/p34 (preview.19): --knownhosts <file> now applies to the jump host; a file with the bastion's line passes the key check and reaches the exit-7 refusal, an empty file gives exit 60. Changed through-a-jump-host.cs to write known_hosts / empty_known_hosts and pass --knownhosts through the curl tool; dropped the HOME setting and the stranger/jumper folders; updated recipe.yml claims, curl-options and recipe.adoc. Kept task, title and the other cases. lint 0 findings; verify.py: verified (windows); build --only clean. Review (fresh lane) still to write review.md, so the second box is left unticked. No defaults taken, nothing for the inbox.
- 2026-12-11 17:09 lane-2: verify ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: exit 0: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: verified
- 2026-12-11 17:09 lane-2: review of ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: a separate reviewer run started
- 2026-12-11 17:10 lane-2: review of ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 17:10 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:11 lane-2: verify ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: exit 0: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: verified
- 2026-12-11 17:11 lane-2: gates passed; done
