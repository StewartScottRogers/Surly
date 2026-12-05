# fanout/pushpin:1.42.0-1

Pushpin (GRIP reverse proxy, Apache-2.0) in front of a 20-line GRIP origin (`backend.py`): a third SSE server for
`--sse` (Part B). The origin answers each GET with `Content-Type: text/event-stream`, `Grip-Hold: stream`,
`Grip-Channel: test` and a keep-alive; Pushpin holds the stream open and sends whatever is published to the channel.
It can also **end the stream cleanly** on demand (`"action":"close"`), which Nchan and Mercure cannot.
Digest `sha256:64050cddf0e3…`, 305 MB; the origin runs on cached `python:3.12.16-slim`.

Run (Git Bash, from this folder):

    docker network create <id>-net
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-gripbackend --network <id>-net \
      -v "$(cygpath -w $PWD):/app:ro" python:3.12.16-slim python -u /app/backend.py
    docker run -d --name <id>-pushpin --network <id>-net -p 127.0.0.1:<P>:7999 -p 127.0.0.1:<C>:5561 \
      -e target=<id>-gripbackend:8000 fanout/pushpin:1.42.0-1

Smoke (2026-12-02, Git for Windows curl 8.22, P=39750, C=39751):

    curl -N -m 5 http://127.0.0.1:$P/sse            -> 200 text/event-stream, "data: stream open", then published events
    curl -H "Content-Type: application/json" -d '{"items":[{"channel":"test","id":"e2","formats":{"http-stream":
         {"content":"id: e2\nevent: message\ndata: hello grip\n\n"}}}]}' http://127.0.0.1:$C/publish/   -> 200 Published
                                                   -> every open subscriber gets "id: e2 / event: message / data: hello grip"
    curl -N -H "Last-Event-ID: e1" …/sse            -> origin sees the header: "data: resumed after e1"
    publish {"formats":{"http-stream":{"action":"close"}}}  -> subscriber stream ends, curl exit 0

Gotchas:
- Pushpin keeps no history: `Last-Event-ID` is passed to the origin, which decides what to replay.
- Response header `Connection: Transfer-Encoding` comes from Pushpin.
- The keep-alive header value needs literal `\n` escapes (`format=cstring`); a real newline splits the header.
