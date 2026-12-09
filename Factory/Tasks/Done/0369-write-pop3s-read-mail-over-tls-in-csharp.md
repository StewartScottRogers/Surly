# Write the recipe pop3s-read-mail-over-tls-in-csharp
key: write-pop3s-read-mail-over-tls-in-csharp
kind: recipe
recipe: pop3s-read-mail-over-tls-in-csharp
depends: [write-pop3s-read-mail-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `pop3s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `pop3s-read-mail-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `pop3s-read-mail-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading Mail over POP3S in C#
Place: `Book/parts/03-secure-servers/chapters/07-logging-in-to-mail/recipes/pop3s-read-mail-over-tls-in-csharp/`
Task, from the reader's side: Your C# test seeds a mailbox with Surl.Api, serves it over pop3s://, and reads it back with Curl.Api, failing if the certificate does not verify.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold pop3s-read-mail-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `pop3s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py pop3s-read-mail-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py pop3s-read-mail-over-tls-in-csharp` and `build.py --only pop3s-read-mail-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:16 lane-1: started as author
- 2026-12-09 lane-1: scaffolded, wrote program.cs, recipe.yml (4 cases: solution, untrusted 60, wrong-name 60, wrong-password 67) and recipe.adoc. `verify.py pop3s-read-mail-over-tls-in-csharp` against the pinned programs (.rel/p31): verified. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. First run was broken: I expected a Return-Path line, but `server.Mail.DeliverAsync` stores the message as given (no SMTP stamp); the case was fixed to claim the From line, which is what the program does. Defaults taken: tier secure-servers, chapter 07-logging-in-to-mail (as planned); mailbox seeded with `server.Mail.DeliverAsync` instead of an SMTP listener (so protocols is `[pop3s]` only); plain program, no MSTest; no case with VerifyPeer off. Twin `pop3s-read-mail-over-tls` does not yet link here in its See Also (another recipe, not mine to edit); this recipe links to it.
- 2026-12-09 10:20 lane-1: verify pop3s-read-mail-over-tls-in-csharp: exit 0: pop3s-read-mail-over-tls-in-csharp: verified
- 2026-12-09 10:20 lane-1: review of pop3s-read-mail-over-tls-in-csharp: a separate reviewer run started
- 2026-12-09 10:21 lane-1: review of pop3s-read-mail-over-tls-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:21 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:22 lane-1: verify pop3s-read-mail-over-tls-in-csharp: exit 0: pop3s-read-mail-over-tls-in-csharp: verified
- 2026-12-09 10:22 lane-1: gates passed; done
