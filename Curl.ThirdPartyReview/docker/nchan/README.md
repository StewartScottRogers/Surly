# curlreview/nchan:1

Second SSE server (besides Mercure) for the port's `--sse` extension option: nginx 1.30.8 + Nchan module v1.3.8 from
Alpine 3.24.4 packages (`nginx=1.30.8-r1`, `nginx-mod-http-nchan=1.30.8-r1`). Messages are published by HTTP POST
and buffered (100 per channel, 1 h), so a subscriber can resume with `Last-Event-ID`.

| Path | Role |
|---|---|
| `POST /pub/<ch>` | Publish; body = `data:` (multi-line bodies become several `data:` lines). Header `X-EventSource-Event: <name>` adds `event:`. GET = channel info, DELETE = delete channel. |
| `GET /sub/<ch>` | Subscribe. With `Accept: text/event-stream` it is SSE; starts with the **oldest** buffered message; `Last-Event-ID` resumes after that id. |
| `GET /sub-new/<ch>` | Same channel, but only messages published after connecting. |
| `GET /health` | `ok` |

SSE ids look like `1796232464:0` (`<unix time>:<index>`). Each stream starts with the comment `: hi`; a `: ping`
comment follows every 15 s.

Build: `docker build -t curlreview/nchan:1 .`

Run: `docker run -d --name nchan -p 127.0.0.1:<PORT>:8080 curlreview/nchan:1`

Smoke (reference curl, `B=http://127.0.0.1:<PORT>`):

```
for m in one two three; do curl -s -o /dev/null -X POST --data "msg-$m" $B/pub/ch1; done
curl -sN -m 3 -H 'Accept: text/event-stream' $B/sub/ch1                         # msg-one, msg-two, msg-three
curl -sN -m 3 -H 'Accept: text/event-stream' -H 'Last-Event-ID: <id of msg-one>' $B/sub/ch1   # msg-two, msg-three only
```

Result (2026-12-02): all three messages with ids; resuming after the first id returned only msg-two and msg-three
(Git for Windows curl and WSL curl). Live delivery on `/sub-new/` and `event:` via `X-EventSource-Event` also pass.

Gotchas:
- The stream never ends: use `-m` (curl then exits 28) or stop it yourself.
- Nchan sends no `retry:` field; test `retry:` handling elsewhere (Mercure or a mock).
- Ids are time-based, so they change on every run: read them from the first subscription.
- The Alpine module is Nchan v1.3.8 (research listed 1.3.9).
