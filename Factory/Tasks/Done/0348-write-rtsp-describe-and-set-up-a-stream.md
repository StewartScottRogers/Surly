# Write the recipe rtsp-describe-and-set-up-a-stream
key: write-rtsp-describe-and-set-up-a-stream
kind: recipe
recipe: rtsp-describe-and-set-up-a-stream
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `rtsp` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `rtsp-describe-and-set-up-a-stream`). The surface is the console (surl and curl).

Title: Seeing That curl Sends Only OPTIONS to an RTSP Server
Place: `Book/parts/04-advanced/chapters/03-protocols-for-programs/recipes/rtsp-describe-and-set-up-a-stream/`
Task, from the reader's side: You test a media client that speaks RTSP and reach for curl -X DESCRIBE or -X SETUP; you want to see what curl really sends a surl server, and where to go for DESCRIBE and SETUP.
Shape (the author's answer (b), 2026-12-09): `curl -X DESCRIBE` (and `-X SETUP`) against a surl rtsp server, with surl's record showing `OPTIONS * RTSP/1.0` arrived each time; say this is upstream curl's behaviour too (the command line cannot choose the RTSP request; libcurl's `CURLOPT_RTSP_REQUEST` can) and send the reader to the C# twin for DESCRIBE and SETUP. Do not repeat `rtsp-ask-what-a-server-offers`; link it from See Also.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold rtsp-describe-and-set-up-a-stream` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `rtsp` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py rtsp-describe-and-set-up-a-stream` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py rtsp-describe-and-set-up-a-stream` and `build.py --only rtsp-describe-and-set-up-a-stream` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:49 lane-1: started as author
- 2026-12-09 lane-1 (author): parked, decision-pending. Probed pinned programs (source .rel/p31/env.sh): `curl -i -X DESCRIBE`, `-X SETUP -H Transport:...` and `-I` against `surl --directory site rtsp://127.0.0.1:18554/` all send `OPTIONS * RTSP/1.0` CSeq 1 and get the OPTIONS answer, exit 0. Curl's console cannot send DESCRIBE or SETUP, so the task cannot be a console recipe; per Policy it was not bent to fit. Ran `plan.py scaffold` (it set the plan row to `drafted`), then removed the folder and set the row back to `planned`. No recipe.yml exists, so `verify.py`, `lint.py` and `build.py --only` were not run. Default taken: no recipe written; question in Decisions-Inbox.md (a Curl `-X` task, a narrower console row, or drop it). Program task for Curl (`-X` sets the RTSP request, as upstream curl does) not filed by this lane; the author's answer decides.
- 2026-12-09 09:50 lane-1: verify rtsp-describe-and-set-up-a-stream: exit 0: (no output)
- 2026-12-09 09:50 lane-1: failed: gate build_one: python3 Book/build/build.py --only rtsp-describe-and-set-up-a-stream exited 1 --only: no recipe named rtsp-describe-and-set-up-a-stream 
- 2026-12-09 09:50 lane-1: started as author
- 2026-12-09 lane-1 (author, second start): state re-checked, unchanged: no recipe folder, plan row `planned`, the question for this task is already in Decisions-Inbox.md (line 56). Curl's console sends only `OPTIONS * RTSP/1.0` (probe above), so a console recipe for DESCRIBE and SETUP would be bent to fit; default taken: not written. No recipe.yml, so verify, lint and build --only were not run; the verify/build lines above ("no recipe named") come from that. Acceptance boxes left unticked: they need the author's answer (a Curl `-X` task, a narrower console row, or drop it).
- 2026-12-09 09:50 lane-1: verify rtsp-describe-and-set-up-a-stream: exit 0: (no output)
- 2026-12-09 09:50 lane-1: failed: gate build_one: python3 Book/build/build.py --only rtsp-describe-and-set-up-a-stream exited 1 --only: no recipe named rtsp-describe-and-set-up-a-stream 
- 2026-12-09 09:50 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-09 planner (interactive): the author answered (b); task retitled and made ready, moved Parked to Backlog. Answer and research in Decisions-Inbox.md.
- 2026-12-09 21:42 lane-1: started as author
- 2026-12-09 lane-1 (author): written to the author's answer (b). Scaffolded with plan.py (row now `drafted`). `verify.py rtsp-describe-and-set-up-a-stream` against pinned programs (source .rel/p31/env.sh): verified, 4 cases (solution: `curl -X DESCRIBE` exits 0, surl's log shows only `OPTIONS * RTSP/1.0`; answer: -i prints the OPTIONS answer; setup: `-X SETUP` gives 200; both-in-log: DESCRIBE, SETUP and no -X all log `OPTIONS *`, CSeq 1). `lint.py` 0 findings; `build.py --only` rendered. Defaults taken: tier advanced, chapter 03-protocols-for-programs (as planned); `protocols: [rtsp, http]` because a second surl serves the log over HTTP (pattern of tftp-choose-a-block-size); the log is shared across cases, so the last case keeps `tail -n 6`. Not claimed: `-H Transport:` (the pinned curl puts that header on the OPTIONS request, twice in one probe), and that upstream curl behaves the same is stated in prose from the author's answer and the existing recipe rtsp-ask-what-a-server-offers, cited to curl-manual and rfc2326. See Also links rtsp-ask-what-a-server-offers and rtsp-play-a-stream-with-libcurl; the C# twin is not linked (not yet written). Review lane still to run.
- 2026-12-09 21:45 lane-1: verify rtsp-describe-and-set-up-a-stream: exit 0: rtsp-describe-and-set-up-a-stream: verified
- 2026-12-09 21:45 lane-1: review of rtsp-describe-and-set-up-a-stream: a separate reviewer run started
- 2026-12-09 21:48 lane-1: review of rtsp-describe-and-set-up-a-stream: the reviewer run ended after 3 min, exit 0
- 2026-12-09 21:48 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-09 21:48 lane-1: verify rtsp-describe-and-set-up-a-stream: exit 0: rtsp-describe-and-set-up-a-stream: verified
- 2026-12-09 21:48 lane-1: gates passed; done
