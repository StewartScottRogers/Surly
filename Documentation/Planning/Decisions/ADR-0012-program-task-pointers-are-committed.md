<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0012: Program-task pointers live in a committed file, Factory/Program-Tasks.yml

## Status

Accepted, 2026-12-02, by the author ("accept 0012"). Proposed the same day by the factory task `program-task-pointers-in-git` (0006), from a finding of the first unattended shift (0004). Supersedes ADR-0011 item 4; the rest of ADR-0011 stands.

## Context

ADR-0011 item 4 put the pointer to a filed program task in the recipe's `verified.yml`, as a `program_tasks` list. But `verified.yml` is never committed: no recipe has one in git, and the verify workflow keeps them only as an artifact. The pointer therefore existed only on the machine that filed the task. Any other checkout, including CI and the next lane on another machine, would see no pointer, file the same task on the Curl or Surl board again, and fail the `program-task` gate.

## Decision

1. **The pointers are `Factory/Program-Tasks.yml`, a committed file written only by `verify.py`.** It maps each recipe key to a list of `{board, id, file, filed}`, as `program_tasks` did. `verified.yml` no longer carries them.
2. **`verify.py --program-tasks` reads it before filing** and writes each pointer to it as soon as the task exists, as before. A recipe already pointed at on a board is not filed there again, on any checkout that has the commit.
3. **A verify run that finds the recipe `verified` removes its pointers** and prints which tasks the release closed. A run with `--no-write` changes nothing. CI's copy of the file is discarded with the checkout, as its `verified.yml` files are.
4. **The lane that files commits the file** with its task, so the pointer travels with the repository.

## Alternatives rejected

- **Commit `verified.yml`.** A thousand files that change on every run and every platform, and differ between machines, would bury every other change.
- **The pointer in `Faults.yml`, beside the judgment.** That file is the verifier's, written by hand with comments; a script rewriting it would lose them, and the judgment and the filing record would be edited by two hands.

## Consequences

- The runner's `program-task` and `verify` gates read `Factory/Program-Tasks.yml`.
- When verify runs on several machines at once, the pointer removals are merged like any other change to the file.
