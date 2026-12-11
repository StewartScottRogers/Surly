# Write the recipe masque-run-http3-through-a-masque-proxy-from-an-agent
key: write-masque-run-http3-through-a-masque-proxy-from-an-agent
kind: recipe
recipe: masque-run-http3-through-a-masque-proxy-from-an-agent
depends: [write-masque-run-http3-through-a-masque-proxy]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `masque` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `masque-run-http3-through-a-masque-proxy`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `masque-run-http3-through-a-masque-proxy` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Running HTTP/3 through a MASQUE Proxy from an Agent
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/masque-run-http3-through-a-masque-proxy-from-an-agent/`
Task, from the reader's side: Your agent must reach an HTTP/3 server through a MASQUE proxy, through curl-mcp.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold masque-run-http3-through-a-masque-proxy-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `masque` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py masque-run-http3-through-a-masque-proxy-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py masque-run-http3-through-a-masque-proxy-from-an-agent` and `build.py --only masque-run-http3-through-a-masque-proxy-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:54 lane-2: started as author
- 2026-12-11 06:40 lane-2 (author): scaffolded; wrote recipe.yml (5 cases), through-the-proxy.cs (MCP SDK 2.4.0, read with the human-readable-csharp skill) and recipe.adoc. Fixture masque-proxy.py copied verbatim from the console twin; surl-mcp `start_server` with `--cert --key --http3` is the HTTP/3 server; Surl has no MASQUE proxy, so this recipe was added to Surl request row 6. verify.py against .rel/p33 on Windows: final run verified, 5 of 5. Over 10 full runs, 3 broke with CurlExit 56 "QUIC: the datagram channel failed ... aborted because of either a thread exit or an application request" (solution twice, connect-ip once); the console twin ran 4 of 4 verified. Judged a Curl fault (policy: the request side failed, and the console program does the same transfer reliably), written in the inbox for the planner to file; the prose makes no claim about it. lint.py 0 findings; build.py --only clean; plan row status drafted. Default taken: an author lane must not change another recipe, so the console twin's See Also does not yet link here (inbox asks the planner for a revision task). Side effect: running verify.py on the console twin to compare rewrote its untracked verified.yml (still verified, date 2026-12-11).
- 2026-12-11 06:01 lane-2: verify masque-run-http3-through-a-masque-proxy-from-an-agent: exit 1:   case connect-ip: exit 1, expected 0; stdout 'MASQUE proxy on 127.0.0.1:28471\nfailure: CurlExit 56\ncurl: (56) QUIC: the datagram channel failed: Unable to read data from the transport connection: The I/O operation has been aborted because of either a thread exit or an application request..\ntool 
- 2026-12-11 06:01 lane-2: review of masque-run-http3-through-a-masque-proxy-from-an-agent: a separate reviewer run started
- 2026-12-11 06:02 lane-2: review of masque-run-http3-through-a-masque-proxy-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 06:02 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:03 lane-2: verify masque-run-http3-through-a-masque-proxy-from-an-agent: exit 0: masque-run-http3-through-a-masque-proxy-from-an-agent: verified
- 2026-12-11 06:03 lane-2: gates passed; done
