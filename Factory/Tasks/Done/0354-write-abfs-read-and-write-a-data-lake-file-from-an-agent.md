# Write the recipe abfs-read-and-write-a-data-lake-file-from-an-agent
key: write-abfs-read-and-write-a-data-lake-file-from-an-agent
kind: recipe
recipe: abfs-read-and-write-a-data-lake-file-from-an-agent
depends: [write-abfs-read-and-write-a-data-lake-file]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfs-read-and-write-a-data-lake-file`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `abfs-read-and-write-a-data-lake-file` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading and Writing an Azure Data Lake File over abfs:// from an Agent
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfs-read-and-write-a-data-lake-file-from-an-agent/`
Task, from the reader's side: Your agent uploads a file to an abfs:// filesystem that surl-mcp serves and lists the folder through curl-mcp.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold abfs-read-and-write-a-data-lake-file-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `abfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py abfs-read-and-write-a-data-lake-file-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py abfs-read-and-write-a-data-lake-file-from-an-agent` and `build.py --only abfs-read-and-write-a-data-lake-file-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-10 03:42 lane-1: started as author
- 2026-12-10 lane-1 (author): written. Scaffolded with `plan.py scaffold`; recipe.yml (13 cases), program.cs (C# on ModelContextProtocol.Core 2.4.0; surl-mcp `start_server`/`list_files`, curl-mcp `curl`), recipe.adoc. `protocols: [abfs]`; every server listens on `abfs://127.0.0.1:0` and every request uses `abfs://data@...`. Defaults taken: tier new-protocols and chapter 01-object-stores (as planned); `.rel/p32` (Surl v0.1.18, Curl v0.4.0-preview.16) used instead of the task's `.rel/p31`, the newest pin winning as for 0339 and 0353; Solution signs with Shared Key, not a Bearer token, since surl refuses a token in clear over plain abfs:// without `--allow-plaintext-auth` (claimed both ways); the `curl` tool, not `transfer`, since `-T`, `-u` and `-v` are needed. First verify run: 12 of 13 passed; `in-clear` expected a request line `GET /data/reports/`, but the pinned curl lists with the Data Lake List Paths call `GET /data?resource=filesystem&recursive=false&directory=reports` (correct per the Azure API), so the claim was corrected to what the program does; `uploads-off` tightened to `403 AuthorizationPermissionMismatch`. Programs do what the task needs; nothing bent. Results: `lint.py <key>` 0 findings; `verify.py <key>` **verified**, 13/13 on windows (verified.yml written by verify.py); `build.py --only <key>` clean. Plan row `drafted` (already set). Not done (lane may not edit other recipes): the console and C# twins do not link back in See Also; noted in the inbox line. Inbox line appended. Review lane still to run.
- 2026-12-10 03:46 lane-1: verify abfs-read-and-write-a-data-lake-file-from-an-agent: exit 0: abfs-read-and-write-a-data-lake-file-from-an-agent: verified
- 2026-12-10 03:46 lane-1: review of abfs-read-and-write-a-data-lake-file-from-an-agent: a separate reviewer run started
- 2026-12-10 03:47 lane-1: review of abfs-read-and-write-a-data-lake-file-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-10 03:47 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 03:48 lane-1: verify abfs-read-and-write-a-data-lake-file-from-an-agent: exit 0: abfs-read-and-write-a-data-lake-file-from-an-agent: verified
- 2026-12-10 03:48 lane-1: gates passed; done
