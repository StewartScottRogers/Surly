<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-in-on-a-device-without-a-browser

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- Fixed: the control token's refusal had no case. New case `control-needs-its-token`, 401.
- Fixed: "the operation takes the name as you give it" had no case and did not say what follows. `approve_device` approves an account that does not exist; now said, with the new case `unknown-account` and its script.
- Fixed: `nobody-answers` allowed 12 seconds, now 20, and claimed polling, which it does not show; it now claims waiting.
- Fixed: no word on how to stop `surl`.
- Linux and macOS have not been run.
