<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-find-which-account-uploaded-a-file

Verdict: accept with fixes

Checked against surl 0.1.16 and curl 8.22.0 (`.rel/p23`) on Windows, 2026-12-03: `Book/REVIEW.md`; `verify.py` on this key verified, 14 cases, after the changes below; `lint.py` 0 findings; `build.py --only` on this key clean; `run.sh` run in a scratch copy on another port (exit 0, the expected three lines); a hand probe with a subfolder upload, an append, and a file holding a bare carriage return, binary bytes and `STOR export.csv`. `run.ps1` was read, not run. The loaded `-j 8` runs of task 0009 were not repeated.

## Findings

Fixed by the reviewer:

1. **A file of the same name in another folder is counted.** After `alice` stored `export.csv` and `bob` stored `old/export.csv`, `who-stored.sh surl.log export.csv` printed `last stored by bob`. The client sends `CWD old`, then `STOR export.csv`, and the script reads only the second. The prose did not say so. Added a paragraph to the Discussion stating the limit and pointing at the `CWD` line. **Added a missing case**, `same-name-in-a-folder-counted`.
2. **An append is not listed.** After `bob` appended with `curl -a`, the log held `APPE`, and the script still named the earlier uploader. The same new paragraph says so and says to search for `APPE`. **Added a missing case**, `append-not-counted`.
3. `recipe.adoc`: named `notes.txt` where the Discussion describes a file whose line looks like a command; the Solution block creates it and the prose did not say what it was for.
4. `recipe.adoc`: removed "one line per connection opened" from the sentence on the default log level. No case proves the count.

No existing case was changed. `verified.yml` and the generated files were rewritten by `verify.py` and `build.py`.

Left open, none blocking:

5. `who-stored.sh` could follow `CWD` and count `APPE`, which would remove the limits in findings 1 and 2. That changes the script and the two new cases, so it is a revision task if the author wants it.
6. The paragraph's last sentence, "Renames are not followed either", is a reading of the script, which looks only for `STOR`; no case renames a file.
7. No case proves that `settled.sh` gives up after 25 tries, that `--log-file` appends, or that the success reply is `226 Transfer complete`. The first two are plain readings of the script and the option; the reply was seen in the hand probe.
8. `notes.txt` and `uploads.sh` in this folder are new and untracked; they belong in the commit with the other fixtures. `verified.yml` does not.

The earlier review's open findings are resolved: uploaded data is no longer read as commands (`command-in-a-file-not-counted`; the probe's odd bytes were also skipped), the Solution makes its own uploads, it starts only `main`, and the claim of `password-nowhere` stops at the password.
