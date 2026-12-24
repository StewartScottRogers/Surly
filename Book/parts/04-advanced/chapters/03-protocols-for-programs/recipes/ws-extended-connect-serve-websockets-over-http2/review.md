<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-serve-websockets-over-http2

The writer's own check. An independent review is still to come.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only.

- All 11 cases passed twice in a row in `verify.py`.
- `lint.py` had no findings.
- `build.py --only` was run and `.generated/solution.adoc` was read.
- Fault in Curl: after surl closes a WebSocket over HTTP/3, curl exits 2 (application error 256) in most runs, after the whole message. The case over-http3 checks the message and not the exit code, with `|| exit 0`; the Discussion says so.
- The refusal of HTTP/2 on wss by a server without the option (exit 35 on Windows) has platform wording and is not a case.
- Linux and macOS have not been run.
