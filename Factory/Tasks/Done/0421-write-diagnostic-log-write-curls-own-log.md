# Write the recipe diagnostic-log-write-curls-own-log
key: write-diagnostic-log-write-curls-own-log
kind: recipe
recipe: diagnostic-log-write-curls-own-log
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `diagnostic-log` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `diagnostic-log-write-curls-own-log`). The surface is the console (surl and curl).

Title: Writing Curl's Own Diagnostic Log
Place: `Book/parts/01-foundations/chapters/08-finding-out-why-a-fetch-failed/recipes/diagnostic-log-write-curls-own-log/`
Task, from the reader's side: A fetch fails and -v does not show why, and you want curl's own diagnostic log with --log-level and --log-file.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold diagnostic-log-write-curls-own-log` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `diagnostic-log` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py diagnostic-log-write-curls-own-log` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py diagnostic-log-write-curls-own-log` and `build.py --only diagnostic-log-write-curls-own-log` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 03:40 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with plan.py (plan row now `drafted`); wrote recipe.yml (11 cases) and recipe.adoc. Probed Curl v0.4.0-preview.17: `--log-level` takes none, error, warning, info, verbose (case-insensitive); debug, trace, off, numbers are exit 2; `--log-file` alone means info; no `--log-file` writes the log to standard error; none makes no file; an unopenable file is a warning only, exit 0; each run overwrites the file (seen, not claimed). verify.py diagnostic-log-write-curls-own-log (source .rel/p33/env.sh, windows): verified, 11/11. lint.py: exit 0, two forward references to the planned C# and agent siblings (allowed). build.py --only: clean. Defaults taken: tier, chapter and title as planned; refused-connection cases use {{port2}} with nothing listening. No Surl server missing (surl --directory); no Curl fault. Inbox: proposal line, plus a planner question (the C# sibling's row says "debug level", which the console refuses). Review lane still to run.
- 2026-12-11 03:43 lane-2: verify diagnostic-log-write-curls-own-log: exit 0: diagnostic-log-write-curls-own-log: verified
- 2026-12-11 03:43 lane-2: review of diagnostic-log-write-curls-own-log: a separate reviewer run started
- 2026-12-11 03:45 lane-2: review of diagnostic-log-write-curls-own-log: the reviewer run ended after 2 min, exit 0
- 2026-12-11 03:45 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 03:45 lane-2: verify diagnostic-log-write-curls-own-log: exit 0: diagnostic-log-write-curls-own-log: verified
- 2026-12-11 03:45 lane-2: gates passed; done
