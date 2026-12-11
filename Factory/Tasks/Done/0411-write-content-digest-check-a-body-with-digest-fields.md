# Write the recipe content-digest-check-a-body-with-digest-fields
key: write-content-digest-check-a-body-with-digest-fields
kind: recipe
recipe: content-digest-check-a-body-with-digest-fields
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `content-digest` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `content-digest-check-a-body-with-digest-fields`). The surface is the console (surl and curl).

Title: Checking a Body with Content-Digest Fields
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/content-digest-check-a-body-with-digest-fields/`
Task, from the reader's side: Your API sends Content-Digest and Repr-Digest fields, and you want curl to send them with its own uploads and check the server's with --content-digest.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold content-digest-check-a-body-with-digest-fields` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `content-digest` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py content-digest-check-a-body-with-digest-fields` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py content-digest-check-a-body-with-digest-fields` and `build.py --only content-digest-check-a-body-with-digest-fields` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:48 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with `plan.py scaffold`; wrote recipe.yml (23 cases) and recipe.adoc. Found: surl v0.1.18 sends no Content-Digest/Repr-Digest, does not check one it is sent (a PUT with a wrong digest is stored, 201) and cannot add a response header, so the API is `digest-server.py`, a Python standard-library stand-in fixture (as the task allows); the recipe says so, and surl takes the PUT uploads and serves a file with no digest. curl (v0.4.0-preview.17) does what ADR-1094 says: Want- fields on every request, SHA-256 Content-Digest and Repr-Digest only on -d/--data-binary bodies (none for -T or -F; the recipe tells the reader to upload with `-X PUT --data-binary @file`), a -H field kept as given, SHA-256 and SHA-512 checked, mismatch exit 56, md5 and unparsable fields ignored. No Curl fault, so nothing for the inbox beyond the accept line. `verify.py content-digest-check-a-body-with-digest-fields` (source .rel/p33/env.sh, windows): verified, 23 of 23 (first run broke on three CRLF expectations in my cases, fixed in the book). `lint.py`: only the two allowed forward references (the -in-csharp and -from-an-agent twins, not written yet). `build.py --only`: rendered. Plan row status `drafted` (already set by scaffold). Bibliography: added `curl-adr-1094`. Surl request item 3 now names this recipe. Accept line in Factory/Decisions-Inbox.md. Defaults taken: tier `advanced`, chapter 10-checking-what-a-download-delivered and title as planned; `protocols: [content-digest]`; schema 1; Python stand-in for the server surl lacks. Review lane still to run.
- 2026-12-11 01:52 lane-1: verify content-digest-check-a-body-with-digest-fields: exit 0: content-digest-check-a-body-with-digest-fields: verified
- 2026-12-11 01:52 lane-1: review of content-digest-check-a-body-with-digest-fields: a separate reviewer run started
- 2026-12-11 01:54 lane-1: review of content-digest-check-a-body-with-digest-fields: the reviewer run ended after 2 min, exit 0
- 2026-12-11 01:54 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 01:54 lane-1: verify content-digest-check-a-body-with-digest-fields: exit 0: content-digest-check-a-body-with-digest-fields: verified
- 2026-12-11 01:54 lane-1: gates passed; done
