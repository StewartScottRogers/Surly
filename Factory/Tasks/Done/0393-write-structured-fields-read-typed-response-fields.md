# Write the recipe structured-fields-read-typed-response-fields
key: write-structured-fields-read-typed-response-fields
kind: recipe
recipe: structured-fields-read-typed-response-fields
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `structured-fields` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `structured-fields-read-typed-response-fields`). The surface is the console (surl and curl).

Title: Reading Structured Response Fields
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/structured-fields-read-typed-response-fields/`
Task, from the reader's side: Your server sends Structured Fields such as Cache-Status and Priority, and you want curl to parse them and show them typed with --structured-fields and -w.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold structured-fields-read-typed-response-fields` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `structured-fields` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py structured-fields-read-typed-response-fields` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py structured-fields-read-typed-response-fields` and `build.py --only structured-fields-read-typed-response-fields` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 22:27 lane-2: started as author
- 2026-12-10 23:05 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (12 cases) and recipe.adoc in `parts/04-advanced/chapters/01-newer-http/recipes/structured-fields-read-typed-response-fields/`. Found: surl 0.1.18 sends no Structured Field (checked `-D -` on a served file, with and without `Want-Repr-Digest`) and has no option to add a response header, so the fields come from `sf-server.py`, a Python standard-library fixture the recipe makes (the pattern of compression-dictionary-receive-a-dictionary-compressed-response); surl serves the same page in case `surl-sends-none`, and the Discussion says so. The steps use `--structured-fields`, `--no-structured-fields`, `-w %{structured_fields}`, `-w %{structured_field.<name>}` and `-v`. `verify.py structured-fields-read-typed-response-fields` with `.rel/p33/env.sh` sourced: **verified**, 12 of 12 cases pass (windows). `lint.py <key>` exit 0 (3 forward references "yet": the C# and agent siblings and content-digest-check-a-body-with-digest-fields, all planned); `build.py --only <key>` clean. Plan row status was already `drafted`. Bibliography: added `rfc9211`, `rfc9218`, `curl-adr-1152`. Acceptance box 4 met as written: Curl did everything the task needs and surl's gap is recorded above and in the recipe, so nothing was bent and no question was parked. Defaults taken: none beyond the planned tier and chapter. Inbox line appended for the author's accept.
- 2026-12-10 22:31 lane-2: verify structured-fields-read-typed-response-fields: exit 0: structured-fields-read-typed-response-fields: verified
- 2026-12-10 22:31 lane-2: review of structured-fields-read-typed-response-fields: a separate reviewer run started
- 2026-12-10 22:34 lane-2: review of structured-fields-read-typed-response-fields: the reviewer run ended after 2 min, exit 0
- 2026-12-10 22:34 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 22:34 lane-2: verify structured-fields-read-typed-response-fields: exit 0: structured-fields-read-typed-response-fields: verified
- 2026-12-10 22:34 lane-2: gates passed; done
