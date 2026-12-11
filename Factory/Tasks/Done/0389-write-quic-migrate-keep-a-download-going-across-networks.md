# Write the recipe quic-migrate-keep-a-download-going-across-networks
key: write-quic-migrate-keep-a-download-going-across-networks
kind: recipe
recipe: quic-migrate-keep-a-download-going-across-networks
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `quic-migrate` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `quic-migrate-keep-a-download-going-across-networks`). The surface is the console (surl and curl).

Title: Keeping an HTTP/3 Download Going When the Network Changes
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/quic-migrate-keep-a-download-going-across-networks/`
Task, from the reader's side: Your client downloads over HTTP/3 on a laptop that moves between networks, and you want to see curl move a QUIC transfer to a new address with --quic-migrate instead of starting again, against a surl HTTP/3 server.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold quic-migrate-keep-a-download-going-across-networks` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `quic-migrate` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py quic-migrate-keep-a-download-going-across-networks` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py quic-migrate-keep-a-download-going-across-networks` and `build.py --only quic-migrate-keep-a-download-going-across-networks` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 21:52 lane-1: started as author
- 2026-12-10 22:40 lane-1 (author): scaffolded and wrote recipe.yml (schema 2, 8 cases) and recipe.adoc. Found: Curl ADR-1150 (in v0.4.0-preview.17) moves a QUIC transfer only after a local path loss socket error; no recipe can cause one on 127.0.0.1 (needs administrator rights; surl has no option; a silent server is a peer failure, which is not moved). Not bent to fit: the Discussion says the claims do not show the move, and the cases prove the option is listed (`--extended-help`), a held path carries the same body over HTTP/3 with `--quic-migrate` and `--no-quic-migrate`, TCP ignores it, a server failure is exit 56 with and without it (Windows; exit 7 on Linux/macOS as a platform case), and `--http3` falls back as before. verify.py against .rel/p33 (windows): verified, 7 pass, 1 skipped (server-failure-on-linux-and-macos). lint.py clean; build.py --only clean; plan row drafted. Defaults taken: tier advanced, chapter 01-newer-http, title as planned; schema 2 for setup; CURL_EXTENSIONS=0 refusal not claimed (schema has no env); bibliography key curl-adr-1150 added. decision-pending: how to prove the move itself (Docker network switch, a Curl test hook, or leave unproved; default leave unproved) is in Factory/Decisions-Inbox.md.
- 2026-12-10 21:55 lane-1: verify quic-migrate-keep-a-download-going-across-networks: exit 0: quic-migrate-keep-a-download-going-across-networks: verified
- 2026-12-10 21:55 lane-1: review of quic-migrate-keep-a-download-going-across-networks: a separate reviewer run started
- 2026-12-10 21:56 lane-1: review of quic-migrate-keep-a-download-going-across-networks: the reviewer run ended after 1 min, exit 0
- 2026-12-10 21:56 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 21:56 lane-1: verify quic-migrate-keep-a-download-going-across-networks: exit 0: quic-migrate-keep-a-download-going-across-networks: verified
- 2026-12-10 21:56 lane-1: gates passed; done
