# Write the recipe client-hints-send-user-agent-client-hints
key: write-client-hints-send-user-agent-client-hints
kind: recipe
recipe: client-hints-send-user-agent-client-hints
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `client-hints` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `client-hints-send-user-agent-client-hints`). The surface is the console (surl and curl).

Title: Sending User-Agent Client Hints
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/client-hints-send-user-agent-client-hints/`
Task, from the reader's side: Your server decides what to send by the Sec-CH-UA client hints, and you want curl to send them with --client-hints and see them arrive at a surl server.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold client-hints-send-user-agent-client-hints` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `client-hints` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py client-hints-send-user-agent-client-hints` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py client-hints-send-user-agent-client-hints` and `build.py --only client-hints-send-user-agent-client-hints` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 22:06 lane-2: started as author
- 2026-12-10 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (schema 2, 9 cases) and recipe.adoc. Found: pinned curl (8.23.0, Curl v0.4.0-preview.17) sends Sec-CH-UA, Sec-CH-UA-Mobile and Sec-CH-UA-Platform with --client-hints to loopback and https URLs, not to plain http on a non-loopback name (judged by host name: --resolve to 127.0.0.1 still gets none); -A leaves Sec-CH-UA naming curl; -H replaces or drops a hint. Surl 0.1.18 has no server that answers by client hints, so the recipe proves arrival with surl --trace-ascii and says so; not bent. verify.py client-hints-send-user-agent-client-hints against .rel/p33 (windows): verified, 9/9 pass. lint.py: clean but for the two forward references to the C# and agent twins (allowed). build.py --only: rendered. Plan row status drafted (set by scaffold). Defaults taken: tier advanced and chapter 01-newer-http (as planned); title kept; protocols [client-hints]; schema 2 for setup: (openssl certificate for shop.example); --http1.1 in the https case so the trace is readable; platform value matched as any quoted string (differs per OS; only Windows run). Question for the author (in Decisions-Inbox): should Surl get a way to vary an answer by client hints? Default meanwhile: arrival only. Review lane still to run.
- 2026-12-10 22:13 lane-2: verify client-hints-send-user-agent-client-hints: exit 0: client-hints-send-user-agent-client-hints: verified
- 2026-12-10 22:13 lane-2: review of client-hints-send-user-agent-client-hints: a separate reviewer run started
- 2026-12-10 22:16 lane-2: review of client-hints-send-user-agent-client-hints: the reviewer run ended after 3 min, exit 0
- 2026-12-10 22:16 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 22:17 lane-2: verify client-hints-send-user-agent-client-hints: exit 0: client-hints-send-user-agent-client-hints: verified
- 2026-12-10 22:17 lane-2: gates passed; done
