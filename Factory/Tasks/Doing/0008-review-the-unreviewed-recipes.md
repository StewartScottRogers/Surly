# Add a review task kind and queue the unreviewed recipes
key: review-tasks-for-unreviewed-recipes
kind: factory
depends: [separate-review-lane]
status: ready
## Why
184 recipes have never had an independent review: 172 with `Verdict: drafted, ready for review` and 12 with `Verdict: draft`. A further 18 were accepted by self-review, which the review gate refuses. ADR-0006 item 2: a recipe is `proposed` only after it passes lint, verify and review.
## Acceptance
- [ ] A `review` task kind: the runner skips the author's run and goes straight to the review lane (0007); gates are lint, verify, build and the review gate; `Policy/Gates.md`, `Done.md`, `Lanes.md` and the Factory README list it
- [ ] One `review` task per recipe whose `review.md` verdict is draft, drafted or a self-review, each with `recipe:` naming it, written by a script in `Book/build/` or `Factory/` that a planner can run again and that never writes a duplicate
- [ ] The tasks are in book order, so a shift reviews the early parts first
- [ ] One shift of `factory.py --hours 2` runs; its outcome (reviewed, accepted, sent back) is in this task's Log
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written. Counts from the `Verdict:` lines of every `review.md` on 2026-12-02.
