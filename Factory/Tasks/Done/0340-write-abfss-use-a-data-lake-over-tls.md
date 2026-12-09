# Write the recipe abfss-use-a-data-lake-over-tls
key: write-abfss-use-a-data-lake-over-tls
kind: recipe
recipe: abfss-use-a-data-lake-over-tls
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfss-use-a-data-lake-over-tls`). The surface is the console (surl and curl).

Title: Using an Azure Data Lake over abfss://
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfss-use-a-data-lake-over-tls/`
Task, from the reader's side: Your job uses abfss:// as it does in production; you want surl to serve the Data Lake account over TLS with your own certificate, and curl to append to a file and read it.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold abfss-use-a-data-lake-over-tls` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `abfss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py abfss-use-a-data-lake-over-tls` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py abfss-use-a-data-lake-over-tls` and `build.py --only abfss-use-a-data-lake-over-tls` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:39 lane-1: started as author
- 2026-12-09 lane-1 author: scaffolded and wrote the recipe (15 cases, schema 2 because of `setup:`). `verify.py abfss-use-a-data-lake-over-tls`: verified against Surl v0.1.18 + Curl v0.4.0-preview.15 (.rel/p31). `lint.py` 0 findings; `build.py --only` clean; plan row status drafted. Finding: `curl -a -T` over abfss:// replaces the file, it does not append; recipe does not claim append, question inboxed. Defaults taken: tier new-protocols, chapter 01-object-stores (as planned); `protocols: [abfss]`; no case for `abfs://` (curl's is TLS-only, task 0339).
- 2026-12-09 09:43 lane-1: verify abfss-use-a-data-lake-over-tls: exit 0: abfss-use-a-data-lake-over-tls: verified
- 2026-12-09 09:43 lane-1: review of abfss-use-a-data-lake-over-tls: a separate reviewer run started
- 2026-12-09 09:43 lane-1: review of abfss-use-a-data-lake-over-tls: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:43 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:44 lane-1: verify abfss-use-a-data-lake-over-tls: exit 0: abfss-use-a-data-lake-over-tls: verified
- 2026-12-09 09:44 lane-1: gates passed; done
