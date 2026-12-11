# Write the recipe ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent
key: write-ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent
kind: recipe
recipe: ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent
depends: [write-ratelimit-pace-wait-for-a-rate-limit-to-reset]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ratelimit-pace` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ratelimit-pace-wait-for-a-rate-limit-to-reset`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ratelimit-pace-wait-for-a-rate-limit-to-reset` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Pacing Requests by the Server's RateLimit Fields from an Agent
Place: `Book/parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent/`
Task, from the reader's side: Your agent makes many calls to a rate-limited API through curl-mcp and must keep to its quota without being refused.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ratelimit-pace` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent` and `build.py --only ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:15 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (schema 2, surface mcp, 7 cases), `pace-the-quota.cs` (C# on ModelContextProtocol.Core 2.4.0) and `recipe.adoc`. surl-mcp 0.1.18 keeps no quota, sends no `RateLimit`/`RateLimit-Policy` field and `start_server` cannot add one, so the API is the console twin's `quota-server.py`, copied unchanged as a fixture with a `servers:` entry; surl-mcp's `start_server` serves a page in one case to show a server that keeps none. Added this recipe to item 3 of `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`. curl-mcp's `transfer` has no field for `--ratelimit-pace` (its schema listed), so pacing goes through the `curl` tool, or the agent reads `RateLimit` from `transfer` headers and waits itself. Found: the hold does not survive between `curl` tool calls (three one-URL paced calls, third refused 429); written as behaviour (each call is its own curl command line; the case proves the behaviour, no document was found that promises otherwise), not a Curl fault. Results against `.rel/p33` on Windows: `verify.py` verified, 7 of 7 cases pass; `lint.py <key>` exit 0, one allowed forward reference to the planned C# twin; `build.py --only <key>` clean. Plan row status was already `drafted`. Default taken: `/no-t`, `-Z`, `--parallel-max`, `--no-ratelimit-pace` and `--extended-help` left to the console twin. No Curl fault for the inbox. Inbox line added.
- 2026-12-11 08:19 lane-1: verify ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent: exit 0: ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent: verified
- 2026-12-11 08:19 lane-1: review of ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent: a separate reviewer run started
- 2026-12-11 08:21 lane-1: review of ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:21 lane-1: the reviewer changed pace-the-quota.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 08:21 lane-1: verify ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent: exit 0: ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent: verified
- 2026-12-11 08:21 lane-1: gates passed; done
