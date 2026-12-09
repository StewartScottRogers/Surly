# Write the recipe pop3s-read-mail-over-tls-from-an-agent
key: write-pop3s-read-mail-over-tls-from-an-agent
kind: recipe
recipe: pop3s-read-mail-over-tls-from-an-agent
depends: [write-pop3s-read-mail-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `pop3s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `pop3s-read-mail-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `pop3s-read-mail-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading Mail over POP3S from an Agent
Place: `Book/parts/03-secure-servers/chapters/07-logging-in-to-mail/recipes/pop3s-read-mail-over-tls-from-an-agent/`
Task, from the reader's side: Your agent reads a test mailbox over pop3s:// through curl-mcp from a server surl-mcp started, logging in only after TLS is up.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold pop3s-read-mail-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `pop3s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py pop3s-read-mail-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py pop3s-read-mail-over-tls-from-an-agent` and `build.py --only pop3s-read-mail-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:18 lane-1: started as author
- 2026-12-09 author lane: scaffolded, wrote recipe.yml (4 cases), program.cs, recipe.adoc. `verify.py` against the pinned programs (.rel/p31): verified, all 4 cases pass on windows. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Defaults taken: tier/chapter as planned; assertions pinned on observed behaviour (login mechanism is CRAM-MD5, so the claim says that, not USER/PASS); no program fault found. Inbox line added. Twins `pop3s-read-mail-over-tls` and `-in-csharp` do not yet link here (other recipes, not edited).
- 2026-12-09 10:22 lane-1: verify pop3s-read-mail-over-tls-from-an-agent: exit 0: pop3s-read-mail-over-tls-from-an-agent: verified
- 2026-12-09 10:22 lane-1: review of pop3s-read-mail-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-09 10:23 lane-1: review of pop3s-read-mail-over-tls-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:23 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:23 lane-1: verify pop3s-read-mail-over-tls-from-an-agent: exit 0: pop3s-read-mail-over-tls-from-an-agent: verified
- 2026-12-09 10:23 lane-1: gates passed; done
