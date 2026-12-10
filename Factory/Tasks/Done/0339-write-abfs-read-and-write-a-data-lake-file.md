# Write the recipe abfs-read-and-write-a-data-lake-file
key: write-abfs-read-and-write-a-data-lake-file
kind: recipe
recipe: abfs-read-and-write-a-data-lake-file
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `abfs` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `abfs-read-and-write-a-data-lake-file`). The surface is the console (surl and curl).

Title: Reading and Writing an Azure Data Lake File over abfs://
Place: `Book/parts/05-new-protocols/chapters/01-object-stores/recipes/abfs-read-and-write-a-data-lake-file/`
Task, from the reader's side: Your job reads and writes Azure Data Lake Storage Gen2 files; you want surl to stand in for the account over plain abfs://, and curl to upload a file and read it back.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold abfs-read-and-write-a-data-lake-file` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `abfs` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py abfs-read-and-write-a-data-lake-file` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py abfs-read-and-write-a-data-lake-file` and `build.py --only abfs-read-and-write-a-data-lake-file` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:38 lane-1: started as author
- 2026-12-09 lane-1 author: PARKED, no recipe written, no Acceptance box ticked. Found, against the pinned programs (Surl v0.1.18, Curl v0.4.0-preview.15, `.rel/p31`, windows): the task needs `curl` to talk to `surl` over plain `abfs://`, and the two do not meet.
  - `surl abfs://127.0.0.1:P/` is plain HTTP/1.1 by definition (Surl ADR-0109 decision 6; conformance row AzureStorage:Surl-Tls-2 says "the port's client reaches only port 443 over TLS, so no live test"). It listens with or without `--cert`/`--key`, and with `--az-plaintext`.
  - `curl abfs://lake@127.0.0.1:P/hello.txt` (with `-u devstoreaccount1:c2VjcmV0` or `--oauth2-bearer`, with and without `--cacert`, with `--proto-default http`) always speaks TLS: exit 35 `SEC_E_INVALID_TOKEN`, since the listener answers in clear. The `abfs://127.0.0.1:P/account/fs/file` emulator path form is refused, exit 3 (`names no file system before the @`).
  - The scheme that does pair is `abfss://` over TLS, which is the separate planned row `abfss-use-a-data-lake-over-tls` (task 0340 and kin). A plain-HTTP `curl http://127.0.0.1:P/lake/hello.txt` reaches the abfs listener (401 without a token), but that is not `abfs://` in curl, so ADR-0023 item 4 ("its steps use that scheme for real") is not met for the client.
  - Default taken: "If the programs do not do what the task needs, the recipe is not bent" (Acceptance). Nothing scaffolded, so no plan.yml status change and `verify.py`/`lint.py`/`build.py` were not run (no recipe exists). Probes: `build/probe.py` with the pinned binaries, four runs, listed above.
  - Not filed as a program task (an author lane cannot write `Faults.yml`); the question is in `Factory/Decisions-Inbox.md`. Marked decision-pending.
- 2026-12-09 09:40 lane-1: verify abfs-read-and-write-a-data-lake-file: exit 0: (no output)
- 2026-12-09 09:40 lane-1: failed: gate build_one: python3 Book/build/build.py --only abfs-read-and-write-a-data-lake-file exited 1 --only: no recipe named abfs-read-and-write-a-data-lake-file 
- 2026-12-09 09:40 lane-1: started as author
- 2026-12-09 lane-1 author (second run): still PARKED, decision-pending. No recipe folder exists, so there is nothing to verify, lint or build; the earlier `verify.py` exit 0 with no output and the `build.py --only` failure ("no recipe named") are both from that. Default taken: the recipe is not bent to fit (Acceptance). The question (options a, b, c) is already in `Factory/Decisions-Inbox.md`, so it is not repeated. No Acceptance box ticked.
- 2026-12-09 09:40 lane-1: verify abfs-read-and-write-a-data-lake-file: exit 0: (no output)
- 2026-12-09 09:40 lane-1: failed: gate build_one: python3 Book/build/build.py --only abfs-read-and-write-a-data-lake-file exited 1 --only: no recipe named abfs-read-and-write-a-data-lake-file 
- 2026-12-09 09:40 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-09 12:24 planner (interactive): **Answered 2026-12-09 by the author: (a), file a Curl bug.** Filed as item 3 of `Documentation/Bug-Reports/2026-12-09T1223-Curl-bug-report.md`, sent to the curl session. 0339, 0353 and 0354 stay parked until a Curl release fixes it.
- 2026-12-10 planner (interactive): Curl v0.4.0-preview.16 fixes item 3 (BL-6606: abfs:// is plain HTTP, port 80 by default; abfss:// is TLS). Probed with .rel/p32: `curl --oauth2-bearer ... abfs://data@127.0.0.1:<port>/hello.txt` reaches `surl abfs://` over HTTP and gets its Data Lake answer (preview.15 exited 35). Ready again; the author's answer (a) stands, write the recipe as planned. 0353 and 0354 follow it.
- 2026-12-10 03:33 lane-1: started as author
- 2026-12-10 lane-1 author: WRITTEN. `plan.py scaffold` made the folder; `recipe.yml` (schema 2, 12 cases, two servers) and `recipe.adoc` written. `verify.py abfs-read-and-write-a-data-lake-file`: **verified**, 12 of 12 pass (Surl 0.1.18, curl 8.23.0 = Curl v0.4.0-preview.16, windows). `lint.py abfs-read-and-write-a-data-lake-file`: 0 findings. `build.py --only abfs-read-and-write-a-data-lake-file`: rendered. `plan.py check`: plan and folders agree; row `drafted`. Inbox line appended.
  - Default taken: sourced `.rel/p32/env.sh`, not the `.rel/p31` the Acceptance names: p31's Curl preview.15 cannot speak plain `abfs://` (the reason this task was parked), and the planner's 2026-12-10 entry probed with p32 (conflicting instructions: the newest).
  - Default taken: the Solution uses Shared Key (`-u`), not a Bearer token. Found by probe: over plain `abfs://`, surl v0.1.18 refuses a Bearer token it holds, 401 InvalidAuthenticationInfo, unless started with `--allow-plaintext-auth` (Surl README, loosening options); Shared Key passes without it, since it sends a signature, not the key. Both are claimed (`token-in-clear-refused`, `token-in-clear-allowed` on a second server `loose`). The planner's "--oauth2-bearer reaches surl abfs://" probe must have had the loosening option; not a program fault, no question raised.
  - Default taken: a wrong Shared Key is claimed as 403 AuthenticationFailed, what surl answers (my first draft guessed 401; the case decided it).
  - Note: `curl` on PATH after sourcing `env.sh` in Git Bash is another build (a debug libcurl with no `abfs`); `.rel/p32/bin/curl` holds only `curl.cmd`. verify.py uses `$SURLY_CURL` and is unaffected; probes must call `$SURLY_CURL` directly.
  - Tier new-protocols, chapter 01-object-stores, as planned. Copyright line in both files. Review lane still to run.
- 2026-12-10 03:36 lane-1: verify abfs-read-and-write-a-data-lake-file: exit 0: abfs-read-and-write-a-data-lake-file: verified
- 2026-12-10 03:36 lane-1: review of abfs-read-and-write-a-data-lake-file: a separate reviewer run started
- 2026-12-10 03:37 lane-1: review of abfs-read-and-write-a-data-lake-file: the reviewer run ended after 1 min, exit 0
- 2026-12-10 03:37 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 03:37 lane-1: verify abfs-read-and-write-a-data-lake-file: exit 0: abfs-read-and-write-a-data-lake-file: verified
- 2026-12-10 03:37 lane-1: gates passed; done
