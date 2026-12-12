<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-resume-a-broken-upload-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, recipe.yml (7 cases), recipe.adoc, verified.yml (verified on Windows only, Curl.Api 0.4.0-preview.20) and program.cs; verify.py not re-run.

1. Fixed (item 14): three Discussion paragraphs ran past 60 words (the `ExtensionOptions` one, the stand-in one, the log one). Each split in two at its idea boundary; no wording changed.
2. Fixed (item 9): "HTTP/2 or HTTP/3" used HTTP unexpanded. Now "Hypertext Transfer Protocol (HTTP) version 2 or 3". `API` in `Curl.Api` is a package name, left as is.
3. Item 4, not changed: the HTTP/2 and HTTP/3 sentence has no case; it rests on the citation <<curl-adr-1398>>, which item 5 allows. A later round could add a case if a stand-in can speak HTTP/2.
4. Item 4, not changed: "`CurlClient.Create` wires in the extensions" is shown by the solution case working, with no case of its own. Acceptable.
5. Item 13, not changed: the closing paragraph says when to use the recipe and points at the console and plain-upload recipes; it does not say that a test needing only a plain upload should skip it. Optional.
6. Items 1 to 3, 6, 7, 11, 12: Problem and Solution match; `resumable-upload` is explained as used; refusals (no Location, misspelt option, plain upload, surl) each have a case and the surl one honestly says it proves only the exit. Cases are specific, with exact server logs, so a port could implement from them.
7. Voice (item 10): no exclamation marks, "simply" or "just".
