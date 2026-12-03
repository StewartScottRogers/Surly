<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0011: Program tasks come from a judgment file, are created by each board's own script, and are pointed at from verified.yml

## Status

Accepted, 2026-12-02, by the author ("accept 0011"). Proposed the same day by the factory task `program-task-writer` (0002). Carries out ADR-0006 item 3; adds one key to `verified.yml` (ADR-0005). Item 4 superseded by ADR-0012: the pointer is in `Factory/Program-Tasks.yml`, since `verified.yml` is never committed.

## Context

ADR-0006 item 3 says a recipe that fails verification through a fault in Surl or Curl becomes a task on that program's board, in that board's format, with `recipe.yml` and the failing output attached, and the recipe is marked `broken` with a pointer to the task. Three things were open. Where the lane's judgment (program or book, and which program) is written, given that `Book/AI.md` forbids editing `verified.yml` by hand and the editorial log holds only the author's decisions. How a task gets an ID on a board whose IDs are one never-reused sequence, allocated only by its script (`task-board.ps1`, "never count by hand"). And where the pointer lives so that a re-verify does not lose it.

## Decision

1. **The judgment is a file the verifier lane writes: `Factory/Faults.yml`.** One entry per recipe key: `program` (`surl`, `curl`, `both` or `book`), `reason` (required: the failing case, what the program did, and the source that agrees with the recipe, per the defaults in `Factory/Policy/Defaults.md`), and optionally a `title` and per-board `touches_surl` / `touches_curl`. The verifier role may change it (`Factory/Policy/Lanes.md`).
2. **`python3 Book/build/verify.py --program-tasks <Curl> <Surl> [key ...]` carries the judgment out and runs no cases.** For every selected recipe that is `broken`, judged `surl`, `curl` or `both`, and has no task on that board yet, it files one task per named board. `book` files nothing; that recipe gets a revision task on this board instead.
3. **Each task is created by the board's own script**, `.claude/skills/task-board/task-board.ps1 new` in the target repository, with `CLAUDE_PROJECT_DIR` set to that repository. The board allocates the ID, slug, front matter and first Log line as it does for any task. The writer then fills in the template's sections: Goal, Context (versions, platforms, date and the lane's reasoning), Acceptance criteria (the failing cases pass, and a test covers them), and Notes holding the failing output and the whole `recipe.yml` in code fences. It also appends a Log line naming the book factory. PowerShell (`pwsh`) is therefore needed on the machine that files tasks.
4. **The pointer is a `program_tasks` key in `verified.yml`**: a list of `{board, id, file, filed}`, written by verify.py (never by hand, as before). Each pointer is written as soon as its task exists, so a failure on the second board never leaves the first task unrecorded. A re-verify that still finds the recipe `broken` keeps the list. One that finds it `verified` drops it: the program's release has closed the loop. The judgment in `Faults.yml` is then stale and is deleted by the next verifier lane.

## Alternatives rejected

- **The judgment in `verified.yml`.** It is written only by verify.py and a hand edit would be overwritten on the next run.
- **The judgment on the command line** (`--fault surl <key>`). It leaves no record of the reasoning for the next lane, and it does not scale to a release that breaks many recipes.
- **Counting the next ID in Python.** The boards say never to. Their script also checks things this writer would duplicate (template, slug, dependencies) and would drift from.

## Consequences

- The `program-task` gate in `Factory/Policy/Gates.md` can be checked by reading `verified.yml`: the task file named there exists on the board.
- The writer adds untracked files to the other repositories' `Tasks/Backlog`. Those boards' own sessions commit them; this repository never commits to them. Until the boards migrate into `Factory/` (ADR-0006 item 5), that hand-off is the only coupling.
- A task created with no `touches` runs alone on its board. A lane that knows the project gives `touches_<board>` so the task can run beside others.
