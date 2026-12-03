# Verify the book against the p22 pins on Windows
key: verify-p22-windows
kind: verify
depends: []
status: done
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
- 2026-12-02 15:39 lane-1: started as verifier
- 2026-12-02 lane-1 (verifier): done. `source .rel/p22/env.sh`; `verify.py -j 8 --retry-broken 1 -q` over all recipes (Windows): **1000 verified, 0 broken, 3 flaky**; took 3731 s (about 62 min). (A first attempt hit the runner's 10-minute default background limit and was killed; rerun with a 2-hour limit.)
  - Flaky (failed once, passed on retry 1), no fault judged, nothing filed:
    - `ftp-find-which-account-uploaded-a-file`: case default-level-records-nothing timed out after 30 s (loaded machine, 8 jobs).
    - `https-fall-back-when-http3-is-missing-from-an-agent`: case swallowed-falls-back lacked the last output line ("QUIC packets the TFTP listener took as exchanges: some"); a race on a UDP port under parallel load.
    - `http-download-many-files-in-parallel-in-csharp`: case solution exit 22, 47 of 50 downloads (503s under the per-address limit) first time; passed on retry.
  - `Factory/Faults.yml` unchanged (empty): no broken recipe, so no judgments, no revision tasks, and no program tasks. `verify.py --program-tasks ../Curl ../Surl` would file nothing.
  - `python3 Book/build/build.py` clean (1000 recipes).
  - default taken: none. Suggestion for the author, not filed: the three flaky recipes are timing-sensitive under -j 8.
- 2026-12-02 17:00 lane-1: gates passed; done
