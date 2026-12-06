<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-resume-a-ranged-download-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md items 1 to 12, with `verify.py` run on `.rel/p26` (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11, dotnet 11.0.100): verified, 5 of 5 cases pass on windows. I did not run linux or macOS.
## Fixes made (minor)
1. recipe.adoc: AWS spelled out on first use ("Amazon Web Services (AWS) Signature Version 4"); HTTPS spelled out on first use in the refusal paragraph (item 9).
2. recipe.adoc: the sentence on `FaultClose.Reset` claimed a reset "would throw away" unread bytes and that arrival "would depend on timing", with no case behind it (items 4, 5). It now says the default is not used here, that a reset can discard unread bytes, and that no case here covers it.
## Findings left for the author (no case changes made)
3. Item 7: the 403 paragraph says what happens but not why the server refuses a wrong secret (signature mismatch is the default for any account) or which option would loosen it. The cases do not cover a loosening (for example an anonymous bucket), so I did not write it; add a case first if the author wants the sentence.
4. Items 4, 6: the Discussion says `Timeout` of 30 seconds "bounds every try, the body included". No case proves it (every try finishes well within 30 seconds); it is a comment in program.cs only. Keep it as the option's meaning here, or add a case that stalls a body.
5. Item 5: "none twice" rests on the solution regex (fetched 2,000,000 for a 2,000,000-byte range, plus a match against the object); sound, but it is a sum, not a per-byte check.
6. The cut cases are [windows, linux]; macOS is excluded for a documented reason in recipe.yml. verified.yml lists windows only, so linux is unproven in this file until CI re-verifies.
## Checked and sound
- Fitness (1 to 3): Problem is the reader's, in a test, with one sentence a search would find; the Solution is the one downloader loop, with `Range` set by hand because `Curl.Api` has no range option.
- Reader (8, 10): readable alone; See Also are pointers; no exclamation marks, "simply" or "just".
- Machine (11, 12): case ids and claims are specific, with exact byte counts and event counts.
