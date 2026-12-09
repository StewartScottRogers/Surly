# Write the recipe mqtt5s-publish-and-subscribe-over-tls-in-csharp
key: write-mqtt5s-publish-and-subscribe-over-tls-in-csharp
kind: recipe
recipe: mqtt5s-publish-and-subscribe-over-tls-in-csharp
depends: [write-mqtt5s-publish-and-subscribe-over-tls]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mqtt5s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `mqtt5s-publish-and-subscribe-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `mqtt5s-publish-and-subscribe-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Publishing and Subscribing with MQTT 5 over TLS in C#
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/mqtt5s-publish-and-subscribe-over-tls-in-csharp/`
Task, from the reader's side: Your C# test publishes over mqtt5s:// with Curl.Api to a Surl.Api broker and checks a subscriber receives the message.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold mqtt5s-publish-and-subscribe-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `mqtt5s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py mqtt5s-publish-and-subscribe-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py mqtt5s-publish-and-subscribe-over-tls-in-csharp` and `build.py --only mqtt5s-publish-and-subscribe-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
