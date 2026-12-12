# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in GraphQL API in Python's standard library alone. It is not a GraphQL engine:
# it knows one query field, book(id: ID!), whose Book has a title, an author and a year,
# and answers introspection with a schema of those two types. POST /graphql answers the
# query; POST /echo answers with the request it was sent, to show what curl sends.
# Usage: python3 gql-server.py <port>
import json
import re
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

BOOKS = {
    "1": {"title": "The Surly Server", "author": "A. Grump", "year": 2026},
    "2": {"title": "Ask Again Later", "author": "B. Terse", "year": 2025},
}
BOOK_FIELDS = ["title", "author", "year"]

SCHEMA = {
    "queryType": {"name": "Query"},
    "mutationType": None,
    "subscriptionType": None,
    "types": [
        {"kind": "OBJECT", "name": "Query", "fields": [{"name": "book"}]},
        {"kind": "OBJECT", "name": "Book", "fields": [{"name": f} for f in BOOK_FIELDS]},
    ],
}


def location(query, offset):
    """The line and column, both counted from 1, of a character in the query."""
    before = query[:offset]
    return {"line": before.count("\n") + 1, "column": offset - before.rfind("\n")}


def answer(request):
    query = request.get("query", "")
    if "__schema" in query:
        return {"data": {"__schema": SCHEMA}}
    selection = re.search(r"book\s*\([^)]*\)\s*\{([^}]*)\}", query)
    if selection is None:
        return {"errors": [{"message": "This API answers only book(id:)."}]}
    unknown_fields = [
        {
            "message": 'Cannot query field "' + field.group(0) + '" on type "Book".',
            "locations": [location(query, selection.start(1) + field.start())],
        }
        for field in re.finditer(r"\w+", selection.group(1))
        if field.group(0) not in BOOK_FIELDS
    ]
    if unknown_fields:
        return {"errors": unknown_fields}
    book_id = str((request.get("variables") or {}).get("id"))
    if book_id not in BOOKS:
        return {
            "data": {"book": None},
            "errors": [{"message": "No book with id " + book_id + ".",
                        "locations": [location(query, selection.start())], "path": ["book"]}],
        }
    wanted = re.findall(r"\w+", selection.group(1))
    return {"data": {"book": {field: BOOKS[book_id][field] for field in wanted}}}


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def send_json(self, value):
        body = (json.dumps(value) + "\n").encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/graphql-response+json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        sent = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))))
        if self.path == "/echo":
            self.send_json({
                "method": self.command,
                "content-type": self.headers.get("Content-Type"),
                "accept": self.headers.get("Accept"),
                "body": sent,
            })
        elif self.path == "/graphql":
            self.send_json(answer(sent))
        else:
            self.send_error(404)


ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
