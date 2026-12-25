<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# sse facts
Checked against: surl 0.4.0-preview.32, curl 0.4.0-preview.31, 2026-12-24, windows.

- surl `--sse /path=file` (http, https): 200 `text/event-stream`, `Cache-Control: no-store`; `retry` moves to the head, comments are kept. Finite: `Last-Event-ID` of the last event is answered 204, an unknown id replays all.
- Refusals: no blank line after the last event, exit 2 naming the line; path without a slash, exit 2; unreadable file, exit 37. The file is read once, at start.
- Cut a stream with `--fault "drop;after-bytes=N;close=graceful;times=1"` (N counts the head, about 156 bytes). Since surl 0.4.0-preview.33, `drop;stage=command;path=/orders;after-bytes=N` cuts that path alone, and then N counts body bytes. A bare connect spends the `times`: use `ready: none`.
- Store `sse`: `add_stream`, `add_event`, `end_stream`, `list_streams` (`readers`), `read_connections` (`last_event_id`, `resumed`, `state`; a comment counts in `events_sent`; a 204 is not listed). surl-mcp puts the answer under `result`.
- Surl.Api: `EventStreams = [new SurlSseStream(path, text, Open:, RetryMilliseconds:)]` takes text, not a file. Curl.Api: `ExtensionOptions = [new("sse", null)]` parses and reconnects.
- MSTest programs run in the build's output folder, and verify starts them from the repository: a fixture file is not found, so keep the text in the class.

## Recipes
sse-serve-a-file-as-events, sse-read-a-server-sent-events-stream and their twins.
