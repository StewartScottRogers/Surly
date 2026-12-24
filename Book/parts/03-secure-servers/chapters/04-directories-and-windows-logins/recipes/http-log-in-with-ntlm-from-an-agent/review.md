<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-log-in-with-ntlm-from-an-agent

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

## Findings

- None.

## Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- Read in the source: surl and curl carry their own MD4, and curl uses the system's NTLM only on Windows, so no case needs `platforms:`.
- Linux and macOS have not been run.
