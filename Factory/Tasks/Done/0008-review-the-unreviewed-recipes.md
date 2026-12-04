# Add a review task kind and queue the unreviewed recipes
key: review-tasks-for-unreviewed-recipes
kind: factory
depends: [separate-review-lane]
status: done
## Why
184 recipes have never had an independent review: 172 with `Verdict: drafted, ready for review` and 12 with `Verdict: draft`. A further 18 were accepted by self-review, which the review gate refuses. ADR-0006 item 2: a recipe is `proposed` only after it passes lint, verify and review.
## Acceptance
- [x] A `review` task kind: the runner skips the author's run and goes straight to the review lane (0007); gates are lint, verify, build and the review gate; `Policy/Gates.md`, `Done.md`, `Lanes.md` and the Factory README list it
- [x] One `review` task per recipe whose `review.md` verdict is draft, drafted or a self-review, each with `recipe:` naming it, written by a script in `Book/build/` or `Factory/` that a planner can run again and that never writes a duplicate
- [x] The tasks are in book order, so a shift reviews the early parts first
- [x] One shift of `factory.py --hours 2` runs; its outcome (reviewed, accepted, sent back) is in this task's Log
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written. Counts from the `Verdict:` lines of every `review.md` on 2026-12-02.
- 2026-12-03 mechanic (interactive): first shift (05:17) stopped at about 06:10 when the machine ran low on memory; it finished one task, 0012, whose real reviewer sent the recipe back. Fixed what it exposed: a review task's send-back is now done and becomes a revision task (0224 for 0012); each task builds only its recipe's page (`build.py --only`, 1.5 min, not 11) and the whole book builds once when the shift ends; a reviewer's fixes are checked before its verdict. Tests moved to `Factory/tests/` (16, 12 and 11 checks pass).
- 2026-12-03 11:30 mechanic: paused for a restart. Still to do: the 2-hour review shift, then this task's outcome in this Log. It was held back because a Curl lane process (`Z:\repos\Curl.lanes\lane4-srv.ps1`, 86 GB at 11:26) left about 1 GB free. To resume, once memory is free: in Bash, `source .rel/p22/env.sh`, then `python3 Factory/factory.py --hours 2 --lanes 1 --kind review`; it starts at 0013. Then record reviewed, accepted, sent back, and minutes per task here, and move this task to Done.
- 2026-12-03 17:00 mechanic (interactive): the 2-hour review shift ran 14:59 to 16:59 with one lane, on the Surl v0.1.16 pins (`.rel/p23`, re-pin 064d65f6), under the 64 GB rule (ADR-0013); free memory stayed near 89 GB. Reviewed 22 (0013 to 0034): accepted 19, most with fixes; sent back 3, now revision tasks 0225 (smtp-keep-mail-across-restarts), 0226 (smtp-send-to-several-recipients) and 0227 (http-put-and-delete-files-in-process). About 5.5 min per task: 2 to 4 min for most, up to 16 for an FTP group-access recipe. Nothing parked. The end-of-shift whole-book build also rewrote 333 `mcp.json` files to Surly.Surl.Mcp@0.1.16, which the re-pin had left at 0.1.15. 0035 onward are still in Backlog for the next review shift. Done.
