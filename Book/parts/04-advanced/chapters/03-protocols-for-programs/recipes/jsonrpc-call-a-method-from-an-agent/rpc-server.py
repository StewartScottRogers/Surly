# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in JSON-RPC 2.0 service in Python's standard library alone. It knows three methods:
# subtract (params by position or by name), sum (a list of numbers) and log (meant as a
# notification). It answers a batch last call first, which the specification allows, so the
# order curl prints is curl's own. POST /rpc answers the calls; POST /echo answers with the
# request it was sent, to show what curl sends.
# Usage: python3 rpc-server.py <port>
import json
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind


def error(code, message, call_id):
    return {"jsonrpc": "2.0", "error": {"code": code, "message": message}, "id": call_id}


def result(value, call_id):
    return {"jsonrpc": "2.0", "result": value, "id": call_id}


def subtract(params):
    if isinstance(params, list) and len(params) == 2:
        return params[0] - params[1]
    if isinstance(params, dict) and {"minuend", "subtrahend"} <= params.keys():
        return params["minuend"] - params["subtrahend"]
    raise ValueError


def total(params):
    if isinstance(params, list) and all(isinstance(n, (int, float)) for n in params):
        return sum(params)
    raise ValueError


METHODS = {"subtract": subtract, "sum": total, "log": lambda params: None}


def answer_one(call):
    """The Response object for one call, or None for a notification."""
    if not isinstance(call, dict) or call.get("jsonrpc") != "2.0" or "method" not in call:
        return error(-32600, "Invalid Request", None)
    is_notification = "id" not in call
    call_id = call.get("id")
    method = METHODS.get(call["method"])
    if method is None:
        reply = error(-32601, "Method not found", call_id)
    else:
        try:
            reply = result(method(call.get("params")), call_id)
        except ValueError:
            reply = error(-32602, "Invalid params", call_id)
    return None if is_notification else reply


def answer(request):
    if isinstance(request, list):
        if not request:
            return error(-32600, "Invalid Request", None)
        replies = [reply for reply in map(answer_one, request) if reply is not None]
        return list(reversed(replies)) or None
    return answer_one(request)


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def send_body(self, body, status=200):
        self.send_response(status)
        if body:
            self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        raw = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path == "/echo":
            echo = {
                "method": self.command,
                "content-type": self.headers.get("Content-Type"),
                "body": json.loads(raw),
            }
            self.send_body((json.dumps(echo) + "\n").encode())
        elif self.path == "/rpc":
            try:
                reply = answer(json.loads(raw))
            except ValueError:
                reply = error(-32700, "Parse error", None)
            self.send_body(b"" if reply is None else (json.dumps(reply) + "\n").encode())
        else:
            self.send_error(404)


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
