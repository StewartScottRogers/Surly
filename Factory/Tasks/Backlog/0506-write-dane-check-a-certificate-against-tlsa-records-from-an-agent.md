# Write the recipe dane-check-a-certificate-against-tlsa-records-from-an-agent
key: write-dane-check-a-certificate-against-tlsa-records-from-an-agent
kind: recipe
recipe: dane-check-a-certificate-against-tlsa-records-from-an-agent
depends: [write-dane-check-a-certificate-against-tlsa-records]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `dane` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `dane-check-a-certificate-against-tlsa-records`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `dane-check-a-certificate-against-tlsa-records` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Checking a Server Certificate against DANE TLSA Records from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/dane-check-a-certificate-against-tlsa-records-from-an-agent/`
Task, from the reader's side: Your agent fetches from a DANE-protected host through curl-mcp and reports when the certificate does not match its TLSA records.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold dane-check-a-certificate-against-tlsa-records-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `dane` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py dane-check-a-certificate-against-tlsa-records-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py dane-check-a-certificate-against-tlsa-records-from-an-agent` and `build.py --only dane-check-a-certificate-against-tlsa-records-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
