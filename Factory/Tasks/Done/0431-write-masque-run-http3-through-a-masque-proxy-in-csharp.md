# Write the recipe masque-run-http3-through-a-masque-proxy-in-csharp
key: write-masque-run-http3-through-a-masque-proxy-in-csharp
kind: recipe
recipe: masque-run-http3-through-a-masque-proxy-in-csharp
depends: [write-masque-run-http3-through-a-masque-proxy]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `masque` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `masque-run-http3-through-a-masque-proxy`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `masque-run-http3-through-a-masque-proxy` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Running HTTP/3 through a MASQUE Proxy in C#
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/masque-run-http3-through-a-masque-proxy-in-csharp/`
Task, from the reader's side: Your C# test fetches over HTTP/3 through a CONNECT-UDP proxy with Curl.Api and checks the request reached the server through it.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold masque-run-http3-through-a-masque-proxy-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `masque` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py masque-run-http3-through-a-masque-proxy-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py masque-run-http3-through-a-masque-proxy-in-csharp` and `build.py --only masque-run-http3-through-a-masque-proxy-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:41 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot run a transfer through a MASQUE proxy. `--masque` is a connection hook (`Curl.Extension.Masque.MasqueExtension.Activate`) in `ExtensionConnectionHookCatalogue`, which only the console `curl` wires in (`Hosts/Curl/Curl.Console/CurlComposition.cs`). Curl.Api's `CurlClient.Create` gives its engine transfer hooks only (`ExtensionTransferHooksFor`, internal), `ApplyExtensionOptions` forwards nothing but `CurlRequest.Dns`, `Curl.Api.xml` names no MASQUE member, `CurlProxyOptions` has no CONNECT-UDP or CONNECT-IP setting, and Libcurl has no extension options. The console twin is verified (Windows, 14/14 cases), so the gap is Curl.Api's alone. The task and ADR-0023 item 4 cannot be met in C#; a recipe showing only the absence would be bent to fit. Default taken (as for 0427 to 0430): no recipe written, nothing scaffolded, plan row left `planned`; verify.py, lint.py and build.py --only have no recipe to run. Surl request item 6 extended to name this recipe (the proxy as a Surl.Api listener). Curl fault (Curl.Api lacks `--masque`'s twin) and the question (park until Curl.Api has it, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner; the agent twin looks possible, as curl-mcp lists `masque`.
- 2026-12-11 04:43 lane-1: verify masque-run-http3-through-a-masque-proxy-in-csharp: exit 0: (no output)
- 2026-12-11 04:43 lane-1: failed (before the preview.19 re-pin): gate build_one: python3 Book/build/build.py --only masque-run-http3-through-a-masque-proxy-in-csharp exited 1 --only: no recipe named masque-run-http3-through-a-masque-proxy-in-csharp 
- 2026-12-11 04:43 lane-2: started as author
- 2026-12-11 lane-2 (author): PARKED again, decision-pending, unchanged. Re-checked the pinned source (.rel/p33): `Hosts/Api/Curl.Api/Client/CurlClient.cs` `ApplyExtensionOptions` still forwards only `CurlRequest.Dns`, and no file under `.rel/p33/src/Curl/Hosts/Api` names MASQUE, so Curl.Api cannot use `--masque` and the task and ADR-0023 item 4 cannot be met in C#. No answer in Factory/Decisions-Inbox.md yet (the 0431 line from lane-1 stands, with the Curl fault for the planner); Surl request item 6 already names this recipe. Default taken (as lane-1, and as 0427 to 0430): no recipe written, nothing scaffolded, plan row left `planned`. So `verify.py` has nothing to verify and `build.py --only` fails with "no recipe named ...": that gate cannot pass until the question is answered, and the task should be parked, not retried.
- 2026-12-11 04:43 lane-2: verify masque-run-http3-through-a-masque-proxy-in-csharp: exit 0: (no output)
- 2026-12-11 04:43 lane-2: failed (before the preview.19 re-pin): gate build_one: python3 Book/build/build.py --only masque-run-http3-through-a-masque-proxy-in-csharp exited 1 --only: no recipe named masque-run-http3-through-a-masque-proxy-in-csharp 
- 2026-12-11 04:43 lane-2: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 14:57 lane-2: started as author
- 2026-12-11 lane-2 (author, after the preview.19 re-pin, .rel/p34): written. Curl.Api now takes `--masque` as `CurlRequest.ExtensionOptions`, so the recipe is possible: through-the-proxy.cs, masque-proxy.py as a fixture (Surl has no MASQUE proxy; item 6 of the Surl request already names this recipe). `verify.py` verified, 7 of 7 cases (Windows); `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`; line in Decisions-Inbox. Defaults taken: tier advanced, chapter 08-proxies-and-tunnels (as planned); CONNECT-IP left to the console twin. No Curl fault.
- 2026-12-11 15:03 lane-2: verify masque-run-http3-through-a-masque-proxy-in-csharp: exit 0: masque-run-http3-through-a-masque-proxy-in-csharp: verified
- 2026-12-11 15:03 lane-2: review of masque-run-http3-through-a-masque-proxy-in-csharp: a separate reviewer run started
- 2026-12-11 15:05 lane-2: review of masque-run-http3-through-a-masque-proxy-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-11 15:05 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 15:05 lane-2: verify masque-run-http3-through-a-masque-proxy-in-csharp: exit 0: masque-run-http3-through-a-masque-proxy-in-csharp: verified
- 2026-12-11 15:05 lane-2: gates passed; done
