# Write the recipe wireguard-fetch-through-a-wireguard-tunnel-from-an-agent
key: write-wireguard-fetch-through-a-wireguard-tunnel-from-an-agent
kind: recipe
recipe: wireguard-fetch-through-a-wireguard-tunnel-from-an-agent
depends: [write-wireguard-fetch-through-a-wireguard-tunnel]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wireguard` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `wireguard-fetch-through-a-wireguard-tunnel`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `wireguard-fetch-through-a-wireguard-tunnel` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching through a WireGuard Tunnel without Admin Rights from an Agent
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/wireguard-fetch-through-a-wireguard-tunnel-from-an-agent/`
Task, from the reader's side: Your agent must fetch from a host on a private WireGuard network through curl-mcp, given only a wg-quick configuration file.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold wireguard-fetch-through-a-wireguard-tunnel-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `wireguard` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py wireguard-fetch-through-a-wireguard-tunnel-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py wireguard-fetch-through-a-wireguard-tunnel-from-an-agent` and `build.py --only wireguard-fetch-through-a-wireguard-tunnel-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:49 lane-1: started as author
- 2026-12-11 06:20 lane-1 (author): scaffolded and wrote the recipe in advanced/08-proxies-and-tunnels: `recipe.yml` (schema 2, surface mcp, protocols [wireguard], 5 cases), `through-the-tunnel.cs` (C# on ModelContextProtocol.Core 2.4.0), `recipe.adoc`. curl-mcp's `curl` tool takes `--wireguard` (its file is checked against CURL_MCP_ROOT, `McpExtensionOptionPathTable`); `transfer` has no field for it. surl-mcp has no WireGuard listener, so the host is a `start_server` server on 127.0.0.1:{{port}} behind the console twin's `wg-peer.py` (same fixture, Python standard library alone) on UDP {{port}}; the program rewrites wg0.conf's Endpoint, starts the peer and stops it by its own process handle. `verify.py wireguard-fetch-through-a-wireguard-tunnel-from-an-agent` against `.rel/p33` on Windows: **verified**, 5 of 5 (solution 200 with the server seeing `Host: 10.8.0.1`; 127.0.0.1 outside AllowedIPs CurlExit 7; localhost CurlExit 6; stranger peer with --connect-timeout 3 CurlExit 28; ../wg0.conf PathRefused). `lint.py` 0 findings; `build.py --only` clean; plan row status `drafted`. Surl request row 10 (WireGuard peer listener): this recipe added. No Curl fault found. Default taken: Policy/Lanes.md (an author lane changes no other recipe) over the task's "See Also both ways", so the console twin does not yet link here; a revision task for it is asked of the planner in the inbox. Inbox line added for the author's accept.
- 2026-12-11 05:53 lane-1: verify wireguard-fetch-through-a-wireguard-tunnel-from-an-agent: exit 0: wireguard-fetch-through-a-wireguard-tunnel-from-an-agent: verified
- 2026-12-11 05:53 lane-1: review of wireguard-fetch-through-a-wireguard-tunnel-from-an-agent: a separate reviewer run started
- 2026-12-11 05:54 lane-1: review of wireguard-fetch-through-a-wireguard-tunnel-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 05:54 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 05:54 lane-1: verify wireguard-fetch-through-a-wireguard-tunnel-from-an-agent: exit 0: wireguard-fetch-through-a-wireguard-tunnel-from-an-agent: verified
- 2026-12-11 05:54 lane-1: gates passed; done
