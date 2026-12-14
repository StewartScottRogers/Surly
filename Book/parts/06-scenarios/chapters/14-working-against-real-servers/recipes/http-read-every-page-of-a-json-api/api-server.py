# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in for an API that returns a list a page at a time, in Python's standard library
# alone. Every address wants the login ann:secret, and each request line goes to requests.log.
#   /items     three pages of two items, each naming the next in a Link header
#   /split     the same, with rel="last" and rel="next" in two Link fields
#   /relative  the same, with links that start at the path
#   /broken    page 2 answers 500
#   /moved     page 2 answers 302
#   /circle    page 1 names itself as the next
#   /stray     page 1 names a next page on localhost, on the other port
#   /sideways  page 1 names a next page on 127.0.0.1, on the other port
#   /brackets  the same as /items, with page[size]=2 in each link
#   /commas    the same, with fields=id,name in each link
#   /unquoted  the same, with rel=next written without quotes
#   /upgrade   page 1 names an https next page on the same host and port
#   /wrapped   each page is an object with the items inside it
#   /named     each item has a name with a letter outside ASCII
# Usage: python3 api-server.py <port> <other-port>
import base64
import json
import socketserver
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlsplit
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

port, other_port = sys.argv[1:3]
ORIGIN = f"http://127.0.0.1:{port}"
LOGIN = "Basic " + base64.b64encode(b"ann:secret").decode()
PAGES = 3


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def answer(self, status, body, links=()):
        self.send_response(status)
        for link in links:
            self.send_header("Link", link)
        self.send_header("Content-Type", "application/json")
        data = body.encode()
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        with open("requests.log", "a") as log:
            log.write("GET " + self.path + "\n")
        if self.headers.get("Authorization") != LOGIN:
            self.answer(401, '{"error": "log in"}\n')
            return
        parts = urlsplit(self.path)
        name = parts.path[1:]
        page = int(parse_qs(parts.query).get("page", ["1"])[0])
        if name == "broken" and page == 2:
            self.answer(500, '{"error": "try later"}\n')
            return
        if name == "moved" and page == 2:
            self.answer(302, "")
            return

        def link(number, rel):
            start = "" if name == "relative" else ORIGIN
            extra = {"brackets": "&page[size]=2", "commas": "&fields=id,name"}.get(name, "")
            quoted = rel if name == "unquoted" else f'"{rel}"'
            return f'<{start}/{name}?page={number}{extra}>; rel={quoted}'

        links = []
        if name == "circle":
            links = [link(1, "next")]
        elif name == "stray":
            links = [f'<http://localhost:{other_port}/payroll.json>; rel="next"']
        elif name == "sideways":
            links = [f'<http://127.0.0.1:{other_port}/payroll.json>; rel="next"']
        elif name == "upgrade":
            links = [f'<https://127.0.0.1:{port}/upgrade?page=2>; rel="next"']
        elif page < PAGES:
            links = [link(PAGES, "last"), link(page + 1, "next")]
            if name != "split":
                links = [", ".join(reversed(links))]
        else:
            links = [link(1, "first")]
        items = [{"id": number} for number in (2 * page - 1, 2 * page)]
        if name == "named":
            items = [dict(item, name="Jos\u00e9") for item in items]
        body = {"items": items} if name == "wrapped" else items
        self.answer(200, json.dumps(body, ensure_ascii=False) + "\n", links)


ThreadingHTTPServer(("127.0.0.1", int(port)), Handler).serve_forever()
