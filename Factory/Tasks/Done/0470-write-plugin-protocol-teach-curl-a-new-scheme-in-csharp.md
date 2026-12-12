# Write the recipe plugin-protocol-teach-curl-a-new-scheme-in-csharp
key: write-plugin-protocol-teach-curl-a-new-scheme-in-csharp
kind: recipe
recipe: plugin-protocol-teach-curl-a-new-scheme-in-csharp
depends: [write-plugin-protocol-teach-curl-a-new-scheme]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `plugin-protocol` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `plugin-protocol-teach-curl-a-new-scheme`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `plugin-protocol-teach-curl-a-new-scheme` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Teaching curl a New URL Scheme with a Helper Program in C#
Place: `Book/parts/04-advanced/chapters/06-hooks-and-custom-servers/recipes/plugin-protocol-teach-curl-a-new-scheme-in-csharp/`
Task, from the reader's side: Your C# code fetches an in-house scheme through Curl.Api by a curl-proto- helper, and its test checks gets and puts reach the helper.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold plugin-protocol-teach-curl-a-new-scheme-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `plugin-protocol` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py plugin-protocol-teach-curl-a-new-scheme-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py plugin-protocol-teach-curl-a-new-scheme-in-csharp` and `build.py --only plugin-protocol-teach-curl-a-new-scheme-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:55 lane-2: started as author
- 2026-12-11 lane-2 author: wrote the recipe (recipe.yml, program.cs with an MSTest class, recipe.adoc). `verify.py` against .rel/p34: verified, 4 cases (get, put, helper error 56, unknown scheme 1). lint 0 findings; `build.py --only` rendered. Plan row set to drafted; line in Decisions-Inbox. Defaults taken: none. The feature has no curl option, so ExtensionOptions is not used; the helper is found on the PATH set before CurlClient.Create. No Surl request row: Surl.Api serves the vault.
- 2026-12-11 17:00 lane-2: verify plugin-protocol-teach-curl-a-new-scheme-in-csharp: exit 0: plugin-protocol-teach-curl-a-new-scheme-in-csharp: verified
- 2026-12-11 17:00 lane-2: review of plugin-protocol-teach-curl-a-new-scheme-in-csharp: a separate reviewer run started
- 2026-12-11 17:01 lane-2: review of plugin-protocol-teach-curl-a-new-scheme-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 17:01 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:02 lane-2: verify plugin-protocol-teach-curl-a-new-scheme-in-csharp: exit 0: plugin-protocol-teach-curl-a-new-scheme-in-csharp: verified
- 2026-12-11 17:02 lane-2: gates passed; done
