# Write the recipe sigstore-verify-a-signed-download
key: write-sigstore-verify-a-signed-download
kind: recipe
recipe: sigstore-verify-a-signed-download
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `sigstore` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `sigstore-verify-a-signed-download`). The surface is the console (surl and curl).

Title: Verifying a Download Signed with Sigstore
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/sigstore-verify-a-signed-download/`
Task, from the reader's side: Your project signs its releases with Sigstore, and you want curl to check the bundle's signature, certificate chain and signer identity with --sigstore-bundle before it writes the file.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold sigstore-verify-a-signed-download` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `sigstore` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py sigstore-verify-a-signed-download` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py sigstore-verify-a-signed-download` and `build.py --only sigstore-verify-a-signed-download` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:42 lane-2: started as author
- 2026-12-11 02:20 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml` (20 cases) and `recipe.adoc`. Surl needs no new server: `surl --directory site` serves the release; no row added to the Surl request. The Sigstore material is fixtures made once for the recipe with Python `cryptography` (not committed): a self-signed P-256 test root `fulcio-root.pem`, a signing certificate it issued (SAN `release@example.org`, extension 1.3.6.1.4.1.57264.1.8 `https://issuer.example.org`, code-signing EKU, valid 2026-11-02 10:00-10:10 UTC), and v0.3 bundles whose tlog entry carries only `integratedTime` (10:05; 10:30 for the late one), as Curl's ADR-1101 reads only that; the prose says they stand in for Fulcio and Rekor. Behaviour read from the pinned source (`Curl.Extension.Sigstore.UnitLibrary`) and ADR-1101, then probed by hand against the pinned curl (my surl stopped by its PID). `verify.py sigstore-verify-a-signed-download` with `.rel/p33/env.sh`: **verified**, 20/20 pass (windows, curl 8.23.0 / Curl v0.4.0-preview.17, surl 0.1.18). `lint.py sigstore-verify-a-signed-download`: exit 0, two findings, both forward references to the planned `-in-csharp` and `-from-an-agent` twins (allowed). `build.py --only sigstore-verify-a-signed-download`: clean. Plan row already `drafted` (set by the scaffold). Bibliography: added `curl-adr-1101`. Inbox: the accept line, and a possible Curl fault (TLS advice printed after every `--sigstore-bundle` exit 60) for the planner. Defaults taken: tier advanced, chapter 10-checking-what-a-download-delivered and title as planned; the exit-60 advice documented as is pending the planner. Review lane still to run.
- 2026-12-11 01:46 lane-2: verify sigstore-verify-a-signed-download: exit 0: sigstore-verify-a-signed-download: verified
- 2026-12-11 01:46 lane-2: review of sigstore-verify-a-signed-download: a separate reviewer run started
- 2026-12-11 01:48 lane-2: review of sigstore-verify-a-signed-download: the reviewer run ended after 2 min, exit 0
- 2026-12-11 01:48 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 01:48 lane-2: verify sigstore-verify-a-signed-download: exit 0: sigstore-verify-a-signed-download: verified
- 2026-12-11 01:48 lane-2: gates passed; done
