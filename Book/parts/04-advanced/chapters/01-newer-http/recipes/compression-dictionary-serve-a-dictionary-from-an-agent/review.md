<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-serve-a-dictionary-from-an-agent

Verdict: accept, with findings the reviewer fixed

An independent review: the reviewer did not write this recipe. Judged against `Book/REVIEW.md` with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. All 4 cases pass; lint is clean. Linux and macOS have not run.

1. Fixed: nothing told a reader with a browser that dictionaries belong on `https` (RFC 9842, section 8). `curl-mcp` uses them over plain `http` here.
2. Fixed: a misspelled case name ended the program silently with exit 0. It now throws.
