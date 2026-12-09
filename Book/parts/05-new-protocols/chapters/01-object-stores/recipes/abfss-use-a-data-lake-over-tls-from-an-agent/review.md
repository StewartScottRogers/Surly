<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: abfss-use-a-data-lake-over-tls-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml (14 cases), recipe.adoc, verified.yml (all 14 cases pass on windows, surl-mcp 0.1.18, curl-mcp 0.4.0.0) and program.cs. I did not re-run verify.py; verified.yml is dated today.

1. Minor fix (item 9): "MCP" was never spelled out and "JSON" was not spelled out on first use. Now "Model Context Protocol (MCP)" in the Problem and "JavaScript Object Notation (JSON)" in the Discussion.
2. Minor fix (item 4): the Discussion said the Bearer token is sent "as an Entra ID access token is sent". No case proves that. Removed the clause.
3. Minor fix (items 4, 10): "asks no one's permission, as the test's own hand does and a client does not" was unclear and went past the case. Now "asks no client for permission", which is what `store-holds-it` states.
4. Not fixed, for the author (item 7): the Discussion says writing and listing are "each off until asked for" but gives no reason for that default. No case could prove a reason, so it is a prose choice: one sentence on why a test server is read only unless told otherwise, naming `--allow-uploads` and `--list-directories` as the loosening options, would satisfy it. The refusals themselves are all backed by cases (`uploads-off`, `listing-off`).
5. Not fixed (item 5): "`surl` never makes a file system" is "never" backed by one case (`missing-file-system`). Acceptable as the case shows the 404 on a first request; soften to "does not make one" if the author wants it strict.
6. Fitness (items 1 to 3, 11): the Solution does what the Problem asks, with the fewest options needed (`--cacert`, `--oauth2-bearer`, `-T` plus the URL twice). The one-sentence claim of each case is specific enough for a port to implement from. No exclamation marks, "simply" or "just". Cross-references (three sibling recipes, five bibliography keys) all exist.

No cases were changed or added.
