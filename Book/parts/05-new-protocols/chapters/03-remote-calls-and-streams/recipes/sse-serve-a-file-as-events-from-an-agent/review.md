<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sse-serve-a-file-as-events-from-an-agent

Verdict: ready for an independent review

Checked by the writer, not an independent reviewer, against `Book/REVIEW.md`, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS have not run.

1. All 5 cases pass twice in a row; lint is clean.
2. The live case waits for a reader with `list_streams` before it adds the event, at most 20 seconds.
