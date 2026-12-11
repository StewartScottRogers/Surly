# Write the recipe graphql-query-an-api
key: write-graphql-query-an-api
kind: recipe
recipe: graphql-query-an-api
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `graphql` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `graphql-query-an-api`). The surface is the console (surl and curl).

Title: Querying a GraphQL API
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/graphql-query-an-api/`
Task, from the reader's side: Your app talks to a GraphQL API, and you want to send a query with variables from the shell, see the errors the response lists, and ask for the schema by introspection, with --graphql.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold graphql-query-an-api` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `graphql` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py graphql-query-an-api` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py graphql-query-an-api` and `build.py --only graphql-query-an-api` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 22:34 lane-1: started as author
- 2026-12-10 22:45 lane-1 (author): done. Scaffolded with plan.py; recipe.yml has 13 cases using --graphql, --graphql-variables, --graphql-operation and --graphql-introspect for real. `verify.py graphql-query-an-api` against .rel/p33 (Surl v0.1.18, Curl v0.4.0-preview.17, windows): verified, 13 of 13. `lint.py graphql-query-an-api`: clean but for 5 forward references (graphql-query-an-api-in-csharp, -from-an-agent, jsonrpc-call-a-method, ws-subprotocol-speak-a-subprotocol-over-websocket), which the gate allows. `build.py --only graphql-query-an-api`: rendered. Plan row status: drafted. Found: surl has no GraphQL server (no graphql subject in `surl --help`, no option to answer a POST with a body) and answers --graphql's POST with 401; per the task, the API is gql-server.py, a Python standard-library stand-in fixture (precedent: structured-fields-read-typed-response-fields), with /echo to show what curl sends; the recipe says so and claims nothing about real GraphQL servers. curl behaved as Curl ADR-1026 says in every case, so nothing was bent. Defaults taken: tier advanced and chapter 03-protocols-for-programs (as planned); title as planned; variables passed as @files, not inline JSON, so run.ps1 needs no JSON quoting. Bibliography: added graphql-over-http, curl-adr-1026, curl-adr-1262. Inbox line appended for the author's accept. Review lane still to run.
- 2026-12-10 22:40 lane-1: verify graphql-query-an-api: exit 0: graphql-query-an-api: verified
- 2026-12-10 22:40 lane-1: review of graphql-query-an-api: a separate reviewer run started
- 2026-12-10 22:44 lane-1: review of graphql-query-an-api: the reviewer run ended after 4 min, exit 0
- 2026-12-10 22:44 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 22:44 lane-1: verify graphql-query-an-api: exit 0: graphql-query-an-api: verified
- 2026-12-10 22:44 lane-1: gates passed; done
