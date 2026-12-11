# Write the recipe oblivious-doh-hide-lookups-from-the-resolver-from-an-agent
key: write-oblivious-doh-hide-lookups-from-the-resolver-from-an-agent
kind: recipe
recipe: oblivious-doh-hide-lookups-from-the-resolver-from-an-agent
depends: [write-oblivious-doh-hide-lookups-from-the-resolver]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `oblivious-doh` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `oblivious-doh-hide-lookups-from-the-resolver`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `oblivious-doh-hide-lookups-from-the-resolver` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Looking Up Names over Oblivious DoH from an Agent
Place: `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/oblivious-doh-hide-lookups-from-the-resolver-from-an-agent/`
Task, from the reader's side: Your agent fetches through curl-mcp with names resolved over Oblivious DoH, and reports which hop failed when one does.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold oblivious-doh-hide-lookups-from-the-resolver-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `oblivious-doh` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py oblivious-doh-hide-lookups-from-the-resolver-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py oblivious-doh-hide-lookups-from-the-resolver-from-an-agent` and `build.py --only oblivious-doh-hide-lookups-from-the-resolver-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:30 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (10 cases), `recipe.adoc` and `look-up-over-oblivious-doh.cs` (C# on ModelContextProtocol.Core 2.4.0; surl-mcp `start_server` + `add_dns_zone`, curl-mcp `curl` with `--odoh-proxy`/`--odoh-target`, `--cacert`). surl-mcp 0.1.18 has no ODoH proxy or target: the console twin's `odoh.py` is copied unchanged as a fixture and started by the program as proxy, HTTP target and HTTPS target (stopped by their own process handles only). The program reports the failed hop from curl's bracketed message (`proxy, unreachable`, `target, unreachable`, `target, certificate not trusted`, else `none named`). `verify.py oblivious-doh-hide-lookups-from-the-resolver-from-an-agent` against `.rel/p33`: **verified**, 10 of 10 pass on Windows. `lint.py <key>`: one finding, the allowed forward reference to the planned C# twin. `build.py --only <key>`: clean. Plan row status `drafted`. Defaults taken: the proxy-URL template, `-k`, `--doh-url` conflict, not-a-URL proxy, address-not-looked-up and surl-as-target are left to the console twin, whose cases prove them; title, tier and chapter as planned. Surl request row 15 already names this agent twin (no new row). No Curl fault found. Inbox line written for the author's accept.
- 2026-12-11 08:35 lane-2: verify oblivious-doh-hide-lookups-from-the-resolver-from-an-agent: exit 0: oblivious-doh-hide-lookups-from-the-resolver-from-an-agent: verified
- 2026-12-11 08:35 lane-2: review of oblivious-doh-hide-lookups-from-the-resolver-from-an-agent: a separate reviewer run started
- 2026-12-11 08:36 lane-2: review of oblivious-doh-hide-lookups-from-the-resolver-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:36 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:37 lane-2: verify oblivious-doh-hide-lookups-from-the-resolver-from-an-agent: exit 0: oblivious-doh-hide-lookups-from-the-resolver-from-an-agent: verified
- 2026-12-11 08:37 lane-2: gates passed; done
