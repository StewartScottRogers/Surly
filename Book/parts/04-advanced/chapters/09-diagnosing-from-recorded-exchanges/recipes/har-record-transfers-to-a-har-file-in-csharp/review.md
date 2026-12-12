<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: har-record-transfers-to-a-har-file-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified on Windows, all five cases pass at Surly.Surl.Api 0.1.18 and Surly.Curl.Api 0.4.0-preview.19; I did not re-run verify). Bibliography keys and the cross-referenced recipes exist.

1. Fix made (items 4, 5): the Discussion said the entry holds the response "headers"; no case reads headers. Removed the word.
2. Fix made (items 4, 5): the paragraph on `timings` named seven fields and the `-1` rule; no case here proves them. Reduced to a pointer to the console recipe, which owns that claim.
3. Fix made (items 4, 5): "The file is replaced on each run, not added to; two requests naming the same file leave only the second" had no case (`several` uses two names). Replaced with what `several` proves, plus a plain statement that the same-name case is not tested here. If the author wants the replacement claim back, add a case `same-name` (two requests, one file, one entry, the second's) and a matching scenario in program.cs.
4. Fix made (items 4, 5): "Browsers and HAR viewers open one" is a general claim with no case; softened to what a reader can do.
5. Passed: Problem is the reader's and searchable (1, 2, 11); solution is the one option the API offers, nothing there only for the test (3); `har`, `ExtensionOptions`, `CurlException` codes are all used in the Discussion with what they do here (6); refusal and write-error cases each have a claim and a paragraph (7); acronyms are spelled out (HTTP, HAR, CI, JSON, URL) (9); no exclamation marks, "simply" or "just" (10); case claims are specific enough to port (12); the wrong-choice paragraph names `HttpClient` and the console recipe (13); paragraphs are short (14).
6. Not changed, for the author: `bad-path` expects the message text `Failed writing the HAR file no-such-folder/check.har`, which is curl's wording and could change between releases; the Discussion rightly relies on `Code` only.
