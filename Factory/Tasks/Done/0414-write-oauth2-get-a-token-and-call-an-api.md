# Write the recipe oauth2-get-a-token-and-call-an-api
key: write-oauth2-get-a-token-and-call-an-api
kind: recipe
recipe: oauth2-get-a-token-and-call-an-api
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `oauth2` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `oauth2-get-a-token-and-call-an-api`). The surface is the console (surl and curl).

Title: Getting an OAuth 2.0 Token and Calling an API with It
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/oauth2-get-a-token-and-call-an-api/`
Task, from the reader's side: Your API wants a Bearer token from an OAuth 2.0 server, and you want curl to get one by the client credentials flow with --oauth2-client-credentials, cache it and send it, with no script around it.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold oauth2-get-a-token-and-call-an-api` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `oauth2` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py oauth2-get-a-token-and-call-an-api` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py oauth2-get-a-token-and-call-an-api` and `build.py --only oauth2-get-a-token-and-call-an-api` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 02:08 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (12 cases) and `recipe.adoc`. Surl v0.1.18 has no OAuth 2.0 token endpoint (checked: `surl --help all` has no oauth2 subject; a client-credentials `POST` to surl's `/token` is answered `401` and curl exits 8, "The token endpoint gave an answer curl cannot use"), so the token endpoint is `token-server.py`, a Python standard-library stand-in the recipe makes and names; surl over HTTPS is the API, holding the stand-in's one token with `--user :t0ken-from-the-server`. The recipe says so and claims only curl's side. `verify.py oauth2-get-a-token-and-call-an-api` (source `.rel/p33/env.sh`, Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 12 of 12 cases pass (run twice, the second after the prose edits). `lint.py oauth2-get-a-token-and-call-an-api`: clean except the two forward references to the planned C# and agent twins, which the Gates allow. `build.py --only oauth2-get-a-token-and-call-an-api`: rendered. Plan row status `drafted`. Defaults taken: tier, chapter and title as the task gives them; `protocols: [oauth2]` only; schema 2, for the `setup:` line that makes the certificate; the token endpoint on plain `http://127.0.0.1` (Curl ADR-1563's loopback-IP exception for the client secret) and the API on HTTPS. Bibliography gained `curl-adr-1075`, `curl-adr-1034`, `curl-adr-1045`, `curl-adr-1563`. Surl request (`Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`) gained item 16, an OAuth 2.0 token endpoint. No Curl fault found; one question for the Curl planner is in the inbox: a cached token the API refuses with `401` is kept and sent again until it expires (documented as is, case `refused-token-stays-cached`). Inbox line written for the author's accept. Scratch servers I started for probing were stopped by their PIDs.
- 2026-12-11 02:15 lane-2: verify oauth2-get-a-token-and-call-an-api: exit 0: oauth2-get-a-token-and-call-an-api: verified
- 2026-12-11 02:15 lane-2: review of oauth2-get-a-token-and-call-an-api: a separate reviewer run started
- 2026-12-11 02:16 lane-2: review of oauth2-get-a-token-and-call-an-api: the reviewer run ended after 2 min, exit 0
- 2026-12-11 02:16 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 02:17 lane-2: verify oauth2-get-a-token-and-call-an-api: exit 0: oauth2-get-a-token-and-call-an-api: verified
- 2026-12-11 02:17 lane-2: gates passed; done
