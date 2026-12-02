# Verify the book against the p22 pins on Windows
key: verify-p22-windows
kind: verify
depends: []
status: ready
## Why
ADR-0006 item 6 and task 0004: the first shift the runner runs unattended. Every recipe is verified against the current pins (Surl v0.1.15, Curl v0.4.0-preview.8, built in `.rel/p22`) on this platform, so `verified.yml` is current and every broken recipe has a task.
## Acceptance
- [ ] In Bash: `source .rel/p22/env.sh`, then `python3 Book/build/verify.py -j 8 --retry-broken 1 -q` over every recipe, writing `verified.yml`
- [ ] Every recipe that is still `broken` is judged in `Factory/Faults.yml` by the defaults in `Policy/Defaults.md` ("A failing case: program or book", "Which program a fault belongs to"); a `book` judgment gets a revision task in `Factory/Tasks/Backlog/` with `recipe:` naming it
- [ ] Program tasks are not filed on the Curl or Surl boards in this run: list them in the Log as what `verify.py --program-tasks ../Curl ../Surl` would file, so the author sees the first ones before the factory writes to another repository
- [ ] `python3 Book/build/build.py` clean
- [ ] The Log gives the counts (verified, broken, flaky) and how long verify took
## Log
- 2026-12-02 planner (interactive, for 0004): written.
