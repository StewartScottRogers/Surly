<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-take-uploads-that-resume-from-an-agent

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 3 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. `expired` has the same 3 s and 6 s as the console twin, with the same limit on a very slow machine.
2. The words after `Recv failure` are the operating system's and are not matched.
