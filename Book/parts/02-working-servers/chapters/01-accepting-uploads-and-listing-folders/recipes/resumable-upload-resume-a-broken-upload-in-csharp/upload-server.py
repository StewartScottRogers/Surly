# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in resumable upload server in Python's standard library alone.
# /tus/<name>: OPTIONS offers tus 1.0.0 with the creation extension; POST creates /uploads/<name>.
# /draft/<name>: OPTIONS states an Upload-Limit, which offers the IETF draft; a PUT with
#   Upload-Complete ?0 creates /uploads/<name>.
# /no-location/<name>: as /draft/, but the creation is answered 201 with no Location.
# /uploads/<name>: HEAD gives the offset; the first PATCH keeps 40 bytes and drops the
#   connection without an answer, a later PATCH appends from the offset. An upload whose
#   name starts with "always-" drops every PATCH.
# /files/<name>: GET gives a finished upload's bytes.
# Any other PUT or POST keeps 40 bytes and drops the connection, as for a plain upload.
# /log/<name>: GET gives what the server saw for that name, one line per request.
# Every answer closes the connection.
# Usage: python3 upload-server.py <port>
import socket
import struct
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

KEEP = 40
uploads = {}
seen = {}


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def answer(self, status, fields=(), body=b""):
        self.send_response(status)
        for name, value in fields:
            self.send_header(name, value)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Connection", "close")
        self.end_headers()
        self.wfile.write(body)

    def drop(self):
        # Close with a reset and no answer: the connection broke.
        self.connection.setsockopt(socket.SOL_SOCKET, socket.SO_LINGER, struct.pack("ii", 1, 0))
        self.close_connection = True
        self.connection.close()

    def keep_some_then_drop(self, upload):
        length = int(self.headers.get("Content-Length", "0"))
        part = self.rfile.read(min(KEEP, length))
        if upload is not None:
            upload["data"] += part
        self.drop()

    def note(self, name, line):
        seen.setdefault(name, []).append(line)

    def name(self, prefix):
        return self.path[len(prefix):]

    def do_OPTIONS(self):
        if self.path.startswith("/tus/"):
            self.answer(204, [("Tus-Resumable", "1.0.0"), ("Tus-Version", "1.0.0"), ("Tus-Extension", "creation")])
        elif self.path.startswith(("/draft/", "/no-location/")):
            self.answer(204, [("Upload-Limit", "max-size=1000000")])
        else:
            self.answer(204, [("Allow", "OPTIONS, GET, HEAD, PUT, POST, PATCH")])

    def create(self, name, with_location=True):
        kind = "tus" if self.headers.get("Tus-Resumable") else "draft"
        self.note(name, "create " + kind + " length " + self.headers["Upload-Length"])
        uploads[name] = {"length": int(self.headers["Upload-Length"]), "data": b"", "patches": 0}
        self.answer(201, [("Location", "/uploads/" + name)] if with_location else [])

    def do_POST(self):
        if self.path.startswith("/tus/") and self.headers.get("Tus-Resumable") == "1.0.0":
            self.create(self.name("/tus/"))
        else:
            self.keep_some_then_drop(None)

    def do_PUT(self):
        creation = self.headers.get("Upload-Complete") == "?0"
        if creation and self.path.startswith("/draft/"):
            self.create(self.name("/draft/"))
        elif creation and self.path.startswith("/no-location/"):
            self.create(self.name("/no-location/"), with_location=False)
        else:
            self.keep_some_then_drop(None)

    def do_HEAD(self):
        upload = uploads.get(self.name("/uploads/"))
        if upload is None:
            self.answer(404)
            return
        self.note(self.name("/uploads/"), "HEAD")
        self.answer(204, [("Upload-Offset", str(len(upload["data"]))), ("Upload-Length", str(upload["length"])),
                          ("Cache-Control", "no-store")])

    def do_PATCH(self):
        name = self.name("/uploads/")
        upload = uploads.get(name)
        if upload is None:
            self.answer(404)
            return
        if int(self.headers.get("Upload-Offset", "-1")) != len(upload["data"]):
            self.answer(409, body=b"offset does not match\n")
            return
        upload["patches"] += 1
        self.note(name, "PATCH from " + self.headers.get("Upload-Offset"))
        if upload["patches"] == 1 or name.startswith("always-"):
            self.keep_some_then_drop(upload)
            return
        length = int(self.headers.get("Content-Length", "0"))
        upload["data"] += self.rfile.read(length)
        self.answer(204, [("Upload-Offset", str(len(upload["data"])))])

    def do_GET(self):
        if self.path.startswith("/log/"):
            text = "".join(line + "\n" for line in seen.get(self.name("/log/"), []))
            self.answer(200, [("Content-Type", "text/plain")], text.encode())
            return
        upload = uploads.get(self.name("/files/"))
        if upload is None or len(upload["data"]) != upload["length"]:
            self.answer(404, body=b"no such file\n")
            return
        self.answer(200, [("Content-Type", "application/octet-stream")], upload["data"])


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
