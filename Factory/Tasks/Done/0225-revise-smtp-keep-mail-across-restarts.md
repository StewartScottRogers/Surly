# Revise smtp-keep-mail-across-restarts as its review asks
key: revise-smtp-keep-mail-across-restarts-2026-12-03
kind: revision
recipe: smtp-keep-mail-across-restarts
depends: []
status: done
## Why
The review in 0018-review-smtp-keep-mail-across-restarts.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/02-working-servers/chapters/02-running-a-mail-server/recipes/smtp-keep-mail-across-restarts/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-03 runner: written from 0018-review-smtp-keep-mail-across-restarts.md's send-back.
- 2026-12-03 19:07 lane-1: started as author
- 2026-12-03 lane-1 (author): findings 1-5 applied. 1 and 2: the Solution is now the fixture `keep.sh`, shown in full, which starts surl on its own folder `store`, sends, waits, flags, stops it with `kill -9`, starts it again and fetches; `seed:` is gone, so the Solution block and run scripts reach no server they did not start. 3: the prose no longer speaks of cases, fixtures or `restart:` keys. 4: Problem reworded as the review suggests. 5: `on-disk` claim gives both paths. New cases `delivered` and `message-kept` carry what the old seed and solution proved on the `kept` server; `data/readme.txt` replaced by `data/.keep`.
- 2026-12-03 lane-1 (author): defaults taken (not in Defaults.md): (a) the restart is shown by a script within schema 2, so no mechanic task for build.py; (b) `memory-before` sends and waits for its own message; (c) `keep.sh` needs a POSIX shell (Git Bash on Windows), as other recipes' scripts do. No question for the author, so nothing added to the inbox; editorial log not touched.
- 2026-12-03 lane-1 (author): with the .rel/p23 pins on windows: lint 0 findings, verify verified, build --only clean; run.sh and run.ps1, each copied alone into an empty directory with the pinned surl and curl on PATH, printed the message and `* SEARCH 1` and exited 0. The C# and agent twins restart inside their own solution programs and do not share findings 1 or 2 (read only, not changed). The second Acceptance box is the review lane's.
- 2026-12-03 19:12 lane-1: verify smtp-keep-mail-across-restarts: exit 0: smtp-keep-mail-across-restarts: verified
- 2026-12-03 19:12 lane-1: review of smtp-keep-mail-across-restarts: a separate reviewer run started
- 2026-12-03 19:20 lane-1: review of smtp-keep-mail-across-restarts: the reviewer run ended after 9 min, exit 0
- 2026-12-03 19:20 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 19:21 lane-1: verify smtp-keep-mail-across-restarts: exit 0: smtp-keep-mail-across-restarts: verified
- 2026-12-03 19:21 lane-1: gates passed; done
