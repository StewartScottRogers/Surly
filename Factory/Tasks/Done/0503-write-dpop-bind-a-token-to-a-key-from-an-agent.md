# Write the recipe dpop-bind-a-token-to-a-key-from-an-agent
key: write-dpop-bind-a-token-to-a-key-from-an-agent
kind: recipe
recipe: dpop-bind-a-token-to-a-key-from-an-agent
depends: [write-dpop-bind-a-token-to-a-key]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `dpop` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `dpop-bind-a-token-to-a-key`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `dpop-bind-a-token-to-a-key` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Binding an Access Token to a Key with DPoP from an Agent
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/dpop-bind-a-token-to-a-key-from-an-agent/`
Task, from the reader's side: Your agent calls a DPoP-protected API through curl-mcp with a key it is given, answering nonce challenges.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold dpop-bind-a-token-to-a-key-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `dpop` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py dpop-bind-a-token-to-a-key-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py dpop-bind-a-token-to-a-key-from-an-agent` and `build.py --only dpop-bind-a-token-to-a-key-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:32 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (12 cases), `recipe.adoc` and `call-the-api.cs` (MCP SDK 2.4.0, surl-mcp `start_server`/`get_events`, curl-mcp `curl`/`transfer`). `protocols: [dpop]`; every case but the refusals uses `--dpop` for real. surl-mcp has no DPoP resource server (Surl request row 17 already covers the agent twin; no row added), so the front is the console twin's `dpop-gate.py`, changed only to read surl's address from `upstream.txt`, written by the agent. `verify.py dpop-bind-a-token-to-a-key-from-an-agent` with `.rel/p33/env.sh`: verified, 12 of 12 cases, Windows. `lint.py`: clean but for the allowed forward reference to `dpop-bind-a-token-to-a-key-in-csharp`. `build.py --only`: clean. Plan row status: drafted. Inbox line added. Defaults taken: the stand-in front (task's own default for a server Surl lacks); `upstream.txt` rather than a second port in the gate's command, because verify waits on every port a server command names and surl starts later, from the program; the public-key refusal, `-i` and the between-runs nonce left to the console twin, whose cases prove them; tier, chapter and title as planned. No Curl fault found; nothing for the inbox but the accept line.
- 2026-12-11 08:38 lane-2: verify dpop-bind-a-token-to-a-key-from-an-agent: exit 0: dpop-bind-a-token-to-a-key-from-an-agent: verified
- 2026-12-11 08:38 lane-2: review of dpop-bind-a-token-to-a-key-from-an-agent: a separate reviewer run started
- 2026-12-11 08:40 lane-2: review of dpop-bind-a-token-to-a-key-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:40 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 08:40 lane-2: verify dpop-bind-a-token-to-a-key-from-an-agent: exit 0: dpop-bind-a-token-to-a-key-from-an-agent: verified
- 2026-12-11 08:40 lane-2: gates passed; done
