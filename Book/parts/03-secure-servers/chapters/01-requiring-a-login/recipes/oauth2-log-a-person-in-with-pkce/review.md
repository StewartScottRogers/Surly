<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-a-person-in-with-pkce

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- Fixed: `redirect-not-registered` gave the app 10 seconds to start and show its address; now 20, for slow runners.
- Fixed: `proof-key-required` claimed "whoever logs in" and tests alice alone; the wording is narrower, and "every client" now cites surl-adr-0211.
- Fixed: the prose did not say that `claims.py` needs Python 3, or how to stop `surl`.
- Linux and macOS have not been run.
