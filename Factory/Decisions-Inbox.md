# Decisions inbox

Questions the factory took a default on, for the author to answer whenever he likes. Answer by writing a line under the question; the planner turns each answer into a revision task and moves the question to Answered. An unanswered question never stops anything.

## Open

(none)

## Answered

- **program-task-pointers-in-git (0006), ADR-0012:** accept? Program-task pointers move from `verified.yml` (never committed, so known only to the machine that filed) to the committed `Factory/Program-Tasks.yml`, written only by `verify.py`; a pointer is removed when its recipe passes again. Default taken: proposed as written.
  - 2026-12-02 author: "accept 0012". ADR-0012 accepted as written; no revision task needed.
- **runner-runs-every-gate (0003), Gates.md:** the factory gate said a factory task may change only `Factory/` and `Book/build/`, but `Lanes.md` lets the mechanic change the templates and decision records, and the same gate asks for a decision record. Default taken: the gate now also allows `Book/templates/` and `Documentation/Planning/Decisions/` ("Conflicting instructions": the two policy files agree with the wider reading). Keep it?
  - 2026-12-02 author: "keep". The factory gate keeps the wider paths; no revision task needed.
- **program-task-writer (0002), ADR-0011:** accept the design? A verifier lane's judgment goes in `Factory/Faults.yml`; `verify.py --program-tasks <Curl> <Surl>` files each task with the board's own `task-board.ps1 new` and records it as `program_tasks` in `verified.yml`. Default taken: proposed as written.
  - 2026-12-02 author: "accept 0011". ADR-0011 accepted as written; no revision task needed.
