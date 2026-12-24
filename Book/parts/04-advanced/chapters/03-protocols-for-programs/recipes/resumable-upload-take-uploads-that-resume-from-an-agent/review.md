<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-take-uploads-that-resume-from-an-agent

Verdict: accept. This is an independent review, by a reviewer who did not write the recipe.

Checked against Surl v0.4.0-preview.32 and Curl v0.4.0-preview.31 on Windows only: all 3 cases pass; `lint.py` is clean. Linux and macOS have not run.

1. Fixed: `appended from: nothing` was said to prove that the server never offered to resume. It shows only that no append was sent; reworded.
2. Not reviewed: the timing of `expired`, which the writer was changing (now 12 s against 20 s). It passed here.
