# Prove a shift with one verify task
key: prove-a-shift
kind: factory
depends: [runner-runs-every-gate]
status: done
## Why
ADR-0006 item 6: the factory proves itself before it runs small. Task 0001 was finished by other means, and `Factory/` has never run a shift. One real `verify` task, run by the runner unattended, proves the loop: the agent's brief, the gates, and the move to Done or Parked.
## Acceptance
- [x] A `verify` task in Backlog that verifies every recipe against the current pins (`.rel/pN`) on this platform
- [x] `python3 Factory/factory.py --once` runs it with no human input and leaves it in `Done/` or `Parked/`, with a Log the next lane can follow
- [x] Any problem the run exposes in the runner, the brief or the policy is fixed here, or filed as a new factory task
- [x] The run is recorded in this task's Log: the agent command, how long it took, and the outcome
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written; depends on 0003.
- 2026-12-02 mechanic (interactive, at the author's "start 0004"): started; moved to Doing so the runner does not take this task itself. Wrote 0005, the verify task the shift will run.
- 2026-12-02 mechanic (interactive): done. `python3 Factory/factory.py --once` ran 0005 unattended, 15:39 to 17:00 (81 min), agent `claude -p --permission-mode bypassPermissions`: no human input, gates passed, 0005 in Done. Verify against p22 on Windows: 1000 verified, 0 broken, 3 flaky (passed on retry), 62 min at -j 8; build clean; `Faults.yml` stays empty. Exposed and fixed here: the lane did not tick its Acceptance boxes, and its first verify was killed by its runtime's 10-minute command limit (it recovered by itself); the brief now asks for both. Exposed and filed: `verified.yml` is never committed, so ADR-0011's `program_tasks` pointer exists only on the filing machine (0006). Not filed, offered to the author: the three flaky recipes (`ftp-find-which-account-uploaded-a-file`, `https-fall-back-when-http3-is-missing-from-an-agent`, `http-download-many-files-in-parallel-in-csharp`) are timing-sensitive under parallel load.
