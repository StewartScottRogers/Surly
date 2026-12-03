# Run a separate review lane after the author's run
key: separate-review-lane
kind: factory
depends: []
status: done
## Why
ADR-0006 item 4 and `Policy/Lanes.md`: a reviewer is always a fresh run that has not seen the author's run. `factory.py` starts one agent per task, so a recipe or revision task can only pass its `review.md` gate if something outside the runner writes the review. No recipe task can finish unattended.
## Acceptance
- [x] For recipe, revision and review tasks, once the author's run passes lint, verify and build, the runner starts a second, fresh run as `reviewer`, with a brief naming the recipe, `Book/REVIEW.md` and the reviewer's limits from `Lanes.md`, and not the author's output
- [x] The reviewer writes `review.md` beside the recipe with a `Verdict:` line, then the review gate runs; a verdict other than accept fails the task with the reviewer's findings in its Log, so the next author run sees them
- [x] The runner records in the task's Log that the review was a separate run (lane, start and end time)
- [x] Tested on a scratch board with fake agent commands: accept goes to Done, needs-work goes back to Backlog with the findings, a reviewer that fails to write `review.md` fails the gate
- [x] `Gates.md` no longer leaves "the reviewer did not write the recipe" to the review lane
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written.
- 2026-12-02 mechanic (interactive, at the author's "start 0007"): done. The review lane is a gate in `factory.py`: for recipe, revision and review tasks, after lint, verify and build pass, `review_lane` starts a fresh run (`factory.yml` `reviewer`, default the `agent`) whose brief is the recipe's path, `Book/REVIEW.md` and `Lanes.md`, never the task file or the author's output; it must write `review.md` (checked by content hash) and the Log records its start, end and exit. A verdict other than accept fails the task with the findings in its Log. If the reviewer changed anything in the recipe besides `review.md`, lint, verify and build run again (`after_review`). A `review` task skips the author run (0008 writes its policy). Tested with stand-in agents on a scratch copy of a recipe: 10 of 10 (accept to Done; send back to Backlog with findings; no review.md fails; a reviewer fix reruns the gates; review task has no author run; a failed author run starts no review; the brief has no task text). Earlier suites 16 of 16 and 11 of 11. Gates.md, Lanes.md and the README describe the lane. Not yet run with a real agent: 0008's first shift does that.
