# Curl bug report, 2026-12-10T0235

From the Surly book factory (task 0372, `rtsp-describe-and-set-up-a-stream-from-an-agent`). Re-run on 2026-12-10 against the pinned release:

- **Curl:** v0.4.0-preview.16 (commit 71898cc1a4), win-x64 (`curl-mcp` from nuget.org 0.4.0-preview.16).
- **Surl:** v0.1.18 (commit 5d6d81c42) as the server.
- **Platform:** Windows 11 x64.

| # | Severity | Area | Finding |
|---|---|---|---|
| 1 | Medium | curl-mcp `transfer`, rtsp | `transfer` on an `rtsp://` URL with `method` `DESCRIBE` (or `SETUP`) sends `OPTIONS * RTSP/1.0` instead, and reports success (`isError` false, `effectiveMethod` `OPTIONS`). Its schema says `method` is "the request method, sent as given" |

Not filed here, already known: `curl -X DESCRIBE rtsp://...` also sends `OPTIONS *`, but that is upstream curl's own behaviour (Curl ADR-0169), and the book documents it as such. Curl.Api's StatusCode 0 for an RTSP answer is BL-6609.

---

## 1. curl-mcp `transfer` sends OPTIONS whatever `method` says, for an rtsp:// URL

- **Severity:** Medium. An agent asks for DESCRIBE, gets a 200 with the OPTIONS answer and no sign that its request was not sent, so it reads the wrong answer as the right one.
- **Repro** (Git Bash on Windows, in an empty folder; the MCP calls are raw JSON-RPC on stdin):

```
mkdir site && echo hi > site/hello.txt
surl -v --directory site rtsp://127.0.0.1:18556 > surl.log 2>&1 &
{ printf '%s\n' \
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"probe","version":"1"}}}' \
  '{"jsonrpc":"2.0","method":"notifications/initialized"}' \
  '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"transfer","arguments":{"url":"rtsp://127.0.0.1:18556/hello.txt","method":"DESCRIBE","headers":[{"name":"Accept","value":"application/sdp"}]}}}'; \
  sleep 8; } | CURL_MCP_ROOT="$(pwd -W)" curl-mcp
grep -E 'OPTIONS|DESCRIBE' surl.log
```

- **Observed:** the call's result has `isError` false and `statusCode` 200; surl's log shows the request line `OPTIONS * RTSP/1.0` (with the call's `Accept` header carried onto it) and the OPTIONS answer (`Public: OPTIONS, DESCRIBE, ...`). The same holds for `method` `SETUP` with a `Transport` header (probed on preview.15 by the factory lane, same result).
- **Expected:** one of these, as the Curl session decides:
  - `transfer` sends the RTSP request `method` names (libcurl chooses it with `CURLOPT_RTSP_REQUEST`, not the custom method string), so `DESCRIBE rtsp://127.0.0.1:18556/hello.txt RTSP/1.0` reaches the server; or
  - `transfer` refuses a `method` it cannot send for `rtsp://` with a tool error, rather than sending OPTIONS and reporting success.
- **Book impact:** the book now documents the current behaviour ("curl-mcp sends only OPTIONS to an RTSP server", task 0372, the author's answer b), and will revise that recipe when a release changes it.

## Closed 2026-12-10

Fixed as BL-6611 (Curl ADR-1592) in Curl v0.4.0-preview.17 (3e981616e1); the book is pinned to it, re-pin CI run 48548209384 passed on Windows, Linux and macOS.
