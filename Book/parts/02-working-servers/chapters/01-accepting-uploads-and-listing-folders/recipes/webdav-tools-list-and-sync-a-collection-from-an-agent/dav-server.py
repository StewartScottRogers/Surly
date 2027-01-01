# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in WebDAV server in Python's standard library alone, serving the folder share/.
# PROPFIND with Depth 1 answers 207 Multistatus: the collection itself, then each entry,
#   with resourcetype, getcontentlength, getlastmodified and getetag (RFC 4918).
#   Every file reports the same last-modified time, so a listing reads the same on every run.
# GET gives a file's bytes. Any other method is answered 405.
# /locked/ answers PROPFIND 403; /garbled/ answers 207 with a body that is not XML;
# /escape/ lists a file, kept.txt, and an entry whose href climbs out of the collection.
# Usage: python3 dav-server.py <port>
import os
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind
from urllib.parse import quote, unquote

ROOT = "share"
MODIFIED = "Mon, 01 Dec 2025 09:00:00 GMT"


def entry(href, path):
    if os.path.isdir(path):
        kind, length = "<D:resourcetype><D:collection/></D:resourcetype>", ""
    else:
        size = os.path.getsize(path)
        kind = "<D:resourcetype/>"
        length = "<D:getcontentlength>%d</D:getcontentlength><D:getetag>\"%d\"</D:getetag>" % (size, size)
    return ("<D:response><D:href>%s</D:href><D:propstat><D:prop>%s%s"
            "<D:getlastmodified>%s</D:getlastmodified></D:prop>"
            "<D:status>HTTP/1.1 200 OK</D:status></D:propstat></D:response>") % (quote(href), kind, length, MODIFIED)


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def answer(self, status, body=b"", content_type="text/plain"):
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def local(self):
        return os.path.join(ROOT, unquote(self.path).lstrip("/"))

    def do_PROPFIND(self):
        self.rfile.read(int(self.headers.get("Content-Length", "0")))
        if self.path == "/locked/":
            self.answer(403, b"no listing here\n")
            return
        if self.path == "/garbled/":
            self.answer(207, b"this is not a multistatus body\n", "application/xml")
            return
        if self.path == "/escape/":
            responses = (entry("/escape/", ROOT)
                       + entry("/escape/../outside.txt", os.path.join(ROOT, "notes.txt"))
                       + entry("/escape/kept.txt", os.path.join(ROOT, "notes.txt")))
        else:
            path = self.local()
            if not os.path.exists(path):
                self.answer(404, b"no such collection\n")
                return
            responses = entry(self.path, path)
            if os.path.isdir(path) and self.headers.get("Depth") == "1":
                for name in sorted(os.listdir(path)):
                    child = os.path.join(path, name)
                    href = self.path + name + ("/" if os.path.isdir(child) else "")
                    responses += entry(href, child)
        body = ('<?xml version="1.0" encoding="utf-8"?><D:multistatus xmlns:D="DAV:">%s</D:multistatus>'
                % responses).encode()
        self.answer(207, body, 'application/xml; charset="utf-8"')

    def do_GET(self):
        path = self.local()
        if self.path == "/escape/kept.txt":
            path = os.path.join(ROOT, "notes.txt")
        if not os.path.isfile(path):
            self.answer(404, b"no such file\n")
            return
        with open(path, "rb") as file:
            self.answer(200, file.read(), "application/octet-stream")

    def do_HEAD(self):
        self.answer(405)

    do_PUT = do_POST = do_DELETE = do_HEAD


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
