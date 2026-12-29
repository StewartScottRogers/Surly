# Copyright (c) 2026 Stewart Rogers. Apache License 2.0.
"""The shared cases of Syslog.md and Memcached.md with both released programs: the bytes curl sends, what surl makes of
them, and curl's output and exit code. Set SURLY_SURL and SURLY_CURL. The verify workflow runs it on each platform."""
import os, socket, subprocess, sys, tempfile, threading, time

surl, curl = os.environ["SURLY_SURL"], os.environ["SURLY_CURL"]
tmp = tempfile.mkdtemp()
ran = wrong = 0
servers = []


def check(name, got, expected):
    global ran, wrong
    ran += 1
    if got != expected:
        wrong += 1
        print(f"WRONG {name}:\n   expected {expected!r}\n   got      {got!r}")


def free_port():
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def start(port, *args):
    log = open(os.path.join(tmp, f"surl-{port}.log"), "wb")
    p = subprocess.Popen([surl, *args], stdout=log, stderr=subprocess.STDOUT, cwd=tmp)
    servers.append(p)
    for _ in range(150):
        try:
            socket.create_connection(("127.0.0.1", port), 0.5).close()
            return
        except OSError:
            if p.poll() is not None:
                break
            time.sleep(0.1)
    log.close()
    sys.exit(f"surl did not start: {args}\n{open(log.name, encoding='utf-8', errors='replace').read()}")


def run_curl(*args):
    p = subprocess.run([curl, "-sS", "-m", "20", *args], capture_output=True, cwd=tmp, timeout=60)
    return p.returncode, p.stdout, p.stderr.decode(errors="replace")


class Tap:
    """A TCP relay to a target port (or a bare listener) that keeps what the client sent on each connection."""

    def __init__(self, target=None):
        self.sent, self.target = [], target
        self.s = socket.create_server(("127.0.0.1", 0))
        self.port = self.s.getsockname()[1]
        threading.Thread(target=self.serve, daemon=True).start()

    def serve(self):
        while True:
            c, _ = self.s.accept()
            self.sent.append(b"")
            threading.Thread(target=self.one, args=(c, len(self.sent) - 1), daemon=True).start()

    def one(self, c, i):
        up = socket.create_connection(("127.0.0.1", self.target)) if self.target else None
        if up:
            threading.Thread(target=self.back, args=(up, c), daemon=True).start()
        try:
            while data := c.recv(65536):
                self.sent[i] += data
                if up:
                    up.sendall(data)
        except OSError:
            pass
        if up:
            try:
                up.shutdown(socket.SHUT_WR)
            except OSError:
                pass
        else:
            c.close()

    @staticmethod
    def back(up, c):
        try:
            while data := up.recv(65536):
                c.sendall(data)
        except OSError:
            pass
        c.close()

    def take(self):
        time.sleep(0.1)
        got, self.sent = b"".join(self.sent), []
        return got


# ---------------------------------------------------------------- memcached
CAFE = "caf\u00e9".encode()
open(os.path.join(tmp, "note.txt"), "wb").write(b"from a file")
GONE = "gone"
M = [  # case, path, options, the request, curl's stdout, exit
    ("M1", "/set/greeting", ["-d", "hello"], b"set greeting 0 0 5\r\nhello\r\n", b"STORED", 0),
    ("M2", "/get/greeting", [], b"get greeting\r\n", b"hello", 0),
    ("M3", "/get/missing", [], b"get missing\r\n", b"", 78),
    ("M4", "/add/greeting", ["-d", "again"], b"add greeting 0 0 5\r\nagain\r\n", b"", 25),
    ("M5", "/set/caf%C3%A9?flags=7&exptime=60", ["-d", ""], b"set " + CAFE + b" 7 60 0\r\n\r\n", b"STORED", 0),
    ("M6", "/get/caf%C3%A9", [], b"get " + CAFE + b"\r\n", b"", 0),
    ("M7", "/append/greeting", ["-d", "\nEND"], b"append greeting 0 0 4\r\n\nEND\r\n", b"STORED", 0),
    ("M8", "/get/greeting", [], b"get greeting\r\n", b"hello\nEND", 0),
    ("M9", "/set/visits", ["-d", "9"], b"set visits 0 0 1\r\n9\r\n", b"STORED", 0),
    ("M10", "/incr/visits/1", [], b"incr visits 1\r\n", b"10", 0),
    ("M11", "/decr/visits/50", [], b"decr visits 50\r\n", b"0", 0),
    ("M12", "/incr/greeting/1", [], b"incr greeting 1\r\n", b"", 8),
    ("M13", "/touch/greeting?exptime=-1", [], b"touch greeting -1\r\n", b"TOUCHED", 0),
    ("M14", "/get/greeting", [], b"get greeting\r\n", b"", 78),
    ("M15", "/delete/visits", [], b"delete visits\r\n", b"DELETED", 0),
    ("M16", "/delete/visits", [], b"delete visits\r\n", b"", 78),
    ("M17", "/flush_all", [], b"flush_all\r\n", b"OK", 0),
    ("C6 file", "/set/", ["-T", "note.txt"], b"set note.txt 0 0 11\r\nfrom a file\r\n", b"STORED", 0),
]
LOGIN = b"version\r\nset auth 0 0 12\r\nalice s3cret\r\n"
plain, tls, plain_login, tls_login = (free_port() for _ in range(4))


def line_ending(out):
    """A status word may end with a line feed or not: the spec does not say."""
    return out.rstrip(b"\r\n") if out.rstrip(b"\r\n") in (b"STORED", b"10", b"0", b"TOUCHED", b"DELETED", b"OK") else out


def memcached():
    start(plain, "--allow-anonymous", f"memcached://127.0.0.1:{plain}")
    start(tls, "--allow-anonymous", "--self-signed", f"memcacheds://127.0.0.1:{tls}")
    start(plain_login, "-u", "alice:s3cret", "--allow-plaintext-auth", f"memcached://127.0.0.1:{plain_login}")
    start(tls_login, "-u", "alice:s3cret", "--self-signed", f"memcacheds://127.0.0.1:{tls_login}")
    tap = Tap(plain)
    for name, path, options, request, out, code in M:
        got = run_curl(*options, f"memcached://127.0.0.1:{tap.port}{path}")
        check(f"{name} bytes", tap.take(), request)
        check(f"{name} result", (got[0], line_ending(got[1])), (code, out))
        got = run_curl("-k", *options, f"memcacheds://127.0.0.1:{tls}{path}")
        check(f"{name} tls", (got[0], line_ending(got[1])), (code, out))
    # L4: a login to a server that needs none never sends the password.
    run_curl("-d", "hello", f"memcached://127.0.0.1:{plain}/set/greeting")
    got = run_curl("-u", "alice:s3cret", f"memcached://127.0.0.1:{tap.port}/get/greeting")
    check("L4 bytes", tap.take(), b"version\r\nget greeting\r\n")
    check("L4 result", got[:2], (0, b"hello"))
    tap = Tap(plain_login)
    for name, options, path, request, out, code in (
            ("L1", ["-u", "alice:s3cret", "-d", "hello"], "/set/greeting", LOGIN + b"set greeting 0 0 5\r\nhello\r\n", b"STORED", 0),
            ("L1 get", ["-u", "alice:s3cret"], "/get/greeting", LOGIN + b"get greeting\r\n", b"hello", 0),
            ("L2", ["-u", "alice:wrong"], "/get/greeting", b"version\r\nset auth 0 0 11\r\nalice wrong\r\n", b"", 67),
            ("L3", [], "/get/greeting", b"get greeting\r\n", b"", 67)):
        got = run_curl(*options, f"memcached://127.0.0.1:{tap.port}{path}")
        check(f"{name} bytes", tap.take(), request)
        check(f"{name} result", (got[0], line_ending(got[1])), (code, out))
        got = run_curl("-k", *options, f"memcacheds://127.0.0.1:{tls_login}{path}")
        check(f"{name} tls", (got[0], line_ending(got[1])), (code, out))
    tap = Tap()
    for name, options, path, code in (
            ("C1 space", [], "/get/two%20words", 3), ("C1 long", [], "/get/" + "k" * 251, 3), ("C2 verb", [], "/fetch/greeting", 3),
            ("C2 query", [], "/get/greeting?colour=red", 3), ("C3", [], "/set/greeting", 2), ("C5", ["-d", "x"], "/get/greeting", 2),
            ("C6 no key", ["-d", "x"], "/set/", 3), ("C7 high", [], "/touch/greeting?exptime=2147483648", 3),
            ("C7 low", [], "/touch/greeting?exptime=-2147483649", 3)):
        got = run_curl(*options, f"memcached://127.0.0.1:{tap.port}{path}")
        check(name, (got[0], tap.take()), (code, b""))
    check("C4", run_curl(f"memcacheds://127.0.0.1:{tls}/get/greeting")[0], 60)


# ---------------------------------------------------------------- syslog
Q = "host=web1&time=2026-12-25T10:00:00Z"
T = "2026-12-25T10:00:00Z"
S1 = f"<13>1 {T} web1 curl - - - hello".encode()
open(os.path.join(tmp, "lines.txt"), "wb").write(b"one\n\ntwo\n")
S = [  # case, options, query, messages, topic
    ("S1", ["-d", "hello"], "", [S1], "syslog/user/notice"),
    ("S2", ["-d", "disk full"], "&facility=local0&severity=error&app=backup&procid=42&msgid=DISK",
     [f"<131>1 {T} web1 backup 42 DISK - disk full".encode()], "syslog/local0/error"),
    ("S3", ["-d", "shipped"], "&sd=%5Border%4032473%20id%3D%227%22%20note%3D%22a%5C%5Db%22%5D",
     [f'<13>1 {T} web1 curl - - [order@32473 id="7" note="a\\]b"] shipped'.encode()], "syslog/user/notice"),
    ("S4", ["-d", "caf\u00e9"], "", [f"<13>1 {T} web1 curl - - - caf\u00e9".encode()], "syslog/user/notice"),
    ("S5", ["-T", "lines.txt"], "", [f"<13>1 {T} web1 curl - - - {w}".encode() for w in ("one", "two")], "syslog/user/notice"),
    ("S6", ["-d", ""], "", [f"<13>1 {T} web1 curl - - -".encode()], "syslog/user/notice"),
]


class Subscriber:
    """A small MQTT 5 client that reads everything below syslog/."""

    def __init__(self, port):
        self.s, self.buffer = socket.create_connection(("127.0.0.1", port), 5), b""
        self.send(0x10, b"\x00\x04MQTT\x05\x02\x00\x3c\x00\x00\x05joint")
        self.send(0x82, b"\x00\x01\x00\x00\x08syslog/#\x00")
        self.packet(), self.packet()

    def send(self, kind, body):
        self.s.sendall(bytes([kind, len(body)]) + body)

    def need(self, n):
        while len(self.buffer) < n:
            more = self.s.recv(65536)
            if not more:
                raise EOFError
            self.buffer += more

    def packet(self):
        length, shift, i = 0, 0, 1
        while True:
            self.need(i + 1)
            b = self.buffer[i]
            length, shift, i = length | (b & 127) << shift, shift + 7, i + 1
            if not b & 128:
                break
        self.need(i + length)
        kind, data, self.buffer = self.buffer[0], self.buffer[i:i + length], self.buffer[i + length:]
        return kind, data

    def messages(self, count):
        got = []
        try:
            while len(got) < count:
                kind, data = self.packet()
                if kind >> 4 == 3:
                    n = int.from_bytes(data[:2], "big")
                    rest = data[2 + n:]
                    got.append((data[2:2 + n].decode(), rest[1 + rest[0]:]))
        except (TimeoutError, EOFError):
            pass
        return got


def syslog():
    udp_tcp, over_tls, mqtt = free_port(), free_port(), free_port()
    start(mqtt, "--allow-anonymous", "--self-signed", f"syslog://127.0.0.1:{udp_tcp}/", f"syslogs://127.0.0.1:{over_tls}/",
          f"mqtt5://127.0.0.1:{mqtt}/")
    sub = Subscriber(mqtt)
    tap = Tap()
    udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    udp.bind(("127.0.0.1", 0))
    udp.settimeout(3)
    for name, options, query, messages, topic in S:
        got = run_curl(*options, f"syslog://127.0.0.1:{udp.getsockname()[1]}/?{Q}{query}")
        check(f"{name} udp exit", got[:2], (0, b""))
        datagrams = []
        try:
            for _ in messages:
                datagrams.append(udp.recv(65536))
        except TimeoutError:
            pass
        check(f"{name} udp bytes", datagrams, messages)
        got = run_curl("--syslog-transport", "tcp", *options, f"syslog://127.0.0.1:{tap.port}/?{Q}{query}")
        check(f"{name} tcp exit", got[:2], (0, b""))
        check(f"{name} tcp bytes", tap.take(), b"".join(b"%d %s" % (len(m), m) for m in messages))
        for carrier, args in (("udp", [f"syslog://127.0.0.1:{udp_tcp}/?{Q}{query}"]),
                              ("tcp", ["--syslog-transport", "tcp", f"syslog://127.0.0.1:{udp_tcp}/?{Q}{query}"]),
                              ("tls", ["-k", f"syslogs://127.0.0.1:{over_tls}/?{Q}{query}"])):
            got = run_curl(*options, *args)
            check(f"{name} to surl {carrier} exit", got[:2], (0, b""))
            check(f"{name} to surl {carrier}", sub.messages(len(messages)), [(topic, m) for m in messages])
    for name, query in (("C1", "&severity=loud"), ("C2", "&colour=red")):
        got = run_curl("--syslog-transport", "tcp", "-d", "x", f"syslog://127.0.0.1:{tap.port}/?{Q}{query}")
        check(name, (got[0], tap.take()), (3, b""))
    check("C3", run_curl("--syslog-transport", "tcp", "-d", "x", f"syslog://127.0.0.1:{free_port()}/")[0], 7)
    check("C4", run_curl("-d", "x", f"syslogs://127.0.0.1:{over_tls}/")[0], 60)


try:
    for part in (memcached, syslog):
        before = ran, wrong
        part()
        print(f"{part.__name__}: {ran - before[0]} checks, {wrong - before[1]} wrong")
finally:
    for p in servers:
        p.kill()
sys.exit(bool(wrong))
