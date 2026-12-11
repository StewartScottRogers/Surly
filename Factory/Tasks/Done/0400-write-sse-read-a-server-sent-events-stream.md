# Write the recipe sse-read-a-server-sent-events-stream
key: write-sse-read-a-server-sent-events-stream
kind: recipe
recipe: sse-read-a-server-sent-events-stream
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `sse` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `sse-read-a-server-sent-events-stream`). The surface is the console (surl and curl).

Title: Reading a Server-Sent Events Stream
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/sse-read-a-server-sent-events-stream/`
Task, from the reader's side: Your app pushes updates as Server-Sent Events, and you want to watch the stream from the shell with --sse and see curl reconnect with Last-Event-ID when it drops.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold sse-read-a-server-sent-events-stream` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `sse` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py sse-read-a-server-sent-events-stream` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py sse-read-a-server-sent-events-stream` and `build.py --only sse-read-a-server-sent-events-stream` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 23:49 lane-1: started as author
- 2026-12-11 lane-1 (author): done. Scaffolded with plan.py; recipe.yml has 11 cases; recipe.adoc written; bibliography gains curl-adr-1067 and curl-adr-1011 (the Curl v0.4.0-preview.17 decisions that define --sse and its parser).
  - Found: surl 0.1.18 has no Server-Sent Events server (not in `surl -V` or `surl --help`) and no way to choose a content type; a file it serves comes as text/plain, which curl --sse writes once (case surl-has-no-event-server). The stream is `sse-server.py`, a Python standard-library stand-in fixture, said so in the recipe and its header comment. curl's `--sse` does what the task needs: normalised event output, Accept/Cache-Control/Pragma fields, Last-Event-ID 2 on reconnection (not the cut-off event's 9), retry honoured (all three connections inside -m 2), default wait over 2 s (exit 28 under -m 2), no repeat after 204, 404 or a refused connection (exit 7). No Curl fault, so nothing for the planner to file.
  - Surl request: added item 12 (a Server-Sent Events stream source) to Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md, with an observed/asked section.
  - verify.py -q --no-write sse-read-a-server-sent-events-stream (source .rel/p33/env.sh, windows): 1 of 1 verified, 11 of 11 cases pass. Run with --no-write because the author role must not change verified.yml.
  - lint.py sse-read-a-server-sent-events-stream: exit 0; two findings are forward references to the planned twins (-in-csharp, -from-an-agent), which the gate allows. build.py --only: rendered, exit 0. plan.yml row status: drafted (already set at scaffold).
  - Inbox: proposed line appended to Factory/Decisions-Inbox.md for the author's accept.
  - default taken: no facts/sse.md fact sheet written, though the writer guide asks for one, because the author lane may change only the recipe folder, the bibliography and chapter or part files it creates (Policy/Lanes.md over the guide); the findings above are the sheet's content for whoever may write it.
  - default taken: the 3-second default reconnection time is claimed as "not within 2 seconds" (the case) plus a citation of curl ADR-1067 for the exact value, since the writer guide allows a time floor, never a window.
- 2026-12-11 00:03 lane-1: verify sse-read-a-server-sent-events-stream: exit 0: sse-read-a-server-sent-events-stream: verified
- 2026-12-11 00:03 lane-1: review of sse-read-a-server-sent-events-stream: a separate reviewer run started
- 2026-12-11 00:07 lane-1: review of sse-read-a-server-sent-events-stream: the reviewer run ended after 4 min, exit 0
- 2026-12-11 00:07 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 00:07 lane-1: verify sse-read-a-server-sent-events-stream: exit 0: sse-read-a-server-sent-events-stream: verified
- 2026-12-11 00:07 lane-1: gates passed; done
