<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sse-serve-a-file-as-events

Verdict: ready for an independent review

Checked by the writer, not an independent reviewer, against `Book/REVIEW.md`, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS have not run.

1. All 13 cases pass twice in a row; lint is clean.
2. The cut at 300 bytes falls inside event 2 with about 50 bytes to spare on each side, so a longer response head would need the number changed.
3. The `cut` server is `ready: none`: a bare connection spends the fault rule's one time.
4. The note on Git Bash rewriting `/orders=orders.txt` was seen by hand; verify runs through cmd.exe and has no case for it.
