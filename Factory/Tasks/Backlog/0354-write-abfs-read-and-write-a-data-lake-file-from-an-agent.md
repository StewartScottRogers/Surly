# Write the recipe abfs-read-and-write-a-data-lake-file-from-an-agent
key: write-abfs-read-and-write-a-data-lake-file-from-an-agent
kind: recipe
recipe: abfs-read-and-write-a-data-lake-file-from-an-agent
depends: [write-abfs-read-and-write-a-data-lake-file]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfs-read-and-write-a-data-lake-file`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `abfs-read-and-write-a-data-lake-file` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading and Writing an Azure Data Lake File over abfs:// from an Agent
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfs-read-and-write-a-data-lake-file-from-an-agent/`
Task, from the reader's side: Your agent uploads a file to an abfs:// filesystem that surl-mcp serves and lists the folder through curl-mcp.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold abfs-read-and-write-a-data-lake-file-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `abfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py abfs-read-and-write-a-data-lake-file-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py abfs-read-and-write-a-data-lake-file-from-an-agent` and `build.py --only abfs-read-and-write-a-data-lake-file-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
