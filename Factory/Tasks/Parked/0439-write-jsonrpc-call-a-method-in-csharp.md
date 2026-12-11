# Write the recipe jsonrpc-call-a-method-in-csharp
key: write-jsonrpc-call-a-method-in-csharp
kind: recipe
recipe: jsonrpc-call-a-method-in-csharp
depends: [write-jsonrpc-call-a-method]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `jsonrpc` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `jsonrpc-call-a-method`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `jsonrpc-call-a-method` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling a JSON-RPC 2.0 Method over HTTP in C#
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/jsonrpc-call-a-method-in-csharp/`
Task, from the reader's side: Your C# test sends a JSON-RPC 2.0 batch through Curl.Api and checks every reply matches its call by id, including an error reply.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold jsonrpc-call-a-method-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `jsonrpc` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py jsonrpc-call-a-method-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py jsonrpc-call-a-method-in-csharp` and `build.py --only jsonrpc-call-a-method-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:56 lane-2: started as author
- 2026-12-11 lane-2 (author): parked, decision-pending. The pinned Curl.Api (0.4.0-preview.17, Curl 3e981616e1, `.rel/p33`) cannot send JSON-RPC calls through the feature. `--jsonrpc` (Curl ADR-1028) is a transfer hook, `Curl.Extension.JsonRpc.JsonRpcExtension.HookFor(ExtensionOptionValues)`, listed in `ExtensionTransferHookCatalogue` and switched on only by the request's `jsonrpc` extension option value; Curl.Api's engine gets transfer hooks, but `CurlClient.ApplyExtensionOptions` fills those values from `CurlRequest.Dns` alone, and `Curl.Api.xml` names no JSON-RPC member (no match for "jsonrpc"; `CurlRequest` properties: Authentication, Body, CustomRequest, Debug, Dns, EmptyHeaders, Ftp, Headers, Http, Mail, Method, Network, Progress, ProtocolRecords, Proxy, RemovedHeaders, Rtsp, Ssh, Telnet, Tftp, Tls, Url). The extension's encoder and pairing (`JsonRpcRequestEncoding`, `JsonRpcReplyPairing`) are internal. Posting a hand-made batch with `CurlRequest.Body` and pairing replies in the test would be the test's JSON-RPC, not curl's: ADR-0023 item 4 and the task cannot be met, and such a recipe would be bent to fit. Same gap as 0432 and 0435 to 0438. Surl side does not block and is already in Surl request item 2 (`jsonrpc-call-a-method`), so no row added. Default taken (as 0427 to 0438): no recipe written, nothing scaffolded, plan row left `planned`, verify and build not run (no recipe to run); question and a Curl fault for the planner appended to `Factory/Decisions-Inbox.md`. Acceptance box met: the fourth (not bent to fit; Log says what was found; question in the inbox).
- 2026-12-11 04:57 lane-2: verify jsonrpc-call-a-method-in-csharp: exit 0: (no output)
- 2026-12-11 04:57 lane-2: failed: gate build_one: python3 Book/build/build.py --only jsonrpc-call-a-method-in-csharp exited 1 --only: no recipe named jsonrpc-call-a-method-in-csharp 
- 2026-12-11 04:57 lane-1: started as author
- 2026-12-11 lane-1 (author): re-checked and still parked, decision-pending. Pins unchanged (`.rel/p33` is the newest; Curl.Api 0.4.0-preview.17): `Curl.Api.xml` still has 0 matches for "jsonrpc", and the inbox has no answer to the 0439 question (inbox entry for 0439 already present, not duplicated). lane-2's finding stands: a recipe would have to post its own batch with `CurlRequest.Body` and pair replies itself, which is bent to fit (ADR-0023 item 4). Default taken (as lane-2 and 0427 to 0438): no recipe written, nothing scaffolded, plan row left `planned`; so verify, lint and build have nothing to run (the runner's earlier `build.py --only` failure is "no recipe named jsonrpc-call-a-method-in-csharp", the expected result for a parked recipe task, not a fault to fix here). No Surl row added (Surl request item 2 already covers `jsonrpc-call-a-method`). Acceptance: only the fourth box met, as before.
- 2026-12-11 04:58 lane-1: verify jsonrpc-call-a-method-in-csharp: exit 0: (no output)
- 2026-12-11 04:58 lane-1: failed: gate build_one: python3 Book/build/build.py --only jsonrpc-call-a-method-in-csharp exited 1 --only: no recipe named jsonrpc-call-a-method-in-csharp 
- 2026-12-11 04:58 lane-1: parked after 2 failed tries; the next lane takes the next ready task
