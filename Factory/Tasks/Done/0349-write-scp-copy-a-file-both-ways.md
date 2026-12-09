# Write the recipe scp-copy-a-file-both-ways
key: write-scp-copy-a-file-both-ways
kind: recipe
recipe: scp-copy-a-file-both-ways
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `scp` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `scp-copy-a-file-both-ways`). The surface is the console (surl and curl).

Title: Copying a File Both Ways with SCP
Place: `Book/parts/03-secure-servers/chapters/03-serving-over-ssh/recipes/scp-copy-a-file-both-ways/`
Task, from the reader's side: Your deployment script copies files with scp; you want a surl SSH server to receive an upload and give it back, so the script can be tested on one machine.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold scp-copy-a-file-both-ways` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `scp` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py scp-copy-a-file-both-ways` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py scp-copy-a-file-both-ways` and `build.py --only scp-copy-a-file-both-ways` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 09:49 lane-1: started as author
- 2026-12-09 lane-1: wrote recipe.yml (6 cases) and recipe.adoc; lint 0 findings; verify.py: verified (pins p31, Surl v0.1.18, Curl v0.4.0-preview.15); build --only clean; plan row drafted; inbox line added. Defaults taken: tier secure-servers, chapter 03-serving-over-ssh (as planned); throwaway host key with -k.
- 2026-12-09 09:50 lane-1: verify scp-copy-a-file-both-ways: exit 0: scp-copy-a-file-both-ways: verified
- 2026-12-09 09:50 lane-1: review of scp-copy-a-file-both-ways: a separate reviewer run started
- 2026-12-09 09:50 lane-1: review of scp-copy-a-file-both-ways: the reviewer run ended after 1 min, exit 0
- 2026-12-09 09:50 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 09:50 lane-1: verify scp-copy-a-file-both-ways: exit 0: scp-copy-a-file-both-ways: verified
- 2026-12-09 09:51 lane-1: gates passed; done
