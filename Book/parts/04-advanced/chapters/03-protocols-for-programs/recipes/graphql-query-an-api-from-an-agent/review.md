<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: graphql-query-an-api-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml (verified, all seven cases pass on Windows only, 2026-12-12); verify.py was not re-run, and no case was changed.

1. Fitness (1 to 3): the Problem asks for the schema, then a query with variables, through `curl-mcp`; the solution case does exactly that. Using the `curl` tool because `transfer` has no `--graphql` field is stated. No option is there only to pass the test.
2. Truth (4 to 7): every Discussion claim maps to a case, except three I reworded (fixes 1 to 3 below). The 401 refusal says why (a write wants a login) and what was not tried.
3. Reader (8 to 10): readable alone; acronyms are spelled out on first use; no exclamation marks, "simply" or "just".
4. Machine (11, 12): the Problem sentence is enough for an index search; case claims are specific enough to port from.
5. When not to use (13): the console recipe, the C# test recipe and the WebSocket subscription recipe are named and linked.
6. Minor fixes made in recipe.adoc:
   1. "Every file `curl` reads must be inside the folder" was an "every" claim with only one case (`--graphql`). Reworded to the case: `--graphql` names a file, and one outside the folder is refused (items 4, 5).
   2. "No option loosens that into an answer" was a "never" with no case. Now says this recipe tried no option, and points to the console recipe's 403 (item 5).
   3. "`curl` refuses before it sends anything when it cannot build the request" generalised from one case. Reworded to the `not-an-object` case (items 4, 5).
   4. The paragraph on `GraphQL error:` lines ran about 85 words. Split in two (item 14).
7. Left, not a defect for this verdict: the recipe is verified on Windows only, as the recipe.yml header says. The Linux and macOS runs are the CI's to add.
