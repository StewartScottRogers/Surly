# Write the program-task writer
key: program-task-writer
kind: factory
depends: []
status: done
## Why
ADR-0006 item 3: a failing recipe judged the program's fault becomes a task on the Curl or Surl board in that board's format, with recipe.yml and the failing output attached.
## Acceptance
- [x] Book/build/verify.py gains --program-tasks <path-to-Curl> <path-to-Surl>, which writes one task per broken recipe judged the program's fault, in that board's Tasks/README.md format
- [x] verified.yml records the pointer
- [x] A decision record if the verified.yml schema changes
## Log
- 2026-12-02 mechanic (interactive, at the author's "start 0002"): done. `Book/build/program_tasks.py`; `verify.py --program-tasks <Curl> <Surl> [key ...]` runs no cases, reads the verifier's judgment from the new `Factory/Faults.yml`, creates each task with the board's own `task-board.ps1 new` (so the board allocates the ID), fills Goal, Context, Acceptance criteria and Notes (failing output and the whole `recipe.yml`), and records `program_tasks` in `verified.yml`, which a re-verify keeps while broken and drops once verified. ADR-0011; Lanes.md lets the verifier write `Faults.yml`. Tested on scratch copies of both boards (Curl BL-6188, Surl BL-2302 filed, both listed ready by each board's `status`; a second run files nothing), never on the real boards. lint clean; verify still passes on existing recipes (p22 pins); build run. Defaults taken: the judgment lives in `Factory/Faults.yml`, because `AI.md` forbids hand edits to `verified.yml` and the editorial log is the author's; ADR-0011 is proposed and in the inbox for his accept.
- 2026-12-02 author: "accept 0011". ADR-0011 accepted.
