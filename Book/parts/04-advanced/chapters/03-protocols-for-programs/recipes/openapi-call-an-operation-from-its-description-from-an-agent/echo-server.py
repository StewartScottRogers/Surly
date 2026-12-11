# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in API in Python's standard library alone. It answers every request with one JSON
# line describing the request it was sent: the method, the path with its query, the
# X-Request-Id, Cookie and Content-Type headers, and the body as text, so a case can show
# exactly what curl built from the OpenAPI description.
# Usage: python3 echo-server.py <port>
import json
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def echo(self):
        length = int(self.headers.get("Content-Length", 0))
        request = {
            "method": self.command,
            "path": self.path,
            "x-request-id": self.headers.get("X-Request-Id"),
            "cookie": self.headers.get("Cookie"),
            "content-type": self.headers.get("Content-Type"),
            "body": self.rfile.read(length).decode() if length else None,
        }
        body = (json.dumps(request) + "\n").encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    do_GET = do_POST = do_PUT = do_DELETE = do_PATCH = echo


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
