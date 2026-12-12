<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: graphql-query-an-api-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, query-the-api.cs and verified.yml (all eight cases pass on Windows, dotnet 11.0.101, Surly.Curl.Api 0.4.0-preview.19, 2026-12-11); verify.py not re-run.

1. Minor fix made (item 4): the Discussion said that leaving out any of `graphql`, `graphql-variables` or `graphql-operation` leaves its member out of the body. No case sends a body without one of them, so it was a guess. The clause is removed. If the author wants it, add a case that sends `/echo` without `graphql-operation`.
2. Minor fix made (items 4, 5): the introspection paragraph named `IntrospectionQuery` and claimed a real API answers with many more types. The stand-in only matches `__schema`, so neither is proved. Both are removed.
3. Minor fix made (item 9): "application programming interface (API)" was spelled out in the Discussion, but `API` first appears in the Problem. It is now spelled out in the Problem.
4. Minor fix made (item 14): three Discussion paragraphs ran well past 60 words (client and request options; the errors listing; the stand-in API). Each is split in two, text unchanged.
5. Not changed (item 2): the Problem says "a stand-in API", which is honest about what was tested but is not how a reader with a real GraphQL API would search. The first sentence of the Discussion and the title carry the search terms, so this is acceptable.
6. Not changed (item 7): the Discussion explains the `jsonrpc` clash (`FailedInit`) and the two `ReadError` refusals, but not why those are the default or any loosening option. None is known to exist; no action unless Curl documents one.
7. No change needed (items 12, 13): case ids and claims are specific enough to port from. The Discussion names the shell recipe for the same query and says subscriptions are out of scope.

No case was changed or added.
