<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-receive-spans-from-a-client-from-an-agent

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 5 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. `read_spans` is checked by filter, never by position.
2. In `clear` the program does not print the span it clears; that it was accepted shows as no warning.
