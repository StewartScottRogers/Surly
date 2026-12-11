# Write the recipe connect-rpc-call-a-connect-service-in-csharp
key: write-connect-rpc-call-a-connect-service-in-csharp
kind: recipe
recipe: connect-rpc-call-a-connect-service-in-csharp
depends: [write-connect-rpc-call-a-connect-service]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `connect-rpc` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `connect-rpc-call-a-connect-service`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `connect-rpc-call-a-connect-service` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling a Connect RPC Service in C#
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/connect-rpc-call-a-connect-service-in-csharp/`
Task, from the reader's side: Your C# test calls a Connect service through Curl.Api with a JSON message and reads each streamed reply.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold connect-rpc-call-a-connect-service-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `connect-rpc` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py connect-rpc-call-a-connect-service-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py connect-rpc-call-a-connect-service-in-csharp` and `build.py --only connect-rpc-call-a-connect-service-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:02 lane-2: started as author
- 2026-12-11 lane-2 (author): parked, decision-pending. The pinned Curl.Api (0.4.0-preview.17, Curl 3e981616e1, `.rel/p33`) cannot make a Connect call through the feature. `--connect-rpc` (Curl ADR-1139) is a transfer hook, `ConnectRpcExtension.HookFor(ExtensionOptionValues)`, listed in `ExtensionTransferHookCatalogue` and switched on only by the request's `connect-rpc` extension option value; Curl.Api's engine gets transfer hooks, but `CurlClient.ApplyExtensionOptions` fills those values from `CurlRequest.Dns` alone, and the package's `Curl.Api.xml` has 0 matches for "connect-rpc" or "ConnectRpc". Libcurl has no extension options. `ConnectEnvelope`, `ConnectRequestMessages` and `ConnectTransferHook` are internal. Posting hand-made JSON or envelopes with `CurlRequest.Body` and unwrapping replies in the test would be the test's Connect client, not curl's: ADR-0023 item 4 and the task cannot be met, and such a recipe would be bent to fit. Same gap as 0432 and 0435 to 0441. The Surl side does not block and is already in Surl request item 2 (`connect-rpc-call-a-connect-service`), so no row added. Default taken (as 0427 to 0441): no recipe written, nothing scaffolded, plan row left `planned`; verify, lint and build not run (no recipe to run; `build.py --only` will say "no recipe named", the expected result for a parked recipe task). Question and a Curl fault for the planner appended to `Factory/Decisions-Inbox.md`. Acceptance box met: the fourth (not bent to fit; Log says what was found; question in the inbox).
- 2026-12-11 05:03 lane-2: verify connect-rpc-call-a-connect-service-in-csharp: exit 0: (no output)
- 2026-12-11 05:03 lane-2: failed: gate build_one: python3 Book/build/build.py --only connect-rpc-call-a-connect-service-in-csharp exited 1 --only: no recipe named connect-rpc-call-a-connect-service-in-csharp 
- 2026-12-11 05:03 lane-1: started as author
- 2026-12-11 lane-1 (author): re-checked lane-2's park; nothing has changed. `.rel/p33` is still the newest pin. The pinned `Curl.Api.xml` (0.4.0-preview.17) has no Connect RPC member: all 68 "connect" matches are CONNECT tunnels, connect timeouts, connections or `ConnectWebSocketAsync`. So the gap stands: Curl.Api cannot switch on `--connect-rpc`, and a hand-made Connect client in the test would bend the recipe to fit. Default taken (as 0427 to 0441): stay parked, decision-pending. No recipe written or scaffolded, and the plan row stays `planned`. The inbox already has the question and the Curl fault for the planner (Decisions-Inbox.md line 183), so nothing was added. The Surl side is already Surl request item 2, so no row was added. Gates: verify, lint and build cannot pass without a recipe. `build.py --only` says "no recipe named", which is expected for a parked recipe task. Acceptance box met: the fourth only.
- 2026-12-11 05:04 lane-1: verify connect-rpc-call-a-connect-service-in-csharp: exit 0: (no output)
- 2026-12-11 05:04 lane-1: failed: gate build_one: python3 Book/build/build.py --only connect-rpc-call-a-connect-service-in-csharp exited 1 --only: no recipe named connect-rpc-call-a-connect-service-in-csharp 
- 2026-12-11 05:04 lane-1: parked after 2 failed tries; the next lane takes the next ready task
