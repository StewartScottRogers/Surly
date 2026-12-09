# Write the recipe pop3s-read-mail-over-tls-in-csharp
key: write-pop3s-read-mail-over-tls-in-csharp
kind: recipe
recipe: pop3s-read-mail-over-tls-in-csharp
depends: [write-pop3s-read-mail-over-tls]
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `pop3s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `pop3s-read-mail-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `pop3s-read-mail-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading Mail over POP3S in C#
Place: `Book/parts/03-secure-servers/chapters/07-logging-in-to-mail/recipes/pop3s-read-mail-over-tls-in-csharp/`
Task, from the reader's side: Your C# test seeds a mailbox with Surl.Api, serves it over pop3s://, and reads it back with Curl.Api, failing if the certificate does not verify.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold pop3s-read-mail-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `pop3s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py pop3s-read-mail-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py pop3s-read-mail-over-tls-in-csharp` and `build.py --only pop3s-read-mail-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
