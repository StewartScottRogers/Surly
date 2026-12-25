<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-change-a-resource

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

## Findings

- Fixed: the paragraph on `coaps` was over the length limit and is now two. That curl offers no pre-shared key now points to the recipe that checks it.
- Open, for the writer: `private/thermostat.txt` and `readonly/thermostat.txt` are committed, but no fixture or server uses them. Remove them.

## Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- By hand, curl with `--cert` (P12 and PEM) against surl with `--cacert` failed the DTLS handshake, exit 35, so it cannot offer a client certificate either.
- Linux and macOS have not been run.
