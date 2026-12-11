# Write the recipe vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent
key: write-vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent
kind: recipe
recipe: vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent
depends: [write-vm-socket-fetch-between-a-virtual-machine-and-its-host]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `vm-socket` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `vm-socket-fetch-between-a-virtual-machine-and-its-host`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `vm-socket-fetch-between-a-virtual-machine-and-its-host` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching between a Virtual Machine and Its Host from an Agent
Place: `Book/parts/01-foundations/chapters/09-choosing-where-surl-listens/recipes/vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent/`
Task, from the reader's side: Your agent checks a service in a guest virtual machine that has no network, through curl-mcp over a vsock or Hyper-V socket.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `vm-socket` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent` and `build.py --only vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:37 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with plan.py; wrote recipe.yml (schema 2, surface mcp, 4 cases), through-a-vm-socket.cs (MCP SDK 2.4.0: start_server, curl tool with --vm-socket, get_exchanges, stop_server), the console twin's hv-relay.ps1 as a fixture, and recipe.adoc. Found: curl-mcp's curl tool accepts --vm-socket (not root-checked); surl-mcp has no vsock/Hyper-V listener, so a start_server server sits behind hv-relay.ps1, started and stopped by PID from the program; Surl request row 9 extended with this recipe. verify.py (source .rel/p33/env.sh, Windows): verified, 4 of 4 pass (solution, host-and-port-are-only-names, nothing-listening, not-an-address); the first run failed not-an-address only because curl adds its "try 'curl --help'" line, so the expectation was widened to it. lint.py: 0 findings; build.py --only: clean; plan row status drafted (set by scaffold). Defaults taken: (1) tier foundations, chapter 09 as the twin; (2) relay-backed Hyper-V loopback as the twin, vsock on Linux unproved and said so; (3) the twin's See Also is not changed (author lane must not touch another recipe, Policy over task) - inboxed for a planner revision task. Inbox line added.
- 2026-12-11 05:41 lane-1: verify vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent: exit 0: vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent: verified
- 2026-12-11 05:41 lane-1: review of vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent: a separate reviewer run started
- 2026-12-11 05:42 lane-1: review of vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 05:42 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 05:42 lane-1: verify vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent: exit 0: vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent: verified
- 2026-12-11 05:42 lane-1: gates passed; done
