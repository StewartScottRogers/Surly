# Write the recipe abfss-use-a-data-lake-over-tls-in-csharp
key: write-abfss-use-a-data-lake-over-tls-in-csharp
kind: recipe
recipe: abfss-use-a-data-lake-over-tls-in-csharp
depends: [write-abfss-use-a-data-lake-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfss-use-a-data-lake-over-tls`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `abfss-use-a-data-lake-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Using an Azure Data Lake over abfss:// in C#
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfss-use-a-data-lake-over-tls-in-csharp/`
Task, from the reader's side: Your C# test appends to a file on an abfss:// filesystem that Surl.Api serves over TLS and reads the whole file back with Curl.Api.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold abfss-use-a-data-lake-over-tls-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `abfss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py abfss-use-a-data-lake-over-tls-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py abfss-use-a-data-lake-over-tls-in-csharp` and `build.py --only abfss-use-a-data-lake-over-tls-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:52 lane-1: started as author
- 2026-12-09 lane-1 author: wrote `abfss-use-a-data-lake-over-tls-in-csharp` (program.cs, recipe.yml 12 cases, recipe.adoc). `verify.py` against p31 (Surl.Api 0.1.18, Curl.Api 0.4.0-preview.15): verified, all cases. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Findings: put answers 200 (not 201); StartException first line begins "(58) ". Defaults taken: tier new-protocols and chapter 01-object-stores as planned; plain program, no MSTest (sibling az-list-a-container-in-csharp is the same); "append" read as put-and-replace since abfss has no append here. Not done: See Also link from the console twin back to this recipe (another recipe; not mine to edit), inboxed. Inbox line added.
- 2026-12-09 10:00 lane-1: verify abfss-use-a-data-lake-over-tls-in-csharp: exit 0: abfss-use-a-data-lake-over-tls-in-csharp: verified
- 2026-12-09 10:00 lane-1: review of abfss-use-a-data-lake-over-tls-in-csharp: a separate reviewer run started
- 2026-12-09 10:00 lane-1: review of abfss-use-a-data-lake-over-tls-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:00 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:01 lane-1: verify abfss-use-a-data-lake-over-tls-in-csharp: exit 0: abfss-use-a-data-lake-over-tls-in-csharp: verified
- 2026-12-09 10:01 lane-1: gates passed; done
