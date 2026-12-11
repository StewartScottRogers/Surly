# Write the recipe graphql-query-an-api-from-an-agent
key: write-graphql-query-an-api-from-an-agent
kind: recipe
recipe: graphql-query-an-api-from-an-agent
depends: [write-graphql-query-an-api]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `graphql` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `graphql-query-an-api`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `graphql-query-an-api` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Querying a GraphQL API from an Agent
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/graphql-query-an-api-from-an-agent/`
Task, from the reader's side: Your agent needs data from a GraphQL API: it introspects the schema through curl-mcp, then sends a query with variables.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold graphql-query-an-api-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `graphql` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py graphql-query-an-api-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py graphql-query-an-api-from-an-agent` and `build.py --only graphql-query-an-api-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 06:35 lane-1: started as author
- 2026-12-11 07:20 lane-1 (author): scaffolded and wrote `graphql-query-an-api-from-an-agent` (advanced/03-protocols-for-programs, schema 2, surface mcp). The C# agent program `query-the-api.cs` drives curl-mcp's `curl` tool with `--graphql-introspect`, `--graphql`, `--graphql-variables` and `--graphql-operation` (ADR-0023 item 4); curl-mcp's `transfer` has no GraphQL field. The API is the console twin's stand-in `gql-server.py` as a `servers:` entry; surl-mcp has no GraphQL server and `start_server` cannot answer a POST with a body, shown by a case (401, `get_exchanges` sees `POST /graphql`); added this recipe to row 2 of the Surl request. `verify.py graphql-query-an-api-from-an-agent` against `.rel/p33`: **verified**, 7 of 7 cases pass on Windows (solution, what-is-sent, unknown-field, no-such-book, not-an-object, outside-the-folder, surl-has-no-graphql). `lint.py`: exit 0, one finding, the allowed forward reference to the planned `graphql-query-an-api-in-csharp`. `build.py --only`: clean. Plan row was already `drafted`. Found: curl-mcp's `curl` tool drops the `GraphQL error:` lines the console writes on standard error (the hook writes to `Console.Error` directly, `GraphQlTransferHook.cs:33`); a Curl fault, in the inbox for the planner. The recipe is not bent: the agent reads the `errors` list from the JSON answer, and the prose says the console differs. Defaults taken: tier advanced and chapter 03-protocols-for-programs, as the plan row and console twin; the agent passes variables inline (no shell to quote around); the recipe asserts today's missing error lines, so a Curl fix will break two cases and need a revision. Inbox line written for the author's accept. Review lane still to run.
- 2026-12-11 06:40 lane-1: verify graphql-query-an-api-from-an-agent: exit 0: graphql-query-an-api-from-an-agent: verified
- 2026-12-11 06:40 lane-1: review of graphql-query-an-api-from-an-agent: a separate reviewer run started
- 2026-12-11 06:42 lane-1: review of graphql-query-an-api-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 06:42 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 06:42 lane-1: verify graphql-query-an-api-from-an-agent: exit 0: graphql-query-an-api-from-an-agent: verified
- 2026-12-11 06:42 lane-1: gates passed; done
