# Write the recipe amqp1s-send-and-receive-over-tls-in-csharp
key: write-amqp1s-send-and-receive-over-tls-in-csharp
kind: recipe
recipe: amqp1s-send-and-receive-over-tls-in-csharp
depends: [write-amqp1s-send-and-receive-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `amqp1s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `amqp1s-send-and-receive-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `amqp1s-send-and-receive-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending and Receiving AMQP 1.0 Messages over TLS in C#
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/amqp1s-send-and-receive-over-tls-in-csharp/`
Task, from the reader's side: Your C# test sends a message over amqp1s:// with Curl.Api to a Surl.Api broker and receives it, failing if the certificate does not verify.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold amqp1s-send-and-receive-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `amqp1s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py amqp1s-send-and-receive-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py amqp1s-send-and-receive-over-tls-in-csharp` and `build.py --only amqp1s-send-and-receive-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:01 lane-1: started as author
- 2026-12-09 lane-1: scaffolded, wrote program.cs, recipe.yml (10 cases), recipe.adoc. `verify.py` against .rel/p31 (Surl 0.1.18, Curl.Api 0.4.0-preview.15): verified, all 10 cases pass. `lint.py` 0 findings; `build.py --only` rendered. Plan row already `drafted`. Programs did what the task needs; no decision question beyond the inbox accept line. Defaults taken: tier new-protocols, chapter 06-securing-the-new-protocols (as planned); no MSTest (plain program, as the AMQP 0-9-1 csharp twin); protocols [amqp1s, amqp1]; empty receive ended by CancellationToken after 2 s. Note: the openssl setup line must not run under Git Bash path conversion (it mangled -subj when I ran it by hand); verify.py ran it fine. Done as author; review lane next.
- 2026-12-09 10:04 lane-1: verify amqp1s-send-and-receive-over-tls-in-csharp: exit 0: amqp1s-send-and-receive-over-tls-in-csharp: verified
- 2026-12-09 10:04 lane-1: review of amqp1s-send-and-receive-over-tls-in-csharp: a separate reviewer run started
- 2026-12-09 10:05 lane-1: review of amqp1s-send-and-receive-over-tls-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:05 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:06 lane-1: verify amqp1s-send-and-receive-over-tls-in-csharp: exit 0: amqp1s-send-and-receive-over-tls-in-csharp: verified
- 2026-12-09 10:06 lane-1: gates passed; done
