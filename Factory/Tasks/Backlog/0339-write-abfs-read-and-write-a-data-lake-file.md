# Write the recipe abfs-read-and-write-a-data-lake-file
key: write-abfs-read-and-write-a-data-lake-file
kind: recipe
recipe: abfs-read-and-write-a-data-lake-file
depends: []
status: ready
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfs-read-and-write-a-data-lake-file`). The surface is the console (surl and curl).

Title: Reading and Writing an Azure Data Lake File over abfs://
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfs-read-and-write-a-data-lake-file/`
Task, from the reader's side: Your job reads and writes Azure Data Lake Storage Gen2 files; you want surl to stand in for the account over plain abfs://, and curl to upload a file and read it back.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold abfs-read-and-write-a-data-lake-file` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `abfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [ ] Every claim is a case in `recipe.yml`; `verify.py abfs-read-and-write-a-data-lake-file` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [ ] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py abfs-read-and-write-a-data-lake-file` and `build.py --only abfs-read-and-write-a-data-lake-file` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
