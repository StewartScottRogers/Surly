<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-a-person-in-with-pkce-from-an-agent

Writer's own check, not an independent review. Verdict: ready for review.

Checked against Book/REVIEW.md with surl 0.4.0-preview.32 (0e5e7df75) and curl 0.4.0-preview.31 (1aacee858f), 2026-12-24, on Windows only. 6 cases, all passing in `verify.py`.

- Partly possible as planned: one `curl` tool call with `--oauth2-pkce` cannot be completed by an agent, because the address comes back only when curl ends. Case `one-call` shows it, and the agent makes the flow's requests itself.
- `--stderr <file>` does not help: curl writes the sign-in line to the real standard error all the same (reported as a fault).
- Linux and macOS have not been run.
