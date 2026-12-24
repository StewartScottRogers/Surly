<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-subprotocol-serve-a-named-subprotocol

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 10 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- The script waits a second between the server's first answer and the publish, since nothing on the console shows that the subscription is in; a very slow machine could need more.
- Linux and macOS have not been run.
