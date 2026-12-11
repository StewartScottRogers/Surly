# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in Connect service in Python's standard library alone, speaking the JSON codec of the
# Connect protocol (connectrpc.com/docs/protocol). greet.v1.GreetService has two procedures:
# Greet, unary, and GreetMany, server-streaming. /echo/Unary and /echo/Stream answer with what
# they were sent, to show what curl sends. A unary answer ends with a line feed, so the shell
# prompt starts on a line of its own. /broken/Stream ends its stream with no end-of-stream
# message.
# Usage: python3 connect-server.py <port>
import json
import struct
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

END_STREAM = 0x02


def compact(message):
    return json.dumps(message, separators=(",", ":")).encode()


def envelope(message, flags=0):
    payload = compact(message)
    return struct.pack(">BI", flags, len(payload)) + payload


def unwrap(body):
    """The (flags, length, message) of each enveloped message in a streaming request."""
    messages = []
    while body:
        flags, length = struct.unpack(">BI", body[:5])
        messages.append((flags, length, json.loads(body[5:5 + length])))
        body = body[5 + length:]
    return messages


def greet(request):
    if not request.get("name"):
        return None, {"code": "invalid_argument", "message": "name is required"}
    return {"greeting": "Hello, " + request["name"] + "."}, None


def greet_many(request):
    if not request.get("name"):
        return [], {"code": "invalid_argument", "message": "name is required"}
    count = request.get("count", 1)
    replies = [{"greeting": "Hello, %s (%d of %d)." % (request["name"], n, count)} for n in range(1, count + 1)]
    return replies, None


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, format, *args):
        pass

    def send_body(self, status, content_type, body):
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def send_unary(self, message, error):
        if error:
            self.send_body(400, "application/json", compact(error) + b"\n")
        else:
            self.send_body(200, "application/json", compact(message) + b"\n")

    def send_stream(self, messages, error, end=True):
        body = b"".join(envelope(message) for message in messages)
        if end:
            body += envelope({"error": error} if error else {}, END_STREAM)
        self.send_body(200, "application/connect+json", body)

    def do_POST(self):
        raw = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path == "/greet.v1.GreetService/Greet":
            self.send_unary(*greet(json.loads(raw)))
        elif self.path == "/greet.v1.GreetService/GreetMany":
            self.send_stream(*greet_many(unwrap(raw)[0][2]))
        elif self.path == "/echo/Unary":
            self.send_unary(self.seen(json.loads(raw)), None)
        elif self.path == "/echo/Stream":
            sent = [{"flags": f, "length": n, "message": m} for f, n, m in unwrap(raw)]
            self.send_stream([self.seen(sent)], None)
        elif self.path == "/broken/Stream":
            self.send_stream([{"greeting": "Hello."}], None, end=False)
        else:
            self.send_error(404)

    def seen(self, body):
        return {
            "method": self.command,
            "content-type": self.headers.get("Content-Type"),
            "connect-protocol-version": self.headers.get("Connect-Protocol-Version"),
            "connect-timeout-ms": self.headers.get("Connect-Timeout-Ms"),
            "body": body,
        }


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
