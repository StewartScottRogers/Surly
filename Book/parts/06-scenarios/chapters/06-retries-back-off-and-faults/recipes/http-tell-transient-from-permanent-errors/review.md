<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-tell-transient-from-permanent-errors

Verdict: accept with fixes

Checked against: Book/REVIEW.md; `recipe.yml`, `recipe.adoc`, `verified.yml` (surl 0.1.16, curl 8.22.0, windows, 2026-12-05); `python3 Book/build/verify.py http-tell-transient-from-permanent-errors` with the `.rel/p23` programs (verified, exit 0); the `--retry` entry of that `curl --manual`.

## Findings

1. Fixed: the Discussion's list of HTTP statuses `curl` treats as transient left out `522` and `524`, which the manual of the verified `curl` includes. Added both.
2. Fixed: the Solution sentence led the reader to expect every path to be fetched in the block under it, which fetches only `/report.txt`. It now says so and points to the checked claims for the rest.
3. Fixed: "every failure becomes worth a retry" under `--retry-all-errors` is wider than its two cases (a `404` and a `503`). Added the `curl-manual` citation.
4. Not changed: the one-second wait from `--retry-delay 1` is stated in the `solution` claim and the Discussion, but no case measures time. It restates the manual.
5. Not changed: of the transient statuses, only `500` and `503` have cases. The others, `429` among them, rest on the citation.
6. Not changed, note for a port: the cases depend on their order. The `times=1` rules are spent once, and the log counts hold only before the two `--retry-all-errors` cases run. `server-saw-one-for-404` counts two paths together; it means one each only alongside `not-found-is-final` and `forbidden-is-final`.

No cases added or changed.
