"""Host-side trigger for TLS-Anvil client mode.

TLS-Anvil (in Docker) runs trigger.sh before every handshake; trigger.sh does an HTTP GET to this listener on the
host, which starts one client process (the reference curl, or the port under test) against TLS-Anvil's published
port and answers at once (TLS-Anvil must not wait for the client to finish).

Usage (Windows host):
  python -I trigger-listener.py --listen 39041 --log clients.log -- "C:/Program Files/Git/ucrt64/bin/curl.exe" -sk --ssl-no-revoke https://127.0.0.1:39040/
Everything after "--" is the client command, run as-is for each trigger (no shell).
"""
import argparse
import http.server
import subprocess
import threading
import time

parser = argparse.ArgumentParser()
parser.add_argument("--listen", type=int, required=True, help="port on 127.0.0.1")
parser.add_argument("--log", default="clients.log", help="file that gets each client's exit code and stderr")
parser.add_argument("--timeout", type=float, default=20.0, help="kill a client after this many seconds")
parser.add_argument("cmd", nargs=argparse.REMAINDER)
args = parser.parse_args()
cmd = args.cmd[1:] if args.cmd and args.cmd[0] == "--" else args.cmd
lock = threading.Lock()
count = 0


def run_client(n):
    started = time.time()
    try:
        p = subprocess.run(cmd, capture_output=True, timeout=args.timeout)
        rc, err = p.returncode, p.stderr.decode("utf-8", "replace").strip().replace("\n", " | ")
    except subprocess.TimeoutExpired:
        rc, err = "timeout", ""
    with lock, open(args.log, "a", encoding="utf-8") as f:
        f.write(f"{n}\t{time.strftime('%H:%M:%S')}\t{time.time() - started:.2f}s\texit={rc}\t{err[:300]}\n")


class Handler(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        global count
        with lock:
            count += 1
            n = count
        threading.Thread(target=run_client, args=(n,), daemon=True).start()
        self.send_response(200)
        self.send_header("Content-Length", "0")
        self.end_headers()

    def log_message(self, *a):
        pass


print(f"trigger listener on 127.0.0.1:{args.listen}, client: {cmd}", flush=True)
http.server.ThreadingHTTPServer(("127.0.0.1", args.listen), Handler).serve_forever()
