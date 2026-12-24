<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-issue-tokens-from-surl

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 10 cases, all passing in `verify.py`.

- surl is both token endpoint and API; no stand-in. Every Discussion claim has a case, except the 30-second margin, which cites curl-adr-1034.
- Finding kept in the text: `--oauth2-client` without an account leaves reads open (case `client-alone-guards-nothing`).
- `token-kept` and `token-expired` run the same script against lifetimes of 3600 s and 1 s, so the refusal is the lifetime's doing. Waits are floors, not windows.
- `--oauth2-allow-http` was tried by hand and works; only the refusal without it is a case.
- Linux and macOS have not been run.
