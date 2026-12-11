# Write the recipe client-hints-send-user-agent-client-hints-in-csharp
key: write-client-hints-send-user-agent-client-hints-in-csharp
kind: recipe
recipe: client-hints-send-user-agent-client-hints-in-csharp
depends: [write-client-hints-send-user-agent-client-hints]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `client-hints` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `client-hints-send-user-agent-client-hints`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `client-hints-send-user-agent-client-hints` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending User-Agent Client Hints in C#
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/client-hints-send-user-agent-client-hints-in-csharp/`
Task, from the reader's side: Your C# test sends client hints through Curl.Api and checks, from Surl.Api's recorded exchange, which fields arrived.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold client-hints-send-user-agent-client-hints-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `client-hints` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py client-hints-send-user-agent-client-hints-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py client-hints-send-user-agent-client-hints-in-csharp` and `build.py --only client-hints-send-user-agent-client-hints-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:48 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot send client hints. `--client-hints` is a transfer hook (`ClientHintsExtension.HookFor`, ADR-1102), switched on only by the `client-hints` extension option value, which `CurlClient.ApplyExtensionOptions` never sets: it fills extension options from `CurlRequest.Dns` alone. `Curl.Api.xml` names no client-hints member (CurlRequest has Authentication, Body, CustomRequest, Debug, Dns, EmptyHeaders, Ftp, Headers, Http, Mail, Method, Network, Progress, ProtocolRecords, Proxy, RemovedHeaders, Rtsp, Ssh, Telnet, Tftp, Tls, Url); Libcurl has no extension options. Hand-set Sec-CH-UA headers in `CurlRequest.Headers` would not use the feature (ADR-0023 item 4), so the recipe would be bent to fit; not done. Default taken (as 0427 to 0433): no recipe written, nothing scaffolded, plan row left `planned`; so verify.py has nothing to verify and lint.py / build.py --only have no recipe (build --only will fail with "no recipe named"); the task should be parked, not retried. No Surl request row: Surl.Api `RecordExchanges` already records the request heads. Curl fault (Curl.Api lacks a client-hints switch, e.g. `CurlHttpOptions.ClientHints`) and the question (park until Curl.Api has it, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner; the agent twin looks possible, as curl-mcp lists `client-hints`.
- 2026-12-11 04:50 lane-1: verify client-hints-send-user-agent-client-hints-in-csharp: exit 0: (no output)
- 2026-12-11 04:50 lane-1: failed: gate build_one: python3 Book/build/build.py --only client-hints-send-user-agent-client-hints-in-csharp exited 1 --only: no recipe named client-hints-send-user-agent-client-hints-in-csharp 
- 2026-12-11 04:50 lane-2: started as author
- 2026-12-11 lane-2 (author): retry re-checked and left PARKED, decision-pending. No newer pin than `.rel/p33`; `Curl.Api.xml` (0.4.0-preview.17) still names no client-hints member (0 matches for "ClientHint"), and the inbox question (line for 0435) has no answer yet. Lane-1's finding stands: Curl.Api cannot switch on `--client-hints`, so a recipe would be bent to fit. Default taken (as lane-1, and 0427 to 0433): no recipe written, nothing scaffolded, plan row left `planned`; nothing new added to the inbox (the fault and question are already there). verify.py has nothing to verify; lint.py and build.py --only have no recipe, so build --only will fail with "no recipe named" again. The runner should park this task (second try), not retry it, until the author answers or a Curl.Api release adds a client-hints switch.
- 2026-12-11 04:50 lane-2: verify client-hints-send-user-agent-client-hints-in-csharp: exit 0: (no output)
- 2026-12-11 04:50 lane-2: failed: gate build_one: python3 Book/build/build.py --only client-hints-send-user-agent-client-hints-in-csharp exited 1 --only: no recipe named client-hints-send-user-agent-client-hints-in-csharp 
- 2026-12-11 04:50 lane-2: parked after 2 failed tries; the next lane takes the next ready task
