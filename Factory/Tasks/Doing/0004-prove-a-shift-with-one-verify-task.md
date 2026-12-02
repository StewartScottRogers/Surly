# Prove a shift with one verify task
key: prove-a-shift
kind: factory
depends: [runner-runs-every-gate]
status: ready
## Why
ADR-0006 item 6: the factory proves itself before it runs small. Task 0001 was finished by other means, and `Factory/` has never run a shift. One real `verify` task, run by the runner unattended, proves the loop: the agent's brief, the gates, and the move to Done or Parked.
## Acceptance
- [ ] A `verify` task in Backlog that verifies every recipe against the current pins (`.rel/pN`) on this platform
- [ ] `python3 Factory/factory.py --once` runs it with no human input and leaves it in `Done/` or `Parked/`, with a Log the next lane can follow
- [ ] Any problem the run exposes in the runner, the brief or the policy is fixed here, or filed as a new factory task
- [ ] The run is recorded in this task's Log: the agent command, how long it took, and the outcome
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written; depends on 0003.
- 2026-12-02 mechanic (interactive, at the author's "start 0004"): started; moved to Doing so the runner does not take this task itself. Wrote 0005, the verify task the shift will run.
