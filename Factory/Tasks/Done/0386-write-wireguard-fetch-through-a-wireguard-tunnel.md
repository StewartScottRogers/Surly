# Write the recipe wireguard-fetch-through-a-wireguard-tunnel
key: write-wireguard-fetch-through-a-wireguard-tunnel
kind: recipe
recipe: wireguard-fetch-through-a-wireguard-tunnel
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wireguard` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `wireguard-fetch-through-a-wireguard-tunnel`). The surface is the console (surl and curl).

Title: Fetching through a WireGuard Tunnel without Admin Rights
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/wireguard-fetch-through-a-wireguard-tunnel/`
Task, from the reader's side: The service you need is reachable only over your team's WireGuard network, and you want curl to fetch through it from a wg-quick file with --wireguard, without installing WireGuard or being an administrator.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold wireguard-fetch-through-a-wireguard-tunnel` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `wireguard` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py wireguard-fetch-through-a-wireguard-tunnel` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py wireguard-fetch-through-a-wireguard-tunnel` and `build.py --only wireguard-fetch-through-a-wireguard-tunnel` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 21:22 lane-2: started as author
- 2026-12-10 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (11 cases) and `recipe.adoc`; added `wg-quick-man`, `curl-adr-1117`, `curl-adr-1159`, `curl-adr-1161` to the bibliography (key and address only). Surl 0.1.18 has no WireGuard listener, so the team's side is the fixture `wg-peer.py` (Python standard library only, so no package to install on CI), a WireGuard responder with a small TCP that relays each tunnelled connection to surl; `through-the-tunnel.sh` rewrites `wg0.conf`'s Endpoint to the run's UDP port (fixtures take no placeholders). `curl --wireguard` is used for real in every tunnel case. `verify.py wireguard-fetch-through-a-wireguard-tunnel` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 11/11 pass. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Defaults taken: tier advanced and chapter 08-proxies-and-tunnels (as planned); `no-peer-at-the-endpoint` limited to Windows (an ICMP-refused UDP port is reported at once there; elsewhere not run); names through the file's `DNS` line cited to curl ADR-1161, not claimed, since the peer plays no DNS server. Found, not claimed: `--resolve files.team.example:80:10.8.0.1` with `--wireguard` still exits 6; question in `Factory/Decisions-Inbox.md`. Inbox line written for the author's accept.
- 2026-12-10 21:29 lane-2: verify wireguard-fetch-through-a-wireguard-tunnel: exit 0: wireguard-fetch-through-a-wireguard-tunnel: verified
- 2026-12-10 21:29 lane-2: review of wireguard-fetch-through-a-wireguard-tunnel: a separate reviewer run started
- 2026-12-10 21:31 lane-2: review of wireguard-fetch-through-a-wireguard-tunnel: the reviewer run ended after 2 min, exit 0
- 2026-12-10 21:31 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 21:32 lane-2: verify wireguard-fetch-through-a-wireguard-tunnel: exit 0: wireguard-fetch-through-a-wireguard-tunnel: verified
- 2026-12-10 21:32 lane-2: gates passed; done
