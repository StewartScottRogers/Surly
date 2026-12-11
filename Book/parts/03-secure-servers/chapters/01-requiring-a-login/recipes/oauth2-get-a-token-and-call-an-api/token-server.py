# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in OAuth 2.0 token endpoint in Python's standard library alone. It knows one
# client, app with the secret s3cret, and one grant, client_credentials (RFC 6749 4.4).
# POST /token answers with the one access token it was started with, good for an hour.
# GET /grants answers how many tokens it has handed out since the last GET /grants.
# GET /last answers the last token request's Authorization scheme and its body.
# Usage: python3 token-server.py <port> <access token>
import base64
import json
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind
from urllib.parse import parse_qs

CLIENT = ("app", "s3cret")
ACCESS_TOKEN = sys.argv[2]
grants = 0
last_request = ""


def client_from(authorization):
    """The client ID and secret an HTTP Basic Authorization field carries, or None."""
    scheme, _, credentials = authorization.partition(" ")
    if scheme != "Basic":
        return None
    client_id, _, secret = base64.b64decode(credentials).decode().partition(":")
    return client_id, secret


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def send(self, status, content_type, text):
        body = text.encode()
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        global grants
        if self.path == "/grants":
            self.send(200, "text/plain", str(grants) + "\n")
            grants = 0
        elif self.path == "/last":
            self.send(200, "text/plain", last_request)
        else:
            self.send_error(404)

    def do_POST(self):
        global grants, last_request
        body = self.rfile.read(int(self.headers.get("Content-Length", 0))).decode()
        authorization = self.headers.get("Authorization") or ""
        last_request = authorization.partition(" ")[0] + "\n" + body + "\n"
        form = parse_qs(body)
        if self.path != "/token":
            self.send_error(404)
        elif client_from(authorization) != CLIENT:
            self.send(401, "application/json", json.dumps(
                {"error": "invalid_client", "error_description": "unknown client or wrong secret"}))
        elif form.get("grant_type") != ["client_credentials"]:
            self.send(400, "application/json", json.dumps({"error": "unsupported_grant_type"}))
        else:
            grants += 1
            answer = {"access_token": ACCESS_TOKEN, "token_type": "Bearer", "expires_in": 3600}
            if "scope" in form:
                answer["scope"] = form["scope"][0]
            self.send(200, "application/json", json.dumps(answer))


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
