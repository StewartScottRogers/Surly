# Write the recipe abfss-use-a-data-lake-over-tls-from-an-agent
key: write-abfss-use-a-data-lake-over-tls-from-an-agent
kind: recipe
recipe: abfss-use-a-data-lake-over-tls-from-an-agent
depends: [write-abfss-use-a-data-lake-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfss-use-a-data-lake-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `abfss-use-a-data-lake-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Using an Azure Data Lake over abfss:// from an Agent
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfss-use-a-data-lake-over-tls-from-an-agent/`
Task, from the reader's side: Your agent writes to an abfss:// filesystem that surl-mcp serves over TLS, through curl-mcp, trusting only your certificate.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold abfss-use-a-data-lake-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `abfss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py abfss-use-a-data-lake-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py abfss-use-a-data-lake-over-tls-from-an-agent` and `build.py --only abfss-use-a-data-lake-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:55 lane-1: started as author
- 2026-12-09 lane-1 author: wrote recipe.yml (13 cases), program.cs, recipe.adoc. verify.py against .rel/p31 (Surl 0.1.18, Curl 0.4.0-preview.15): verified. lint.py and build.py --only clean; plan row drafted. No program faults found. Defaults taken: tier new-protocols and chapter 01-object-stores (as planned); three in-memory servers. First verify run broke on my own regex for the uploads-off case (the 403 line continues); fixed the case, not a program. Inbox line appended. Review lane still to run.
- 2026-12-09 10:01 lane-1: verify abfss-use-a-data-lake-over-tls-from-an-agent: exit 0: abfss-use-a-data-lake-over-tls-from-an-agent: verified
- 2026-12-09 10:01 lane-1: review of abfss-use-a-data-lake-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-09 10:01 lane-1: review of abfss-use-a-data-lake-over-tls-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:01 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:03 lane-1: verify abfss-use-a-data-lake-over-tls-from-an-agent: exit 0: abfss-use-a-data-lake-over-tls-from-an-agent: verified
- 2026-12-09 10:03 lane-1: gates passed; done
