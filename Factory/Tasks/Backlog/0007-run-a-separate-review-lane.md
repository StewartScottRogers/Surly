# Run a separate review lane after the author's run
key: separate-review-lane
kind: factory
depends: []
status: ready
## Why
ADR-0006 item 4 and `Policy/Lanes.md`: a reviewer is always a fresh run that has not seen the author's run. `factory.py` starts one agent per task, so a recipe or revision task can only pass its `review.md` gate if something outside the runner writes the review. No recipe task can finish unattended.
## Acceptance
- [ ] For recipe, revision and review tasks, once the author's run passes lint, verify and build, the runner starts a second, fresh run as `reviewer`, with a brief naming the recipe, `Book/REVIEW.md` and the reviewer's limits from `Lanes.md`, and not the author's output
- [ ] The reviewer writes `review.md` beside the recipe with a `Verdict:` line, then the review gate runs; a verdict other than accept fails the task with the reviewer's findings in its Log, so the next author run sees them
- [ ] The runner records in the task's Log that the review was a separate run (lane, start and end time)
- [ ] Tested on a scratch board with fake agent commands: accept goes to Done, needs-work goes back to Backlog with the findings, a reviewer that fails to write `review.md` fails the gate
- [ ] `Gates.md` no longer leaves "the reviewer did not write the recipe" to the review lane
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written.
