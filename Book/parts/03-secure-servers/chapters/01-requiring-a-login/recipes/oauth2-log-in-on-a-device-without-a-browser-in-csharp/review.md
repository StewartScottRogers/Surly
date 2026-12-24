<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-in-on-a-device-without-a-browser-in-csharp

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 4 cases, all passing in `verify.py`.

- Expiry is the server's `expired_token`, on a moved clock; the device's own clock is real, so each case waits for one poll, about five seconds.
- Linux and macOS have not been run.
