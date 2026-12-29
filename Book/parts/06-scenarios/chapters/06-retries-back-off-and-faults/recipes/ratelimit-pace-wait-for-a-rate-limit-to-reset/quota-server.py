# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# An API with a quota, in Python's standard library alone: two requests in each window of
# three seconds, counted apart for each query string, so each run has a quota of its own.
# Every answer carries RateLimit-Policy and RateLimit (draft-ietf-httpapi-ratelimit-headers).
# /api sends the seconds left in the window as t; /no-t leaves t out, so only the policy's
# window w says how long to wait. /slow is /api with each answer held for a second. A request
# past the quota is refused with 429.
# Usage: python3 quota-server.py <port>
import math
import sys
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind
from threading import Lock

QUOTA = 2
WINDOW = 3
windows = {}
lock = Lock()


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def do_GET(self):
        path, _, query = self.path.partition("?")
        if path not in ("/api", "/no-t", "/slow"):
            self.send_error(404)
            return
        now = time.monotonic()
        with lock:
            number, start, used = windows.get(query, (0, 0.0, QUOTA))
            if now >= start + WINDOW:
                number, start, used = number + 1, now, 0
            refused = used >= QUOTA
            if not refused:
                used += 1
            windows[query] = (number, start, used)
        left = max(1, math.ceil(start + WINDOW - now))
        state = '"default";r=' + str(QUOTA - used)
        if path != "/no-t":
            state += ";t=" + str(left)
        if refused:
            body = "429 quota used up\n"
        else:
            body = "200 window " + str(number) + ", request " + str(used) + "\n"
        if path == "/slow":
            time.sleep(1)
        self.send_response(429 if refused else 200)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("RateLimit-Policy", '"default";q=' + str(QUOTA) + ";w=" + str(WINDOW))
        self.send_header("RateLimit", state)
        self.end_headers()
        self.wfile.write(body.encode())


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
