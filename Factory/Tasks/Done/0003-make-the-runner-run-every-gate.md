# Make the runner run every gate
key: runner-runs-every-gate
kind: factory
depends: []
status: done
## Why
ADR-0006 items 4 and 6: the runner and its gates must work before the factory can run a shift. Today `Factory/factory.py` moves a task into `Tasks/Doing/`, which does not exist (git keeps no empty folders), so it fails on its first task. A failing task returns to Backlog still `ready`, so it is retried for the rest of the shift. Its `GATES` table covers less than `Policy/Gates.md`.
## Acceptance
- [x] The runner creates `Tasks/Doing/` and `Tasks/Parked/` if they are missing
- [x] A task that fails its gates twice is moved to `Parked/` with `status: parked` and the reason in its Log, and the lane takes the next ready task
- [x] recipe and revision: the runner also runs `verify.py <key>` (the result is recorded whatever it is) and requires a `review.md` beside the recipe with verdict `accept`
- [x] program-task: every `program_tasks` entry in the recipe's `verified.yml` names a task file that exists on its board (ADR-0011)
- [x] verify: every `broken` recipe has either a fix task on this board or a `program_tasks` pointer
- [x] factory: the change touches only `Factory/` and `Book/build/`, and every task file still parses
- [x] Gates that `Policy/Gates.md` lists and the runner does not check are named in Gates.md as checked by the review lane, so the two files agree
- [x] Tested on a scratch copy of the board with a passing task, a failing one and a parked one; lint, verify and build still run on the existing recipes
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written from the gap between `factory.py` and `Policy/Gates.md`.
- 2026-12-02 mechanic (interactive, at the author's "start 0003"): done. `factory.py`: creates `Doing/` and `Parked/`; parks a task after `tries` (2) failures with `status: parked`; gates are functions per kind: recipe and revision run lint, `verify.py <recipe>` (logged whatever it says), build and a `review.md` verdict of accept that is not a self-review; program-task checks each `program_tasks` file on its board (found by name in any `Tasks/` folder, since boards move tasks), with board paths in `factory.yml` `boards`; verify checks every recipe has a `verified.yml` dated since the task started on this platform and every broken one has a program task or an open task naming it; factory checks the change scope against `git status` before and after, and that every task file parses. An agent that overruns is a failure, not a crash. Found and fixed: the brief went to the agent in the Windows code page and failed on the arrows in `Defaults.md`; every subprocess is now UTF-8. Tested on a scratch board: 16 of 16 (pass to Done, fail twice to Parked, dependency on a parked task waits, scope violation, bad task file, review verdicts, board lookup, verify gate, real board parses). lint and build clean; verify of two recipes against p22 passes. Defaults taken: a task names its recipe with an optional `recipe:` line, else its key (README task format); the factory gate's allowed paths widened to match `Lanes.md` (inbox). Gates.md now names the gates left to the review lane.
