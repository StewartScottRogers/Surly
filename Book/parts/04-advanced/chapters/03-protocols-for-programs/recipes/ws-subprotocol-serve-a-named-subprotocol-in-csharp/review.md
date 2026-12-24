<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-subprotocol-serve-a-named-subprotocol-in-csharp

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

## Findings

- Fixed: the program waited a fixed half second before it published. It now publishes, waits for the server's record of the delivery, and publishes again if there is none.
- Fixed: the conversation could be printed before the server had recorded its last step. The new wait covers that too.

## Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- Linux and macOS have not been run.
