# Write the recipe ssh-jump-reach-a-server-through-a-jump-host
key: write-ssh-jump-reach-a-server-through-a-jump-host
kind: recipe
recipe: ssh-jump-reach-a-server-through-a-jump-host
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ssh-jump` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ssh-jump-reach-a-server-through-a-jump-host`). The surface is the console (surl and curl).

Title: Reaching a Server through an SSH Jump Host
Place: `Book/parts/03-secure-servers/chapters/03-serving-over-ssh/recipes/ssh-jump-reach-a-server-through-a-jump-host/`
Task, from the reader's side: The server you need sits behind a bastion host that only lets SSH in, and you want curl to fetch from it through the bastion with --ssh-jump, with a surl SSH server standing in for the bastion.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ssh-jump-reach-a-server-through-a-jump-host` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ssh-jump` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ssh-jump-reach-a-server-through-a-jump-host` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ssh-jump-reach-a-server-through-a-jump-host` and `build.py --only ssh-jump-reach-a-server-through-a-jump-host` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 21:11 lane-1: started as author
- 2026-12-10 lane-1 (author): scaffolded and wrote the recipe; `verify.py ssh-jump-reach-a-server-through-a-jump-host` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 9 cases. `lint.py` 0 findings; `build.py --only` rendered; `plan.py check` agrees; plan row `drafted`.
  Found: surl's SSH server refuses every `direct-tcpip` channel (RFC 4254 reason code 1, administratively prohibited; Surl ADR-0051, `SshConnectionProtocol.cs` at v0.1.18), so no fetch through a surl bastion is possible; curl passes the key check and login, then exits 7. curl checks the jump host's key only against `$HOME/.ssh/known_hosts` (`SshJumpServices.KnownHostsPath`), so `--knownhosts`, `--hostpubsha256` and `-k` all still give exit 60. Not bent to fit: the recipe teaches the three failures by exit code (60 key, 67 login, 7 forward; 2 for a value with no user) and says plainly it shows no successful fetch.
  Defaults taken: retitled "Finding Why a Secure Shell Jump Fails" (key kept; the planned title would claim a fetch no case proves) and the plan row's title changed to match, decision-pending; tier secure-servers and chapter 03-serving-over-ssh (as planned); `protocols: [ssh-jump, sftp, http]`; fixtures `trust.sh` (writes the known-hosts line) and `as-home.sh` (runs curl with `HOME` set to a folder of the recipe's own), so the reader's own known-hosts file is never read or written; the bastion serves no folder (two surl processes cannot share one, exit 124); bibliography keys `curl-adr-1167` and `surl-adr-0051` added. Questions inboxed: a Surl opt-in for `direct-tcpip` forwarding, and whether curl's `--ssh-jump` should honour `--knownhosts`/`--hostpubsha256`. Review lane still to run.
- 2026-12-10 21:19 lane-1: verify ssh-jump-reach-a-server-through-a-jump-host: exit 0: ssh-jump-reach-a-server-through-a-jump-host: verified
- 2026-12-10 21:19 lane-1: review of ssh-jump-reach-a-server-through-a-jump-host: a separate reviewer run started
- 2026-12-10 21:22 lane-1: review of ssh-jump-reach-a-server-through-a-jump-host: the reviewer run ended after 3 min, exit 0
- 2026-12-10 21:22 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 21:22 lane-1: verify ssh-jump-reach-a-server-through-a-jump-host: exit 0: ssh-jump-reach-a-server-through-a-jump-host: verified
- 2026-12-10 21:22 lane-1: gates passed; done
