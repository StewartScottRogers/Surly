# Write the recipe content-digest-check-a-body-with-digest-fields-from-an-agent
key: write-content-digest-check-a-body-with-digest-fields-from-an-agent
kind: recipe
recipe: content-digest-check-a-body-with-digest-fields-from-an-agent
depends: [write-content-digest-check-a-body-with-digest-fields]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `content-digest` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `content-digest-check-a-body-with-digest-fields`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `content-digest-check-a-body-with-digest-fields` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Checking a Body with Content-Digest Fields from an Agent
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/content-digest-check-a-body-with-digest-fields-from-an-agent/`
Task, from the reader's side: Your agent posts data through curl-mcp with digest fields and reports when a response body does not match its digest.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold content-digest-check-a-body-with-digest-fields-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `content-digest` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py content-digest-check-a-body-with-digest-fields-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py content-digest-check-a-body-with-digest-fields-from-an-agent` and `build.py --only content-digest-check-a-body-with-digest-fields-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:26 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with plan.py; wrote recipe.yml (schema 2, surface mcp, 10 cases), digest-agent.cs and recipe.adoc. Surl has no server that sends or checks digest fields and surl-mcp's start_server cannot add a response header, so the API is the console twin's digest-server.py (Python standard library), and one case shows a surl-mcp server sending none; added this recipe to item 3 of the Surl request (2026-12-10T2320). Probed curl-mcp's tools: transfer has no digest field, so every check runs through the curl tool with --content-digest (a case shows transfer passing a mismatched body). verify.py (source .rel/p33/env.sh, Windows): verified, 10 of 10 cases. lint.py: exit 0, one allowed forward reference to the planned C# twin. build.py --only: clean. Plan row status: drafted. No Curl fault found: exit 56 on a mismatch and md5 ignored match curl ADR-1094 and RFC 9530. Defaults taken: tier, chapter, title as planned; stand-in server as the task allows. Inbox line added for the author's accept. Review lane still to run.
- 2026-12-11 08:30 lane-1: verify content-digest-check-a-body-with-digest-fields-from-an-agent: exit 0: content-digest-check-a-body-with-digest-fields-from-an-agent: verified
- 2026-12-11 08:30 lane-1: review of content-digest-check-a-body-with-digest-fields-from-an-agent: a separate reviewer run started
- 2026-12-11 08:32 lane-1: review of content-digest-check-a-body-with-digest-fields-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:32 lane-1: the reviewer changed digest-agent.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 08:32 lane-1: verify content-digest-check-a-body-with-digest-fields-from-an-agent: exit 0: content-digest-check-a-body-with-digest-fields-from-an-agent: verified
- 2026-12-11 08:32 lane-1: gates passed; done
