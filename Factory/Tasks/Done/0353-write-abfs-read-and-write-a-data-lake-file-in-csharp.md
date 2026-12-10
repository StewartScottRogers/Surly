# Write the recipe abfs-read-and-write-a-data-lake-file-in-csharp
key: write-abfs-read-and-write-a-data-lake-file-in-csharp
kind: recipe
recipe: abfs-read-and-write-a-data-lake-file-in-csharp
depends: [write-abfs-read-and-write-a-data-lake-file]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfs-read-and-write-a-data-lake-file`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `abfs-read-and-write-a-data-lake-file` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading and Writing an Azure Data Lake File over abfs:// in C#
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfs-read-and-write-a-data-lake-file-in-csharp/`
Task, from the reader's side: Your C# test writes a file to an abfs:// filesystem that Surl.Api serves and reads it back with Curl.Api.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold abfs-read-and-write-a-data-lake-file-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `abfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py abfs-read-and-write-a-data-lake-file-in-csharp` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py abfs-read-and-write-a-data-lake-file-in-csharp` and `build.py --only abfs-read-and-write-a-data-lake-file-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-10 03:37 lane-2: started as author
- 2026-12-10 03:55 lane-2 (author): scaffolded with plan.py; wrote recipe.yml (10 cases), program.cs and recipe.adoc. `verify.py abfs-read-and-write-a-data-lake-file-in-csharp`: **verified**, 10/10 pass (Surl.Api 0.1.18, Curl.Api 0.4.0-preview.16, dotnet 11.0.100, windows). `lint.py` 0 findings; `build.py --only` clean. The programs do what the task needs; nothing bent. Defaults taken: (1) `.rel/p32` sourced, not the task's `.rel/p31` (newest pin wins; packages.yml already at preview.16); (2) tier new-protocols, chapter 01-object-stores, as planned; (3) a plain file-based program, no MSTest, matching the sibling abfss C# recipe; (4) Solution signs with Shared Key, Bearer token shown on a second read-only server with AllowPlaintextAuthentication, as in the console twin; (5) the console twin's `-v` claims dropped (no verbose output in Curl.Api to check). See Also links the console twin and the abfss C# recipe; the console twin does not link back (another recipe, not mine to edit; noted in the inbox). Plan row was already `drafted`. Inbox line appended.
- 2026-12-10 03:40 lane-2: verify abfs-read-and-write-a-data-lake-file-in-csharp: exit 0: abfs-read-and-write-a-data-lake-file-in-csharp: verified
- 2026-12-10 03:40 lane-2: review of abfs-read-and-write-a-data-lake-file-in-csharp: a separate reviewer run started
- 2026-12-10 03:41 lane-2: review of abfs-read-and-write-a-data-lake-file-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-10 03:41 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 03:42 lane-2: verify abfs-read-and-write-a-data-lake-file-in-csharp: exit 0: abfs-read-and-write-a-data-lake-file-in-csharp: verified
- 2026-12-10 03:42 lane-2: gates passed; done
