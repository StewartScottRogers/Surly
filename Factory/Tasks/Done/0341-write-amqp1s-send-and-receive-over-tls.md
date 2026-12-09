# Write the recipe amqp1s-send-and-receive-over-tls
key: write-amqp1s-send-and-receive-over-tls
kind: recipe
recipe: amqp1s-send-and-receive-over-tls
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `amqp1s` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `amqp1s-send-and-receive-over-tls`). The surface is the console (surl and curl).

Title: Sending and Receiving AMQP 1.0 Messages over TLS
Place: `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/amqp1s-send-and-receive-over-tls/`
Task, from the reader's side: Your service sends AMQP 1.0 messages over TLS, as to Azure Service Bus; you want a surl broker on amqp1s:// and curl to send a message and receive it.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold amqp1s-send-and-receive-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `amqp1s` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py amqp1s-send-and-receive-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py amqp1s-send-and-receive-over-tls` and `build.py --only amqp1s-send-and-receive-over-tls` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:40 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote the recipe (7 cases). `verify.py` against .rel/p31 (Surl v0.1.18, Curl v0.4.0-preview.15): verified. `lint.py` 0 findings; `build.py --only` rendered; plan row status `drafted`. Programs did what the task needs: amqp1s PLAIN login over TLS works; plain amqp1 refuses PLAIN; no -u gets no ANONYMOUS. No defaults beyond tier/chapter from the plan; `amqp1` added to protocols. Inbox line written; review.md left to the review lane.
- 2026-12-09 09:42 lane-1: verify amqp1s-send-and-receive-over-tls: exit 0: amqp1s-send-and-receive-over-tls: verified
- 2026-12-09 09:42 lane-1: review of amqp1s-send-and-receive-over-tls: a separate reviewer run started
- 2026-12-09 09:43 lane-1: review of amqp1s-send-and-receive-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:43 lane-1: failed: gate review_accepted: Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/amqp1s-send-and-receive-over-tls/review.md: verdict is 'send back', not accept. Findings: Checked against Book/REVIEW.md (all twelve points), reading recipe.yml, recipe.adoc and verified.yml, and running `python3 build/verify.py amqp1s-send-and-receive-over-tls` with the `.rel/p31` pins (result: verified, all seven cases pass). I checked the bibliography keys and both See Also anchors exist, and checked `surl --help amqp1` and `--help --allow-plaintext-auth` for the loosening options.  No minor fixes made. No cases added or changed.  Findings:  1. (Point 7, must fix.) The Discussion says `surl` refuses PLAIN on `amqp1://` and refuses ANONYMOUS when accounts exist, but names neither loosening option. `surl --help amqp1` lists `--allow-plaintext-auth` (offers PLAIN over unencrypted connections) and `--allow-anonymous` (accepts most logins or none). The sibling recipe `amqps-log-in-over-tls` does this for AMQP 0-9-1. To satisfy it: add one case per option (a server started with `--allow-plaintext-auth` on which the plain `amqp1://` login succeeds; one with `--allow-anonymous` on which `curl` with no `-u` succeeds), add the options to `surl-options`, then state in the Discussion what each does here and why the default is to refuse (the password crosses the network in clear)
- 2026-12-09 09:43 lane-1: started as author
- 2026-12-09 lane-1 author (revision after send-back): applied review findings 1 and 2. Added servers plaintext (--allow-plaintext-auth) and anonymous (--allow-anonymous) and cases plaintext-allowed, plaintext-wrong-password, anonymous-allowed (10 cases); both options in surl-options; Discussion states what each does and why the default refuses; 'orders is the queue' reworded to what the solution proves. Probed both options against .rel/p31 first. Finding 3 (windows-only verified.yml) needs a verify on the other platforms; not mine. First verify after the edit failed on a port clash (servers exited at start 1), the rerun: verified. lint 0 findings; build --only rendered; plan row status drafted. No defaults beyond those already logged.
- 2026-12-09 09:45 lane-1: verify amqp1s-send-and-receive-over-tls: exit 0: amqp1s-send-and-receive-over-tls: verified
- 2026-12-09 09:45 lane-1: review of amqp1s-send-and-receive-over-tls: a separate reviewer run started
- 2026-12-09 09:45 lane-1: review of amqp1s-send-and-receive-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:45 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:45 lane-1: verify amqp1s-send-and-receive-over-tls: exit 0: amqp1s-send-and-receive-over-tls: verified
- 2026-12-09 09:45 lane-1: gates passed; done
