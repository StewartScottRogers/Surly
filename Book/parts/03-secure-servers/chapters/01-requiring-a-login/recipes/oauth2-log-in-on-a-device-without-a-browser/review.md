<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-in-on-a-device-without-a-browser

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 7 cases, all passing in `verify.py`.

- Approval, denial, nobody answering, `authorization_pending` and `slow_down` each have a case.
- A device code's 600 seconds have no option and the console has no clock to move, so expiry is a case of the C# recipe, linked from the text.
- Linux and macOS have not been run.
