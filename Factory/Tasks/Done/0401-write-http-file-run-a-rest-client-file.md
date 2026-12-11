# Write the recipe http-file-run-a-rest-client-file
key: write-http-file-run-a-rest-client-file
kind: recipe
recipe: http-file-run-a-rest-client-file
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `http-file` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `http-file-run-a-rest-client-file`). The surface is the console (surl and curl).

Title: Running a .http File from the Command Line
Place: `Book/parts/06-scenarios/chapters/10-running-in-ci-and-scripts/recipes/http-file-run-a-rest-client-file/`
Task, from the reader's side: Your team keeps API requests in a Visual Studio or VS Code .http file, and you want CI to run the same file against a surl server with --http-file and a named environment.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold http-file-run-a-rest-client-file` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `http-file` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py http-file-run-a-rest-client-file` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py http-file-run-a-rest-client-file` and `build.py --only http-file-run-a-rest-client-file` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 00:07 lane-2: started as author
- 2026-12-11 00:20 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (8 cases) and recipe.adoc from Curl's ADR-1073 and the pinned binaries' behaviour, prototyped first in a scratch folder. `verify.py http-file-run-a-rest-client-file` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 8/8 cases pass (first run was broken on one case only because the `-K` refusal's stderr line wraps; the expectation now matches the unwrapped part). `lint.py http-file-run-a-rest-client-file`: 0 findings. `build.py --only http-file-run-a-rest-client-file`: rendered. Plan row status `drafted`. Bibliography gained `curl-adr-1073` (exists at tag v0.4.0-preview.17). Surl: no server missing (the HTTP file server with `--allow-uploads` and `--user` serves the feature), so no row in the Surl request. Found: Curl exits 2, not ADR-1073's 26, for an unreadable .http or environment file; not claimed in the recipe, written in the inbox for the planner to file. Found: `-f` before `--http-file` reaches only the first request and the run's exit is the last request's; the recipe proves and says this, and the inbox holds the question whether Curl should apply such options to every request. Defaults taken: tier scenarios and chapter 10-running-in-ci-and-scripts as planned; title kept as planned; environments `dev`/`ci` choose a tenant folder (the port is dynamic, so it comes through `{{$processEnv SURL_PORT}}`, not the environment file); token through `{{$processEnv API_TOKEN}}` with `--allow-plaintext-auth`, as in `curl-parameterise-a-suite-with-variables`. Inbox line added for the author's accept. Review lane still to run.
- 2026-12-11 00:14 lane-2: verify http-file-run-a-rest-client-file: exit 0: http-file-run-a-rest-client-file: verified
- 2026-12-11 00:14 lane-2: review of http-file-run-a-rest-client-file: a separate reviewer run started
- 2026-12-11 00:25 lane-2: review of http-file-run-a-rest-client-file: the reviewer run ended after 12 min, exit 0
- 2026-12-11 00:25 lane-2: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 00:26 lane-2: verify http-file-run-a-rest-client-file: exit 0: http-file-run-a-rest-client-file: verified
- 2026-12-11 00:26 lane-2: gates passed; done
