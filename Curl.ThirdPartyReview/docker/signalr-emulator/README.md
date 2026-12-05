# mcr.microsoft.com/signalr/signalr-emulator:1.7.2

Azure SignalR Service emulator (serverless mode), a second SignalR server for the port's `signalr` extended protocol,
next to `curlreview/signalr:1`. It needs **JWT access tokens** (HS256, signed with the connection-string AccessKey)
for client negotiate and for the REST API. No build: the image is used as is. `jwt.py` makes the tokens.

- Port 8888 (`asrs-emulator start -i 0.0.0.0`). Plain HTTP, no TLS.
- Connection string (printed at start, fixed public test key):
  `Endpoint=http://0.0.0.0;Port=8888;AccessKey=ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789ABCDEFGH;Version=1.0;`
- Client URL: `http://host:port/client/?hub=<hub>` (token audience = that URL). REST: `/api/v1/hubs/<hub>[/users/<id>|/groups/<g>]`.
- Transports offered by negotiate: WebSockets (Text, Binary), ServerSentEvents, LongPolling (Text, Binary).
- No upstream is configured, so client-to-server invocations go nowhere; messages to clients come from the REST API.

Run: `docker run -d --name sre -p 127.0.0.1:<PORT>:8888 mcr.microsoft.com/signalr/signalr-emulator:1.7.2`

Smoke with Git for Windows curl 8.22 (2026-12-02, all passed; Git Bash with `MSYS_NO_PATHCONV=1`):

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"; B=http://127.0.0.1:<PORT>
CT=$(python -I jwt.py "$B/client/?hub=chat" user1)
"$C" -X POST -H "Authorization: Bearer $CT" "$B/client/negotiate?hub=chat&negotiateVersion=1"
#  200 {"negotiateVersion":1,"connectionId":"…","connectionToken":"<TOK>","availableTransports":[…]}
"$C" -X POST "$B/client/negotiate?hub=chat&negotiateVersion=1"        # 401 (no token)
"$C" -X POST -H "Authorization: Bearer $(python -I jwt.py "$B/client/?hub=chat" u 3600 <other 43-char key>)" …   # 401
printf '{"protocol":"json","version":1}\x1e' > hs.bin
"$C" -H "Authorization: Bearer $CT" --data-binary @hs.bin "$B/client/?hub=chat&id=<TOK>"   # 200 (long-polling send)
"$C" -H "Authorization: Bearer $CT" "$B/client/?hub=chat&id=<TOK>"   # poll: 200 empty, then 200 "{}\x1e" (handshake reply)
ST=$(python -I jwt.py "$B/api/v1/hubs/chat")
"$C" -H "Authorization: Bearer $ST" -H "Content-Type: application/json" \
  -d '{"target":"newMessage","arguments":["hello from REST"]}' "$B/api/v1/hubs/chat"            # 202
#  next poll: 200 {"type":1,"target":"newMessage","arguments":["hello from REST"]}\x1e
"$C" … -d '{"target":"direct","arguments":[1]}' "$B/api/v1/hubs/chat/users/user1"   # 202 (token aud = that URL)
"$C" -I "$B/api/v1/health"                                                          # 200
```

Gotchas:

- The first long poll after the handshake can return 200 with an empty body; the handshake reply `{}` comes on the
  next poll. A client must keep polling, not treat the empty 200 as an error.
- Messages pushed before a poll is open are queued and delivered on the next poll.
- WebSockets, SSE and MessagePack are offered but were not smoke-tested here (no node client run).
- `jwt.py` adds `nameid` (user id) when a second argument is given; needed for `/users/<id>` delivery.
