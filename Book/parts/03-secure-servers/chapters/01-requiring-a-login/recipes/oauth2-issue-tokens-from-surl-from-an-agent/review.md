<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-issue-tokens-from-surl-from-an-agent

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 5 cases, all passing in `verify.py`.

- The expired case waits three real seconds on a one-second token; surl-mcp has no way to move the clock.
- Linux and macOS have not been run.
