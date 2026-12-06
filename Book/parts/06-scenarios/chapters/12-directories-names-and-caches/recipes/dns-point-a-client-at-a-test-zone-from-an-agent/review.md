<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-point-a-client-at-a-test-zone-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, point-at-zone.cs and verified.yml (verified 2026-12-06, windows, surl-mcp 0.1.16, curl-mcp 0.4.0.0: 5 of 5 cases pass); I did not re-run verify.py.

1. Fix (acronyms, rubric 9): SOA, NS, A, TTL and JSON were not spelled out in the Discussion; now spelled on first use.
2. Fix (truth, rubric 4/5): the closing advice "check the trust before the zone" had no case behind it. The before-seed and untrusted cases print the identical line, so it now says that, and that an agent must check both zone (`read_zone`) and trust. The "60" remark now cites curl-manual rather than stating it unsupported.
3. Fitness: the Problem is the reader's, the Solution is the minimal set of options (`--max-time` is a guard and is explained; `-s -S` explained). No option exists only to pass.
4. Every Discussion claim maps to a case: solution, before-seed, not-in-zone, untrusted, read-back. The statements that DoH is Transport Layer Security from the first byte and one `/dns-query` resource are restatements of the program's setup rather than cases of their own; acceptable, as the solution case fails if either is wrong.
5. No refusal by the server needs a loosening option; the failures are the client's lookups, and the Discussion says what each means. The Surl console recipe's `--doh-insecure` alternative is correctly left to that recipe.
6. Previous review.md was the author's self-review; replaced.
