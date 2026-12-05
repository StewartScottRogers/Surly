# curlreview/socketio-py:1

Second Socket.IO server (Python `python-socketio` 5.18.1 / `python-engineio` 4.15.1 on `aiohttp` 3.14.5, base
`python:3.12.16-slim`; every dependency pinned in `requirements.txt`) for the port's `socketio` / `socketios`
extended protocols. Same events and namespaces as `docker/socketio` (Node), plus **native TLS**.

- Ports: 5000 plain HTTP, 5443 HTTPS (self-signed P-256 certificate made at build time, SAN `localhost`,
  `127.0.0.1`; copy it out with `docker cp <name>:/certs/server.crt .`). Path `/socket.io/`, EIO 4, polling and
  websocket.
- Namespaces: `/` (open) and `/admin` (handshake auth `{"token":"secret"}`, else CONNECT_ERROR
  `{"message":"unauthorized"}`).
- Events: on connect the server emits `welcome {id,nsp}` (after the CONNECT reply). `echo` → server emits `echo`
  with the same data and acks it; `ack` → ack `{"ok":true,"got":[args]}`; `broadcast` → emitted to the namespace.
- `GET /health` → `ok`.

Build: `docker build -t curlreview/socketio-py:1 .`

Run: `docker run -d --name siopy -p 127.0.0.1:<P>:5000 -p 127.0.0.1:<PTLS>:5443 curlreview/socketio-py:1`

Smoke, raw Engine.IO polling with Git for Windows curl 8.22 (2026-12-02, passed; `|` = the 0x1E separator):

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"; B="http://127.0.0.1:<P>/socket.io/?EIO=4&transport=polling"
"$C" "$B"                                  # 0{"sid":"<SID>","upgrades":["websocket"],"pingTimeout":20000,"pingInterval":25000,"maxPayload":10000000}
"$C" --data-binary '40' "$B&sid=<SID>"     # OK
"$C" "$B&sid=<SID>"                        # 40{"sid":"…"}|42["welcome",{"id":"…","nsp":"/"}]
"$C" --data-binary '421["echo",{"hello":"world"}]' "$B&sid=<SID>"; "$C" "$B&sid=<SID>"
                                           # 42["echo",{"hello":"world"}]|431[{"hello":"world"}]
"$C" --data-binary '40/admin,{"token":"bad"}' …   → 44/admin,{"message":"unauthorized"}
"$C" --data-binary '40/admin,{"token":"secret"}' … → 40/admin,{"sid":"…"} + welcome
"$C" --data-binary '42/admin,7["ack","ping",42]' … → 43/admin,7[{"ok":true,"got":["ping",42]}]
"$C" --cacert server.crt "https://localhost:<PTLS>/socket.io/?EIO=4&transport=polling"   # 0{"sid":…} over TLS
```

Smoke, python-socketio client 5.18.1 over websocket, plain and TLS (passed):

```
docker run --rm --network container:siopy -v "<this dir>:/c:ro" -v "<dir>\server.crt:/ca.crt:ro" python:3.12.16-slim sh -c \
 'pip install -q "python-socketio[client]==5.18.1"; python -I /c/smoke-client.py http://localhost:5000; python -I /c/smoke-client.py https://localhost:5443 /ca.crt'
#  transport: websocket / ack reply: {'ok': True, 'got': ['ping', 42]} / echo ack + echo event {'hello': 'world'}
#  admin bad token refused / admin ack: {'ok': True, 'got': ['x']}   (same lines for TLS)
```

Gotchas:

- python-socketio sends events emitted inside the `connect` handler **before** the CONNECT reply; the server
  defers `welcome` with a background task so the order matches the Node server.
- The certificate only names `localhost`/`127.0.0.1`: from another container use `--network container:<server>`.
- Git for Windows curl rejected `--cacert` with an absolute `/c/...` path containing spaces ("badly used here");
  a relative path works.
- Each python-socketio `Client` object holds one connection: a second `connect` on it says "Already connected".
