# Write the recipe dpop-bind-a-token-to-a-key
key: write-dpop-bind-a-token-to-a-key
kind: recipe
recipe: dpop-bind-a-token-to-a-key
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `dpop` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `dpop-bind-a-token-to-a-key`). The surface is the console (surl and curl).

Title: Binding an Access Token to a Key with DPoP
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/dpop-bind-a-token-to-a-key/`
Task, from the reader's side: Your API accepts only DPoP-bound tokens, and you want curl to sign a proof for each request with --dpop and answer the server's DPoP-Nonce challenge.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold dpop-bind-a-token-to-a-key` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `dpop` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py dpop-bind-a-token-to-a-key` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py dpop-bind-a-token-to-a-key` and `build.py --only dpop-bind-a-token-to-a-key` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 02:17 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with plan.py (plan row now `drafted`); wrote recipe.yml (schema 2, 14 cases) and recipe.adoc; added `curl-adr-1145` to the bibliography. verify.py dpop-bind-a-token-to-a-key against .rel/p33 (Surl v0.1.18, Curl v0.4.0-preview.17, windows): verified, 14/14 pass. lint.py dpop-bind-a-token-to-a-key: exit 0, 2 findings, both forward references to the planned C# and agent twins (allowed). build.py --only dpop-bind-a-token-to-a-key: rendered. Found: surl has no DPoP resource server and answers `Authorization: DPoP` with 401 (case surl-alone-refuses-dpop). Default taken (a claim with no server, most reasonable reading): the API's front is `dpop-gate.py`, a fixture stand-in in Python's standard library alone, that verifies each proof (typ, ES256 signature by a pure-Python P-256 check, htm, htu, ath, iat, unused jti, nonce), demands a DPoP-Nonce, and passes the requests it takes to surl with the token as Bearer; the recipe claims only what curl does. Default taken: tier and chapter as the plan row (secure-servers, requiring-a-login). Row 17 (DPoP resource server) added to the growing Surl request, Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md. No Curl fault found; behaviour matches Curl ADR-1145. Inbox line written for the author's accept.
- 2026-12-11 02:22 lane-1: verify dpop-bind-a-token-to-a-key: exit 0: dpop-bind-a-token-to-a-key: verified
- 2026-12-11 02:22 lane-1: review of dpop-bind-a-token-to-a-key: a separate reviewer run started
- 2026-12-11 02:24 lane-1: review of dpop-bind-a-token-to-a-key: the reviewer run ended after 2 min, exit 0
- 2026-12-11 02:24 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 02:25 lane-1: verify dpop-bind-a-token-to-a-key: exit 0: dpop-bind-a-token-to-a-key: verified
- 2026-12-11 02:25 lane-1: gates passed; done
