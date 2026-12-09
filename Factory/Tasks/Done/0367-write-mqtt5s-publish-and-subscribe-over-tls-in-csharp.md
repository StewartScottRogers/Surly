# Write the recipe mqtt5s-publish-and-subscribe-over-tls-in-csharp
key: write-mqtt5s-publish-and-subscribe-over-tls-in-csharp
kind: recipe
recipe: mqtt5s-publish-and-subscribe-over-tls-in-csharp
depends: [write-mqtt5s-publish-and-subscribe-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mqtt5s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `mqtt5s-publish-and-subscribe-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `mqtt5s-publish-and-subscribe-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Publishing and Subscribing with MQTT 5 over TLS in C#
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/mqtt5s-publish-and-subscribe-over-tls-in-csharp/`
Task, from the reader's side: Your C# test publishes over mqtt5s:// with Curl.Api to a Surl.Api broker and checks a subscriber receives the message.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold mqtt5s-publish-and-subscribe-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `mqtt5s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py mqtt5s-publish-and-subscribe-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py mqtt5s-publish-and-subscribe-over-tls-in-csharp` and `build.py --only mqtt5s-publish-and-subscribe-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:13 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote `mqtt5s-publish-and-subscribe-over-tls-in-csharp` (protocols: [mqtt5s]; 6 cases). `verify.py` against p31 (Surl.Api 0.1.18, Curl.Api 0.4.0-preview.15): verified. lint 0 findings; build --only clean; plan row status checked. Finding: Curl.Api publishes over mqtt5s:// (POST) and subscribes (GET) with one client; nothing bent. Defaults taken: tier new-protocols, chapter 06-securing-the-new-protocols (as planned); program exits with the CurlException code on a refusal; no MSTest (plain program, as sibling recipes). Twin's See Also does not yet link here (not mine to edit). Review lane still to run.
- 2026-12-09 10:19 lane-1: verify mqtt5s-publish-and-subscribe-over-tls-in-csharp: exit 0: mqtt5s-publish-and-subscribe-over-tls-in-csharp: verified
- 2026-12-09 10:19 lane-1: review of mqtt5s-publish-and-subscribe-over-tls-in-csharp: a separate reviewer run started
- 2026-12-09 10:20 lane-1: review of mqtt5s-publish-and-subscribe-over-tls-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:20 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:20 lane-1: verify mqtt5s-publish-and-subscribe-over-tls-in-csharp: exit 0: mqtt5s-publish-and-subscribe-over-tls-in-csharp: verified
- 2026-12-09 10:20 lane-1: gates passed; done
