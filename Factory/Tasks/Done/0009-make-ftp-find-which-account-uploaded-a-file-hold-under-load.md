# Make ftp-find-which-account-uploaded-a-file pass under parallel load
key: steady-ftp-find-which-account-uploaded-a-file
kind: revision
recipe: ftp-find-which-account-uploaded-a-file
depends: [separate-review-lane]
status: done
## Why
The first unattended shift (0005, verify against p22 on Windows at `-j 8`) found this recipe flaky: case `default-level-records-nothing` timed out after 30 s while verify ran 8 recipes at once. It passed on retry, but CI also runs recipes side by side, and a flaky claim makes every release look broken.
## Acceptance
- [x] The cause is found and fixed in the recipe (a wait on readiness rather than on time, a limit set for the case, or a claim narrowed to what holds), not by lengthening a timeout alone
- [x] `verify.py -j 8 ftp-find-which-account-uploaded-a-file` passes 10 runs in a row while other recipes run beside it (for example with `--shard` over the rest of its chapter)
- [x] The claim the case proves is unchanged, or the change is in `review.md`
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written from 0005's Log.
- 2026-12-03 17:45 lane-1: started as author
- 2026-12-03 lane-1 (author): done. Cause: `settled.sh` never saw its condition come true, so every call waited out all 25 tries (6.6 s on an idle Windows machine, each try starting several MSYS processes; past the 30 s case limit under load). In the `-v` log ` opened: ` also matched `Data connection opened:`, which has no `ended;` line; the default-level log never writes `ended;` at all.
  - Fix: `settled.sh` counts only `* Exchange N opened:` and `* Exchange N ended;`. Case `default-level-records-nothing` no longer calls it (nothing to wait for there; surl at d865bc0e1 writes its log with AutoFlush, and the opened line is in it when curl returns). New case `default-level-records-no-end` proves the reason. Prose and script comment now say 25 tries, not 5 seconds. No timeout lengthened; the claim of `default-level-records-nothing` is unchanged.
  - Gates (Windows, .rel/p23): lint 0 findings; verify verified (about 3 s); build --only clean. `verify.py -j 8` on this key passed 10 runs in a row while the other 17 recipes of its chapter ran with `--no-write -j 7` in a loop (every completed load pass 17 of 17). Free memory stayed above 92 GB of 125 GB.
  - A first 10-run attempt does not count: the load loop passed keys with trailing slashes and ran 0 recipes. Redone with correct keys.
  - Not changed (outside this task's recipe): these recipes also contain `grep -c ' opened: '` and may have the same slow wait; worth a revision task each after checking: http-download-several-files-at-once, smtp-catch-a-duplicate-from-a-lost-reply, ftp-see-which-command-broke-a-transfer, http-compare-a-good-and-a-bad-request, http-find-the-request-that-failed. The -csharp and -from-an-agent siblings were not checked.
  - default taken: none from the table. `editorial/log.md` not edited (not in the author lane's list for a revision).
- 2026-12-03 17:52 lane-1: verify ftp-find-which-account-uploaded-a-file: exit 0: ftp-find-which-account-uploaded-a-file: verified
- 2026-12-03 17:52 lane-1: review of ftp-find-which-account-uploaded-a-file: a separate reviewer run started
- 2026-12-03 17:55 lane-1: review of ftp-find-which-account-uploaded-a-file: the reviewer run ended after 3 min, exit 0
- 2026-12-03 17:55 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 17:55 lane-1: verify ftp-find-which-account-uploaded-a-file: exit 0: ftp-find-which-account-uploaded-a-file: verified
- 2026-12-03 17:55 lane-1: failed: gate review_accepted: Book/parts/02-working-servers/chapters/12-diagnosing-from-what-was-recorded/recipes/ftp-find-which-account-uploaded-a-file/review.md: verdict is 'send back', not accept. Findings: Checked against surl 0.1.16 and curl 8.22.0 (`.rel/p23`) on Windows, 2026-12-03: `Book/REVIEW.md`; `lint.py` 0 findings; `verify.py` on this key verified, 11 cases, after the changes below; `build.py --only` on this key clean; `run.sh` and two probes run by hand in scratch folders. `run.ps1` was read, not run. The ten loaded `-j 8` runs of task 0009 were not repeated.  ## Findings  Open, and the reason for the send-back:  1. **The script can name the wrong account.** `-v` logs uploaded data as `#n < ...` lines, the same shape as a command. Probe: `alice` uploaded `export.csv`, then `bob` uploaded `notes.txt`, whose one line is `STOR export.csv` ending in carriage return and line feed. `who-stored.sh surl.log export.csv` printed `last stored by bob`, though `bob` never stored that file. To satisfy: `who-stored.sh` ignores `<` lines between `Data connection opened` and `Data connection closed` of the same exchange (allowing for data whose last line has no line end, after which check how the next log line starts), and a new case uploads such a file and expects `alice`. 2. **The Solution as generated does not produce its own output.** The block and `run.sh` start the servers and read t
- 2026-12-03 17:55 lane-1: started as author
- 2026-12-03 lane-1 (author, second run): done. Applied the review's findings.
  - 1 (wrong account): `who-stored.sh` skips `<` lines between `Data connection opened` and `closed` of an exchange. A probe showed data with no final line end is still logged as its own line, with `closed` on the next, so no extra handling is needed. New case `command-in-a-file-not-counted` (fixture `notes.txt`).
  - 2 and 3 (Solution made no output, showed unused servers): the Solution now runs new fixture `uploads.sh {{port}}` first, so the block, `run.sh` and `run.ps1` upload, and only `main` is shown. A script rather than `curl` lines in the case, so the generated sentence naming who prints the output stays true. The `solution` case claim now includes the uploads and checks `site/export.csv`; `alice-stores`, `bob-replaces`, `too-big-refused` are unchanged but now run after the log counts, which therefore stay as they were.
  - 5: the claim of `password-nowhere` stops at the password. 4 left (minor).
  - The claim of `default-level-records-nothing` (the flaky case) is unchanged.
  - Gates (Windows, .rel/p23): lint 0 findings; verify verified; build --only clean; `run.sh` and `run.ps1` run in scratch copies, both exit 0 with the expected three lines. `verify.py -j 8` on this key passed 10 runs in a row while the other 17 recipes of the chapter ran with `--no-write -j 7` in a loop (3 load passes, each exit 0). Free memory 91 GB before the load.
  - default taken: none from the table. `editorial/log.md` not edited (not in the author lane's list for a revision). `review.md` left for the reviewer.
- 2026-12-03 18:01 lane-1: verify ftp-find-which-account-uploaded-a-file: exit 0: ftp-find-which-account-uploaded-a-file: verified
- 2026-12-03 18:01 lane-1: review of ftp-find-which-account-uploaded-a-file: a separate reviewer run started
- 2026-12-03 18:04 lane-1: review of ftp-find-which-account-uploaded-a-file: the reviewer run ended after 3 min, exit 0
- 2026-12-03 18:04 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-03 18:05 lane-1: verify ftp-find-which-account-uploaded-a-file: exit 0: ftp-find-which-account-uploaded-a-file: verified
- 2026-12-03 18:05 lane-1: gates passed; done
