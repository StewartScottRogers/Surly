<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: file-read-a-local-file-with-curl-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md and Book/AI.md, reading recipe.yml, recipe.adoc, program.cs and verified.yml (all four cases pass on windows, dated 2026-12-09, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.15). I did not re-run verify.py.

1. Minor fix (rubric 9): "URL" was not spelled out in the Problem. Now "Uniform Resource Locator (URL)" on first use.
2. Minor fix (rubric 5): "gives the absolute `file://` form on every platform" was verified on windows only. Dropped "on every platform".
3. Minor fix (rubric 4): the claim that `file://data/hello.txt` reads `data` as a host name has no case. Cut to what the `relative-refused` case proves: the URL is refused as malformed, code 3.
4. Minor fix (rubric 5): "nothing else reports them" had no case. Replaced with a plain statement that the test program catches the exception and prints the codes.
5. Note, no change: only the `windows` platform is verified so far; the other two platforms need a verify run before `published`.
6. Note, no change: fitness (1-3), voice (10) and machine specificity (11-12) are fine. The two failure cases and the `server` case match their claims. No cases were added or changed.
