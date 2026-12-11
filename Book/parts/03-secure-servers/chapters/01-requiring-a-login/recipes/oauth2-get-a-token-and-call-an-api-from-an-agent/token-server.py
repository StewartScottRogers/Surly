# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in OAuth 2.0 authorization server in Python's standard library alone. It knows two
# clients and two grants. app, with the secret s3cret, gets tokens by client credentials
# (RFC 6749 4.4). tv, a public client with no secret, gets them by the device grant (RFC 8628):
# POST /device answers a device code and the user code WDJB-MJHT, and the person is taken to
# sign in after the first poll, so the first token request is authorization_pending and the
# second is answered with a token. The device code lasts the seconds given as the third
# argument; a person who never signs in is the client tv-nobody, whose polls stay pending.
# POST /token answers with the one access token the server was started with, good for an hour.
# GET /grants answers how many tokens it has handed out since the last GET /grants.
# GET /last answers the last token request's Authorization scheme and its body.
# Usage: python3 token-server.py <port> <access token> <device code lifetime in seconds>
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
DEVICE_CLIENTS = {"tv", "tv-nobody"}
DEVICE_GRANT = "urn:ietf:params:oauth:grant-type:device_code"
ACCESS_TOKEN = sys.argv[2]
DEVICE_CODE_LIFETIME = int(sys.argv[3])
grants = 0
last_request = ""
polls = {}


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

    def send_json(self, status, answer):
        self.send(status, "application/json", json.dumps(answer))

    def grant(self, form):
        global grants
        grants += 1
        answer = {"access_token": ACCESS_TOKEN, "token_type": "Bearer", "expires_in": 3600}
        if "scope" in form:
            answer["scope"] = form["scope"][0]
        self.send_json(200, answer)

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
        global last_request
        body = self.rfile.read(int(self.headers.get("Content-Length", 0))).decode()
        authorization = self.headers.get("Authorization") or ""
        last_request = authorization.partition(" ")[0] + "\n" + body + "\n"
        form = parse_qs(body)
        client_id = form.get("client_id", [""])[0]
        grant_type = form.get("grant_type", [""])[0]
        if self.path == "/device" and client_id in DEVICE_CLIENTS:
            device_code = client_id + "-device-code"
            polls[device_code] = 0
            self.send_json(200, {
                "device_code": device_code,
                "user_code": "WDJB-MJHT",
                "verification_uri": "https://login.example/device",
                "expires_in": DEVICE_CODE_LIFETIME,
                "interval": 1})
        elif self.path == "/device":
            self.send_json(401, {"error": "invalid_client"})
        elif self.path != "/token":
            self.send_error(404)
        elif grant_type == DEVICE_GRANT and client_id in DEVICE_CLIENTS:
            device_code = form.get("device_code", [""])[0]
            polls[device_code] = polls.get(device_code, 0) + 1
            if client_id == "tv" and polls[device_code] > 1:
                self.grant(form)
            else:
                self.send_json(400, {"error": "authorization_pending"})
        elif client_from(authorization) != CLIENT:
            self.send_json(401, {"error": "invalid_client",
                                 "error_description": "unknown client or wrong secret"})
        elif grant_type != "client_credentials":
            self.send_json(400, {"error": "unsupported_grant_type"})
        else:
            self.grant(form)


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
