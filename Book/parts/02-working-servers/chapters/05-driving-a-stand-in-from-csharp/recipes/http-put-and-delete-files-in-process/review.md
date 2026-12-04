<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-put-and-delete-files-in-process

Verdict: accept with fixes

Checked against `Book/REVIEW.md`; `verify.py` on windows with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (the 9 cases as received passed, then all 11 with the two added here); `build.py --only`; `lint.py` (0 findings); and the Surl README, `SurlServerFiles` and `HttpRequestAnswerer` source under `.rel/p23/src`.

## Findings

1. Rubric 4: the Discussion and the claim of `nothing-to-delete` say a refused delete changes nothing, but that case's output shows only the two refusals. Fixed by adding a case (item 3).
2. Rubric 7: the Discussion said "the loosening options do not let it through" after trying two of them, and gave no reason for the `405`. Fixed (items 4 and 5).

## Minor fixes made

3. Added a missing case, `nothing-to-delete-unchanged`: after the two refused deletes, `/` and `/reports` list what they held before. `files.cs` gained the `nothing-unchanged` scenario and its header comment line.
4. Added a missing case, `client-delete-allow`: the `405` carries `Allow: GET, HEAD, PUT`. `files.cs` gained the `client-delete-allow` scenario, its header comment line, and that scenario in `loosened`.
5. `recipe.adoc`: named the two loosening options and what each does here, replaced the general "the loosening options" sentence, and reported the `Allow` field.

No existing case was changed.

## Passed

6. The Solution does what the Problem asks: put on a running server, delete, and a client that sees both. The Problem and title are enough to pick the recipe from the index.
7. The two findings of the earlier send-back are satisfied: the claim of `hidden-refused` now says "by default", with `dot-files-served` beside it, and the client's `DELETE` with loosening options on has a case and a sentence.
8. The put, delete, overwrite, folder, event, login and dot-file statements each match a case. HTTP is spelled out; the voice is right.
