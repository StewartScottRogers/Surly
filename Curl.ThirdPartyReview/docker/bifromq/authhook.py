# Webhook for BifroMQ's DemoAuthProvider: POST /auth gets MQTT3AuthData as protobuf JSON
# (username, password base64); POST /check gets a permission check and must answer true/false.
# Accepts only smoke / smokepw (test values). Run: python -I authhook.py [port]
import base64, json, sys
from http.server import BaseHTTPRequestHandler, HTTPServer
class H(BaseHTTPRequestHandler):
    def do_POST(self):
        req = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))) or b"{}")
        if self.path.endswith("/auth"):
            pw = base64.b64decode(req.get("password", "")).decode(errors="replace")
            ok = req.get("username") == "smoke" and pw == "smokepw"
            body = {"ok": {"tenantId": "smoketenant", "userId": "smoke"}} if ok else {"reject": {"code": "BadPass", "reason": "bad credentials"}}
            print("auth", req.get("username"), "->", "ok" if ok else "reject", flush=True)
        else:
            body = True
        out = json.dumps(body).encode()
        self.send_response(200); self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(out))); self.end_headers(); self.wfile.write(out)
    def log_message(self, *a): pass
HTTPServer(("0.0.0.0", int(sys.argv[1]) if len(sys.argv) > 1 else 8080), H).serve_forever()
