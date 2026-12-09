# Write the recipe file-read-a-local-file-with-curl-from-an-agent
key: write-file-read-a-local-file-with-curl-from-an-agent
kind: recipe
recipe: file-read-a-local-file-with-curl-from-an-agent
depends: [write-file-read-a-local-file-with-curl]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `file` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `file-read-a-local-file-with-curl`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `file-read-a-local-file-with-curl` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading a Local File with a file:// URL from an Agent
Place: `Book/parts/01-foundations/chapters/02-fetching-over-the-simpler-protocols/recipes/file-read-a-local-file-with-curl-from-an-agent/`
Task, from the reader's side: Your agent fetches inputs through curl-mcp; you want it to read a local file with a file:// URL and see how curl reports a missing one.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold file-read-a-local-file-with-curl-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `file` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py file-read-a-local-file-with-curl-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py file-read-a-local-file-with-curl-from-an-agent` and `build.py --only file-read-a-local-file-with-curl-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 12:10 lane-1: started as author
- 2026-12-09 lane-1: done. Scaffolded; program read-file.cs; 5 cases; verify.py (pins .rel/p31) result: verified. lint 0 findings; build --only clean; plan row drafted; inbox line added. Defaults taken: tier foundations, chapter 02-fetching-over-the-simpler-protocols, mcp-tools [curl]. Finding: curl-mcp 0.4.0-preview.15 refuses a relative file:// URL and any path outside CURL_MCP_ROOT with failure kind PathRefused and no exit code (curl never runs), so the console twin's exit 3 does not appear here; the recipe claims what the program does, and the question is in the inbox. Review lane still to run.
- 2026-12-09 12:24 lane-1: verify file-read-a-local-file-with-curl-from-an-agent: exit 0: file-read-a-local-file-with-curl-from-an-agent: verified
- 2026-12-09 12:24 lane-1: review of file-read-a-local-file-with-curl-from-an-agent: a separate reviewer run started
- 2026-12-09 12:25 lane-1: review of file-read-a-local-file-with-curl-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 12:25 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 12:26 lane-1: verify file-read-a-local-file-with-curl-from-an-agent: exit 0: file-read-a-local-file-with-curl-from-an-agent: verified
- 2026-12-09 12:26 lane-1: gates passed; done
