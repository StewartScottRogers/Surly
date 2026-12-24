<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-change-a-resource-in-csharp

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

## Findings

- None.

## Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- The result is read from the server's store, not over CoAP, so a client fault cannot hide itself.
- Linux and macOS have not been run.
