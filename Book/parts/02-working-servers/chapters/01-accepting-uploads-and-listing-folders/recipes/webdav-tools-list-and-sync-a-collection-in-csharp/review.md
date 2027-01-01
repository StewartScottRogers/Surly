<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-list-and-sync-a-collection-in-csharp

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run. The stand-in cases need `python3` on PATH; here it was a copy of python.exe in a temporary environment.

1. "The other entries are copied" was unproven; the stand-in now lists `kept.txt` and the test asserts it.

## Earlier review

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, verified.yml (verified 2026-12-11 on Windows, all nine cases pass) and the test program's use of the stream, cleanup and free port. I did not re-run verify.py. Lint reports 26 findings elsewhere in the book, none for this recipe.

1. Item 14 (fixed): six Discussion paragraphs ran past 60 words. I split them: the `CurlClient`/`CurlRequest` paragraph, the test-class paragraph (class set-up, then the first test), the sync paragraph (current / replaced / kept extra file), the exit-code paragraph (the code `2` sentence now follows on its own line) and the stand-in server paragraph (what it is, what it serves, what it claims).
2. Item 4 (fixed): the Discussion said the feature judges a file by length and last-modified time. Only the length case is tested. The sentence now says the tests changed only the length. "Never deletes" became "did not delete it", which is what the case proved.
3. Item 7 (fixed): the escaping-path refusal gave no reason. It now says why (a listing cannot make the program write outside the folder it was given) and that no option tested loosens it. No loosening option has a case, so none is named.
4. Item 4 (fixed, wording): "The program reads it as a stream" became "The test reads it as a stream", since it is the test that reads `response.Body`.
5. Item 1 (left, for the author): the title and Solution say "Listing and Syncing", but the Problem mentions only mirroring and checking the copy. Listing appears only in the Discussion. Adding "and lists its entries" to the Problem would match the title. This is a wording choice, so I did not change the Problem.
6. Items 5, 6, 9, 10, 11, 12, 13 pass: options `webdav-sync` and `webdav-list` are explained as used here; acronyms are spelled out on first use; the voice is plain; nothing claimed beyond the nine cases; the shell and agent recipes, `http-list-a-directory` and `http-accept-uploads` are named for nearby problems.

No case was changed or added.
