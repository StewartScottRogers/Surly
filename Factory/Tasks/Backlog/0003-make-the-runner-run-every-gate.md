# Make the runner run every gate
key: runner-runs-every-gate
kind: factory
depends: []
status: ready
## Why
ADR-0006 items 4 and 6: the runner and its gates must work before the factory can run a shift. Today `Factory/factory.py` moves a task into `Tasks/Doing/`, which does not exist (git keeps no empty folders), so it fails on its first task. A failing task returns to Backlog still `ready`, so it is retried for the rest of the shift. Its `GATES` table covers less than `Policy/Gates.md`.
## Acceptance
- [ ] The runner creates `Tasks/Doing/` and `Tasks/Parked/` if they are missing
- [ ] A task that fails its gates twice is moved to `Parked/` with `status: parked` and the reason in its Log, and the lane takes the next ready task
- [ ] recipe and revision: the runner also runs `verify.py <key>` (the result is recorded whatever it is) and requires a `review.md` beside the recipe with verdict `accept`
- [ ] program-task: every `program_tasks` entry in the recipe's `verified.yml` names a task file that exists on its board (ADR-0011)
- [ ] verify: every `broken` recipe has either a fix task on this board or a `program_tasks` pointer
- [ ] factory: the change touches only `Factory/` and `Book/build/`, and every task file still parses
- [ ] Gates that `Policy/Gates.md` lists and the runner does not check are named in Gates.md as checked by the review lane, so the two files agree
- [ ] Tested on a scratch copy of the board with a passing task, a failing one and a parked one; lint, verify and build still run on the existing recipes
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written from the gap between `factory.py` and `Policy/Gates.md`.
