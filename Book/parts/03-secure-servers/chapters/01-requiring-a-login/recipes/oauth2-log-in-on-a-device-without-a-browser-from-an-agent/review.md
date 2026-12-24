<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-in-on-a-device-without-a-browser-from-an-agent

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- Fixed: the text guessed why an agent sees the unknown-code error. An old code gives another message ("no longer pending"), so the guess was partly wrong; removed.
- Fixed: the text did not warn that the account is not checked; it now does, and points to the console recipe's case.
- Linux and macOS have not been run.
