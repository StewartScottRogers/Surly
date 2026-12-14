# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in for a busy server, in Python's standard library alone. It keeps each request
# line in requests.log.
#   /seconds/...    first request: 429, Retry-After: 2
#   /date/...       first request: 503, Retry-After: an HTTP-date three seconds ahead
#   /long/...       every request: 429, Retry-After: 60
#   /forbidden/...  every request: 403, Retry-After: 1
# A later request for a /seconds/ or /date/ path is answered 200, saying how long after
# the first one it came.
# Usage: python3 busy-server.py <port>
import email.utils
import socketserver
import sys
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

first_seen = {}


def how_long(gap):
    # A tenth of a second is allowed for the clocks: two seconds counts from 1.9.
    if gap < 1.9:
        return "under 2 seconds"
    if gap < 5:
        return "2 to 5 seconds"
    return "5 seconds or more"


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def answer(self, status, body, retry_after=None):
        self.send_response(status)
        if retry_after is not None:
            self.send_header("Retry-After", retry_after)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body.encode())

    def do_GET(self):
        now = time.monotonic()
        with open("requests.log", "a") as log:
            log.write("GET " + self.path + "\n")
        kind = self.path.split("/")[1]
        if kind == "long":
            self.answer(429, "busy\n", "60")
        elif kind == "forbidden":
            self.answer(403, "forbidden\n", "1")
        elif self.path in first_seen:
            self.answer(200, "report ready, asked again after " + how_long(now - first_seen[self.path]) + "\n")
        else:
            first_seen[self.path] = now
            if kind == "date":
                self.answer(503, "busy\n", email.utils.formatdate(time.time() + 3, usegmt=True))
            else:
                self.answer(429, "busy\n", "2")


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
