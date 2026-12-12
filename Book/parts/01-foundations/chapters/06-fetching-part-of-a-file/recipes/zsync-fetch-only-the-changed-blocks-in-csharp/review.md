<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: zsync-fetch-only-the-changed-blocks-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, using recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, 2026-12-11, five cases pass; not re-run); cross-reference targets and bibliography keys confirmed to exist.

1. Minor fix made (item 14): the paragraph on the control file ran to about 75 words with two ideas (the block layout, then the `SHA-1` and the old copy). Split in two.
2. Minor fix made (item 14): the paragraph on the foreign version ended with a second idea (the server saw two requests, so no byte count is printed). Split in two.
3. For the author, not changed (items 4, 5): "as no response arrived" explains why `StatusCode` is `0` in the up-to-date case. The case proves the 0, not the reason. Consider "the status is `0`" alone, or a citation.
4. For the author, not changed (item 2): the Problem names the means (zsync, `Curl.Api`) more than the reader's need. A reader searching for "download only changed parts of a file in C#" matches the title, but the first sentence could say "update a file by fetching only the blocks that changed" first.
5. Passed: Solution solves the Problem (1); every option used (`zsync`, `zsync-seed`, `RecordExchanges`, `ListenUrls`) is explained here (6); each refusal has a case and a reason (7); the recipe stands alone, acronyms (MD4, SHA-1) are spelled out, no banned words (8 to 10); when-not-to-use names three recipes with links (13); cases carry exact output a port could match (12).
