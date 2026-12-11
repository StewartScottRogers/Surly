# Write the recipe plugin-protocol-teach-curl-a-new-scheme
key: write-plugin-protocol-teach-curl-a-new-scheme
kind: recipe
recipe: plugin-protocol-teach-curl-a-new-scheme
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `plugin-protocol` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `plugin-protocol-teach-curl-a-new-scheme`). The surface is the console (surl and curl).

Title: Teaching curl a New URL Scheme with a Helper Program
Place: `Book/parts/04-advanced/chapters/06-hooks-and-custom-servers/recipes/plugin-protocol-teach-curl-a-new-scheme/`
Task, from the reader's side: Your tools use an in-house URL scheme, and you want curl to fetch and upload with it through a curl-proto-<scheme> helper program on PATH.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold plugin-protocol-teach-curl-a-new-scheme` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `plugin-protocol` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py plugin-protocol-teach-curl-a-new-scheme` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py plugin-protocol-teach-curl-a-new-scheme` and `build.py --only plugin-protocol-teach-curl-a-new-scheme` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:24 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold`; wrote recipe.yml (10 cases) and recipe.adoc. The feature has no curl option (protocols.yml `options: []`), so the steps use it the only way it exists: a `curl-proto-vault` helper on PATH (sh script plus a `.cmd` shim for Windows' PATHEXT), backed by `surl --directory vault --allow-uploads --allow-anonymous` (http uploads need a login without `--allow-anonymous`). Contract from Curl ADR-1142, ADR-1248, ADR-1552 and Conformance/Extended/Plugin.md; all three added to the bibliography. Dropped claims no case proves (first PATH folder wins, `curl-proto-http` ignored, helper's stderr). `verify.py plugin-protocol-teach-curl-a-new-scheme` (source `.rel/p33/env.sh`, windows): verified, 10/10 pass. `lint.py` exit 0 with 2 findings, both forward references to the planned C# and agent siblings (allowed). `build.py --only` clean. Plan row status `drafted` (set by scaffold). Defaults taken: tier, chapter and title as planned; helper written once in sh and shimmed on Windows. No Surl request row needed; no Curl fault found. Inbox line added. Review lane still to run.
- 2026-12-11 04:28 lane-2: verify plugin-protocol-teach-curl-a-new-scheme: exit 0: plugin-protocol-teach-curl-a-new-scheme: verified
- 2026-12-11 04:28 lane-2: review of plugin-protocol-teach-curl-a-new-scheme: a separate reviewer run started
- 2026-12-11 04:31 lane-2: review of plugin-protocol-teach-curl-a-new-scheme: the reviewer run ended after 3 min, exit 0
- 2026-12-11 04:31 lane-2: the reviewer changed recipe.adoc, recipe.yml, vault/.surl/lock; lint, verify and build again
- 2026-12-11 04:31 lane-2: verify plugin-protocol-teach-curl-a-new-scheme: exit 0: plugin-protocol-teach-curl-a-new-scheme: verified
- 2026-12-11 04:31 lane-2: gates passed; done
