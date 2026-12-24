<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-serve-websockets-over-http2-from-an-agent

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 3 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- The server echoes and never closes, because a server that closes over HTTP/3 can make curl-mcp answer "An error occurred invoking 'curl'" (3 of 15 calls), a Curl fault.
- Linux and macOS have not been run.
