<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: cache-dir-reuse-downloads-from-a-disk-cache

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc` and `verified.yml`, with `lint.py` passing and a fresh `verify.py cache-dir-reuse-downloads-from-a-disk-cache` run on Windows against the p33 pins (Surl 0.1.18, Curl v0.4.0-preview.17): verified, all 15 cases pass.

1. Item 9, fixed. "RFC 9111" was not spelled out. It now reads "Request for Comments (RFC) 9111", as in the book's other recipes.
2. Item 9, fixed. "SHA-256" was not spelled out. It now reads "Secure Hash Algorithm 256 (SHA-256)".
3. Item 5, no change. "A `HEAD` request (`-I`) goes to the server every time" rests on one case (`head-passes-through`, one request) and the citation `curl-adr-1069`. The citation covers "every time", so it stands.
4. Item 8, no change. The See Also links to the C# and agent siblings point at recipes not yet written. They are planned in `editorial/plan.yml` and on the backlog (task 0451 and its pair), so the site shows them as to come. Lint warns but passes.
5. Items 1 to 3, 6, 7 and 10 to 14 pass. The Solution solves the stated Problem with one option. Every option used (`--cache-dir`, `-H`, `-I`, `-o`, `-s`, `-S`, `-v`, `-w`) is explained as it is used here. The refusal of a folder under a file gives its reason and its exit code. The wrong-choice paragraph names `http-skip-unchanged-files-with-etags` and links to it. Every Discussion paragraph is 61 words or fewer. Each claim has a case or a citation. No cases were added or changed.
