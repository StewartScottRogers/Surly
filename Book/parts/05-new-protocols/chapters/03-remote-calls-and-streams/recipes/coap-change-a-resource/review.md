<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-change-a-resource

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 14 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- That surl takes a write from a coaps client with a pre-shared key or a client certificate is cited from surl-adr-0097 and has no case: this curl offers neither.
- POST to a folder and block-wise uploads were tried by hand and are not in the recipe.
- Linux and macOS have not been run.
