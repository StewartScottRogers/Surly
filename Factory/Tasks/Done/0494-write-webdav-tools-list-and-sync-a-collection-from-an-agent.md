# Write the recipe webdav-tools-list-and-sync-a-collection-from-an-agent
key: write-webdav-tools-list-and-sync-a-collection-from-an-agent
kind: recipe
recipe: webdav-tools-list-and-sync-a-collection-from-an-agent
depends: [write-webdav-tools-list-and-sync-a-collection]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `webdav-tools` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `webdav-tools-list-and-sync-a-collection`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `webdav-tools-list-and-sync-a-collection` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Listing and Syncing a WebDAV Folder from an Agent
Place: `Book/parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders/recipes/webdav-tools-list-and-sync-a-collection-from-an-agent/`
Task, from the reader's side: Your agent lists a WebDAV folder through curl-mcp and syncs it into a local folder to work on.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold webdav-tools-list-and-sync-a-collection-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `webdav-tools` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py webdav-tools-list-and-sync-a-collection-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py webdav-tools-list-and-sync-a-collection-from-an-agent` and `build.py --only webdav-tools-list-and-sync-a-collection-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:02 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (schema 2, surface mcp, `protocols: [webdav-tools]`, `--webdav-list` and `--webdav-sync` used for real through curl-mcp's `curl` tool), `webdav.cs` (C# on ModelContextProtocol.Core 2.4.0) and `recipe.adoc`. surl-mcp has no WebDAV server: `start_server` answers PROPFIND 501, shown in case `surl-has-no-webdav`; the collection is the console twin's stand-in `dav-server.py`, copied unchanged with its `share/` fixtures, as a `servers:` entry. Surl request row 14 already names "its C# and agent twins": no row added. `verify.py webdav-tools-list-and-sync-a-collection-from-an-agent` against `.rel/p33` (source `.rel/p33/env.sh`), Windows: **verified**, 13 of 13 cases. `lint.py <key>` exit 0, one finding, the allowed forward reference to the planned `-in-csharp` twin; `build.py --only <key>` clean. Plan row status `drafted` (set by scaffold). curl-mcp checks the `--webdav-sync` folder against `CURL_MCP_ROOT` (`PathRefused`), so no Curl fault found. Defaults taken: (1) the program prints `/` for the platform's separator in curl's sync lines so the outputs hold on every platform; (2) `--no-webdav-list` and the command-line refusals (exit 1, 2) are left to the console twin, which shows them, and the prose says so. Program checked against the human-readable-csharp skill. Probe stand-in started by hand stopped by its own PID. Inbox line written for the author's accept.
- 2026-12-11 08:08 lane-1: verify webdav-tools-list-and-sync-a-collection-from-an-agent: exit 0: webdav-tools-list-and-sync-a-collection-from-an-agent: verified
- 2026-12-11 08:08 lane-1: review of webdav-tools-list-and-sync-a-collection-from-an-agent: a separate reviewer run started
- 2026-12-11 08:09 lane-1: review of webdav-tools-list-and-sync-a-collection-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:09 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:10 lane-1: verify webdav-tools-list-and-sync-a-collection-from-an-agent: exit 0: webdav-tools-list-and-sync-a-collection-from-an-agent: verified
- 2026-12-11 08:10 lane-1: gates passed; done
