<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oblivious-doh-run-a-proxy-and-target-in-csharp

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- Reads both halves' events and waits up to 10 s for them, since an event can trail the answer.
