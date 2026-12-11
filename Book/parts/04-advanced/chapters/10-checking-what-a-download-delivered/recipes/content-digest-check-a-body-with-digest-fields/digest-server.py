# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# An API that sends and checks Digest Fields (RFC 9530), in Python's standard library alone.
# GET answers site/report.json with the digest fields listed for its path below.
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
from pathlib import Path

REPORT = Path("site/report.json").read_bytes()


def sha(algorithm, data):
    return base64.b64encode(hashlib.new(algorithm, data).digest()).decode()


GOOD = "sha-256=:" + sha("sha256", REPORT) + ":"
WRONG = "sha-256=:" + sha("sha256", b"a report from yesterday") + ":"

FIELDS = {
    "/report.json": [("Content-Digest", GOOD)],
    "/report-sha512.json": [("Content-Digest", "sha-512=:" + sha("sha512", REPORT) + ":")],
    "/report-repr.json": [("Repr-Digest", GOOD)],
    "/report-changed.json": [("Content-Digest", WRONG)],
    "/report-changed-repr.json": [("Repr-Digest", WRONG)],
    "/report-md5.json": [("Content-Digest", "md5=:" + sha("md5", b"anything at all") + ":")],
    "/report-garbled.json": [("Content-Digest", "sha-256=not a byte sequence")],
}


def verdict(field, sent, body):
    if sent is None:
        return field + ": not sent"
    if sent.strip() == "sha-256=:" + sha("sha256", body) + ":":
        return field + ": matches"
    return field + ": does not match"


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def send(self, body, fields):
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body)))
        for name, value in fields:
            self.send_header(name, value)
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.path not in FIELDS:
            self.send_error(404)
            return
        self.send(REPORT, FIELDS[self.path])

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", "0")))
        lines = [
            verdict("Content-Digest", self.headers.get("Content-Digest"), body),
            verdict("Repr-Digest", self.headers.get("Repr-Digest"), body),
        ]
        answer = ("\n".join(lines) + "\n").encode()
        self.send(answer, [("Content-Digest", "sha-256=:" + sha("sha256", answer) + ":")])

    do_PUT = do_POST


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
