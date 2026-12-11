# Write the recipe checksum-verify-a-download-against-its-digest-from-an-agent
key: write-checksum-verify-a-download-against-its-digest-from-an-agent
kind: recipe
recipe: checksum-verify-a-download-against-its-digest-from-an-agent
depends: [write-checksum-verify-a-download-against-its-digest]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `checksum` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `checksum-verify-a-download-against-its-digest`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `checksum-verify-a-download-against-its-digest` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Verifying a Download against Its SHA-256 from an Agent
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/checksum-verify-a-download-against-its-digest-from-an-agent/`
Task, from the reader's side: Your agent downloads files with known digests through curl-mcp and must refuse any that do not match.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold checksum-verify-a-download-against-its-digest-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `checksum` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py checksum-verify-a-download-against-its-digest-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py checksum-verify-a-download-against-its-digest-from-an-agent` and `build.py --only checksum-verify-a-download-against-its-digest-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:21 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded; wrote `recipe.yml` (5 cases), `fetch-checked.cs`, `mcp.json` (copied from `http-verify-a-download-checksum-from-an-agent`), `recipe.adoc`; removed the template's `program.cs`. `--checksum`, `--remove-on-error`, `-f`, `-s`, `-S`, `-o` run for real through curl-mcp's `curl` tool. `verify.py checksum-verify-a-download-against-its-digest-from-an-agent` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, win-x64): **verified**, 5 of 5. `lint.py <key>`: exit 0, one allowed forward reference (`-in-csharp`, planned). `build.py --only <key>`: clean. Plan row status `drafted`. The programs do everything the task needs: surl-mcp serves and changes the file (`start_server`, `put_file`), so no Surl request row; no Curl fault. Default taken: the agent downloads to `<name>.part` and moves it into place after exit 0, because `--remove-on-error` deletes whatever `-o` named; upper-case and other-algorithm digests left to the console twin, whose cases prove them. Inbox line added for the author's accept.
- 2026-12-11 08:24 lane-2: verify checksum-verify-a-download-against-its-digest-from-an-agent: exit 0: checksum-verify-a-download-against-its-digest-from-an-agent: verified
- 2026-12-11 08:24 lane-2: review of checksum-verify-a-download-against-its-digest-from-an-agent: a separate reviewer run started
- 2026-12-11 08:25 lane-2: review of checksum-verify-a-download-against-its-digest-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:25 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:26 lane-2: verify checksum-verify-a-download-against-its-digest-from-an-agent: exit 0: checksum-verify-a-download-against-its-digest-from-an-agent: verified
- 2026-12-11 08:26 lane-2: gates passed; done
