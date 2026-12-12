# Write the recipe ws-extended-connect-open-a-websocket-over-http2-in-csharp
key: write-ws-extended-connect-open-a-websocket-over-http2-in-csharp
kind: recipe
recipe: ws-extended-connect-open-a-websocket-over-http2-in-csharp
depends: [write-ws-extended-connect-open-a-websocket-over-http2]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ws-extended-connect` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ws-extended-connect-open-a-websocket-over-http2`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `ws-extended-connect-open-a-websocket-over-http2` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Opening a WebSocket over HTTP/2 or HTTP/3 in C#
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/ws-extended-connect-open-a-websocket-over-http2-in-csharp/`
Task, from the reader's side: Your C# test opens a WebSocket by extended CONNECT over HTTP/2 through Curl.Api and exchanges a message.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ws-extended-connect-open-a-websocket-over-http2-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ws-extended-connect` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ws-extended-connect-open-a-websocket-over-http2-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ws-extended-connect-open-a-websocket-over-http2-in-csharp` and `build.py --only ws-extended-connect-open-a-websocket-over-http2-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked with the other C# twins: Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md).
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl 0.4.0-preview.19 carries BL-6716 (ALPN on `wss://` over HTTP/2). Surl has no extended CONNECT server yet (Surl BL-2778 to BL-2783, request item 7), so use what the pins give and say so.
- 2026-12-11 15:05 lane-1: started as author
- 2026-12-11 lane-1 author: `ws-extended-connect-open-a-websocket-over-http2-in-csharp` written; `lint.py` clean (one forward reference, to the agent twin); `verify.py` run against `.rel/p34` (Surl v0.1.18, Curl v0.4.0-preview.19, windows): verified, 7 of 7; `build.py --only` clean; plan row already `drafted`. Found: `CurlRequest.ExtensionOptions` with `ws-extended-connect` = `h2` opens the WebSocket by extended CONNECT on a ws:// URL (server saw HTTP/2 CONNECT, IsWebSocketRequest true). Surl has no extended CONNECT server (request item 7, already in the handed-over request, so no row added), so the HTTP/2 server is ASP.NET Core Kestrel in the program (`#:sdk Microsoft.NET.Sdk.Web`, `HttpProtocols.Http2`); Surl.Api serves the HTTP/1.1 refusal and control cases. Defaults taken: Kestrel as the server (not a Python fixture); the recipe only reads the server's message. Curl fault, for the planner to file: a `CurlRequest` with `Body` (POST) and `ws-extended-connect` h2 sends no message; the Kestrel server waited 5 s on ReceiveAsync and got nothing (console `-d` sends one), then the client's response read failed with CurlException "The server reset the WebSocket's HTTP/2 stream with InternalError" (RFC 8441 section 5); `ConnectWebSocketAsync` takes no extension options. The recipe claims nothing about sending. Review lane still to run.
- 2026-12-11 15:21 lane-1: verify ws-extended-connect-open-a-websocket-over-http2-in-csharp: exit 0: ws-extended-connect-open-a-websocket-over-http2-in-csharp: verified
- 2026-12-11 15:21 lane-1: review of ws-extended-connect-open-a-websocket-over-http2-in-csharp: a separate reviewer run started
- 2026-12-11 15:25 lane-1: review of ws-extended-connect-open-a-websocket-over-http2-in-csharp: the reviewer run ended after 4 min, exit 0
- 2026-12-11 15:25 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 15:26 lane-1: verify ws-extended-connect-open-a-websocket-over-http2-in-csharp: exit 0: ws-extended-connect-open-a-websocket-over-http2-in-csharp: verified
- 2026-12-11 15:26 lane-1: gates passed; done
