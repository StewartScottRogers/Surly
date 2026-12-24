<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-serve-websockets-over-http2-from-an-agent

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

## Findings

- None.

## Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- The events are read after every call has ended, so nothing in the program depends on a short wait.
- Linux and macOS have not been run.
