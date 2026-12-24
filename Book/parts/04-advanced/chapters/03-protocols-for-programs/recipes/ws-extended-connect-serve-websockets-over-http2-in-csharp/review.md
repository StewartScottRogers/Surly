<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-serve-websockets-over-http2-in-csharp

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 5 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- The program does not read to the end of the message stream: over HTTP/3 Curl.Api can throw there (seen in 1 of 4 runs), the same fault as in the console recipe. The Discussion says so.
- Linux and macOS have not been run.
