# Write the recipe ohttp-relay-send-a-request-through-oblivious-http
key: write-ohttp-relay-send-a-request-through-oblivious-http
kind: recipe
recipe: ohttp-relay-send-a-request-through-oblivious-http
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ohttp-relay` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ohttp-relay-send-a-request-through-oblivious-http`). The surface is the console (surl and curl).

Title: Sending a Request through an Oblivious HTTP Relay
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/ohttp-relay-send-a-request-through-oblivious-http/`
Task, from the reader's side: You want a server to get your request without learning your address, and curl to send it as Oblivious HTTP through a relay with --ohttp-relay and --ohttp-keys.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ohttp-relay-send-a-request-through-oblivious-http` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ohttp-relay` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ohttp-relay-send-a-request-through-oblivious-http` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ohttp-relay-send-a-request-through-oblivious-http` and `build.py --only ohttp-relay-send-a-request-through-oblivious-http` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 21:45 lane-2: started as author
- 2026-12-10 22:40 lane-2 (author): done, proposed. `plan.py scaffold` made the folder; `recipe.yml` (schema 2, 17 cases) and `recipe.adoc` written. Surl has no Oblivious HTTP relay or gateway, so both are a fixture, `ohttp.py` (Python standard library only: X25519, HKDF-SHA256, ChaCha20-Poly1305, HPKE base mode, Binary HTTP known-length), started as the relay ({{port2}}) and the gateway ({{port3}}); surl `--directory site` is the target behind the gateway. The recipe says so. `surl.test` is a name only the gateway knows, so the Solution working proves the path. `verify.py ohttp-relay-send-a-request-through-oblivious-http` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 17 of 17 cases. `lint.py <key>`: 0 findings. `build.py --only <key>`: rendered. Plan row `drafted`. Bibliography: added `rfc9180`, `rfc9292`, `curl-adr-1157`, `curl-adr-1113`. Defaults taken: tier advanced and chapter 08-proxies-and-tunnels (as planned); `protocols: [ohttp-relay]`; schema 2, as the masque recipe; the stdlib fixture in place of a surl server (task's written default); only the HPKE suite X25519/HKDF-SHA256/ChaCha20-Poly1305 is proved. Found, not claimed: `-d name=ann` with `--ohttp-relay` is refused, exit 2, "--ohttp-relay cannot send a form (-F)", though Curl ADR-1157 says the `-d` body is carried; by Policy/Defaults this is a Curl fault (the program's own decision record agrees with the expected behaviour). Recipe not bent: it makes no `-d` claim. Inbox line written (accept, the `-d` fault, and whether Surl should get an Oblivious HTTP gateway). Review lane still to run.
- 2026-12-10 21:50 lane-2: verify ohttp-relay-send-a-request-through-oblivious-http: exit 0: ohttp-relay-send-a-request-through-oblivious-http: verified
- 2026-12-10 21:50 lane-2: review of ohttp-relay-send-a-request-through-oblivious-http: a separate reviewer run started
- 2026-12-10 21:52 lane-2: review of ohttp-relay-send-a-request-through-oblivious-http: the reviewer run ended after 1 min, exit 0
- 2026-12-10 21:52 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 21:52 lane-2: verify ohttp-relay-send-a-request-through-oblivious-http: exit 0: ohttp-relay-send-a-request-through-oblivious-http: verified
- 2026-12-10 21:52 lane-2: gates passed; done
