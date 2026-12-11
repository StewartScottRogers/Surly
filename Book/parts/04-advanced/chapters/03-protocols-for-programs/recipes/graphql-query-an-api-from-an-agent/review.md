<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: graphql-query-an-api-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), reading `recipe.yml`, `recipe.adoc`, `query-the-api.cs`, `mcp.json`, the generated blocks and `verified.yml` (all seven cases `pass` on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0; not re-run, since `verified.yml` is current and no case changed). `lint.py` exits 0 after the fixes below. The console twin, `graphql-query-an-api`, was read for the cross-references.

1. Item 5 (fixed). The Discussion said a GraphQL API reports errors "usually with status `200`", citing <<graphql-over-http>>. That draft asks a server answering `application/graphql-response+json` for a 4xx status when the answer has no `data`, which is what the `unknown-field` case's answer is. No case proves "usually". Changed to: the API reports errors in an `errors` list (cited), and the stand-in sends that list with status `200`, which is what the cases show.

2. Item 7 (fixed). The `surl-has-no-graphql` paragraph said `surl` refuses the `POST` with `401` but not why, or whether an option loosens it. Added that `surl` wants a login for a write, and pointed to <<graphql-query-an-api>>, whose reviewer-added case `surl-open-still-refuses` shows that an account and uploads allowed still get `403 Forbidden`. That is a pointer to a proven case, not a new claim. No case added here.

3. Item 6 (fixed). The `not-an-object` paragraph said `standardError` carries `curl`'s message without naming `-S`, which the case passes to get it. Added "with `-S`".

4. Item 14 (fixed). Five Discussion paragraphs ran past 60 words: the `curl` tool (75), the query file and variables (70), the errors list (65), `surl` (110) and the stand-in (75). Each is split at an idea boundary with no words changed except those in findings 1 and 2. Every Discussion paragraph is now 60 words or fewer.

5. Item 3 (no change). `-o refused.txt` in the `surl-has-no-graphql` case is there only to keep `standardOutput` empty. It is a refusal case, not the Solution, and the Discussion says why, so it stays.

6. Item 4 (no change; for the author). The `gql-server.py` stand-in answers every GraphQL error with status `200`. A real server that follows <<graphql-over-http>> may answer a validation error with `400`. Nothing here proves what `curl-mcp` answers then: probably exit code `0` without `-f`, and a tool error with it. A case for it would need the stand-in changed, which a reviewer may not do. Worth a revision task once a real GraphQL server, or a 400 route in the stand-in, is available.

7. Items 1, 2, 8 to 13 (no finding). The Solution does what the Problem asks: introspect, write the query from the schema, send it with variables. The Problem uses the reader's words, and its title and first sentence would be found by a search. Every acronym is spelled out on first use. The voice is dry, with no exclamation marks, "simply" or "just". Case ids and claims are specific enough to port. The recipe says when to use something else: the console twin to try a query by hand, WebSocket for subscriptions, and why `transfer` is not used. `<<graphql-query-an-api-in-csharp>>` points at a recipe not written yet. Lint warns about it, and the site marks it as to come.
