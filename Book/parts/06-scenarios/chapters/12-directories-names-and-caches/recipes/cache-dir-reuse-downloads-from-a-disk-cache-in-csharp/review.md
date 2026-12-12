<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: cache-dir-reuse-downloads-from-a-disk-cache-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, cache-fetch.cs and verified.yml; lint shows no findings for this recipe, and `verify.py` ran with the pinned programs (Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19): all five cases pass.

1. Item 4 (a claim with no case), added a case. The Discussion said that when the file changes while the copy is fresh, the client serves the old copy without asking. No case showed it. I added case `stale` (marked in its claim as reviewer-added): the file changes, the second fetch sends no `Cache-Control`, and the caller gets the old body with no request reaching the server. To run it I added a `stale` argument to `cache-fetch.cs`, which reuses the `changed` file rewrite. No existing case or its argument was changed.
2. Item 5, fixed. The trap sentence now says what `stale` proved: the copy is served "without asking the server" when the request carries no `Cache-Control` field.
3. Item 4, fixed. The Discussion said the client keeps a lock file in the cache folder. No case covered that, and it was only a code comment. I cut the reason and kept the cleanup sentence.
4. Item 9, fixed. `ETag` is now spelled out as "entity tag (`ETag`)" on first use.
5. Item 14, fixed. The first and second Discussion paragraphs were over 60 words, so I split each at a sentence boundary. No wording changed.
6. Item 13 passes. The Discussion names the console recipe and `http-skip-unchanged-files-with-etags` (which exists), and says what was not tried.
7. Item 5, left for the author, minor. "Stays fresh for weeks" is arithmetic from the heuristic (about a tenth of 344 days is 34 days), not a case. It is a plain consequence of the cited rule, so I left it. A case printing the freshness would need a program change.

Items 1 to 3, 6 to 8, 10 to 12 pass. The Problem is in the reader's words and the index sentence is enough for a machine. The case ids are specific enough for a port. The voice is plain, with no "just", "simply" or exclamation marks.
