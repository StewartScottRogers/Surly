# Write the recipe quic-migrate-keep-a-download-going-across-networks-from-an-agent
key: write-quic-migrate-keep-a-download-going-across-networks-from-an-agent
kind: recipe
recipe: quic-migrate-keep-a-download-going-across-networks-from-an-agent
depends: [write-quic-migrate-keep-a-download-going-across-networks]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `quic-migrate` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `quic-migrate-keep-a-download-going-across-networks`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `quic-migrate-keep-a-download-going-across-networks` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Keeping an HTTP/3 Download Going When the Network Changes from an Agent
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/quic-migrate-keep-a-download-going-across-networks-from-an-agent/`
Task, from the reader's side: Your agent runs long HTTP/3 downloads on a machine whose network changes, and you want curl-mcp to migrate the QUIC connection rather than fail.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold quic-migrate-keep-a-download-going-across-networks-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `quic-migrate` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py quic-migrate-keep-a-download-going-across-networks-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py quic-migrate-keep-a-download-going-across-networks-from-an-agent` and `build.py --only quic-migrate-keep-a-download-going-across-networks-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:12 lane-1: started as author
- 2026-12-11 06:40 lane-1 (author): scaffolded with `plan.py scaffold` (plan row set `drafted`); wrote `recipe.yml`, `download.cs` (template's `program.cs` removed) and `recipe.adoc`. `protocols: [quic-migrate]`; the `curl` tool runs `--quic-migrate` and `--no-quic-migrate` for real (curl-mcp's `transfer` has no field for them). surl-mcp `start_server` runs `s1` with `--http3` and `s2` without; `get_exchanges` tells QUIC from TCP. `verify.py quic-migrate-keep-a-download-going-across-networks-from-an-agent` against `.rel/p33` (surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17, ModelContextProtocol.Core 2.4.0, dotnet 11.0.101, Windows): **verified**, 8 pass, 2 skipped (`server-failure-on-linux-and-macos`, `server-failure-without-the-option-on-linux-and-macos`, exit 7, mirroring the console twin; they need a Linux and a macOS run). Found: the pins cannot show the move itself (a local path loss on 127.0.0.1 needs administrator rights; surl and surl-mcp cannot cause one), as in the console twin; the recipe says so and proves only what is around the move, with the move cited from Curl ADR-1150. Not bent: no case claims a migration happened. `lint.py <key>` 0 findings; `build.py --only <key>` clean. Free memory before verify 89.3 GB. Defaults taken: tier advanced and chapter 01-newer-http as planned; title as planned; See Also both ways not done (an author lane must not change another recipe, Policy/Lanes.md over the task), so the console twin's back-link is in the inbox for the planner. No Surl request row added (no missing server: path loss is a client-side network change). No Curl fault. Inbox line appended.
- 2026-12-11 06:15 lane-1: verify quic-migrate-keep-a-download-going-across-networks-from-an-agent: exit 0: quic-migrate-keep-a-download-going-across-networks-from-an-agent: verified
- 2026-12-11 06:15 lane-1: review of quic-migrate-keep-a-download-going-across-networks-from-an-agent: a separate reviewer run started
- 2026-12-11 06:16 lane-1: review of quic-migrate-keep-a-download-going-across-networks-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 06:16 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:17 lane-1: verify quic-migrate-keep-a-download-going-across-networks-from-an-agent: exit 0: quic-migrate-keep-a-download-going-across-networks-from-an-agent: verified
- 2026-12-11 06:17 lane-1: gates passed; done
