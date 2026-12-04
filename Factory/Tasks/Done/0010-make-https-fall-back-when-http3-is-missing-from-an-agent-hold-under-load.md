# Make https-fall-back-when-http3-is-missing-from-an-agent pass under parallel load
key: steady-https-fall-back-when-http3-is-missing-from-an-agent
kind: revision
recipe: https-fall-back-when-http3-is-missing-from-an-agent
depends: [separate-review-lane]
status: done
## Why
The first unattended shift (0005, verify against p22 on Windows at `-j 8`) found this recipe flaky: case `swallowed-falls-back` lacked its last output line ("QUIC packets the TFTP listener took as exchanges: some"): a race on a UDP port under parallel load. It passed on retry, but CI also runs recipes side by side, and a flaky claim makes every release look broken.
## Acceptance
- [x] The cause is found and fixed in the recipe (a wait on readiness rather than on time, a limit set for the case, or a claim narrowed to what holds), not by lengthening a timeout alone
- [x] `verify.py -j 8 https-fall-back-when-http3-is-missing-from-an-agent` passes 10 runs in a row while other recipes run beside it (for example with `--shard` over the rest of its chapter)
- [x] The claim the case proves is unchanged, or the change is in `review.md`
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written from 0005's Log.
- 2026-12-03 18:05 lane-1: started as author
- 2026-12-03 lane-1 (author): done. Cause, not a packet race: in `swallowed` the HTTPS server took any free TCP port and the TFTP server then needed the same number on UDP. This Windows machine reserves UDP blocks that TCP still hands out (`netsh int ipv4 show excludedportrange protocol=udp`, e.g. 63998-64597), TCP numbers come in sequence, so all five retries landed in the block, and the program then carried on with no listener, printing everything but the last line. Reproduced 3 of 3 with the unchanged program by advancing the TCP counter to 63998-64299. About 120 runs of an instrumented copy outside such a block, up to 48 at once and under CPU load, all printed `some`.
  - Fix (`fallback.cs`): for `swallowed` modes the port is drawn at random from 20000-39999, for both servers, up to 20 draws; if none works the program exits 2 with a message instead of running without the listener. Discussion updated to match. No timeout changed; every claim in `recipe.yml` is unchanged. The `-csharp` sibling already draws its port this way.
  - Gates (Windows, .rel/p23): with the TCP counter steered into the block, the fixed program printed the full expected output for `swallowed` (twice) and `swallowed-only`; lint 0 findings; verify verified; build --only clean. `verify.py -j 8` on this key passed 10 runs in a row while the other 11 recipes of its chapter ran with `--no-write -j 7` in a loop (5 load passes, each 11 of 11). Free memory stayed at 85 GB or more of 126 GB.
  - Not changed (outside this task's recipe): `https-fall-back-when-http3-is-missing` (console) puts both listeners on `{{port2}}`, a number chosen by `verify.py`; not checked against the reserved UDP blocks.
  - default taken: none. `editorial/log.md` not edited (not in the author lane's list for a revision). `review.md` left for the reviewer.
- 2026-12-03 18:29 lane-1: verify https-fall-back-when-http3-is-missing-from-an-agent: exit 0: https-fall-back-when-http3-is-missing-from-an-agent: verified
- 2026-12-03 18:29 lane-1: review of https-fall-back-when-http3-is-missing-from-an-agent: a separate reviewer run started
- 2026-12-03 18:31 lane-1: review of https-fall-back-when-http3-is-missing-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-03 18:31 lane-1: the reviewer changed .generated/solution.adoc, fallback.cs, recipe.adoc; lint, verify and build again
- 2026-12-03 18:31 lane-1: verify https-fall-back-when-http3-is-missing-from-an-agent: exit 0: https-fall-back-when-http3-is-missing-from-an-agent: verified
- 2026-12-03 18:32 lane-1: gates passed; done
