<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: segments-download-a-file-in-parallel-ranges-in-csharp

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. "Four ranges" and "nothing is sent" had no proof. The program now records exchanges, prints the Range headers, and counts connections after a refused count.
2. Reworded the confused "a failed segment ... is a different task" sentence; dropped "as without" from a claim.

## Earlier review

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with recipe.yml, recipe.adoc, program.cs and verified.yml (all six cases pass, verified 2026-12-11 on windows; verify.py not re-run).

1. Fixed (items 4, 5): "The response is the first segment's" had no case behind it; the cases prove only the status 206 and the body. Reworded to state the status and the body.
2. Fixed (items 4, 5): "fetches them in parallel and writes the bodies out in order" was a claim no case tests. The paragraph now says the test proves the joined body, not the parallelism.
3. Fixed (item 5): "a `404` with or without `segments`" — only the with case exists. Now "with `segments`". The `missing-file` claim in recipe.yml still says "as without"; I did not change a case. The author may wish to reword it or add a case without segments.
4. Fixed (item 14): the server paragraph (about 62 words) and the final paragraph (server stopping plus the alternatives) each held two ideas. Both split.
5. Not fixed (item 5): the `zero-segments` claim says "before anything is sent". The case shows the exception, not that nothing was sent; the Discussion's "nothing is sent" restates it. Needs a case (for example a server-side request count) or softer wording.
6. Not fixed (item 3, nit): program.cs compares by SHA-256 digest and then byte for byte; the digest adds nothing the byte comparison does not. Remove it from the program in a revision.
7. Items 1, 2, 6, 7, 8, 10, 11, 12, 13 checked: no findings. The range limit 1 to 64 is stated with its message; links name the byte-range and resume recipes for nearby problems.
