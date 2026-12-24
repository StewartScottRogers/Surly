<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-take-uploads-that-resume-in-csharp

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 5 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. Expiry is on a clock the test moves, inside a fault override that returns no fault, so nothing waits.
2. The offsets are read from what the server received, which shows the client resumed and did not start again.
