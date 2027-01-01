<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: segments-download-a-file-in-parallel-ranges

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. The Discussion contradicted itself: after "a script that tests for `200` needs no change" it said such a script "will think it failed" (left from the old behaviour). Removed.
2. No case showed the ranges; added `four-ranges` (probe plus four ranges).
3. "Joins fall in the middle of a line" is true of two of three joins. "Four requests" corrected to five. Added how to stop `surl`.

## Earlier review

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `Book/AI.md`, `recipe.yml` (11 cases) and `verified.yml`; re-ran `verify.py segments-download-a-file-in-parallel-ranges` on 2026-12-11 with the newest `.rel` pins (surl 0.1.18, curl 8.23.0, Windows): verified, all 11 cases pass. No cases were changed or added.

1. Fixed (item 14). Five of the six Discussion paragraphs ran 62 to 86 words with two ideas each. Each is now split in two at its idea boundary, with no words changed: the 300-byte fixture apart from the solution; RFC 9110's strong-validator rule apart from what `surl` serves; the size downloaded apart from the first segment's status; the 1-to-64 limit apart from how the count is split; the 404 cases apart from the `-r` and `--compressed` cases. The longest paragraph is now 60 words.
2. Fixed (items 5 and 10). "four requests to a busy server are four times the work for it" said more than any case proves. It now reads "four requests to a busy server are three more than it needed", which is a plain count.
3. Not fixed, for the author (item 4). Two statements explain a result without a case of their own: the segments are fetched "in parallel" (no case shows the requests overlap in time), and `--compressed` leaves the transfer whole because compressed ranges "cannot be taken apart and decoded one by one" (the `with-compressed` case proves the outcome, not the reason). Both are what `--segments` is documented to do, so they can stand if `curl-manual` says so; otherwise cite it or soften to the outcome alone.
4. Not fixed, for the author (item 8). See Also links `segments-download-a-file-in-parallel-ranges-in-csharp` and `-from-an-agent`, which are in `editorial/plan.yml` but not written yet; `lint.py` reports both as pointing at no recipe. The links resolve once those recipes exist; until then, publishing this one leaves two dead links.
5. No finding on items 1, 2, 3, 6, 7, 9, 11, 12 and 13. The Solution is one option on an ordinary download and nothing in it serves only the test. Every option used (`--segments`, `-o`, `-s`, `-w`, `-r`, `-f`, `--compressed`, `--directory`) is said in the Discussion to do what it does here. HTTP and ETag are spelled out. The refusals (0 and 65) give the exit code and the message. The last paragraph names when not to use the recipe and links the byte-range and resume recipes instead. The case ids and claims give exact Content-Range values and byte counts, so a port could implement from them.
