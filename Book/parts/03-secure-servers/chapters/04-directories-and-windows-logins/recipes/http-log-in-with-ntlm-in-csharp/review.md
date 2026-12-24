<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-log-in-with-ntlm-in-csharp

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 5 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- Curl.Api's HttpAuthenticationMethods.Any picks NTLM, and console --anyauth never does. Seen by hand; the recipe does not mention it.
- Linux and macOS have not been run.
