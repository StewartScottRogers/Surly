# Write the recipe oblivious-doh-hide-lookups-from-the-resolver
key: write-oblivious-doh-hide-lookups-from-the-resolver
kind: recipe
recipe: oblivious-doh-hide-lookups-from-the-resolver
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `oblivious-doh` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `oblivious-doh-hide-lookups-from-the-resolver`). The surface is the console (surl and curl).

Title: Looking Up Names over Oblivious DoH
Place: `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/oblivious-doh-hide-lookups-from-the-resolver/`
Task, from the reader's side: You want neither your DNS resolver nor the network to see both who you are and what you look up, and curl to resolve over Oblivious DoH through a proxy and a target with --odoh-proxy and --odoh-target.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold oblivious-doh-hide-lookups-from-the-resolver` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `oblivious-doh` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py oblivious-doh-hide-lookups-from-the-resolver` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py oblivious-doh-hide-lookups-from-the-resolver` and `build.py --only oblivious-doh-hide-lookups-from-the-resolver` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 02:00 lane-1: started as author
- 2026-12-11 02:40 lane-1 (author): written and verified. `plan.py scaffold` made the folder in `05-new-protocols/chapters/04-lookup-and-data`. surl 0.1.18 has no Oblivious DoH proxy or target (`surl --help all` lists none), so `odoh.py`, a Python standard-library stand-in built from Curl ADR-1127 and the Curl source at `.rel/p33/src` (wire format, key ID, response key derivation, `/.well-known/odohconfigs`), plays both, its HPKE code taken from the `ohttp-relay` recipe; the target forwards each opened query to surl's own DNS listener, and surl serves the service. The recipe says so. `verify.py oblivious-doh-hide-lookups-from-the-resolver` (`.rel/p33`, Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified, 18 of 18 cases pass** (first run: 16 pass, `target-over-https` and `target-insecure` exit 6, traced to the stand-in closing TLS without close_notify; fixed in the stand-in, the Curl side written in the inbox as a possible fault). `lint.py <key>`: clean except the two allowed forward references to the C# and agent twins. `build.py --only <key>`: clean. Plan row status `drafted` (set by scaffold). Bibliography gained `curl-adr-1127`, `curl-adr-1012`. Surl request item 15 added (an ODoH proxy and target). Inbox: the accept line and the possible Curl fault. Defaults taken: tier, chapter and title as planned; `protocols: [oblivious-doh, dns, http]` (DNS and HTTP are what surl serves); schema 2 for the `setup:` that makes the HTTPS target's certificate; claims about padding and HTTP/1.1-only requests left out, having no case. No review.md written: the review lane writes it.
- 2026-12-11 02:07 lane-1: verify oblivious-doh-hide-lookups-from-the-resolver: exit 0: oblivious-doh-hide-lookups-from-the-resolver: verified
- 2026-12-11 02:07 lane-1: review of oblivious-doh-hide-lookups-from-the-resolver: a separate reviewer run started
- 2026-12-11 02:08 lane-1: review of oblivious-doh-hide-lookups-from-the-resolver: the reviewer run ended after 1 min, exit 0
- 2026-12-11 02:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 02:08 lane-1: verify oblivious-doh-hide-lookups-from-the-resolver: exit 0: oblivious-doh-hide-lookups-from-the-resolver: verified
- 2026-12-11 02:08 lane-1: gates passed; done
