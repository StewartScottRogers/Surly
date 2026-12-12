<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: graphql-query-an-api-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, query-the-api.cs and verified.yml (all eight cases pass on Windows with Surly.Curl.Api 0.4.0-preview.22, 2026-12-12); lint reports 0 findings after the fixes. I did not re-run verify.py.

1. Fitness (1 to 3): the Solution does what the Problem says: query and variables in, `GraphQL error:` lines counted from the request's own `StandardError`, exit 1 on any. The options used (`graphql`, `graphql-variables`, `StandardError`) are the minimum; `graphql-operation` and `graphql-introspect` appear only in cases the Discussion explains. No change needed.
2. Truth (4 to 7), fixed: the Discussion said that with a `StringWriter` per request "a test that sends several at once keeps their listings apart" and that with `null` "the lines go nowhere". No case sends several requests or leaves `StandardError` null, so both were guesses. I removed that sentence. If the author wants the claim, add a case that sends two requests at once with separate writers.
3. Truth, no change: "usually with status 200" is hedged and the cases show 200. "It does not put them on `CurlResponse`" is supported only by the cases showing the body unchanged; acceptable as a restatement.
4. Reader (8 to 10): readable alone; acronyms (API, JSON, HTTP, URL) are spelled out on first use; no exclamation marks, "simply" or "just". The Problem says "stand-in" API, which a reader with a real API may not search for; the Discussion's last paragraphs do say it claims nothing about real servers. Left as is.
5. Machine (11, 12): the Problem and the case claims name the options, exit codes and the `CurlException` codes (26, 2) exactly enough for a port to implement from them.
6. When not (13): present. It names the shell recipe and says a subscription is not what `graphql` sends. No change.
7. Paragraph length (14), fixed: three paragraphs ran over about 60 words or held two ideas. I split the one on refused requests (query file and variables, then `graphql` with `jsonrpc`) and the one on `gql-server.py` (how it is started, then what it is not), and shortened the `StandardError` paragraph by removing the sentence in finding 2. No case was changed or added.
