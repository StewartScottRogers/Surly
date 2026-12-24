<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-serve-a-webdav-collection-from-an-agent

Verdict: accept. This is an independent review, by a reviewer who did not write the recipe.

Checked against Surl v0.4.0-preview.32 and Curl v0.4.0-preview.31 on Windows only: all 4 cases pass; `lint.py` is clean. Linux and macOS have not run.

1. No fault found. The program turns local separators into `/`, so its output is the same on each platform.
