<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-a-person-in-with-pkce-in-csharp

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 5 cases, all passing in `verify.py`.

- Runs Curl.Api's own `oauth2-pkce` as the app, and the single requests for the ID token, the late code and the replay.
- The signature check has a counter-case: the same signature over other claims fails.
- The free redirect port is found and released before the app takes it, so another program could take it in between; not seen.
- Linux and macOS have not been run.
