# curlreview/socketio:1

Socket.IO v4 reference server (Node `socket.io@4.8.4` on `node:22.23.5-alpine`) for the port's `socketio` extension protocol.

- Port: 3000/tcp, plain HTTP. Engine.IO v4 path `/socket.io/`, polling plus websocket upgrade. No TLS: `socketios` needs a TLS proxy in front.
- Namespaces: `/` (open) and `/admin` (needs handshake auth `{"token":"secret"}`, otherwise `connect_error: unauthorized`).
- Events: on connect the server emits `welcome {id,nsp}`. `echo` makes the server emit `echo` with the same args (and call the ack if one is given).
  `ack` calls the ack with `{ok:true, got:[args]}`. `broadcast` emits `broadcast` to the whole namespace.
- `GET /health` returns `ok`.

Build: `docker build -t curlreview/socketio:1 .`

Run: `docker run -d --name sio -p 127.0.0.1:<PORT>:3000 curlreview/socketio:1`

Smoke (reference client in a throwaway container on the same docker network):

```
docker run --rm --network <net> -v "<this dir>/smoke-client.js:/c/smoke-client.js:ro" -w /c node:22.23.5-alpine \
  sh -c "npm i -s --no-save socket.io-client@4.8.4 >/dev/null 2>&1; node smoke-client.js http://sio:3000"
```

Expected: `echo event: {"hello":"world"}`, `ack reply: {"ok":true,"got":["ping",42]} transport: websocket`, `admin namespace auth ok`.

Quick raw check: `curl "http://127.0.0.1:<PORT>/socket.io/?EIO=4&transport=polling"` returns `0{"sid":...,"upgrades":["websocket"],...}`.
