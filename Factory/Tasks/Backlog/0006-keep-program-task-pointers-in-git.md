# Keep program-task pointers where git keeps them
key: program-task-pointers-in-git
kind: factory
depends: []
status: ready
## Why
Found by the first shift (0004/0005). ADR-0011 records a filed program task as `program_tasks` in the recipe's `verified.yml`, but `verified.yml` is never committed: no recipe has one in git, and CI keeps them only as an artifact. So the pointer lives only on the machine that filed the task. Another machine, or CI, files the same task again, and the program-task gate cannot pass anywhere else.
## Acceptance
- [ ] The pointer is kept in a committed file (for example `Factory/Faults.yml` beside the judgment, or a `Factory/Program-Tasks.yml` written by verify.py), and `--program-tasks` reads it there before filing
- [ ] The runner's program-task and verify gates read it there
- [ ] ADR-0011 amended, or a new decision record that supersedes its item 4, in the inbox for the author's accept
- [ ] Tested on scratch copies of both boards, as in 0002: a second run on a clean checkout files nothing
## Log
- 2026-12-02 mechanic (interactive, 0004): written from the first shift's findings.
