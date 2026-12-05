<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0016: The website shows CI's verify results; verify still runs only on a re-pin

## Status

Accepted, 2026-12-05, by the author ("1.c": step 1 of the review of the AI consumption brief, with option C). Implements Proposals 4 and 13 of `Documentation/Planning/Briefs/2026-12-05-ai-agent-and-human-consumption-review.md`. Overtakes the last consequence of ADR-0005.

## Context

The website called every recipe a draft and every claim "not recorded", while CI had verified 918 of the 1,000 recipes on Windows, Linux and macOS against the released programs. `verified.yml` is never committed (see ADR-0012's context): the verify workflow keeps it as an artifact of each run. The site's build starts from a clean checkout, so it had no results. Readers and agents were told not to trust claims that had passed.

## Decision

1. **`book.yml` brings in the results.** Before `build.py`, `Book/build/verify_results.py --into-tree` finds the newest completed verify run pushed from a `verify-run/` branch whose `pins.yml` and `packages.yml` are identical to the checkout's, downloads its artifacts, and writes one merged `verified.yml` into each recipe. Nothing is committed.
2. **A result counts only for what was run.** A recipe gets the run's result only when its inputs (every file in its folder except the prose, the review and the generated files) have the same blob ids at the run's commit and now. A recipe moved to another chapter keeps its result; one edited, added or given a new program has none and shows as a draft.
3. **Merging the platforms.** A recipe is `verified` when no platform failed it, and the page names the platforms it passed on. If any platform failed it, it is `broken`, and the page says where and not to rely on it. A case is `fail` if it failed anywhere, `pass` if it passed anywhere else, and `skipped` only if every platform skipped it.
4. **The run is the evidence.** The merged file records the run's address as `evidence`; the index and each recipe's Markdown carry it.
5. **Every status sentence is generated.** The landing page's line and the opening of `llms.txt` are counted from the results by `machine.status_sentence`. The draft note under a Solution and the footer say what a draft means instead of claiming the programs are unreleased.
6. **Verify runs when it does now (option C).** Only a re-pin, a push to a `verify-run/` branch, or a manual `gh workflow run verify.yml`. Recipes the factory changes between re-pins stay drafts on the site until the next run. Rejected: a nightly run (option A) and a run on every push to master (option B), each for its CI cost.

## Consequences

- The site's status is true of each recipe as it stands, not of the book as a whole.
- On 2026-12-05 the site shows 918 verified and 82 drafts: the recipes the review shifts have changed since the 2026-12-03 run.
- GitHub keeps artifacts 90 days. A pin set with no verify run for 90 days falls back to all drafts; `gh workflow run verify.yml` renews it.
- A verify run started from the Actions tab with other refs is never used, because its pins are not the file's.
- The book's build needs `actions: read` and the `gh` CLI. A local build without them shows every recipe as a draft, which is true of that build.
