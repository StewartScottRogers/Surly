# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in Server-Sent Events server in Python's standard library alone.
# /ticks: the first connection sets the retry time to 100 ms, sends events 1 and 2 (with a
#   comment and an unknown field among them) and the start of an event it never finishes,
#   then closes. A reconnection with Last-Event-ID 2 gets event 3 and closes. Any other
#   reconnection gets 204 No Content, which tells the client to stop.
# /no-retry: sends event 1 with no retry field and closes; a reconnection gets 204.
# /headers: answers once, as plain text, with the request fields a stream server reads.
# Usage: python3 sse-server.py <port>
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

TICKS_FIRST = (
    "retry: 100\n"
    ": a comment, which the client drops\n"
    "id: 1\n"
    "event: tick\n"
    "data: one\n"
    "\n"
    "id: 2\n"
    "colour: blue\n"
    "data: two\n"
    "data: lines\n"
    "\n"
    "id: 9\n"
    "data: cut off\n"
)
TICKS_AFTER_2 = "id: 3\nevent: tick\ndata: three\n\n"
NO_RETRY = "id: 1\ndata: one\n\n"
FIELDS = ["Accept", "Cache-Control", "Pragma", "Last-Event-ID"]


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def answer(self, status, content_type, text):
        body = text.encode()
        self.send_response(status)
        if content_type:
            self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Connection", "close")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        last_event_id = self.headers.get("Last-Event-ID")
        if self.path == "/headers":
            text = "".join(f"{name}: {self.headers.get(name)}\n" for name in FIELDS)
            self.answer(200, "text/plain", text)
        elif self.path == "/ticks" and last_event_id is None:
            self.answer(200, "text/event-stream", TICKS_FIRST)
        elif self.path == "/ticks" and last_event_id == "2":
            self.answer(200, "text/event-stream; charset=utf-8", TICKS_AFTER_2)
        elif self.path == "/no-retry" and last_event_id is None:
            self.answer(200, "text/event-stream", NO_RETRY)
        elif self.path in ("/ticks", "/no-retry"):
            self.answer(204, None, "")
        else:
            self.answer(404, "text/plain", "no such stream\n")


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
