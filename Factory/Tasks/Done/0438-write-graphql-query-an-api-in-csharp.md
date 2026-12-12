# Write the recipe graphql-query-an-api-in-csharp
key: write-graphql-query-an-api-in-csharp
kind: recipe
recipe: graphql-query-an-api-in-csharp
depends: [write-graphql-query-an-api]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `graphql` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `graphql-query-an-api`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `graphql-query-an-api` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Querying a GraphQL API in C#
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/graphql-query-an-api-in-csharp/`
Task, from the reader's side: Your C# test sends a GraphQL query with variables through Curl.Api to a stand-in API and fails on any error the response lists.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold graphql-query-an-api-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `graphql` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py graphql-query-an-api-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py graphql-query-an-api-in-csharp` and `build.py --only graphql-query-an-api-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:54 lane-2: started as author
- 2026-12-11 05:05 lane-2 (author): parked, decision-pending. The pinned Curl.Api (0.4.0-preview.17, Curl 3e981616e1, `.rel/p33`) cannot send a GraphQL request through the feature. `--graphql`, `--graphql-variables`, `--graphql-operation` and `--graphql-introspect` (Curl ADR-1026) are a transfer hook, `Curl.Extension.GraphQl.GraphQlTransferHook.ActivatedBy(ExtensionOptionValues)`, switched on only by the request's extension option values; Curl.Api's engine gets transfer hooks, but `CurlClient.ApplyExtensionOptions` fills those values from `CurlRequest.Dns` alone, and `Curl.Api.xml` names no GraphQL member (`CurlRequest`: Method, Url, Headers, Body, Http, Rtsp, Dns and the like). The extension's own types ship in the package (`GraphQlRequestEncoding.Encode`, `GraphQlErrorListing.LinesOf`), but calling them and posting the bytes with `CurlRequest.Body` would be the program's own JSON, not the feature, and errors would not be listed by the hook; so ADR-0023 item 4 (use the feature's options for real) and the task ("sends a GraphQL query with variables through Curl.Api") cannot be met, and such a recipe would be bent to fit. Same gap as 0432, 0435, 0436 and 0437. The Surl side does not block: Surl.Api has response overrides that could stand in for the API in process; the console twin already sits in Surl request item 2, so no row added. Default taken (as 0427 to 0437): no recipe written, nothing scaffolded, plan row left `planned`, verify not run (no recipe to run); question and a Curl fault for the planner in `Factory/Decisions-Inbox.md`. No Acceptance box met.
- 2026-12-11 04:55 lane-2: verify graphql-query-an-api-in-csharp: exit 0: (no output)
- 2026-12-11 04:55 lane-2: failed (before the preview.19 re-pin): gate build_one: python3 Book/build/build.py --only graphql-query-an-api-in-csharp exited 1 --only: no recipe named graphql-query-an-api-in-csharp 
- 2026-12-11 04:55 lane-1: started as author
- 2026-12-11 lane-1 (author): still parked, decision-pending. Checked again: the pin is unchanged (`.rel/p33` is the newest; Curl.Api 0.4.0-preview.17), and the author has not answered the 0438 question in `Factory/Decisions-Inbox.md` (line for 0438 already there, so none added). The finding of lane-2's 05:05 entry stands: Curl.Api fills extension option values from `CurlRequest.Dns` alone, so the GraphQL hook cannot be switched on through Curl.Api, and a recipe that posts hand-made JSON would be bent to fit. Default taken (as 0427 to 0437): no recipe written, nothing scaffolded, plan row left `planned`, verify and build not meaningful (no recipe; the runner's 04:55 build gate failure is that absence). No Acceptance box met.
- 2026-12-11 04:56 lane-1: verify graphql-query-an-api-in-csharp: exit 0: (no output)
- 2026-12-11 04:56 lane-1: failed (before the preview.19 re-pin): gate build_one: python3 Book/build/build.py --only graphql-query-an-api-in-csharp exited 1 --only: no recipe named graphql-query-an-api-in-csharp 
- 2026-12-11 04:56 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 15:19 lane-2: started as author
- 2026-12-11 lane-2 (author): written against `.rel/p34` (Curl.Api 0.4.0-preview.19). The earlier gap is closed: `CurlRequest.ExtensionOptions` with `graphql`, `graphql-variables`, `graphql-operation` and `graphql-introspect` (null value) switches the hook on (probed first in a scratch app: the POST body, headers and the listing were as ADR-1026 says). The hook lists errors on the process's `Console.Error`, not on `CurlResponse`, so the program swaps `Console.Error` for a `StringWriter` while it reads the answer and fails on any `GraphQL error:` line. Recipe: `query-the-api.cs`, fixtures from the console twin (`book.graphql`, `isbn.graphql`, `gql-server.py`), 8 cases. `verify.py graphql-query-an-api-in-csharp`: verified, 8 of 8 cases, windows only. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted` (scaffold set it). Defaults taken: stand-in API is the console twin's `gql-server.py` (Surl has no POST-answering server; item 2 of the open Surl request already covers it, so no row added); no Surl case, since neither `surl` nor Surl.Api can answer the POST; no MSTest (the program is a plain file-based app that exits 1 on a listed error, as the sibling C# recipes do). Not run: Linux and macOS.

- 2026-12-11 15:27 lane-2: verify graphql-query-an-api-in-csharp: exit 0: graphql-query-an-api-in-csharp: verified
- 2026-12-11 15:27 lane-2: review of graphql-query-an-api-in-csharp: a separate reviewer run started
- 2026-12-11 15:28 lane-2: review of graphql-query-an-api-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 15:28 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 15:28 lane-2: verify graphql-query-an-api-in-csharp: exit 0: graphql-query-an-api-in-csharp: verified
- 2026-12-11 15:28 lane-2: gates passed; done
