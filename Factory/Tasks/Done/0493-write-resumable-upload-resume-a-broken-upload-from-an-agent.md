# Write the recipe resumable-upload-resume-a-broken-upload-from-an-agent
key: write-resumable-upload-resume-a-broken-upload-from-an-agent
kind: recipe
recipe: resumable-upload-resume-a-broken-upload-from-an-agent
depends: [write-resumable-upload-resume-a-broken-upload]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `resumable-upload` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `resumable-upload-resume-a-broken-upload`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `resumable-upload-resume-a-broken-upload` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Resuming an Upload after the Connection Breaks from an Agent
Place: `Book/parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders/recipes/resumable-upload-resume-a-broken-upload-from-an-agent/`
Task, from the reader's side: Your agent uploads a large file through curl-mcp and must finish it after the connection breaks, without sending it all again.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold resumable-upload-resume-a-broken-upload-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `resumable-upload` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py resumable-upload-resume-a-broken-upload-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py resumable-upload-resume-a-broken-upload-from-an-agent` and `build.py --only resumable-upload-resume-a-broken-upload-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 07:56 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and wrote `recipe.yml`, `resume.cs` and `recipe.adoc`. surl-mcp has no resumable upload server: the uploads go to the console twin's stand-in `upload-server.py` (fixture copied unchanged, `servers:` entry); Surl request row 13 already covers this twin, so no row added. curl-mcp's `transfer` has no resumable field, so the upload runs through the `curl` tool with `--resumable-upload -T`; a case shows `transfer` breaks with `CurlExit 56`. `verify.py resumable-upload-resume-a-broken-upload-from-an-agent` against `.rel/p33`: **verified**, 9 of 9 cases, Windows (dotnet 11.0.101, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0). `lint.py` exit 0, one finding: the forward reference to the planned C# twin (allowed). `build.py --only` clean. Plan row was already `drafted`. Default taken: the `-v` trace prints `* Recv failure` without the operating system's words, and the two exit-56 cases match curl's message by pattern, so the outputs do not depend on the platform. Default taken: `--no-resumable-upload` is left to the console twin; this recipe uses `--resumable-upload` for real in every upload case. No Curl fault found; nothing bent. Inbox line written.
- 2026-12-11 08:01 lane-2: verify resumable-upload-resume-a-broken-upload-from-an-agent: exit 0: resumable-upload-resume-a-broken-upload-from-an-agent: verified
- 2026-12-11 08:01 lane-2: review of resumable-upload-resume-a-broken-upload-from-an-agent: a separate reviewer run started
- 2026-12-11 08:02 lane-2: review of resumable-upload-resume-a-broken-upload-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:02 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:02 lane-2: verify resumable-upload-resume-a-broken-upload-from-an-agent: exit 0: resumable-upload-resume-a-broken-upload-from-an-agent: verified
- 2026-12-11 08:02 lane-2: gates passed; done
