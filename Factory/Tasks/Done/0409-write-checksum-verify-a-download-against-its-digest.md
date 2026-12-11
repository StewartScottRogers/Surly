# Write the recipe checksum-verify-a-download-against-its-digest
key: write-checksum-verify-a-download-against-its-digest
kind: recipe
recipe: checksum-verify-a-download-against-its-digest
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `checksum` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `checksum-verify-a-download-against-its-digest`). The surface is the console (surl and curl).

Title: Verifying a Download against Its SHA-256
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/checksum-verify-a-download-against-its-digest/`
Task, from the reader's side: You download a release with a published SHA-256, and you want curl itself to fail the transfer with --checksum when the file differs, not a separate step.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold checksum-verify-a-download-against-its-digest` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `checksum` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py checksum-verify-a-download-against-its-digest` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py checksum-verify-a-download-against-its-digest` and `build.py --only checksum-verify-a-download-against-its-digest` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:36 lane-1: started as author
- 2026-12-11 lane-1 (author): written. Probed the pinned Curl first: `--checksum <alg>:<hex>` (sha1, sha224, sha256, sha384, sha512, sha512-224, sha512-256, either case), mismatch exit 61 naming both digests, bad value exit 2, body written before the verdict (ADR-1096 says so; not a fault). Surl's `--directory` server is enough, so no stand-in and no Surl request row. `verify.py checksum-verify-a-download-against-its-digest` against `.rel/p33` (Surl 0.1.18, Curl 8.23.0 / v0.4.0-preview.17, windows): verified, 14 of 14 cases pass. `lint.py` clean apart from four forward references (the C# and agent siblings, `sigstore-verify-a-signed-download`), which the gate allows; `build.py --only` clean. Plan row set to `drafted`; bibliography gained `curl-adr-1096`; inbox line added. Defaults taken: tier, chapter and title as planned; schema 1. No Curl fault, nothing parked. Review lane still to run.
- 2026-12-11 01:40 lane-1: verify checksum-verify-a-download-against-its-digest: exit 0: checksum-verify-a-download-against-its-digest: verified
- 2026-12-11 01:40 lane-1: review of checksum-verify-a-download-against-its-digest: a separate reviewer run started
- 2026-12-11 01:42 lane-1: review of checksum-verify-a-download-against-its-digest: the reviewer run ended after 2 min, exit 0
- 2026-12-11 01:42 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 01:42 lane-1: verify checksum-verify-a-download-against-its-digest: exit 0: checksum-verify-a-download-against-its-digest: verified
- 2026-12-11 01:42 lane-1: gates passed; done
