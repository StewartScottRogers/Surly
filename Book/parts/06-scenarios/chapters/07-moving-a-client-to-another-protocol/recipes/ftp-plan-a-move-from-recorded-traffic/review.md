<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-plan-a-move-from-recorded-traffic

Verdict: accept

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc and verified.yml, with `python3 Book/build/verify.py ftp-plan-a-move-from-recorded-traffic` on the newest `.rel/p*` pins (windows, 2026-12-05): all 4 cases pass (commands, solution, effects, workaround). I made no edits and added no case. The See Also targets and the bibliography keys `sftp-draft` and `rfc4217` exist.

## Findings

1. Fitness: the Problem is the reader's (read the FTP commands a client uses, try each over SFTP, report gaps) and the Solution does that and no more. No option is there only to pass the test.
2. Truth: each Discussion claim traces to a case. The command list, the `SIZE` that came with `RETR`, and `MDTM` coming from `-I` follow from `commands`. The rename replacing the file follows from `commands`. The exit `21` refusal, the `-I` gap and the unchanged `in/upload.csv` follow from `solution` and `effects`. Both workarounds follow from `workaround`. The refusal gets its reason (the SFTP draft) and says no loosening option was tried.
3. Nit, not fixed: "A file's bytes travel in the same record, between the server's `150` and its next reply" has no case of its own. It explains how to parse `get_exchanges` and is the only claim of that kind. An author may add a case that shows the `150` line, or cut the sentence.
4. Reader: acronyms are spelled out on first use; the FTP command names are protocol verbs, not acronyms. The recipe reads alone. The voice is plain, with no exclamation marks, "simply" or "just".
5. Machine: the case ids and claims are specific enough to port from, and the Problem sentence is enough to select the recipe from the index.
