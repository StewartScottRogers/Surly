# Write the recipe ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp
key: write-ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp
kind: recipe
recipe: ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp
depends: [write-ws-subprotocol-speak-a-subprotocol-over-websocket]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-subprotocol` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-subprotocol-speak-a-subprotocol-over-websocket`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `ws-subprotocol-speak-a-subprotocol-over-websocket` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Speaking STOMP, WAMP or GraphQL Subscriptions over WebSocket in C#
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp/`
Task, from the reader's side: Your C# test opens a WebSocket with the graphql-transport-ws subprotocol through Curl.Api and receives one subscription event.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `ws-subprotocol` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp` and `build.py --only ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:59 lane-2: started as author
- 2026-12-11 lane-2 (author): PARKED, decision-pending. Found, from the pinned sources and package docs (`.rel/p33`, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot turn on `--ws-subprotocol`. It is a transfer hook (`WebSocketSubprotocolsExtension.HookFor`) switched on by the `ws-subprotocol` extension option; `CurlClient.ApplyExtensionOptions` (`Hosts/Api/Curl.Api/Client/CurlClient.cs`) forwards extension options from `CurlRequest.Dns` only; `ConnectWebSocketAsync` takes a URL and `CurlWebSocketOptions` (`AutoPong`, `RawMode`, `Bits`) and no headers, so even `Sec-WebSocket-Protocol` cannot be set by hand; `Curl.Api.xml` has no "subprotocol" or "graphql"; Libcurl has no extension options. Writing the graphql-transport-ws messages by hand would not use the feature (ADR-0023 item 4), so the recipe is not bent to fit. Nor can any case receive a subscription event: surl has only `--ws-echo` and Surl.Api 0.1.18 no WebSocket member. Defaults taken (as 0427 to 0437): no recipe written, `plan.py scaffold` not run, plan row left `planned`; `verify.py`, `lint.py` and `build.py --only` have no recipe to run, so their gates cannot pass while parked. Surl request: row 21 added (a WebSocket subprotocol server, naming this recipe, 2026-12-11). Question and the Curl.Api fault for the planner are in `Factory/Decisions-Inbox.md` under 0441. Acceptance box 4 met; the others wait on a Curl.Api release with the option.
- 2026-12-11 05:01 lane-2: verify ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp: exit 0: (no output)
- 2026-12-11 05:01 lane-2: failed: gate build_one: python3 Book/build/build.py --only ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp exited 1 --only: no recipe named ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp 
- 2026-12-11 05:01 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED again, decision-pending, nothing changed since lane-2. Re-checked: pins still `.rel/p33` (Curl.Api 0.4.0-preview.17 the only version there); `Curl.Api.xml` still has no match for "subprotocol" or "graphql", so Curl.Api cannot turn on `--ws-subprotocol` and no honest recipe can be written. Defaults taken (same as lane-2): no recipe written, `plan.py scaffold` not run, plan row left `planned`; lint, verify and build gates have no recipe to run. The question and the Curl.Api fault are already in `Factory/Decisions-Inbox.md` under 0441 and Surl request row 21 already names this recipe, so nothing was added. Retrying this task before a Curl.Api release with the option will fail the same way.
- 2026-12-11 05:02 lane-1: verify ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp: exit 0: (no output)
- 2026-12-11 05:02 lane-1: failed: gate build_one: python3 Book/build/build.py --only ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp exited 1 --only: no recipe named ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp 
- 2026-12-11 05:02 lane-1: parked after 2 failed tries; the next lane takes the next ready task
