# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A site that offers a shared dictionary and answers with responses compressed against it
# (RFC 9842), in Python's standard library alone. It serves site/app.v1.js with
# Use-As-Dictionary, and site/app.v2.js as dcb (Brotli), or with ?coding=dcz as dcz
# (Zstandard), to a client whose Available-Dictionary names app.v1.js; to any other client,
# as it is. ?coding=wrong-hash sends dcb under a header that names another dictionary.
# Python's standard library has no Brotli and, before 3.14, no Zstandard, so the two
# streams below were made once from the two files, and are sent as they are:
#   brotli -q 11 -D site/app.v1.js -c site/app.v2.js           (Brotli 1.2.0)
#   compression.zstd.compress(v2, level=19,
#       zstd_dict=compression.zstd.ZstdDict(v1, is_raw=True))  (Python 3.14)
# Every request is written to dict.log with the three headers that matter here.
# Usage: python3 dict-server.py <port>
import base64
import hashlib
import ssl
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind
from pathlib import Path

DICTIONARY = Path("site/app.v1.js").read_bytes()
PLAIN = Path("site/app.v2.js").read_bytes()
HASH = hashlib.sha256(DICTIONARY).digest()
BROTLI = base64.b64decode("odgHwC8po7CTmgyzWAGwSuUfOA==")
ZSTANDARD = base64.b64decode("KLUv/SD8dQAAKC8yMjsKAgBioOTvmSs=")
DCB_MAGIC = b"\xff\x44\x43\x42"                      # RFC 9842 section 4
DCZ_MAGIC = b"\x5e\x2a\x4d\x18\x20\x00\x00\x00"      # RFC 9842 section 5


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def answer(self, body, headers):
        self.send_response(200)
        self.send_header("Content-Type", "text/javascript")
        self.send_header("Content-Length", str(len(body)))
        for name, value in headers:
            self.send_header(name, value)
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        path, _, query = self.path.partition("?")
        offered = self.headers.get("Available-Dictionary", "")
        accepted = [coding.strip() for coding in self.headers.get("Accept-Encoding", "").split(",")]
        with open("dict.log", "a", encoding="utf-8") as log:
            log.write(f"GET {self.path} Available-Dictionary: {offered or '-'}"
                      f" Dictionary-ID: {self.headers.get('Dictionary-ID', '-')}"
                      f" Accept-Encoding: {self.headers.get('Accept-Encoding', '-')}\n")
        if path == "/app.v1.js":
            self.answer(DICTIONARY, [("Use-As-Dictionary", 'match="/app.*.js", id="app"')])
            return
        if path != "/app.v2.js":
            self.send_error(404)
            return
        vary = ("Vary", "Accept-Encoding, Available-Dictionary")
        names_ours = offered == ":" + base64.b64encode(HASH).decode() + ":"
        if names_ours and query == "coding=dcz" and "dcz" in accepted:
            self.answer(DCZ_MAGIC + HASH + ZSTANDARD, [("Content-Encoding", "dcz"), vary])
        elif names_ours and query == "coding=wrong-hash" and "dcb" in accepted:
            self.answer(DCB_MAGIC + bytes(32) + BROTLI, [("Content-Encoding", "dcb"), vary])
        elif names_ours and "dcb" in accepted:
            self.answer(DCB_MAGIC + HASH + BROTLI, [("Content-Encoding", "dcb"), vary])
        else:
            self.answer(PLAIN, [vary])


server = ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler)
context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)      # curl uses a dictionary over https only
context.load_cert_chain("server.pem", "server.key")
server.socket = context.wrap_socket(server.socket, server_side=True)
server.serve_forever()
