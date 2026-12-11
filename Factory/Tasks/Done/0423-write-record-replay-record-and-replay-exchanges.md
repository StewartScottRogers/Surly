# Write the recipe record-replay-record-and-replay-exchanges
key: write-record-replay-record-and-replay-exchanges
kind: recipe
recipe: record-replay-record-and-replay-exchanges
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `record-replay` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `record-replay-record-and-replay-exchanges`). The surface is the console (surl and curl).

Title: Recording Exchanges and Replaying Them Offline
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/record-replay-record-and-replay-exchanges/`
Task, from the reader's side: You want to record a run against a surl server with --record and replay it later with --replay, with no server and no network.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold record-replay-record-and-replay-exchanges` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `record-replay` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py record-replay-record-and-replay-exchanges` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py record-replay-record-and-replay-exchanges` and `build.py --only record-replay-record-and-replay-exchanges` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:03 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with plan.py; probed --record/--replay on the pins (everything matched Curl ADR-1135); wrote recipe.yml (schema 2, 19 cases) and recipe.adoc. verify.py -q --no-write record-replay-record-and-replay-exchanges against .rel/p33 (Surl v0.1.18, Curl v0.4.0-preview.17, windows): 1 of 1 verified, 19 of 19 cases pass (verified.yml left to the runner/verifier). lint.py: clean but for 2 allowed forward references (the csharp and agent siblings). build.py --only: clean. Plan row status: drafted. Defaults taken: tier/chapter/title as planned; schema 2; offline replay proved with the reserved host surl.test reached through --connect-to while recording, since verify cannot stop a server between cases (new default: 'A case that needs a server gone: use a host that does not exist, reached via --connect-to while it must be up'). Bibliography gained rfc6761. No Surl server missing, no Curl fault, so no inbox question; proposal line appended to Decisions-Inbox. No facts/record-replay.md written (outside the author lane's paths). Probe servers stopped by PID (43624, 35040, 52592); one wrapper PID (144761) had already exited.
- 2026-12-11 04:08 lane-1: verify record-replay-record-and-replay-exchanges: exit 0: record-replay-record-and-replay-exchanges: verified
- 2026-12-11 04:08 lane-1: review of record-replay-record-and-replay-exchanges: a separate reviewer run started
- 2026-12-11 04:09 lane-1: review of record-replay-record-and-replay-exchanges: the reviewer run ended after 1 min, exit 0
- 2026-12-11 04:09 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 04:09 lane-1: verify record-replay-record-and-replay-exchanges: exit 0: record-replay-record-and-replay-exchanges: verified
- 2026-12-11 04:09 lane-1: gates passed; done
