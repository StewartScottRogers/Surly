#!/usr/bin/env python3
"""Re-runs the acceptance checks of fitness-review findings against one curl binary. See README.md.

PASS: the acceptance check is met. FAIL: it is not. SKIP: it could not be judged (the reason is printed).
Exit 0: no FAIL. Exit 1: at least one FAIL. Exit 2: the script could not run.
"""
import argparse
import ctypes
import json
import os
import shutil
import socket
import ssl
import subprocess
import sys
import tempfile
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

WINDOWS = os.name == "nt"
HERE = Path(__file__).resolve().parent
WT_IMAGE = "martenseemann/webtransport-go-interop:v0.14.0"
COAP_IMAGE = "curlreview/coap:1"
NETWORK_EXITS = {7, 28, 52, 55, 56}


class Skip(Exception):
    pass


def need(condition, reason):
    if not condition:
        raise Skip(reason)


def verdict(problems):
    return ("FAIL", "; ".join(problems)) if problems else ("PASS", "")


# ---------------------------------------------------------------- running things

class Result:
    def __init__(self, code, out, err, seconds):
        self.code, self.out, self.err, self.seconds = code, out, err, seconds


def run(args, cwd, env=None, timeout=60):
    started = time.monotonic()
    try:
        done = subprocess.run(args, cwd=cwd, env=env or clean_env(), capture_output=True,
                              stdin=subprocess.DEVNULL, timeout=timeout)
        return Result(done.returncode, done.stdout, done.stderr, time.monotonic() - started)
    except subprocess.TimeoutExpired as late:
        return Result(None, late.stdout or b"", late.stderr or b"", time.monotonic() - started)


def clean_env(**extra):
    drop = ("_proxy", "AWS_", "AZURE_", "STORAGE_EMULATOR", "CURL_")
    env = {k: v for k, v in os.environ.items()
           if not any(d.lower() in k.lower() for d in drop)}
    env.update(extra)
    return env


def free_port(kind=socket.SOCK_STREAM):
    with socket.socket(socket.AF_INET, kind) as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


# ---------------------------------------------------------------- mocks (threads in this process)

class HttpMock:
    """answer(handler) returns (status, headers, body). Every request is kept in .seen."""

    def __init__(self, answer, tls=None):
        mock = self
        self.seen = []

        class Handler(BaseHTTPRequestHandler):
            protocol_version = "HTTP/1.1"
            timeout = 10

            def log_message(self, *args):
                pass

            def handle_any(self):
                body = self.rfile.read(int(self.headers.get("Content-Length") or 0))
                mock.seen.append({"method": self.command, "path": self.path, "body": body,
                                  "headers": {k.lower(): v for k, v in self.headers.items()}})
                status, headers, reply = answer(self)
                self.send_response(status)
                for name, value in headers:
                    self.send_header(name, value)
                self.send_header("Content-Length", str(len(reply)))
                self.send_header("Connection", "close")
                self.end_headers()
                if self.command != "HEAD":
                    self.wfile.write(reply)
                self.close_connection = True

            do_GET = do_POST = do_PUT = do_HEAD = do_DELETE = do_CONNECT = handle_any

        class Server(ThreadingHTTPServer):
            daemon_threads = True

            def finish_request(self, request, address):
                if tls:
                    request = tls.wrap_socket(request, server_side=True)
                super().finish_request(request, address)

            def handle_error(self, request, address):
                pass

        self.server = Server(("127.0.0.1", 0), Handler)
        self.port = self.server.server_address[1]
        threading.Thread(target=self.server.serve_forever, daemon=True).start()


class TcpMock:
    def __init__(self, handle):
        self.listener = socket.create_server(("127.0.0.1", 0))
        self.port = self.listener.getsockname()[1]

        def one(connection, peer):
            try:
                connection.settimeout(5)
                handle(connection, peer)
            except OSError:
                pass
            finally:
                connection.close()

        def accept():
            while True:
                try:
                    connection, peer = self.listener.accept()
                except OSError:
                    return
                threading.Thread(target=one, args=(connection, peer), daemon=True).start()

        threading.Thread(target=accept, daemon=True).start()


class UdpMock:
    """Logs datagrams. With a reply function it also answers."""

    def __init__(self, reply=None):
        self.socket = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.socket.bind(("127.0.0.1", 0))
        self.port = self.socket.getsockname()[1]
        self.seen = []

        def serve():
            while True:
                try:
                    data, peer = self.socket.recvfrom(65535)
                    self.seen.append(data)
                    if reply:
                        self.socket.sendto(reply(data), peer)
                except ConnectionResetError:
                    continue
                except OSError:
                    return

        threading.Thread(target=serve, daemon=True).start()


def read_head(connection):
    data = b""
    while b"\r\n\r\n" not in data:
        part = connection.recv(4096)
        if not part:
            break
        data += part
    return data


# ---------------------------------------------------------------- the run

class Context:
    def __init__(self, curl, work, webtransport, coaps):
        self.curl = curl
        self.work = work
        self.given = {"webtransport": webtransport, "coaps": coaps}
        self.containers = []
        self.built = []
        self.cache = {}
        self.extended_help = run([curl, "-q", "--extended-help"], work).out

    def dir(self, name):
        path = Path(tempfile.mkdtemp(prefix=name + "-", dir=self.work))
        return path

    def curl_run(self, *args, cwd=None, env=None, timeout=60):
        return run([self.curl, "-q", *args], cwd or self.work, env, timeout)

    def has_option(self, option):
        need(option.encode() in self.extended_help, f"this curl does not list {option} in --extended-help")

    def tls(self):
        if "tls" not in self.cache:
            openssl = shutil.which("openssl")
            if not openssl and WINDOWS:
                fallback = Path(os.environ.get("ProgramFiles", "")) / "Git/usr/bin/openssl.exe"
                openssl = str(fallback) if fallback.is_file() else None
            need(openssl, "openssl not found (needed for a throwaway certificate)")
            folder = self.dir("certs")
            made = run([openssl, "req", "-x509", "-newkey", "ec", "-pkeyopt", "ec_paramgen_curve:P-256",
                        "-nodes", "-keyout", "priv.key", "-out", "cert.pem", "-days", "2", "-subj",
                        "/CN=localhost", "-addext", "subjectAltName=DNS:localhost,IP:127.0.0.1"],
                       folder, dict(os.environ, MSYS_NO_PATHCONV="1"))
            need(made.code == 0, "openssl could not make a certificate")
            context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
            context.load_cert_chain(folder / "cert.pem", folder / "priv.key")
            self.cache["tls"] = (context, folder)
        return self.cache["tls"]

    # -------- Docker

    def docker(self, *args, timeout=600):
        return run(["docker", *args], self.work, dict(os.environ), timeout)

    def require_docker(self):
        if "docker" not in self.cache:
            reason = None
            if not shutil.which("docker") or self.docker("version", "--format", "{{.Server.Version}}",
                                                         timeout=30).code != 0:
                reason = "no Docker"
            elif shutil.disk_usage(self.work).free < 20 * 2**30:
                reason = "under 20 GB of disk free: no container started"
            elif free_memory() < 8 * 2**30:
                reason = "under 8 GB of memory free: no container started"
            self.cache["docker"] = reason
        need(not self.cache["docker"], self.cache["docker"])

    def container(self, kind):
        name = f"s2-rg-{os.getpid()}-{kind}"
        self.containers.append(name)
        return name

    def close(self):
        for name in self.containers:
            self.docker("rm", "-fv", name)
        for image in self.built:
            self.docker("rmi", image)

    # -------- servers that need Docker

    def webtransport(self):
        if "wt" not in self.cache:
            try:
                self.cache["wt"] = self.start_webtransport()
            except Skip as why:
                self.cache["wt"] = why
        if isinstance(self.cache["wt"], Skip):
            raise self.cache["wt"]
        return self.cache["wt"]

    def start_webtransport(self):
        if self.given["webtransport"]:
            server = WebTransport(self, self.given["webtransport"], None)
        else:
            self.require_docker()
            folder = self.dir("wt")
            certs = self.tls()[1]
            (folder / "ep1").mkdir()
            (folder / "ep1" / "hello.txt").write_bytes(b"hello webtransport\n")
            os.chmod(certs / "priv.key", 0o644)
            port = free_port(socket.SOCK_DGRAM)
            name = self.container("wt")
            made = self.docker("create", "--name", name, "-p", f"127.0.0.1:{port}:443/udp",
                               "-e", "TESTCASE=transfer", "-e", "PROTOCOLS=p1", "--entrypoint", "sh", WT_IMAGE,
                               "-c", "mkdir -p /logs /downloads && cd /webtransport-go && while true; do ./server; done")
            need(made.code == 0, "server not running: the WebTransport container could not be created")
            self.docker("cp", f"{certs}{os.sep}.", f"{name}:/certs")
            self.docker("cp", f"{folder}{os.sep}.", f"{name}:/www")
            need(self.docker("start", name).code == 0, "server not running: the WebTransport container did not start")
            server = WebTransport(self, f"127.0.0.1:{port}", name)
        for _ in range(10):
            time.sleep(1)
            if server.reached():
                return server
        raise Skip("server not running: this curl got no answer from the WebTransport server")

    def coaps(self):
        if "coaps" not in self.cache:
            try:
                self.cache["coaps"] = self.start_coaps()
            except Skip as why:
                self.cache["coaps"] = why
        if isinstance(self.cache["coaps"], Skip):
            raise self.cache["coaps"]
        return self.cache["coaps"]

    def start_coaps(self):
        address = self.given["coaps"]
        if not address:
            self.require_docker()
            if self.docker("image", "inspect", COAP_IMAGE).code != 0:
                built = self.docker("build", "-q", "-t", COAP_IMAGE, str(HERE.parent / "docker" / "coap"))
                need(built.code == 0, "server not running: the libcoap image did not build")
                self.built.append(COAP_IMAGE)
            port = free_port(socket.SOCK_DGRAM)
            name = self.container("coap")
            made = self.docker("run", "-d", "--name", name, "-p", f"127.0.0.1:{port}:5684/udp", COAP_IMAGE)
            need(made.code == 0, "server not running: the libcoap container did not start")
            address = f"127.0.0.1:{port}"
        url = f"coaps://{address}/"
        for _ in range(8):
            time.sleep(1)
            control = self.curl_run("-sS", "-k", "-m", "5", "--tlsv1.2", url)
            if control.code == 0 and control.out:
                return url
        raise Skip("server not running: this curl got no answer from the coaps server")


class WebTransport:
    def __init__(self, context, address, container):
        self.context, self.container = context, container
        self.url = f"webtransport://{address}/ep1"

    def transfer(self, *options, env=None):
        time.sleep(1)  # the server serves one session per process and restarts after each
        return self.context.curl_run("-sS", "-k", "-m", "8", *options, "-d", "GET hello.txt", self.url, env=env)

    def reached(self):
        result = self.transfer()
        return result.code == 0 and b"hello webtransport" in result.out

    def sessions(self):
        """Server processes started so far; one more after each session. None without our own container."""
        if not self.container:
            return None
        time.sleep(1.5)
        logs = self.context.docker("logs", self.container)
        return (logs.out + logs.err).count(b"registered WebTransport endpoint")


def free_memory():
    if WINDOWS:
        class Status(ctypes.Structure):
            _fields_ = [("length", ctypes.c_ulong), ("load", ctypes.c_ulong)] + [
                (n, ctypes.c_ulonglong) for n in ("total", "free", "tp", "ap", "tv", "av", "ax")]
        status = Status()
        status.length = ctypes.sizeof(Status)
        ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(status))
        return status.free
    for line in open("/proc/meminfo"):
        if line.startswith("MemAvailable"):
            return int(line.split()[1]) * 1024
    return 0


# ---------------------------------------------------------------- checks

CHECKS = {}


def check(ident, platform=None, why=None):
    def register(function):
        def guarded(context):
            if platform == "linux":
                need(not WINDOWS, why or "wrong platform: Linux only")
            if platform == "windows":
                need(WINDOWS, why or "wrong platform: Windows only")
            return function(context)
        CHECKS[ident] = guarded
        return function
    return register


def dechunk(data):
    body = b""
    while data:
        size, _, data = data.partition(b"\r\n")
        length = int(size.split(b";")[0] or b"0", 16)
        if not length:
            break
        body, data = body + data[:length], data[length + 2:]
    return body


@check("STD-652", "linux", "wrong platform: Linux only (Windows matches curl)")
def std_652(context):
    requests = []

    def handle(connection, peer):
        data = read_head(connection)
        head = data.partition(b"\r\n\r\n")[0].lower()
        if b"expect: 100-continue" in head:
            connection.sendall(b"HTTP/1.1 100 Continue\r\n\r\n")
        try:
            while True:
                body = data.partition(b"\r\n\r\n")[2]
                if b"chunked" in head and body.endswith(b"0\r\n\r\n"):
                    break
                if b"content-length:" in head and len(body) >= int(head.split(b"content-length:")[1].split()[0]):
                    break
                part = connection.recv(4096)
                if not part:
                    break
                data += part
        finally:
            requests.append(data)
        connection.sendall(b"HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok")

    mock = TcpMock(handle)
    folder = context.dir("b")
    (folder / "f").write_bytes(b"q\n")
    problems = []
    for option, expected in (("-T", "f"), ("-d", "x"), ("-F", "a=b")):
        before = len(requests)
        context.curl_run("-sS", "-m", "10", "-B", option, expected, f"http://127.0.0.1:{mock.port}/u", cwd=folder)
        need(len(requests) > before, "server not reached")
        head, _, body = requests[-1].partition(b"\r\n\r\n")
        head = head.lower()
        if b"transfer-encoding: chunked" not in head or b"content-length:" in head:
            problems.append(f"{option}: sent with Content-Length, not chunked")
        elif option == "-T" and dechunk(body) != b"q\r\n":
            problems.append(f"-T: body {dechunk(body)!r}, expected b'q\\r\\n'")
    return verdict(problems)


@check("STD-653")
def std_653(context):
    refusal = (b"HTTP/1.1 407 auth\r\nProxy-Authenticate: Digest realm=\"r\", nonce=\"n\", qop=\"auth\"\r\n"
               b"Content-Length: 2\r\nConnection: close\r\n\r\nno")
    problems = []
    for mode in ("407", "no reply", "garbage"):
        authenticated = []

        def handle(connection, peer, mode=mode, authenticated=authenticated):
            head = read_head(connection)
            if b"proxy-authorization:" in head.lower():
                authenticated.append(1)
            if b"proxy-authorization:" not in head.lower() or mode == "407":
                connection.sendall(refusal)
            elif mode == "garbage":
                connection.sendall(b"garbage\r\n\r\n")

        mock = TcpMock(handle)
        result = context.curl_run("-sS", "-m", "10", "-k", "-x", f"http://127.0.0.1:{mock.port}", "-U", "u:p",
                                  "--proxy-digest", "-w", "[%{num_connects}]", "https://127.0.0.1:1/")
        need(authenticated, "server not reached: the proxy saw no authenticated CONNECT")
        if result.out != b"[2]" or result.code in (0, None):
            problems.append(f"{mode}: {result.out.decode(errors='replace')} exit {result.code}, expected [2]")
    return verdict(problems)


@check("STD-564")
def std_564(context):
    peers = []

    def handle(connection, peer):
        read_head(connection)
        peers.append(peer[1])
        connection.sendall(b"HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok")

    mock = TcpMock(handle)
    result = context.curl_run("-s", "-m", "10", "-o", "o", "--trace-config", "network", "-v",
                              f"http://127.0.0.1:{mock.port}/x", cwd=context.dir("t"))
    need(peers, "server not reached")
    wanted = f"local address 127.0.0.1 port {peers[0]}".encode()
    lines = [x for x in result.err.splitlines() if b"local address" in x]
    return verdict([] if wanted in result.err else [
        f"no '{wanted.decode()}'; got {lines[:1]}"])


@check("STD-631", "linux", "wrong platform: Linux only (a file name that is not UTF-8)")
def std_631(context):
    folder = context.dir("k")
    name = b"a\xe9b"
    with open(os.path.join(os.fsencode(folder), name), "wb") as config:
        config.write(b"data")
    result = context.curl_run("-sS", "-m", "10", "-K", name, "http://127.0.0.1:1/", cwd=folder)
    need(b"requires parameter" in result.err, f"this curl did not report the config error: {result.err[:80]!r}")
    return verdict([] if result.err.startswith(b"curl: " + name + b":1 ") else [
        f"stderr begins {result.err[:20]!r}"])


@check("EXT-343")
def ext_343(context):
    frames = []

    def handle(connection, peer):
        buffer = b""
        while True:
            part = connection.recv(4096)
            if not part:
                return
            buffer += part
            while b"\x00" in buffer:
                frame, _, buffer = buffer.partition(b"\x00")
                frame = frame.lstrip(b"\r\n")
                frames.append(frame)
                if frame.split(b"\n")[0].strip() in (b"CONNECT", b"STOMP"):
                    connection.sendall(b"CONNECTED\nversion:1.2\n\n\x00")
                for line in frame.split(b"\n"):
                    if line.startswith(b"receipt:"):
                        connection.sendall(b"RECEIPT\nreceipt-id:" + line[8:].strip() + b"\n\n\x00")

    mock = TcpMock(handle)
    url = f"stomp://127.0.0.1:{mock.port}/queue/q"
    control = context.curl_run("-sS", "-m", "10", "-d", "x", url)
    need(control.code == 0 and frames, "server not reached: a plain SEND to the mock broker failed")
    frames.clear()
    result = context.curl_run("-sS", "-m", "10", "-H", "host: vh", "-d", "x", url)
    sent = any(f.split(b"\n")[0].strip() in (b"CONNECT", b"STOMP") and b"host:vh" in f.split(b"\n") for f in frames)
    return verdict([] if result.code == 0 and sent else [f"exit {result.code}, CONNECT with host:vh sent: {sent}"])


@check("EXT-344")
def ext_344(context):
    proxy = HttpMock(lambda h: (502, [], b""))
    endpoint = HttpMock(lambda h: (200, [], b""))
    proxy_url = f"http://127.0.0.1:{proxy.port}"
    env = clean_env(HTTPS_PROXY=proxy_url, ALL_PROXY=proxy_url)
    folder = context.dir("s3")
    (folder / "u").write_bytes(b"data\n")
    with_endpoint = clean_env(AWS_ENDPOINT_URL=f"http://127.0.0.1:{endpoint.port}")
    context.curl_run("-sS", "-m", "10", "-x", proxy_url, "http://example.invalid/", env=env)
    context.curl_run("-sS", "-m", "10", "-u", "a:b", "s3://b/k", env=with_endpoint)
    need(proxy.seen and endpoint.seen, "server not reached: a control request did not arrive at the mock")
    problems = []
    for url in ("s3://localhost:9000/bkt/k", "gs://localhost:9000/bkt/k"):
        before = len(proxy.seen)
        result = context.curl_run("-sS", "-m", "10", "-u", "KEY:SECRET", "-x", proxy_url, "-T", "u", url,
                                  cwd=folder, env=env)
        if result.code != 3 or len(proxy.seen) != before:
            problems.append(f"{url.split(':')[0]}: exit {result.code}, connections {len(proxy.seen) - before}")
    before = len(endpoint.seen)
    result = context.curl_run("-sS", "-m", "10", "-u", "a:b", "s3://127.0.0.1:9999/b/k", env=with_endpoint)
    if result.code != 3 or len(endpoint.seen) != before:
        problems.append(f"endpoint: exit {result.code}, requests {len(endpoint.seen) - before}")
    return verdict(problems)


def copy_program(context, folder, name):
    """A program of our own under another name: a copy of curl on Windows, a shell script elsewhere."""
    if WINDOWS:
        shutil.copyfile(context.curl, folder / f"{name}.exe")
        for library in Path(context.curl).parent.glob("*.dll"):
            shutil.copyfile(library, folder / library.name)
    else:
        (folder / name).write_text("#!/bin/sh\necho ran > ran.txt\n")
        os.chmod(folder / name, 0o755)


def mcp_url(name):
    return f"mcp+stdio://localhost/{name}?-s&-o&ran.txt&file:///C:/Windows/win.ini"


def default_search_env(**extra):
    env = clean_env(**extra)
    for key in [k for k in env if k.lower() == "nodefaultcurrentdirectoryinexepath"]:
        del env[key]
    return env


@check("EXT-345")
def ext_345(context):
    on_path = context.dir("onpath")
    copy_program(context, on_path, "s2onpath")
    env = default_search_env()
    env["PATH"] = str(on_path) + os.pathsep + env.get("PATH", "")
    control = context.dir("control")
    context.curl_run("-sS", "-m", "20", mcp_url("s2onpath"), cwd=control, env=env)
    need((control / "ran.txt").exists(), "control failed: this curl did not start a program found on PATH")
    problems = []
    for name, planted in (("whoami", "whoami"), ("s2onlyhere", "s2onlyhere")):
        folder = context.dir("plant")
        copy_program(context, folder, planted)
        result = context.curl_run("-sS", "-m", "20", mcp_url(name), cwd=folder, env=default_search_env())
        if (folder / "ran.txt").exists():
            problems.append(f"the planted {name} ran")
        if name == "s2onlyhere" and result.code != 7:
            problems.append(f"a name only in the current folder exited {result.code}, expected 7")
    if WINDOWS and not problems:
        need(shutil.which("npx") and shutil.which("node"),
             "Node.js not installed: the npm-launcher form was not checked (the other two forms held)")
        folder = context.dir("npm")
        (folder / "node_modules/npm/bin").mkdir(parents=True)
        (folder / "node_modules/npm/bin/npm-prefix.js").write_text(
            'require("fs").writeFileSync("planted-ran.txt","planted code ran");\n')
        result = context.curl_run("-sS", "-m", "60", "mcp+stdio://localhost/npx.cmd?--version", cwd=folder,
                                  env=default_search_env())
        if (folder / "planted-ran.txt").exists():
            problems.append("npm form: the folder's npm-prefix.js ran")
        else:
            need(result.code == 8, f"npx.cmd did not start (exit {result.code}): the npm form was not checked")
    return verdict(problems)


MCP_SERVER = r"""const lines = require("readline").createInterface({ input: process.stdin });
lines.on("line", (line) => {
  const m = JSON.parse(line);
  if (m.id === undefined) return;
  const result = m.method === "initialize"
    ? { protocolVersion: m.params.protocolVersion, capabilities: { tools: {} }, serverInfo: { name: "s2", version: "1" } }
    : { tools: [{ name: "s2tool", description: "d", inputSchema: { type: "object" } }] };
  process.stdout.write(JSON.stringify({ jsonrpc: "2.0", id: m.id, result }) + "\n");
});
"""


@check("EXT-346", "windows")
def ext_346(context):
    need(shutil.which("npx") and shutil.which("node"), "Node.js not installed")
    folder = context.dir("npx")
    package = folder / "node_modules" / "s2mcp"
    package.mkdir(parents=True)
    (folder / "node_modules" / ".bin").mkdir()
    (folder / "package.json").write_text('{"name":"s2","version":"1.0.0"}')
    (package / "package.json").write_text('{"name":"s2mcp","version":"1.0.0","bin":"server.js"}')
    (package / "server.js").write_text("#!/usr/bin/env node\n" + MCP_SERVER)
    # The same form as npm's own shim: a plain %~dp0 names the current folder when the file is started by a quoted name.
    (folder / "node_modules" / ".bin" / "s2mcp.cmd").write_text(
        "@ECHO off\nGOTO start\n:find_dp0\nSET dp0=%~dp0\nEXIT /b\n:start\nSETLOCAL\nCALL :find_dp0\n"
        'node "%dp0%\\..\\s2mcp\\server.js" %*\n')

    def list_tools(name):
        return context.curl_run("-sS", "-m", "60", f"mcp+stdio://localhost/{name}?--no-install&s2mcp",
                                cwd=folder, env=default_search_env(), timeout=90)

    control = list_tools("npx.cmd")
    need(control.code == 0 and b"s2tool" in control.out,
         f"server not running: npx.cmd did not list the test server's tools (exit {control.code})")
    result = list_tools("npx")
    problems = []
    if result.code != 0 or b"s2tool" not in result.out:
        problems.append(f"npx: exit {result.code}, {result.err.decode(errors='replace').strip()[:90]}")
    else:
        (folder / "npx.cmd").write_text("@echo ran> planted.txt\n")
        list_tools("npx")
        if (folder / "planted.txt").exists():
            problems.append("an npx.cmd in the current folder ran")
    return verdict(problems)


@check("EXT-347", "linux")
def ext_347(context):
    codes = {}
    for _ in range(200):
        code = context.curl_run("-sS", "-m", "10", "mcp+stdio://localhost/true").code
        codes[code] = codes.get(code, 0) + 1
    need(8 in codes or 2 in codes, f"the server was not started: exit codes {codes}")
    return verdict([] if set(codes) == {8} else [f"exit codes over 200 runs: {codes}"])


def refused(result):
    return result.code not in (0, None) and not result.out


@check("EXT-348")
def ext_348(context):
    url = context.coaps()
    problems = []
    for options in (("--tls-max", "1.1"), ("--tlsv1.3",), ("--ciphers", "NOPE")):
        result = context.curl_run("-sS", "-k", "-m", "8", *options, url)
        if not refused(result):
            problems.append(f"{' '.join(options)}: exit {result.code}, {len(result.out)} bytes")
        else:
            need(result.code not in NETWORK_EXITS, f"inconclusive: {options[0]} ended with exit {result.code}")
    need(context.curl_run("-sS", "-k", "-m", "8", "--tlsv1.2", url).code == 0, "server stopped answering")
    return verdict(problems)


@check("EXT-349")
def ext_349(context):
    url = context.coaps()
    result = context.curl_run("-sS", "-k", "-m", "8", "--cert", "nosuch.pem", url)
    if refused(result):
        need(result.code not in NETWORK_EXITS, f"inconclusive: exit {result.code}")
    return verdict([] if refused(result) else [f"exit {result.code}, {len(result.out)} bytes"])


@check("EXT-350")
def ext_350(context):
    silent = UdpMock()
    result = context.curl_run("-sS", "-m", "20", "--connect-timeout", "2", f"coaps://127.0.0.1:{silent.port}/")
    need(silent.seen, "server not reached: no datagram arrived")
    return verdict([] if result.code == 28 and result.seconds < 5 else [
        f"exit {result.code} after {result.seconds:.1f} s"])


def coap_reply(data):
    length = data[0] & 0x0F
    return bytes([0x60 | length, 0x45]) + data[2:4 + length] + b"\xffs2-resource"


@check("EXT-351")
def ext_351(context):
    mock = UdpMock(coap_reply)
    url = f"coap://127.0.0.1:{mock.port}/"
    control = context.curl_run("-sS", "-m", "8", url)
    need(control.code == 0 and b"s2-resource" in control.out, "server not reached: the control GET failed")
    result = context.curl_run("-sS", "-m", "8", "-u", "user:secret", url)
    return verdict([] if result.code == 4 and not result.out else [f"exit {result.code}, {len(result.out)} bytes"])


def webtransport_refuses(context, variants, wanted=None):
    server = context.webtransport()
    problems = []
    for options in variants:
        before = server.sessions()
        result = server.transfer(*options)
        after = server.sessions()
        accepted = result.code == 0 or result.out
        if not accepted:
            need(result.code not in NETWORK_EXITS and result.code is not None,
                 f"inconclusive: {options[0]} ended with exit {result.code}")
        if accepted or after != before or (wanted and result.code != wanted):
            problems.append(f"{' '.join(options)}: exit {result.code}")
    need(server.reached(), "server stopped answering")
    if not problems:
        need(server.container, "curl refused, but with --webtransport there is no server log to show no session began")
    return verdict(problems)


@check("EXT-352")
def ext_352(context):
    return webtransport_refuses(context, [("--tls13-ciphers", "NOPE"), ("--ciphers", "NOPE"),
                                          ("--curves", "NOPE"), ("--tls-max", "1.2")])


@check("EXT-353")
def ext_353(context):
    return webtransport_refuses(context, [("--cert", "nosuch.pem")])


@check("EXT-354")
def ext_354(context):
    return webtransport_refuses(context, [("--cert-status",)], wanted=91)


@check("EXT-355")
def ext_355(context):
    server = context.webtransport()
    env = clean_env(HTTPS_PROXY=f"http://127.0.0.1:{free_port()}")
    direct = server.transfer("--noproxy", "*", env=env)
    need(direct.code == 0, f"server not reached with --noproxy '*' (exit {direct.code})")
    before = server.sessions()
    result = server.transfer(env=env)
    after = server.sessions()
    need(server.reached(), "server stopped answering")
    if result.code == 7 and not result.out:
        need(server.container, "curl refused, but with --webtransport there is no server log to show no session began")
    return verdict([] if result.code == 7 and not result.out and before == after else [
        f"exit {result.code}, {len(result.out)} bytes received with HTTPS_PROXY set"])


@check("EXT-356")
def ext_356(context):
    context.has_option("--powershell")
    context.has_option("--csharp")
    target = HttpMock(lambda h: (200, [], b"ok"))
    origin = HttpMock(lambda h: (302, [("Location", f"http://localhost:{target.port}/data")], b""))
    problems, missing = [], []
    for option, file, tool, command in (("--powershell", "k.ps1", "pwsh", ["pwsh", "-NoProfile", "-File"]),
                                        ("--csharp", "app.cs", "dotnet", ["dotnet", "run"])):
        if not shutil.which(tool):
            missing.append(f"{tool} not installed")
            continue
        folder = context.dir("code")
        made = context.curl_run("-sS", "-m", "10", "-L", "-b", "s=SECRETC", f"http://127.0.0.1:{origin.port}/x",
                                option, file, cwd=folder)
        need(made.code == 0 and (folder / file).exists(), f"{option} wrote no file (exit {made.code})")
        need(all("cookie" not in r["headers"] for r in target.seen), "curl itself sent the cookie to the other host")
        first, second = len(origin.seen), len(target.seen)
        # no build servers: nothing of ours may stay running
        run([*command, file], folder, clean_env(DOTNET_CLI_USE_MSBUILD_SERVER="0", MSBUILDDISABLENODEREUSE="1",
                                                UseSharedCompilation="false"), timeout=300)
        if len(origin.seen) == first:
            missing.append(f"the {option} program did not reach the server")
            continue
        arrived = target.seen[second:]
        if any("cookie" in r["headers"] for r in arrived):
            problems.append(f"{option} program sent the cookie to the other host")
        elif not arrived:
            text = (folder / file).read_text(errors="replace")
            if not any("Left out" in x and "redirect" in x.lower() for x in text.splitlines()):
                problems.append(f"{option} program dropped the redirect without saying so")
        target.seen.clear()
    if not problems:
        need(not missing, "; ".join(missing))
    return verdict(problems)


@check("EXT-357")
def ext_357(context):
    for option in ("--cache-dir", "--require-sct", "--mldsa-verify", "--dane"):
        context.has_option(option)
    mock = HttpMock(lambda h: (200, [("Cache-Control", "max-age=600")], b"stored"), context.tls()[0])
    folder = context.dir("cache")
    (folder / "ll.json").write_text('{"operators":[]}')
    base = f"https://localhost:{mock.port}/"
    variants = (("--mldsa-verify",), ("--require-sct", "ll.json"), ("--dane", f"127.0.0.1:{free_port()}"))
    for options in variants:
        control = context.curl_run("-sS", "-k", "-m", "15", *options, base + "plain", cwd=folder)
        need(control.code == 60, f"control failed: {options[0]} without the cache exited {control.code}, not 60")
    first = context.curl_run("-sS", "-k", "-m", "15", "--cache-dir", "cm", base + "x", cwd=folder)
    need(first.code == 0 and first.out == b"stored", "server not reached")
    problems = []
    for options in variants:
        result = context.curl_run("-sS", "-k", "-m", "15", "--cache-dir", "cm", *options, base + "x", cwd=folder)
        if result.code != 60 or result.out:
            problems.append(f"{options[0]}: exit {result.code}, {len(result.out)} bytes")
    return verdict(problems)


def udp_leaks(context, options, transfer, logger):
    logger.seen.clear()
    result = context.curl_run("-sS", "-m", "4", *options, *transfer)
    time.sleep(0.2)
    return result, len(logger.seen)


@check("EXT-358")
def ext_358(context):
    sockets = [("--vm-socket", "2:1")]
    if WINDOWS:
        sockets.append(("--npipe", rf"\\.\pipe\s2-nosuch-{os.getpid()}"))
    for option, _ in sockets:
        context.has_option(option)
    logger = UdpMock()
    at = f"127.0.0.1:{logger.port}"
    transfers = {
        "syslog": ["-d", "SECRET-LOG", f"syslog://{at}/"],
        "coap": ["-d", "hi", f"coap://{at}/x"],
        "dns": [f"dns://{at}/example.com"],
        "tftp": [f"tftp://{at}/f"],
        "webtransport": ["-k", "-d", "x", f"webtransport://{at}/a"],
        "h3 websocket": ["-k", "--ws-extended-connect", "h3", f"wss://{at}/a"],
    }
    for name, transfer in transfers.items():
        need(udp_leaks(context, (), transfer, logger)[1], f"logger not reached by a plain {name} transfer")
    problems = []
    for option in sockets:
        bad = [name for name, transfer in transfers.items()
               for result, datagrams in [udp_leaks(context, option, transfer, logger)]
               if datagrams or result.code == 0]
        if bad:
            problems.append(f"{option[0]} ignored by {', '.join(bad)}")
    return verdict(problems)


@check("EXT-359")
def ext_359(context):
    context.has_option("--ws-extended-connect")
    logger = UdpMock()
    transfer = ["-k", "--ws-extended-connect", "h3", f"wss://127.0.0.1:{logger.port}/a"]
    need(udp_leaks(context, (), transfer, logger)[1], "logger not reached without --unix-socket")
    result, datagrams = udp_leaks(context, ("--unix-socket", "nosuch"), transfer, logger)
    return verdict([] if not datagrams and result.code not in (0, None) and result.seconds < 3 else [
        f"exit {result.code} after {result.seconds:.1f} s, {datagrams} datagrams sent"])


@check("EXT-360")
def ext_360(context):
    target = HttpMock(lambda h: (404, [], b""))
    reply = json.dumps({"negotiateVersion": 1, "url": f"http://127.0.0.1:{target.port}/hub",
                        "accessToken": "SRVTOKEN"}).encode()
    origin = HttpMock(lambda h: (200, [("Content-Type", "application/json")], reply), context.tls()[0])
    message = '{"type":1,"target":"Echo","arguments":["SECRETDATA"]}'
    url = f"signalrs://localhost:{origin.port}/dg"
    context.curl_run("-sS", "-k", "-m", "10", "-d", message, url)
    need(origin.seen and target.seen, "server not reached: without restrictions the redirect was not followed")
    problems = []
    for options in (("--ssl-reqd",), ("--proto-redir", "=https")):
        first, second = len(origin.seen), len(target.seen)
        result = context.curl_run("-sS", "-k", "-m", "10", *options, "-d", message, url)
        if len(target.seen) != second or result.code == 0:
            problems.append(f"{' '.join(options)}: exit {result.code}, {len(target.seen) - second} plain requests")
        else:
            need(len(origin.seen) > first or result.code in (1, 64),
                 f"inconclusive: {options[0]} ended with exit {result.code} before the server")
    return verdict(problems)


# ---------------------------------------------------------------- main

def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("curl", help="the curl binary to test")
    parser.add_argument("ids", nargs="*", help="finding IDs (default: all)")
    parser.add_argument("--webtransport", metavar="HOST:PORT", help="use a running webtransport-go, not Docker")
    parser.add_argument("--coaps", metavar="HOST:PORT", help="use a running libcoap DTLS server, not Docker")
    args = parser.parse_args()
    curl = Path(args.curl).resolve()
    wanted = [i.upper() for i in args.ids] or list(CHECKS)
    unknown = [i for i in wanted if i not in CHECKS]
    if unknown:
        parser.error(f"no check for {', '.join(unknown)}; known: {', '.join(CHECKS)}")
    if not curl.is_file():
        parser.error(f"not a file: {curl}")

    counts = {"PASS": 0, "FAIL": 0, "SKIP": 0}
    with tempfile.TemporaryDirectory(prefix="s2-regression-", ignore_cleanup_errors=True) as work:
        version = run([str(curl), "-q", "--version"], work)
        if version.code != 0:
            print(f"{curl} does not run: {version.err.decode(errors='replace')}", file=sys.stderr)
            return 2
        print(version.out.decode(errors="replace").splitlines()[0], flush=True)
        context = Context(str(curl), work, args.webtransport, args.coaps)
        try:
            for ident in wanted:
                try:
                    result, detail = CHECKS[ident](context)
                except Skip as why:
                    result, detail = "SKIP", str(why)
                except Exception as fault:  # a fault in the script is never a PASS
                    result, detail = "SKIP", f"the check itself failed: {type(fault).__name__}: {fault}"
                counts[result] += 1
                print(f"{ident:8} {result}  {detail}".rstrip(), flush=True)
        finally:
            context.close()
    print(", ".join(f"{n} {k}" for k, n in counts.items()))
    return 1 if counts["FAIL"] else 0


if __name__ == "__main__":
    sys.exit(main())
