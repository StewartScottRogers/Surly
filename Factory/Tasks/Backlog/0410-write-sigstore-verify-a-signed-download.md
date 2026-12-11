# Write the recipe sigstore-verify-a-signed-download
key: write-sigstore-verify-a-signed-download
kind: recipe
recipe: sigstore-verify-a-signed-download
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `sigstore` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `sigstore-verify-a-signed-download`). The surface is the console (surl and curl).

Title: Verifying a Download Signed with Sigstore
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/sigstore-verify-a-signed-download/`
Task, from the reader's side: Your project signs its releases with Sigstore, and you want curl to check the bundle's signature, certificate chain and signer identity with --sigstore-bundle before it writes the file.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold sigstore-verify-a-signed-download` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `sigstore` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py sigstore-verify-a-signed-download` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py sigstore-verify-a-signed-download` and `build.py --only sigstore-verify-a-signed-download` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
