<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-a-person-in-with-pkce-from-an-agent

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- Fixed: `one-call` gave `curl` 5 seconds to start and print its address; now 20, for slow runners.
- Nothing else found.
- Linux and macOS have not been run.
