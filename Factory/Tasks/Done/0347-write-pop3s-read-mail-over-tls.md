# Write the recipe pop3s-read-mail-over-tls
key: write-pop3s-read-mail-over-tls
kind: recipe
recipe: pop3s-read-mail-over-tls
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `pop3s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `pop3s-read-mail-over-tls`). The surface is the console (surl and curl).

Title: Reading Mail over POP3S
Place: `Book/parts/03-secure-servers/chapters/07-logging-in-to-mail/recipes/pop3s-read-mail-over-tls/`
Task, from the reader's side: Your mail client reads over pop3s:// on port 995; you want a surl mailbox served over TLS with your own certificate, and curl to list and fetch its messages.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold pop3s-read-mail-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `pop3s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py pop3s-read-mail-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py pop3s-read-mail-over-tls` and `build.py --only pop3s-read-mail-over-tls` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:47 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote `pop3s-read-mail-over-tls` (secure-servers, 07-logging-in-to-mail). `lint.py <key>` 0 findings; `verify.py <key>` against Surl 0.1.18 and curl 8.23.0 (source .rel/p31/env.sh, Windows): verified, 5/5 pass; `build.py --only` rendered. Plan row status `drafted`. Programs did what the task needed; no program fault.
  - default taken: tier/chapter as planned; `protocols: [pop3s, smtp]` (seed over SMTP, clear, loopback); port 995 stated from RFC 8314 only, not as a case; no case for pop3:// against the TLS port (platform-dependent exit). Inbox line appended.
- 2026-12-09 09:49 lane-1: verify pop3s-read-mail-over-tls: exit 0: pop3s-read-mail-over-tls: verified
- 2026-12-09 09:49 lane-1: review of pop3s-read-mail-over-tls: a separate reviewer run started
- 2026-12-09 09:50 lane-1: review of pop3s-read-mail-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:50 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:50 lane-1: verify pop3s-read-mail-over-tls: exit 0: pop3s-read-mail-over-tls: verified
- 2026-12-09 09:50 lane-1: gates passed; done
