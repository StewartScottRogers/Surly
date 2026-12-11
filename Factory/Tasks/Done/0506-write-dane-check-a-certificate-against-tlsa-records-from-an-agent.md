# Write the recipe dane-check-a-certificate-against-tlsa-records-from-an-agent
key: write-dane-check-a-certificate-against-tlsa-records-from-an-agent
kind: recipe
recipe: dane-check-a-certificate-against-tlsa-records-from-an-agent
depends: [write-dane-check-a-certificate-against-tlsa-records]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `dane` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `dane-check-a-certificate-against-tlsa-records`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `dane-check-a-certificate-against-tlsa-records` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Checking a Server Certificate against DANE TLSA Records from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/dane-check-a-certificate-against-tlsa-records-from-an-agent/`
Task, from the reader's side: Your agent fetches from a DANE-protected host through curl-mcp and reports when the certificate does not match its TLSA records.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold dane-check-a-certificate-against-tlsa-records-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `dane` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py dane-check-a-certificate-against-tlsa-records-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py dane-check-a-certificate-against-tlsa-records-from-an-agent` and `build.py --only dane-check-a-certificate-against-tlsa-records-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:44 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (7 cases), program.cs (C# on ModelContextProtocol.Core 2.4.0: start_server HTTPS and dns://, add_dns_zone, curl-mcp `curl` tool with `--dane`, `--cacert`, `--resolve`, `-k`, `-sS`) and recipe.adoc. `verify.py dane-check-a-certificate-against-tlsa-records-from-an-agent` against `.rel/p33` (Surl 0.1.18, Curl 0.4.0-preview.17), Windows: **verified**, 7 of 7 cases pass. `lint.py` 0 findings; `build.py --only` clean. Plan row was already `drafted`. Found: the pinned programs do what the twin's refusing side needs, through MCP exactly as on the console (exit 60, same message; `add_dns_zone` refuses TLSA by name like surl's zone files). The accepting side (a signed matching record) cannot be run locally; not claimed, as in the console twin; its question is already in the inbox from 0418. Defaults taken: tier, chapter and title as planned; `--dane` not-an-address and the console zone-file refusal left to the console twin; console twin's See Also not edited (Lanes.md: an author lane must not change another recipe), so the See Also link is one way; a revision task asked of the planner in the inbox. Surl request row 19 already covers this twin. No Curl fault. Inbox line added. Review lane still to run.
- 2026-12-11 08:48 lane-2: verify dane-check-a-certificate-against-tlsa-records-from-an-agent: exit 0: dane-check-a-certificate-against-tlsa-records-from-an-agent: verified
- 2026-12-11 08:48 lane-2: review of dane-check-a-certificate-against-tlsa-records-from-an-agent: a separate reviewer run started
- 2026-12-11 08:49 lane-2: review of dane-check-a-certificate-against-tlsa-records-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:49 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:50 lane-2: verify dane-check-a-certificate-against-tlsa-records-from-an-agent: exit 0: dane-check-a-certificate-against-tlsa-records-from-an-agent: verified
- 2026-12-11 08:50 lane-2: gates passed; done
