# curlreview/signalr:1

Minimal ASP.NET Core SignalR hub (net11.0) for the port's `signalr` extension protocol. It is built and run on
`mcr.microsoft.com/dotnet/sdk:11.0` pinned by digest (SDK 11.0.100, the image already on the review machine), so no other base image is pulled.

- Port: 8080/tcp, plain HTTP. No TLS: `signalrs` needs a TLS proxy. JSON hub protocol only (no MessagePack).
- Hubs: `/hub` (anonymous) and `/authhub` (needs `Authorization: Bearer test-token` or `?access_token=test-token`; otherwise 401, negotiate included).
- Hub methods: `Echo(string)` returns the string, `Add(int,int)` returns the sum, `Broadcast(string)` sends `message` to all clients,
  `StreamCount(int n)` streams 0..n-1 to the caller.
- Transports offered: WebSockets, ServerSentEvents, LongPolling. `GET /health` returns `ok`.

Build: `docker build -t curlreview/signalr:1 .`

Run: `docker run -d --name signalr -p 127.0.0.1:<PORT>:8080 curlreview/signalr:1`

Smoke (long polling end to end with curl; `\x1e` is the record separator):

```
curl -s -X POST "http://127.0.0.1:<PORT>/hub/negotiate?negotiateVersion=1"
#   {"negotiateVersion":1,"connectionId":"...","connectionToken":"<T>","availableTransports":[...]}
curl -s "http://127.0.0.1:<PORT>/hub?id=<T>"            # initial poll: 200
printf '{"protocol":"json","version":1}\x1e' | curl -s --data-binary @- "http://127.0.0.1:<PORT>/hub?id=<T>"
curl -s "http://127.0.0.1:<PORT>/hub?id=<T>"            # {} + RS (handshake ok)
printf '{"type":1,"invocationId":"1","target":"Echo","arguments":["hi-signalr"]}\x1e' | curl -s --data-binary @- "http://127.0.0.1:<PORT>/hub?id=<T>"
curl -s "http://127.0.0.1:<PORT>/hub?id=<T>"            # {"type":3,"invocationId":"1","result":"hi-signalr"} + RS
```

The first GET poll must come before the handshake POST; posting the handshake first gets 400.
A WebSocket upgrade on `/hub?id=<T>` returns `101 Switching Protocols`.
