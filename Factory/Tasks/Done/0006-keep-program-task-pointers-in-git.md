# Keep program-task pointers where git keeps them
key: program-task-pointers-in-git
kind: factory
depends: []
status: done
## Why
Found by the first shift (0004/0005). ADR-0011 records a filed program task as `program_tasks` in the recipe's `verified.yml`, but `verified.yml` is never committed: no recipe has one in git, and CI keeps them only as an artifact. So the pointer lives only on the machine that filed the task. Another machine, or CI, files the same task again, and the program-task gate cannot pass anywhere else.
## Acceptance
- [x] The pointer is kept in a committed file (for example `Factory/Faults.yml` beside the judgment, or a `Factory/Program-Tasks.yml` written by verify.py), and `--program-tasks` reads it there before filing
- [x] The runner's program-task and verify gates read it there
- [x] ADR-0011 amended, or a new decision record that supersedes its item 4, in the inbox for the author's accept
- [x] Tested on scratch copies of both boards, as in 0002: a second run on a clean checkout files nothing
## Log
- 2026-12-02 mechanic (interactive, 0004): written from the first shift's findings.
- 2026-12-02 mechanic (interactive, at the author's "start 0006"): done. Pointers now in the committed `Factory/Program-Tasks.yml` (`{recipe key: [{board, id, file, filed}]}`), written only by verify.py: `--program-tasks` reads it before filing and writes each pointer as soon as its task exists; a verify run that finds a recipe verified removes its pointers and prints which tasks closed (not with `--no-write`); `verified.yml` no longer carries `program_tasks`. The runner's program-task and verify gates read the file. ADR-0012 (proposed, inbox) supersedes ADR-0011 item 4; AI.md, Gates.md, Lanes.md, Faults.yml and the Factory README point at the new file. Tested on scratch copies of both boards: 11 of 11 (filed Curl BL-6248 and Surl BL-2320 on the copies; a second run on a clean checkout files nothing; the gate passes, survives the board moving its task, fails when the task is gone; passing again removes the pointers). Runner tests 16 of 16. lint and build clean; verify of one recipe against p22 passes. Real Curl and Surl boards untouched. Default taken: `Book/AI.md` changed outside the factory gate's paths, because it named `verified.yml` as where the pointer is ("Conflicting instructions": AI.md must stay true).
- 2026-12-02 author: "accept 0012". ADR-0012 accepted.
