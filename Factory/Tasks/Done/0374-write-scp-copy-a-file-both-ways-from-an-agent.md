# Write the recipe scp-copy-a-file-both-ways-from-an-agent
key: write-scp-copy-a-file-both-ways-from-an-agent
kind: recipe
recipe: scp-copy-a-file-both-ways-from-an-agent
depends: [write-scp-copy-a-file-both-ways]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `scp` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `scp-copy-a-file-both-ways`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `scp-copy-a-file-both-ways` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Copying a File Both Ways with SCP from an Agent
Place: `Book/parts/03-secure-servers/chapters/03-serving-over-ssh/recipes/scp-copy-a-file-both-ways-from-an-agent/`
Task, from the reader's side: Your agent copies a file to an scp:// server that surl-mcp started and back again through curl-mcp, checking the host key first.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold scp-copy-a-file-both-ways-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `scp` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py scp-copy-a-file-both-ways-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py scp-copy-a-file-both-ways-from-an-agent` and `build.py --only scp-copy-a-file-both-ways-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:22 lane-1: started as author
- 2026-12-09 lane-1: author done. Scaffolded, wrote recipe.yml (5 cases), program.cs, recipe.adoc. verify.py scp-copy-a-file-both-ways-from-an-agent (pins p31): verified. lint 0 findings; build --only clean; plan row drafted. Defaults taken: tier/chapter as planned; pin from host_key.pub instead of -k; downloads to stdout. Nothing the programs failed to do, so no program question. Inbox line written.
- 2026-12-09 10:25 lane-1: verify scp-copy-a-file-both-ways-from-an-agent: exit 0: scp-copy-a-file-both-ways-from-an-agent: verified
- 2026-12-09 10:25 lane-1: review of scp-copy-a-file-both-ways-from-an-agent: a separate reviewer run started
- 2026-12-09 10:26 lane-1: review of scp-copy-a-file-both-ways-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:26 lane-1: gates passed; done
