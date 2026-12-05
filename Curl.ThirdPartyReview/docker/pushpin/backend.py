# Minimal GRIP origin: every GET is held as an SSE stream on channel "test" (or ?channel=).
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs
class H(BaseHTTPRequestHandler):
    def do_GET(self):
        q = parse_qs(urlparse(self.path).query); ch = q.get("channel", ["test"])[0]
        body = b"event: message\ndata: stream open\n\n"
        lei = self.headers.get("Last-Event-ID")
        if lei: body = ("event: message\ndata: resumed after " + lei + "\n\n").encode()
        self.send_response(200)
        self.send_header("Content-Type", "text/event-stream")
        self.send_header("Grip-Hold", "stream")
        self.send_header("Grip-Channel", ch)
        bs = chr(92); self.send_header("Grip-Keep-Alive", ":" + bs + "n" + bs + "n; format=cstring; timeout=20")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers(); self.wfile.write(body)
ThreadingHTTPServer(("0.0.0.0", 8000), H).serve_forever()
