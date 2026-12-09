# Write the recipe pop3s-read-mail-over-tls
key: write-pop3s-read-mail-over-tls
kind: recipe
recipe: pop3s-read-mail-over-tls
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `pop3s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `pop3s-read-mail-over-tls`). The surface is the console (surl and curl).

Title: Reading Mail over POP3S
Place: `Book/parts/03-secure-servers/chapters/07-logging-in-to-mail/recipes/pop3s-read-mail-over-tls/`
Task, from the reader's side: Your mail client reads over pop3s:// on port 995; you want a surl mailbox served over TLS with your own certificate, and curl to list and fetch its messages.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold pop3s-read-mail-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `pop3s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py pop3s-read-mail-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py pop3s-read-mail-over-tls` and `build.py --only pop3s-read-mail-over-tls` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
