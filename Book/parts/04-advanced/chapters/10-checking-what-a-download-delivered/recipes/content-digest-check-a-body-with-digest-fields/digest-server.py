# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# An API that checks Digest Fields (RFC 9530), in Python's standard library alone.
# POST and PUT, to any path, check the request's Content-Digest and Repr-Digest against the
# body received and answer one line for each, with a correct Content-Digest of the answer.
# Usage: python3 digest-server.py <port>
import base64
import hashlib
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind


def sha256_field(data):
    return "sha-256=:" + base64.b64encode(hashlib.sha256(data).digest()).decode() + ":"


def verdict(field, sent, body):
    if sent is None:
        return field + ": not sent"
    if sent.strip() == sha256_field(body):
        return field + ": matches"
    return field + ": does not match"


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", "0")))
        lines = [
            verdict("Content-Digest", self.headers.get("Content-Digest"), body),
            verdict("Repr-Digest", self.headers.get("Repr-Digest"), body),
        ]
        answer = ("\n".join(lines) + "\n").encode()
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(answer)))
        self.send_header("Content-Digest", sha256_field(answer))
        self.end_headers()
        self.wfile.write(answer)

    do_PUT = do_POST


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
