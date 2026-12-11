<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: plugin-protocol-teach-curl-a-new-scheme

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `Book/AI.md`, the bibliography keys it cites, and a run of `verify.py plugin-protocol-teach-curl-a-new-scheme` on Windows with Surl 0.1.18 and Curl 0.4.0-preview.17 (`.rel/p33`): all 12 cases pass, the two added below included. `lint.py` passes; its only notes for this recipe are the See Also pointers to the C# and agent recipes, which are planned and show as to come.

1. Item 4 and 5, fixed, two cases added. The Discussion said `curl` "refuses what it cannot hand over rather than drop it quietly". A probe showed that is not so in general: `-H` (and `-A`) are dropped quietly and the transfer succeeds. Added the case `headers-are-dropped-quietly` (exit 0, body unchanged) and `-H` to `curl-options`; narrowed the sentence to the two options it does refuse, and added a short paragraph saying other options, such as `-H`, are dropped quietly.
2. Item 4, fixed, case added. "A helper that wants a user name reads it from the URL" had no case. Added `user-name-in-the-url-reaches-the-helper` (`vault://alice@…`, exit 0, body unchanged), and the sentence now says the user name in the URL is not refused and reaches the helper with the URL.
3. Item 5, fixed. "`CURL_EXTENSIONS=0` turns every extended protocol off": the case proves it for `vault://` only. Now "turns the extended protocols off".
4. Item 2, fixed. The Problem named the solution's mechanism (`curl-proto-<scheme>` on `PATH`), which a reader with the problem does not yet know to search for. Now: "by handing those URLs to a helper program of your own."
5. Item 9, fixed. RFC was not spelled out: now "Request for Comments (RFC) 3986".
6. Item 14, fixed. Seven Discussion paragraphs ran 66 to 94 words. Split each at an idea boundary; every paragraph is now 60 words or fewer. No wording changed in the splits.
7. Items 1, 3, 6, 7, 8, 10, 11, 12, 13: no finding. The Solution fetches and the upload cases show the other half of the Problem; `-s`, `-S`, `-T`, `-d`, `-u`, `-x`, `--noproxy` and the three `surl` options are each explained as used here; the refusals of `-u`, `-x` and cmd.exe metacharacters say why and name `--noproxy "*"` as the loosening; the closing paragraph names when this is the wrong recipe and links `surl-serve-your-own-protocol-in-process`.

No existing case was changed.
