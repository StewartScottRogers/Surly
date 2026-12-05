<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-skip-unchanged-files-with-etags-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, sync.cs and verified.yml, with `verify.py` and `lint.py` run on 2026-12-05 on windows (dotnet 11.0.100, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8): the 6 original cases passed before the fixes, all 7 pass after them, lint has 0 findings.

## Findings

All were fixed in this review. No existing case was changed.

1. Truth: the Discussion said the entity tag is "a validator that changes whenever the file does". The tag is made from write time and length, so that is false. Fixed in recipe.adoc: the sentence now says what the tag is for, that it is not made from the content, and that a rewrite keeping time and length keeps the tag.
2. Added a missing case, `same-stamp-missed`, for finding 1: `ALPHA` over `alpha` with the clock not moved is answered `304` and the job holds the old copy. This needed a new `same-stamp` mode in sync.cs (the switch branch, the header comment line and the `showTags` list).
3. Fitness: the Solution says the job keeps the body only when the answer is `200`, but sync.cs treated every status other than `304` and `404` as a fetch, so an error reply would have overwritten the local copy. Fixed in sync.cs: `case 200` stores the body; any other status reports it and keeps the local copy. recipe.adoc says so in one sentence. No case provokes such a status.
4. Reader: the saved tags live in a dictionary in memory, which the Discussion did not say. Added that, and that a job which exits between runs has to save the tag too.
5. Truth: "a job comparing dates would fetch it again for nothing" holds only for a job that fetches when the date differs, not for one that fetches when it is newer. Narrowed. The lead sentence "The other cases are where a date would fall short" also covered the deleted file, which is not about dates; replaced with "Dates are a weaker test of change than tags."
