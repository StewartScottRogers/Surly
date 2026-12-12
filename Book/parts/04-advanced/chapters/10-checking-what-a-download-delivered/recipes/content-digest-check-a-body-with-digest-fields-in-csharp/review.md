<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: content-digest-check-a-body-with-digest-fields-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml (all 15 cases pass on Windows, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19); lint reports nothing for this recipe. I did not re-run verify.py.

Minor fixes I made, all in recipe.adoc, no case touched:

1. Item 9: "API" was used in the Solution before it was spelled out. The spelling-out "application programming interface (API)" now stands in the Solution, and the Discussion says "the API".
2. Item 14: the paragraph beginning "So the API in this recipe is `DigestApi`" ran to about 70 words and held two ideas (what the API is; what it answers to POST and GET). Split into two paragraphs.
3. Items 4 and 5: "Every request asks for the server's digests" was wider than the cases: `request-fields` proves it for one POST with a body only. Now "The request asks for the server's digests".

Findings left as they are:

4. Items 1 to 3 pass. The Solution is the one option the task needs, and the Problem is the reader's. The Problem does not say the Content-Digest is added by the option, but the title and Solution make that plain.
5. Items 4 to 7 pass. Each Discussion claim traces to a case or a cited RFC. The refusal's cause (checked only when the stream ends, thrown from the body read, code 56) is covered by `changed-body-refused` and `changed-body-already-read`; the option as the switch is covered by `unchecked-without-the-option`.
6. Item 12, a possible added case, not added: whether a GET (no body) still sends the Want-Content-Digest and Want-Repr-Digest fields is untested. The Discussion no longer claims it.
7. Item 13 passes: it names the limit (a digest proves no sender) and points to the checksum recipe for a digest published elsewhere.
8. Provenance for the author: the header of recipe.yml says only Windows outputs have been run, and verified.yml lists only windows, so this recipe is not yet verified on Linux and macOS. The API under test is a stand-in (`DigestApi`) because Surl.Api 0.1.18 sends no digest fields; that is stated openly in the prose.
