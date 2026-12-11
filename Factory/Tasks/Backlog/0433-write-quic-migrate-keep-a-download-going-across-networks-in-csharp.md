# Write the recipe quic-migrate-keep-a-download-going-across-networks-in-csharp
key: write-quic-migrate-keep-a-download-going-across-networks-in-csharp
kind: recipe
recipe: quic-migrate-keep-a-download-going-across-networks-in-csharp
depends: [write-quic-migrate-keep-a-download-going-across-networks]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `quic-migrate` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `quic-migrate-keep-a-download-going-across-networks`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `quic-migrate-keep-a-download-going-across-networks` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Keeping an HTTP/3 Download Going When the Network Changes in C#
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/quic-migrate-keep-a-download-going-across-networks-in-csharp/`
Task, from the reader's side: Your C# app downloads over HTTP/3, and you want a test proving a transfer through Curl.Api survives a change of local address, against a Surl.Api server serving HTTP/3.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold quic-migrate-keep-a-download-going-across-networks-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `quic-migrate` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py quic-migrate-keep-a-download-going-across-networks-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py quic-migrate-keep-a-download-going-across-networks-in-csharp` and `build.py --only quic-migrate-keep-a-download-going-across-networks-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
