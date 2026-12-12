# Revise graphql-query-an-api-from-an-agent: Curl's own GraphQL error lines now reach standardError
key: revise-graphql-query-an-api-from-an-agent-standard-error
kind: revision
recipe: graphql-query-an-api-from-an-agent
depends: []
status: done
## Why
Curl v0.4.0-preview.22 (BL-6737, Curl ADR-1635) sends the graphql extension's error lines to the `curl` tool's `standardError`, as the console sends them to standard error; before, they went to curl-mcp's own log and the agent saw none. Cases `unknown-field` and `no-such-book` now print one more line, for example `standardError: GraphQL error: Cannot query field "isbn" on type "Book". (line 4, column 5)`, before the line the agent derives from the body, and are broken on Linux, macOS and Windows (CI run 48981453746).

Update those cases' claims to include the `standardError` line, and the prose: the agent can read Curl's list of errors from `standardError` (with locations and paths) as well as from the body. Remove anything that says the tool hides those lines. Keep the other cases.
## Acceptance
- [x] `unknown-field` and `no-such-book` claim the `standardError` line; no prose says it is missing
- [ ] `recipe.yml` claims match; lint, verify (source `.rel/p36/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-12 07:25 planner (interactive): filed from CI run 48981453746 on the preview.22 re-pin.
- 2026-12-12 07:17 lane-1: started as author
- 2026-12-12 author lane: unknown-field and no-such-book claims and expected stdout now carry the standardError line (formats copied from the console recipe graphql-query-an-api); the Discussion paragraph no longer says standardError is empty of GraphQL lines. query-the-api.cs unchanged (PrintAnswer already prints standardError). lint 0 findings, verify.py: verified (p36 env), build --only clean. No defaults taken. Awaiting the runner's fresh review (second box left open).
- 2026-12-12 07:19 lane-1: verify graphql-query-an-api-from-an-agent: exit 0: graphql-query-an-api-from-an-agent: verified
- 2026-12-12 07:19 lane-1: review of graphql-query-an-api-from-an-agent: a separate reviewer run started
- 2026-12-12 07:21 lane-1: review of graphql-query-an-api-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-12 07:21 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-12 07:21 lane-1: verify graphql-query-an-api-from-an-agent: exit 0: graphql-query-an-api-from-an-agent: verified
- 2026-12-12 07:21 lane-1: gates passed; done
