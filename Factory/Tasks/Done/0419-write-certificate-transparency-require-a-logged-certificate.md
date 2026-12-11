# Write the recipe certificate-transparency-require-a-logged-certificate
key: write-certificate-transparency-require-a-logged-certificate
kind: recipe
recipe: certificate-transparency-require-a-logged-certificate
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `certificate-transparency` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `certificate-transparency-require-a-logged-certificate`). The surface is the console (surl and curl).

Title: Requiring a Certificate Logged in Certificate Transparency
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/certificate-transparency-require-a-logged-certificate/`
Task, from the reader's side: You want curl to refuse any server certificate that was not logged in Certificate Transparency, with --require-sct and a log list.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold certificate-transparency-require-a-logged-certificate` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `certificate-transparency` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py certificate-transparency-require-a-logged-certificate` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py certificate-transparency-require-a-logged-certificate` and `build.py --only certificate-transparency-require-a-logged-certificate` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 02:59 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded; recipe written. Found (Curl ADR-1129 and its source at v0.4.0-preview.17): `--require-sct <v3 log list>` runs after curl accepts the chain, needs the issuer certificate the server sent (the issuer key hash), reads only `operators[].logs[].key` and derives each log ID itself; at least one embedded v1 SCT from a listed log, not in the future, with a verifying signature lets the chain stand; anything else is exit 60. Both sides are proved: `ct-log.py` (fixture; Python standard library, `openssl` signs) plays a log of the recipe's own, writes its list, signs the leaf's TBSCertificate as RFC 6962 3.2 says and re-issues the leaf with the SCT extension. 9 cases: solution (0), SCT embedded (openssl text), no-SCT leaf refused (60), same without the option (0), other log's list (60), `-k` still refused (60), list missing (60), list not JSON (60), no value (2). Found on the way: `surl` v0.1.18 on Windows crashes at start (unhandled CryptographicException, 0xE0434352) on chains whose intermediate is `CN=Test Intermediate`, because 37 such intermediates from earlier runs sit in `Cert:\CurrentUser\CA` (each successful start adds one); `https-serve-a-certificate-chain` verifies broken today for that reason. The recipe takes names of its own (`Transparency Test Root`/`Intermediate`) and says why in a recipe.yml comment only (no case proves the crash, so the prose does not claim it). Also: a root-signed leaf sent beside its root leaves curl no issuer (Windows' TLS stack drops the root), and a leaf sent alone is filled in from the same store, so neither is a case. `verify.py certificate-transparency-require-a-logged-certificate` with `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, all 9 pass (the first run, with the `Test` names, was broken: server main exited 3762504530). `lint.py` 0 findings; `build.py --only` rendered. Plan row is `drafted` (the scaffold set it). Defaults taken: tier, chapter and title as planned; `protocols: [certificate-transparency]`; schema 2 (for `setup:`); the CA names of the recipe's own; the crowded certificate store left alone (not this lane's to clear; question in the inbox). Bibliography gained `curl-adr-1129`. Surl request row 20 added (the crash; Surl needs no new server, since serving a chain is all CT needs of it). No Curl fault found. Proposed line and the store question appended to `Factory/Decisions-Inbox.md`.
- 2026-12-11 03:08 lane-2: verify certificate-transparency-require-a-logged-certificate: exit 0: certificate-transparency-require-a-logged-certificate: verified
- 2026-12-11 03:08 lane-2: review of certificate-transparency-require-a-logged-certificate: a separate reviewer run started
- 2026-12-11 03:09 lane-2: review of certificate-transparency-require-a-logged-certificate: the reviewer run ended after 1 min, exit 0
- 2026-12-11 03:09 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 03:09 lane-2: verify certificate-transparency-require-a-logged-certificate: exit 0: certificate-transparency-require-a-logged-certificate: verified
- 2026-12-11 03:09 lane-2: gates passed; done
