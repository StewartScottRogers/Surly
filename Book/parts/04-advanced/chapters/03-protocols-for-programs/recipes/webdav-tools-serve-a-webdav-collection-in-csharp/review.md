<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-serve-a-webdav-collection-in-csharp

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 5 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. Each test makes its own mirror folder and deletes that folder alone.
2. The login test shows the refusal only; the accepted login is a case in the console and agent twins.
