# Write the recipe wss-send-and-receive-messages-over-tls-in-csharp
key: write-wss-send-and-receive-messages-over-tls-in-csharp
kind: recipe
recipe: wss-send-and-receive-messages-over-tls-in-csharp
depends: [write-wss-send-and-receive-messages-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `wss-send-and-receive-messages-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `wss-send-and-receive-messages-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending and Receiving WebSocket Messages over TLS in C#
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/wss-send-and-receive-messages-over-tls-in-csharp/`
Task, from the reader's side: Your C# test opens a wss:// connection with Curl.Api to a Surl.Api server, sends a message and checks the reply, failing on an untrusted certificate.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold wss-send-and-receive-messages-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `wss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py wss-send-and-receive-messages-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py wss-send-and-receive-messages-over-tls-in-csharp` and `build.py --only wss-send-and-receive-messages-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:29 lane-1: started as author
- 2026-12-09 author lane: scaffolded, wrote program.cs, recipe.yml (3 cases: solution, untrusted-certificate, insecure) and recipe.adoc. verify.py: verified (pinned .rel/p31). lint.py 0 findings; build.py --only clean; plan row already drafted. Defaults taken: tier secure-servers, chapter 02-serving-over-tls (as planned); no MSTest (program prints, as the C# twins). Console twin has no link back to this recipe (not mine to edit). Inbox line appended.
- 2026-12-09 10:31 lane-1: verify wss-send-and-receive-messages-over-tls-in-csharp: exit 0: wss-send-and-receive-messages-over-tls-in-csharp: verified
- 2026-12-09 10:31 lane-1: review of wss-send-and-receive-messages-over-tls-in-csharp: a separate reviewer run started
- 2026-12-09 10:32 lane-1: review of wss-send-and-receive-messages-over-tls-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:32 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:32 lane-1: verify wss-send-and-receive-messages-over-tls-in-csharp: exit 0: wss-send-and-receive-messages-over-tls-in-csharp: verified
- 2026-12-09 10:32 lane-1: gates passed; done
