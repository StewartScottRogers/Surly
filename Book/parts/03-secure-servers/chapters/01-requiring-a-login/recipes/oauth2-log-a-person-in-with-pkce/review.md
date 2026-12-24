<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-a-person-in-with-pkce

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 9 cases, all passing in `verify.py`.

- The browser is a second curl: surl's authorization endpoint takes HTTP Basic and has no page.
- `ready` is the Listening line, since `{{port2}}` in `--oauth2-redirect-uri` is the app's port and surl never listens on it.
- `claims.py` decodes the ID token and does not check its signature; the text says so and links the C# recipe, which does.
- The unregistered-redirect case waits 10 s by design.
- Linux and macOS have not been run.
