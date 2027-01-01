<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: record-replay-record-and-replay-exchanges

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. The Discussion gave the key as method and URL only; a `-d` body and a `-r` range are in it too. Fixed, with cases `body-in-key` and `range-in-key`.
2. "No timings" had no case; now "connect time of zero", case `replay-has-no-connect-time`.
3. Added how to stop `surl`.

## Earlier review

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `Book/AI.md`, `recipe.yml`, `recipe.adoc` and `verified.yml` (status verified, all 19 cases pass, surl 0.1.18 and curl 8.23.0 from pin p33, Windows only, 2026-12-11); `lint.py` run after the fixes. `verify.py` was not re-run: the fixes touch prose only, and no case was changed or added.

1. Fixed (item 4, item 12). The Discussion said the key is the SHA-256 of the method and URL "on one line"; case `record-through-connect-to` says the hashed text is that line and a line feed. The Discussion now says "on one line ended by a line feed", so a port can compute the file name from the prose as well as from the case.
2. Fixed (item 5). The `-i` paragraph said the replayed head appears "as `-i` showed them when the exchange was recorded"; no case runs `-i` on the recording run, so that comparison was unproven. It now says "as `curl` received them", which is what `what-the-file-holds` and `replay-the-head` show together.
3. Not changed, noted (item 4). "A replay reports no timings, since there was no connection" and "headers carry dates and tokens that change between runs" have no case; both cite `curl-adr-1135`, which item 5 accepts. A case such as `-w '%{time_connect}'` on a replay would turn the first into a test, if the author wants one.
4. Not changed, noted (item 8). See Also points at `record-replay-record-and-replay-exchanges-in-csharp` and `-from-an-agent`, which are planned (`editorial/plan.yml`, Backlog tasks 0467 and 0511) but not written; `lint.py` reports both as pointing at no recipe yet, and the site shows them as to come. They are pointers, not prerequisites; the recipe reads alone.
5. Passes, for the record. Fitness: the Solution is `--record` then `--replay`, nothing more; `--connect-to`, `-s`, `-S` and the `file://` reads are there only for the cases, and the Discussion says why (items 1 to 3). Every option and exit code (0, 6, 7, 22, 37) is explained as it acts here (item 6); the exit-7 refusal and its loosening, `--record` beside `--replay`, are both given (item 7). Acronyms URL, SHA-256 and HTTP are spelled out before use (item 9); no exclamation marks, "simply" or "just" (item 10). When not to use it: `--har` for timings and `surl --trace-ascii` for the request as the server saw it, both linked (item 13). Every Discussion paragraph is under 60 words (item 14).
