# Write the recipe quic-migrate-keep-a-download-going-across-networks-in-csharp
key: write-quic-migrate-keep-a-download-going-across-networks-in-csharp
kind: recipe
recipe: quic-migrate-keep-a-download-going-across-networks-in-csharp
depends: [write-quic-migrate-keep-a-download-going-across-networks]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `quic-migrate` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `quic-migrate-keep-a-download-going-across-networks`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `quic-migrate-keep-a-download-going-across-networks` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Keeping an HTTP/3 Download Going When the Network Changes in C#
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/quic-migrate-keep-a-download-going-across-networks-in-csharp/`
Task, from the reader's side: Your C# app downloads over HTTP/3, and you want a test proving a transfer through Curl.Api survives a change of local address, against a Surl.Api server serving HTTP/3.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold quic-migrate-keep-a-download-going-across-networks-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `quic-migrate` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py quic-migrate-keep-a-download-going-across-networks-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py quic-migrate-keep-a-download-going-across-networks-in-csharp` and `build.py --only quic-migrate-keep-a-download-going-across-networks-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:46 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot turn on `--quic-migrate`. It is a connection hook (`Curl.Extension.QuicMigration.QuicMigrationExtension.Activate`, wrapping the datagram connector) in `ExtensionConnectionHookCatalogue`, which only the console `curl` wires in (`Hosts/Curl/Curl.Console/CurlComposition.cs`). Curl.Api's `CurlClient.Create` gives its engine transfer hooks only (`ExtensionTransferHooksFor`, internal), `ApplyExtensionOptions` forwards nothing but `CurlRequest.Dns`, `Curl.Api.xml` has no migration member, and Libcurl has no extension options. The task and ADR-0023 item 4 cannot be met in C#; a recipe showing only a plain HTTP/3 download would be bent to fit. Default taken (as for 0427 to 0432): no recipe written, nothing scaffolded, plan row left `planned`; so `verify.py` has nothing to verify and `build.py --only` will fail with "no recipe named ..." until the question is answered. No Surl request row added: Surl.Api serves HTTP/3 already, and the gap is the client's. Curl fault (Curl.Api lacks `--quic-migrate`'s twin) and the question (park until Curl.Api has it, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner; the agent twin looks possible, as curl-mcp lists `quic-migrate`. No Acceptance box ticked.
- 2026-12-11 04:48 lane-1: verify quic-migrate-keep-a-download-going-across-networks-in-csharp: exit 0: (no output)
- 2026-12-11 04:48 lane-1: failed: gate build_one: python3 Book/build/build.py --only quic-migrate-keep-a-download-going-across-networks-in-csharp exited 1 --only: no recipe named quic-migrate-keep-a-download-going-across-networks-in-csharp 
- 2026-12-11 04:48 lane-2: started as author
- 2026-12-11 lane-2 (author): re-checked lane-1's finding against the same pins (.rel/p33): no Curl.Api or Libcurl source file and no `Curl.Api.xml` member mentions QUIC migration, so Curl.Api still cannot turn on `--quic-migrate`. Default taken (same as lane-1): stays PARKED, decision-pending; no recipe written, nothing scaffolded, plan row left `planned`; no Surl request row (Surl.Api serves HTTP/3; the gap is the client's). The Curl fault and the question are already in Factory/Decisions-Inbox.md (entry 0433), so nothing new was added there. No Acceptance box ticked; the build_one gate will keep failing until the author answers.
- 2026-12-11 04:48 lane-2: verify quic-migrate-keep-a-download-going-across-networks-in-csharp: exit 0: (no output)
- 2026-12-11 04:48 lane-2: failed: gate build_one: python3 Book/build/build.py --only quic-migrate-keep-a-download-going-across-networks-in-csharp exited 1 --only: no recipe named quic-migrate-keep-a-download-going-across-networks-in-csharp 
- 2026-12-11 04:48 lane-2: parked after 2 failed tries; the next lane takes the next ready task
