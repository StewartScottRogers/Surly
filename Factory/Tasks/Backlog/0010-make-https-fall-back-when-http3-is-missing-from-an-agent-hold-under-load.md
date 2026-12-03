# Make https-fall-back-when-http3-is-missing-from-an-agent pass under parallel load
key: steady-https-fall-back-when-http3-is-missing-from-an-agent
kind: revision
recipe: https-fall-back-when-http3-is-missing-from-an-agent
depends: [separate-review-lane]
status: ready
## Why
The first unattended shift (0005, verify against p22 on Windows at `-j 8`) found this recipe flaky: case `swallowed-falls-back` lacked its last output line ("QUIC packets the TFTP listener took as exchanges: some"): a race on a UDP port under parallel load. It passed on retry, but CI also runs recipes side by side, and a flaky claim makes every release look broken.
## Acceptance
- [ ] The cause is found and fixed in the recipe (a wait on readiness rather than on time, a limit set for the case, or a claim narrowed to what holds), not by lengthening a timeout alone
- [ ] `verify.py -j 8 https-fall-back-when-http3-is-missing-from-an-agent` passes 10 runs in a row while other recipes run beside it (for example with `--shard` over the rest of its chapter)
- [ ] The claim the case proves is unchanged, or the change is in `review.md`
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written from 0005's Log.
