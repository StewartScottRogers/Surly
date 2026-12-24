<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-serve-a-dictionary

Verdict: ready for an independent review

Checked by the writer, not an independent reviewer, against `Book/REVIEW.md`, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS have not run.

1. All 10 cases pass twice in a row; lint is clean.
2. Compressed sizes are claimed only as under 200 bytes (94 and 115 were seen for a similar page), so a new compressor version does not break them.
3. curl decoding `dcb` from surl is not shown: curl offers both codings and surl then picks `dcz`. The older recipe shows curl decoding `dcb`.
4. The note on Git Bash rewriting values that start with `/` has no case, as verify runs through cmd.exe.
