# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in web server that only redirects, in Python's standard library alone.
#   /report.txt      301 to /latest/report.txt, which answers 302 to the file server
#   /ftp/report.txt  302 to the file server's ftp address
#   /dict            302 to a dict: address
#   /loop            302 to itself
#   /payroll.txt     302 to the private server
#   /here, /there    302 to /whoami on this server, by the same name and as localhost
#   /whoami          says which login arrived
#   /move302, /move307  that status, to /echo
#   /echo            says the method and body that arrived
# Usage: python3 redirect-server.py <port> <file-port> <ftp-port> <private-port>
import socketserver
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

port, file_port, ftp_port, private_port = sys.argv[1:5]

REDIRECTS = {
    "/report.txt": (301, "/latest/report.txt"),
    "/latest/report.txt": (302, f"http://127.0.0.1:{file_port}/report.txt"),
    "/ftp/report.txt": (302, f"ftp://127.0.0.1:{ftp_port}/report.txt"),
    "/dict": (302, f"dict://127.0.0.1:{ftp_port}/d:surly"),
    "/loop": (302, "/loop"),
    "/payroll.txt": (302, f"http://127.0.0.1:{private_port}/payroll.txt"),
    "/here": (302, "/whoami"),
    "/there": (302, f"http://localhost:{port}/whoami"),
    "/move302": (302, "/echo"),
    "/move307": (307, "/echo"),
}


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def handle_any(self):
        sent = self.rfile.read(int(self.headers.get("Content-Length", "0"))).decode()
        status, location, body = 200, None, ""
        if self.path in REDIRECTS:
            status, location = REDIRECTS[self.path]
        elif self.path == "/whoami":
            body = f"login: {self.headers.get('Authorization', 'none')}\n"
        elif self.path == "/echo":
            body = f"{self.command} body: {sent or 'none'}\n"
        else:
            status, body = 404, "no such page\n"
        self.send_response(status)
        if location:
            self.send_header("Location", location)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body.encode())

    do_GET = handle_any
    do_POST = handle_any


ThreadingHTTPServer(("127.0.0.1", int(port)), Handler).serve_forever()
