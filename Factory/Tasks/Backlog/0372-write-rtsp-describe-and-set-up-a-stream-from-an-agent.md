# Write the recipe rtsp-describe-and-set-up-a-stream-from-an-agent
key: write-rtsp-describe-and-set-up-a-stream-from-an-agent
kind: recipe
recipe: rtsp-describe-and-set-up-a-stream-from-an-agent
depends: [write-rtsp-describe-and-set-up-a-stream]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `rtsp` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `rtsp-describe-and-set-up-a-stream`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `rtsp-describe-and-set-up-a-stream` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Seeing That curl-mcp Sends Only OPTIONS to an RTSP Server
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/rtsp-describe-and-set-up-a-stream-from-an-agent/`
Task, from the reader's side: Your agent asks curl-mcp for DESCRIBE or SETUP on an RTSP server that surl-mcp started; you want to see what really reaches the server, and where to go for DESCRIBE and SETUP.
Shape (the author's answer (b), 2026-12-10): surl-mcp `start_server` on `rtsp://`; curl-mcp `transfer` with `method` `DESCRIBE` answers 200 with `info.effectiveMethod` `OPTIONS`, and surl-mcp's `get_exchanges` shows `OPTIONS * RTSP/1.0`; say plainly the tool reports no error, that this is filed with Curl (Documentation/Bug-Reports/2026-12-10T0235-Curl-bug-report.md), and send the reader to the C# twin for DESCRIBE and SETUP. Mirror the console twin `rtsp-describe-and-set-up-a-stream`; link it from See Also.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold rtsp-describe-and-set-up-a-stream-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `rtsp` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py rtsp-describe-and-set-up-a-stream-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py rtsp-describe-and-set-up-a-stream-from-an-agent` and `build.py --only rtsp-describe-and-set-up-a-stream-from-an-agent` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 planner (interactive): first probe whether curl-mcp's `transfer` tool sends a real DESCRIBE and SETUP for an `rtsp://` URL with `method`; its `curl` tool sends only `OPTIONS *`, as curl does. If neither can, park with the finding (do not bend the recipe).
- 2026-12-09 22:03 lane-2: started as author
- 2026-12-09 22:20 lane-2 (author): **parked, decision-pending; no recipe written.** Probe against `.rel/p31` (surl-mcp 0.1.18, curl-mcp 0.4.0-preview.15), a C# MCP SDK 2.4.0 client: `start_server` with `rtsp://127.0.0.1:0` and `hello.txt`, then curl-mcp `transfer` on `rtsp://…/hello.txt` with `method` `OPTIONS`, `DESCRIBE` (header `Accept: application/sdp`) and `SETUP` (header `Transport: RTP/AVP;unicast;client_port=5000-5001`), and the `curl` tool with `-X DESCRIBE` and `--request SETUP`. Every call answered `statusCode` 200 with the OPTIONS answer (`Public: OPTIONS, DESCRIBE, …`, empty body), none a tool error; `transfer`'s `info.effectiveMethod` was `OPTIONS` each time. surl-mcp `get_exchanges` showed five exchanges, each received line `OPTIONS * RTSP/1.0` with `CSeq: 1`; `transfer` carried the extra header onto the OPTIONS request (`Accept`, `Transport`), the `curl` tool sent `User-Agent: curl/8.23.0`. So neither curl-mcp tool can send DESCRIBE or SETUP, and the task (walk OPTIONS, DESCRIBE, SETUP and report what the stream offers) cannot be done from an agent with the pinned programs. Not bent. `transfer`'s own schema says `method` is "sent as given", and the pinned program instead sends OPTIONS silently, so by Policy/Defaults ("the program's own documentation agrees") this reads as a Curl fault in `transfer`, not a book fault; filing it is the verifier's or the author's call (this lane may not write under `Factory/` beyond the task and inbox). Defaults taken: no scaffold (none made, so nothing to remove), plan row left `planned`, task status `parked`. `verify.py` not run: there is no recipe. Question in `Factory/Decisions-Inbox.md`.
- 2026-12-09 22:05 lane-2: verify rtsp-describe-and-set-up-a-stream-from-an-agent: exit 0: (no output)
- 2026-12-09 22:05 lane-2: failed: gate build_one: python3 Book/build/build.py --only rtsp-describe-and-set-up-a-stream-from-an-agent exited 1 --only: no recipe named rtsp-describe-and-set-up-a-stream-from-an-agent 
- 2026-12-10 planner (interactive): the author answered (b) and (a); retitled and made ready, moved Parked to Backlog; Curl bug filed in Documentation/Bug-Reports/2026-12-10T0235-Curl-bug-report.md.
- 2026-12-10 planner (interactive): Curl filed the bug as BL-6611 (transfer will send RTSP requests through CURLOPT_RTSP_REQUEST and refuse other methods), due in v0.4.0-preview.17. The author chose to keep (b): write the OPTIONS-only recipe now against preview.16; it gets a revision task at the preview.17 re-pin.
