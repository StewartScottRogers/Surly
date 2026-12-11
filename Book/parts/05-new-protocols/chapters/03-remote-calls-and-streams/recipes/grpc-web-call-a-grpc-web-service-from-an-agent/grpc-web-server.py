# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in gRPC-Web service in Python's standard library alone, speaking the binary form of
# gRPC-Web (github.com/grpc/grpc, doc/PROTOCOL-WEB.md) over HTTP/1.1. greet.v1.Greeter has one
# unary method, SayHello: its request has the name in field 1, its reply the greeting in field 1.
# Any other Greeter method gets a trailers-only answer, grpc-status 12, unimplemented.
# /echo/Request answers with what it was sent, as JSON text in the reply message, to show what
# curl sends; a request that is not gRPC-Web gets the same JSON as a plain answer.
# /broken/NoStatus answers with a message and no grpc-status anywhere; /broken/Compressed with a
# frame marked compressed. /text/SayHello answers SayHello in the base64 text form of gRPC-Web.
# Usage: python3 grpc-web-server.py <port>
import base64
import json
import struct
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

GRPC_WEB = "application/grpc-web+proto"
TRAILERS = 0x80


def frame(payload, flags=0):
    return struct.pack(">BI", flags, len(payload)) + payload


def trailers(status, message=None):
    block = "grpc-status: %d\r\n" % status
    if message:
        block += "grpc-message: %s\r\n" % message
    return frame(block.encode(), TRAILERS)


def unframe(body):
    """The message in a request's one frame, or None when the body is not one frame."""
    if len(body) < 5:
        return None
    flags, length = struct.unpack(">BI", body[:5])
    if flags != 0 or length != len(body) - 5:
        return None
    return body[5:]


def string_field_1(message):
    """Field 1 of a protobuf message, read as a string (tag 0x0A, then a one-byte length)."""
    if len(message) >= 2 and message[0] == 0x0A and message[1] == len(message) - 2:
        return message[2:].decode()
    return ""


def greeting(name):
    text = ("Hello, " + name + ".").encode()
    return bytes([0x0A, len(text)]) + text


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, format, *args):
        pass

    def answer(self, content_type, body, extra=()):
        self.send_response(200)
        self.send_header("Content-Type", content_type)
        for name, value in extra:
            self.send_header(name, value)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        raw = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path == "/echo/Request":
            seen = json.dumps(self.seen(raw), separators=(",", ":")).encode() + b"\n"
            if self.headers.get("Content-Type") == GRPC_WEB:
                self.answer(GRPC_WEB, frame(seen) + trailers(0))
            else:
                self.answer("application/json", seen)
        elif self.path == "/greet.v1.Greeter/SayHello":
            name = string_field_1(unframe(raw) or b"")
            if name:
                self.answer(GRPC_WEB, frame(greeting(name)) + trailers(0))
            else:
                self.answer(GRPC_WEB, trailers(3, "name%20is%20required"))
        elif self.path.startswith("/greet.v1.Greeter/"):
            self.answer(GRPC_WEB, b"", [("grpc-status", "12"), ("grpc-message", "unknown%20method")])
        elif self.path == "/broken/NoStatus":
            self.answer(GRPC_WEB, frame(greeting("nobody")))
        elif self.path == "/broken/Compressed":
            self.answer(GRPC_WEB, frame(greeting("Ada"), 0x01) + trailers(0))
        elif self.path == "/text/SayHello":
            reply = frame(greeting(string_field_1(unframe(raw) or b""))) + trailers(0)
            self.answer("application/grpc-web-text+proto", base64.b64encode(reply) + b"\n")
        else:
            self.send_error(404)

    def seen(self, raw):
        return {
            "content-type": self.headers.get("Content-Type"),
            "accept": self.headers.get("Accept"),
            "x-grpc-web": self.headers.get("X-Grpc-Web"),
            "body": raw.hex(" "),
        }


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
