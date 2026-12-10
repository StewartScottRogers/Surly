# curlreview/signalr-go:1

A second, non-.NET SignalR server: [philippseith/signalr](https://github.com/philippseith/signalr) **v0.11.0**
(Go, commit `4e9d5e18680be93b2114dc92cd6e2e98dc4ccdb9`) with a small hub in `main.go`, built with
`golang:1.27.4-alpine3.24`, run on `alpine:3.24.4`. It checks the port's SignalR client against an independent
implementation of the hub protocol, including **MessagePack** and the **Server-Sent Events** transport.

Hub at `/chat`. Transports offered by negotiate: `WebSockets` (Text, Binary) and `ServerSentEvents` (Text).
**No long polling** (the library does not have it). No auth, no TLS. Any `Origin` is accepted.

Hub methods (names are case-insensitive): `echo(s)` → `receive(s)` to the caller; `broadcast(s)` → `receive(s)` to all;
`add(a,b)` → completion with result; `upper(s)` → string result; `count(n)` → stream 1..n (100 ms apart);
`fail()` → Close message (`allowReconnect: true`); unknown target → completion with `error`.

Build: `docker build -t curlreview/signalr-go:1 .` (needs the Go module proxy)

Run: `docker run -d --name <id>-signalrgo -p 127.0.0.1:<P>:8080 curlreview/signalr-go:1`

Smoke (2026-12-02):

    curl -X POST "http://127.0.0.1:<P>/chat/negotiate?negotiateVersion=1"      (Git for Windows and WSL)
      -> {"connectionToken":"…==","connectionId":"…","negotiateVersion":1,"availableTransports":[WebSockets Text/Binary, ServerSentEvents Text]}
    SSE: curl -N -H "Accept: text/event-stream" "http://127.0.0.1:<P>/chat?id=<token>"  (background), then
         POST /chat?id=<token> '{"protocol":"json","version":1}\x1e' -> 200; SSE: data: {}
         POST invocations add(2,3), echo("hi"), StreamInvocation count(3) -> 200; SSE: result 5, receive "hi", items 1,2,3, completion
         POST nosuch + fail -> SSE: {"type":3,"error":"Unknown method nosuch"}, {"type":7,"error":"closed by Fail()","allowReconnect":true}
         POST /chat?id=nope -> 404
    WebSockets: WSL curl ws:// -> 101 Switching Protocols
         python websockets 15.0.1 + msgpack 1.1.2 (`ws_smoke.py http://host.docker.internal:<P>/chat` in a python:3.12.16-slim container):
         json handshake {} -> upper("abc") = "ABC"
         messagepack handshake {} -> [3,{},'1',3,42] for add(40,2); stream count(3): [2,{},'2',1] … [3,{},'2',2]

Gotchas:
- The SSE GET **must** send `Accept: text/event-stream`; without it the GET is not an SSE connection.
- A POST to a token whose SSE stream is not open gets **425 Too Early**, and the server logs
  `handlePost for SSE connection repeated` every ~10 ms for that token (thousands of lines; a library quirk, not
  harmful to other connections). Open the SSE stream first and wait for it.
- `connectionToken` is base64url with `==` padding; it works unencoded in the query string.
- Git for Windows curl `ws://… -i -m 2` timed out with 0 bytes shown; WSL curl shows the 101. Use WSL curl or a
  real client for WebSocket checks.
- Keep-alive pings every 15 s.

Re-checked 2026-12-04: negotiate -> WebSockets Text/Binary + ServerSentEvents; `POST /chat?id=nope` -> 404; `ws_smoke.py` JSON and MessagePack (add 40+2 = 42, stream) ok; unchanged.
