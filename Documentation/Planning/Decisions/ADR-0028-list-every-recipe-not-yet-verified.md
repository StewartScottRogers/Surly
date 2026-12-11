<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0028: List every recipe not yet verified, and why, on the command line and the website

## Status

Accepted, 2026-12-11, at the author's request ("I need a way to list and find all the unverified recipes in the book", then "do all of it"). Extends ADR-0016.

## Context

ADR-0016 brings the newest CI verify run made with the current pins into every website build: `verify_results.py` merges each recipe's per-platform `verified.yml` files into one status. That status answers "did it pass where it ran", not "is it verified". Four things stayed hidden:

- A recipe whose shard stopped early on one platform still showed as verified, on the platforms it reached.
- A recipe that passed only on a retry (`verify.py --retry-broken`) showed as verified, with nothing to say it was flaky.
- Nothing listed the recipes that are not verified. The front page gave a count; finding which ones meant reading 24 job logs.
- A recipe planned but not written, or written but not yet accepted by the author, was in a different tool (`plan.py status`), with counts only.

On 2026-12-11 the first CI run on Curl v0.4.0-preview.19 broke 43 recipes across the platforms, and 141 others had no macOS result because a shard was cancelled. Telling them apart took an hour by hand.

## Decision

1. **`verify_results.py` also writes `generated/verification.json`.** For the run it found, and for every recipe on disk, it records whether the recipe ran unchanged (`ran`), changed since (`changed`) or is newer (`new`), and what each platform gave: `verified`, `flaky` or `broken`, read from each shard's `verify.log`. With no run for the current pins it writes `"run": null`. It is generated, so it is not committed (ADR-0012 still holds for `verified.yml`).
2. **`build/verified.py` lists every planned recipe that is not fully verified, with each reason.** Fully verified means: the run ran it unchanged on Linux, macOS and Windows, and every case passed on each. The reasons are `not-written`, `not-accepted`, `no-run`, `changed`, `new`, `broken-<os>`, `flaky-<os>`, `not-run-<os>`, and `broken-here` (this machine's last `verify.py`). It filters by part, chapter, protocol, surface, reason and key, prints a table, totals or JSON lines, and always exits 0: it is a list, not a gate.
3. **The website has a Verification page,** `verification.html`, made by `site.py` from the same rows: the totals by reason, then a table with a filter box. The front page links it after the two appendices, with the count verified on all three platforms.

## Alternatives rejected

- **Commit a record of each CI run** (`Book/verification.yml`, written by a script from the run's artifacts). Tried first, the same day. It duplicated what ADR-0016 already fetches at every website build, and it would go stale between a re-pin and the next recording, a second truth beside the site's.
- **Change what the front page counts as verified** to the three-platform rule. The status sentence (ADR-0016) names the platforms it counts; the Verification page gives the stricter count beside it, so neither hides the other.
- **Make `verified.py` a gate.** The book is never fully verified while recipes are being written; a gate that always fails is ignored.
