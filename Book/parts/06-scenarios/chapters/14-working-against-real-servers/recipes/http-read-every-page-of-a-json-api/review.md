<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-read-every-page-of-a-json-api

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, and a throwaway server that probed the unchanged `walk.sh`. After the fixes, `lint.py` reported 0 findings, `verify.py http-read-every-page-of-a-json-api` reported `verified` with surl 0.1.18 and Curl (curl 8.23.0) on Windows only, and `build.py` completed. Linux and macOS have not run.

No existing case was changed. Six cases were added: `brackets-in-link`, `comma-in-link`, `unquoted-rel-ends-early`, `other-scheme-not-followed`, `object-page-stops`, `non-ascii-kept`.

1. Fixed. A page that was a JSON object printed its key names as the list, with exit 0. `walk.sh` now exits 1 and prints nothing. Case `object-page-stops`.
2. Fixed. On Windows a non-ASCII letter came out corrupted (`é` as `Ã©`), with exit 0, because Python read the pages in the local code page. It now reads bytes. Case `non-ascii-kept`.
3. Fixed. A next link with `[ ]`, such as `page[size]=2`, failed: `curl` read it as a range and exited 3, which the script also uses for "not following". `walk.sh` now passes `-g`, added to `curl-options`. Case `brackets-in-link`.
4. Fixed. A comma inside a next address ended the walk after page 1 with exit 0. The script now splits the header before each `<`, not at commas. Case `comma-in-link`.
5. Fixed. The Discussion did not say that `rel=next` without quotes yields a partial list with exit 0 (items 4 and 5). It does now. Case `unquoted-rel-ends-early`.
6. Added. "Same scheme" had no case (item 4). Case `other-scheme-not-followed`.
7. Fixed. "API" was not spelled out in the Problem (item 9), and `-u` was not explained with the other options (item 6). The new mention of ASCII is spelled out too.
8. Fixed, in support of the cases above. `api-server.py` has six new addresses, and sends `Content-Length` in bytes instead of characters. The Discussion's "last line of the script" now says "the Python at the end of the script".
9. Left as it is. The script's exit codes 1, 3 and 4 can also be `curl`'s own, because it passes `curl`'s code through. The message on standard error tells them apart: `walk:` or `curl:`. Renumbering would change existing cases.
