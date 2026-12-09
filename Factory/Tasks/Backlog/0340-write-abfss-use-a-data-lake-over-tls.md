# Write the recipe abfss-use-a-data-lake-over-tls
key: write-abfss-use-a-data-lake-over-tls
kind: recipe
recipe: abfss-use-a-data-lake-over-tls
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfss-use-a-data-lake-over-tls`). The surface is the console (surl and curl).

Title: Using an Azure Data Lake over abfss://
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfss-use-a-data-lake-over-tls/`
Task, from the reader's side: Your job uses abfss:// as it does in production; you want surl to serve the Data Lake account over TLS with your own certificate, and curl to append to a file and read it.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold abfss-use-a-data-lake-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `abfss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py abfss-use-a-data-lake-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py abfss-use-a-data-lake-over-tls` and `build.py --only abfss-use-a-data-lake-over-tls` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
