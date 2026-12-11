# Write the recipe ohttp-relay-send-a-request-through-oblivious-http-in-csharp
key: write-ohttp-relay-send-a-request-through-oblivious-http-in-csharp
kind: recipe
recipe: ohttp-relay-send-a-request-through-oblivious-http-in-csharp
depends: [write-ohttp-relay-send-a-request-through-oblivious-http]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ohttp-relay` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ohttp-relay-send-a-request-through-oblivious-http`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `ohttp-relay-send-a-request-through-oblivious-http` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending a Request through an Oblivious HTTP Relay in C#
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/ohttp-relay-send-a-request-through-oblivious-http-in-csharp/`
Task, from the reader's side: Your C# test sends a request through an Oblivious HTTP relay with Curl.Api and checks the gateway received and answered it.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold ohttp-relay-send-a-request-through-oblivious-http-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `ohttp-relay` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py ohttp-relay-send-a-request-through-oblivious-http-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py ohttp-relay-send-a-request-through-oblivious-http-in-csharp` and `build.py --only ohttp-relay-send-a-request-through-oblivious-http-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:43 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot send a request through an Oblivious HTTP relay. `--ohttp-relay`/`--ohttp-keys` are a transfer hook (`ObliviousHttpExtension.HookFor` in `ExtensionTransferHookCatalogue`); Curl.Api's engine gets transfer hooks, but they are switched on only by extension option values, which `CurlClient.ApplyExtensionOptions` fills from `CurlRequest.Dns` alone. `Curl.Api.xml` names no Oblivious HTTP member; Libcurl has no extension options. Wiring a hand-made `ManagedCurlEngine` and an `ICurlEngine` wrapper that sets `EasyOptions.ExtensionOptions` would use Curl's seam libraries, not Curl.Api, so it was not done. The task and ADR-0023 item 4 cannot be met in C#; a recipe showing only the absence would be bent to fit. Default taken (as 0427 to 0431): no recipe written, nothing scaffolded, plan row left `planned`; so verify.py has nothing to verify and lint.py / build.py --only have no recipe (build --only will fail with "no recipe named"); the task should be parked, not retried. Surl request item 5 extended to name this recipe. Curl fault (Curl.Api lacks an Oblivious HTTP option, e.g. `CurlRequest.ObliviousHttp` with `Relay` and `Keys`) and the question (park until Curl.Api has it, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner; the agent twin looks possible, as curl-mcp lists `ohttp-relay` and `ohttp-keys`.
- 2026-12-11 04:45 lane-1: verify ohttp-relay-send-a-request-through-oblivious-http-in-csharp: exit 0: (no output)
- 2026-12-11 04:45 lane-1: failed: gate build_one: python3 Book/build/build.py --only ohttp-relay-send-a-request-through-oblivious-http-in-csharp exited 1 --only: no recipe named ohttp-relay-send-a-request-through-oblivious-http-in-csharp 
- 2026-12-11 04:45 lane-2: started as author
- 2026-12-11 lane-2 (author): re-checked, still PARKED, decision-pending. Pins unchanged (.rel/p33 is newest); no answer in Factory/Decisions-Inbox.md to the 0432 question. `Curl.Api.xml` (0.4.0-preview.17) still names no Oblivious HTTP member (its one "ohttp" hit is `ToHttpResponseMessage`), and `CurlClient.ApplyExtensionOptions` still fills extension options from `CurlRequest.Dns` alone, so lane-1's finding stands. Default taken (as lane-1): nothing scaffolded or written, plan row left `planned`; no new inbox line (lane-1's 0432 entry already holds the Curl fault and the question); Surl request item 5 already names this recipe. verify.py / lint.py / build.py --only have no recipe to act on, so the build gate fails by design; the runner should park this task rather than retry it until the author answers.
- 2026-12-11 04:46 lane-2: verify ohttp-relay-send-a-request-through-oblivious-http-in-csharp: exit 0: (no output)
- 2026-12-11 04:46 lane-2: failed: gate build_one: python3 Book/build/build.py --only ohttp-relay-send-a-request-through-oblivious-http-in-csharp exited 1 --only: no recipe named ohttp-relay-send-a-request-through-oblivious-http-in-csharp 
- 2026-12-11 04:46 lane-2: parked after 2 failed tries; the next lane takes the next ready task
