<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-in-on-a-device-without-a-browser-from-an-agent

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 4 cases, all passing in `verify.py`.

- The device's `curl` call and the store calls run side by side; the user code is read from `list_device_codes`, not from curl.
- No claim that surl checks the approved account: it was seen to take a name that has no account.
- Linux and macOS have not been run.
