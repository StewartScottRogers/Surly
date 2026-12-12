# Write the recipe grpc-web-call-a-grpc-web-service-in-csharp
key: write-grpc-web-call-a-grpc-web-service-in-csharp
kind: recipe
recipe: grpc-web-call-a-grpc-web-service-in-csharp
depends: [write-grpc-web-call-a-grpc-web-service]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `grpc-web` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `grpc-web-call-a-grpc-web-service`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `grpc-web-call-a-grpc-web-service` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Calling a gRPC-Web Service in C#
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/grpc-web-call-a-grpc-web-service-in-csharp/`
Task, from the reader's side: Your C# test calls a gRPC-Web endpoint through Curl.Api and fails when the reply's grpc-status is not 0.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold grpc-web-call-a-grpc-web-service-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `grpc-web` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py grpc-web-call-a-grpc-web-service-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py grpc-web-call-a-grpc-web-service-in-csharp` and `build.py --only grpc-web-call-a-grpc-web-service-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:04 lane-2: started as author
- 2026-12-11 lane-2 (author): parked, decision-pending. Found: the pinned Curl.Api (0.4.0-preview.17, Curl 3e981616e1, `.rel/p33`) has no way to switch on `--grpc-web`. The feature is a transfer hook (`Curl.Extension.GrpcWeb.GrpcWebExtension.HookFor`, in `ExtensionTransferHookCatalogue`) activated by the `grpc-web` extension option value, but `CurlClient.ApplyExtensionOptions` sets extension options from `CurlRequest.Dns` only (Curl ADR-1319); `Curl.Api.xml` has 0 matches for "grpc"; reflection on `Curl.Extension.GrpcWeb.UnitLibrary.dll` shows one exported type, `GrpcWebExtension`, with its framing and status reading internal; Libcurl has no extension options (as found for 0441, 0442). Framing and parsing gRPC-Web by hand on `CurlRequest.Body` and `CurlRequest.Headers` would be the test's client, not the feature (ADR-0023 item 4), so the recipe is not bent to fit. Default taken (as 0427 to 0442): no recipe written, nothing scaffolded, plan row left `planned`; `verify.py`, `lint.py` and `build.py` not run, since there is no recipe to run them on. Surl request: item 11 (gRPC-Web on the gRPC server) already there; no row added. Question and the Curl fault for the planner to file are in `Factory/Decisions-Inbox.md` under 0443. Acceptance boxes left unticked except the parking one.
- 2026-12-11 05:06 lane-2: verify grpc-web-call-a-grpc-web-service-in-csharp: exit 0: (no output)
- 2026-12-11 05:06 lane-2: failed (before the preview.19 re-pin): gate build_one: python3 Book/build/build.py --only grpc-web-call-a-grpc-web-service-in-csharp exited 1 --only: no recipe named grpc-web-call-a-grpc-web-service-in-csharp 
- 2026-12-11 05:06 lane-1: started as author
- 2026-12-11 lane-1 (author): re-checked lane-2's park, still holds. `.rel/p33` is still the newest pin (Curl.Api 0.4.0-preview.17); its `Curl.Api.xml` still has 0 matches for "grpc", so Curl.Api cannot switch on `--grpc-web`. Default taken (same as lane-2, and 0427 to 0442): no recipe written, nothing scaffolded, plan row left `planned`. The build_one gate failure ("no recipe named ...") follows from that and is expected for a parked task. The inbox entry under 0443 already holds the question and the Curl fault for the planner; no new line added. Surl request item 11 already covers gRPC-Web; no row added. Acceptance: only the parking box ticked.
- 2026-12-11 05:06 lane-1: verify grpc-web-call-a-grpc-web-service-in-csharp: exit 0: (no output)
- 2026-12-11 05:06 lane-1: failed (before the preview.19 re-pin): gate build_one: python3 Book/build/build.py --only grpc-web-call-a-grpc-web-service-in-csharp exited 1 --only: no recipe named grpc-web-call-a-grpc-web-service-in-csharp 
- 2026-12-11 05:06 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 15:29 lane-2: started as author

- 2026-12-11 lane-2 (author): written against `.rel/p34` (Curl.Api 0.4.0-preview.19), superseding the earlier parks. `CurlRequest.ExtensionOptions = [new("grpc-web", null)]` plus the message as `Body` switches `--grpc-web` on; non-zero grpc-status arrives as `CurlException` (22, 8, 61). Scaffolded; `lint.py` 0 findings; `verify.py` verified, 7 of 7 cases; `build.py --only` clean; plan row `drafted`. Defaults taken: service is an in-process `HttpListener` (Surl has no gRPC-Web server), Surl request row 11 added to the open request `2026-12-11T1520-Surl-bug-report.md`; the program exits 1 on a `CurlException` so cases can assert failures; the base64 text form and `-d`/`--no-grpc-web` left out because no case here proves them. Inbox line rewritten as `proposed`.
- 2026-12-11 15:34 lane-2: verify grpc-web-call-a-grpc-web-service-in-csharp: exit 0: grpc-web-call-a-grpc-web-service-in-csharp: verified
- 2026-12-11 15:34 lane-2: review of grpc-web-call-a-grpc-web-service-in-csharp: a separate reviewer run started
- 2026-12-11 15:37 lane-2: review of grpc-web-call-a-grpc-web-service-in-csharp: the reviewer run ended after 3 min, exit 0
- 2026-12-11 15:37 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 15:38 lane-2: verify grpc-web-call-a-grpc-web-service-in-csharp: exit 0: grpc-web-call-a-grpc-web-service-in-csharp: verified
- 2026-12-11 15:38 lane-2: gates passed; done
