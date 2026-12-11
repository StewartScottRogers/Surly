# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A server that sends Structured Fields (RFC 9651) on its responses, in Python's standard
# library alone. Every path answers 200 with site/page.txt and the fields listed for it
# below; any other path answers 404.
# Usage: python3 sf-server.py <port>
import base64
import hashlib
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind
from pathlib import Path

BODY = Path("site/page.txt").read_bytes()
DIGEST = base64.b64encode(hashlib.sha256(BODY).digest()).decode()

FIELDS = {
    # A cache hit with 30 seconds to live, sent at urgency 1, incrementally.
    "/page.txt": [
        ("Cache-Status", "ExampleCache; hit; ttl=30"),
        ("Priority", "u=1, i"),
    ],
    # Two caches on the path, each adding its own line: one forwarded and stored, one hit.
    "/two-caches": [
        ("Cache-Status", "ExampleCache; fwd=uri-miss; stored"),
        ("Cache-Status", "OriginShield; hit; ttl=-5"),
    ],
    # The SHA-256 digest of the body, a Byte Sequence.
    "/digest": [
        ("Content-Digest", "sha-256=:" + DIGEST + ":"),
    ],
    # A Priority that is not a valid Dictionary, beside a Cache-Status that is.
    "/broken": [
        ("Priority", "u=1.5.5"),
        ("Cache-Status", "ExampleCache; hit"),
    ],
    # Cache-Control is not a Structured Field, so it is not parsed.
    "/unstructured": [
        ("Cache-Control", "max-age=30"),
    ],
}


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def do_GET(self):
        if self.path not in FIELDS:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(BODY)))
        for name, value in FIELDS[self.path]:
            self.send_header(name, value)
        self.end_headers()
        self.wfile.write(BODY)


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
