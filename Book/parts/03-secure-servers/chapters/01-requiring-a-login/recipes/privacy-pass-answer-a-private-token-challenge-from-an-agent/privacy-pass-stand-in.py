# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in Privacy Pass origin and issuer (RFC 9577, RFC 9578, token type 2, Blind RSA)
# in Python's standard library alone. It opens both ports, then makes a 2048-bit RSA key,
# which takes a second or two; requests sent meanwhile wait and are answered after.
# The origin, on the first port, answers a request without a good token with 401 and a
# PrivateToken challenge naming the issuer and its key. A request with a good token is passed on
# to surl, whose address is the line in upstream.txt, and surl's answer comes back. A token is
# good when its challenge is one this origin sent and has not taken before, its key is the
# issuer's, and its RSASSA-PSS signature holds. Requests under /open/ are passed on, without the
# /open prefix, with no challenge.
# The issuer, on the second port, answers GET /.well-known/private-token-issuer-directory and a
# TokenRequest POSTed to /token-request with a blind signature; /refusing answers 403 and
# /forging answers 256 random bytes.
# GET /gate/log and GET /issuer/log answer one line per request since the last time they were
# read. GET /gate/token answers what the last token held, one fact per line.
# Usage: python3 privacy-pass-stand-in.py <origin port> <issuer port>
import base64
import hashlib
import json
import secrets
import sys
import threading
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

FRONT_PORT, ISSUER_PORT = int(sys.argv[1]), int(sys.argv[2])
TOKEN_TYPE = 2
KEY_LENGTH = 256

# Both ports are opened before the key is made, which takes a second or two in pure Python.
# A client that connects meanwhile waits in the queue and is answered once the key is ready,
# instead of being refused. Each server is given its handler once the handlers exist.
issuer = ThreadingHTTPServer(("127.0.0.1", ISSUER_PORT), BaseHTTPRequestHandler)
origin = ThreadingHTTPServer(("127.0.0.1", FRONT_PORT), BaseHTTPRequestHandler)


def probably_prime(number):
    if any(number % small == 0 for small in (3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37)):
        return False
    odd, twos = number - 1, 0
    while odd % 2 == 0:
        odd, twos = odd // 2, twos + 1
    for _ in range(40):
        witness = pow(secrets.randbelow(number - 3) + 2, odd, number)
        if witness in (1, number - 1):
            continue
        for _ in range(twos - 1):
            witness = pow(witness, 2, number)
            if witness == number - 1:
                break
        else:
            return False
    return True


def random_prime():
    while True:
        candidate = secrets.randbits(1024) | (3 << 1022) | 1
        if probably_prime(candidate):
            return candidate


E = 65537
while True:
    first_prime, second_prime = random_prime(), random_prime()
    PHI = (first_prime - 1) * (second_prime - 1)
    if first_prime != second_prime and PHI % E != 0:
        break
N = first_prime * second_prime
D = pow(E, -1, PHI)


def der(tag, content):
    length = len(content)
    if length < 128:
        return bytes([tag, length]) + content
    size = (length.bit_length() + 7) // 8
    return bytes([tag, 0x80 | size]) + length.to_bytes(size, "big") + content


def der_integer(value):
    return der(0x02, value.to_bytes(value.bit_length() // 8 + 1, "big"))


# The key as RFC 9578 section 6.5 says: an id-RSASSA-PSS SubjectPublicKeyInfo with SHA-384,
# MGF1 with SHA-384 and a 48-byte salt.
SHA384 = der(0x30, der(0x06, bytes.fromhex("608648016503040202")))
PSS_PARAMETERS = der(0x30, der(0xA0, SHA384)
                     + der(0xA1, der(0x30, der(0x06, bytes.fromhex("2a864886f70d010108")) + SHA384))
                     + der(0xA2, der_integer(48)))
ALGORITHM = der(0x30, der(0x06, bytes.fromhex("2a864886f70d01010a")) + PSS_PARAMETERS)
TOKEN_KEY = der(0x30, ALGORITHM + der(0x03, b"\x00" + der(0x30, der_integer(N) + der_integer(E))))
TOKEN_KEY_ID = hashlib.sha256(TOKEN_KEY).digest()
ISSUER_NAME = f"127.0.0.1:{ISSUER_PORT}".encode()
ORIGIN_INFO = f"127.0.0.1:{FRONT_PORT}".encode()

lock = threading.Lock()
challenges_sent = set()
blinded_messages_seen = []
logs = {"gate": [], "issuer": []}
last_token = ""


def b64url(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode()


def unpadded(text):
    return base64.urlsafe_b64decode(text + "=" * (-len(text) % 4))


def mgf1_sha384(seed, length):
    mask = b""
    counter = 0
    while len(mask) < length:
        mask += hashlib.sha384(seed + counter.to_bytes(4, "big")).digest()
        counter += 1
    return mask[:length]


def pss_sha384_holds(message, signature):
    """RSASSA-PSS-VERIFY (RFC 8017 section 8.1.2) with SHA-384, MGF1 with SHA-384 and a 48-byte salt."""
    if len(signature) != KEY_LENGTH:
        return False
    encoded = pow(int.from_bytes(signature, "big"), E, N).to_bytes(KEY_LENGTH, "big")
    if encoded[0] & 0x80 or encoded[-1] != 0xBC:
        return False
    masked, digest = encoded[:-49], encoded[-49:-1]
    block = bytes(a ^ b for a, b in zip(masked, mgf1_sha384(digest, len(masked))))
    block = bytes([block[0] & 0x7F]) + block[1:]
    salt_start = len(block) - 48
    if block[:salt_start - 1] != b"\x00" * (salt_start - 1) or block[salt_start - 1] != 1:
        return False
    salt = block[salt_start:]
    return hashlib.sha384(b"\x00" * 8 + hashlib.sha384(message).digest() + salt).digest() == digest


def fault_in(token):
    """What is wrong with the token, or "" when it is good."""
    global last_token
    if len(token) != 2 + 32 + 32 + 32 + KEY_LENGTH or int.from_bytes(token[:2], "big") != TOKEN_TYPE:
        return "not a token of type 2"
    token_input, authenticator = token[:98], token[98:]
    challenge_digest, key_id = token[34:66], token[66:98]
    with lock:
        known_challenge = challenge_digest in challenges_sent
        signed_bytes_seen = any(authenticator in seen or token_input in seen for seen in blinded_messages_seen)
    signature_holds = pss_sha384_holds(token_input, authenticator)
    last_token = (f"token type: {TOKEN_TYPE}\n"
                  f"challenge is one the origin sent: {known_challenge}\n"
                  f"key is the issuer's: {key_id == TOKEN_KEY_ID}\n"
                  f"signature holds: {signature_holds}\n"
                  f"issuer saw these bytes: {signed_bytes_seen}\n")
    if not known_challenge:
        return "challenge not sent or already used"
    if key_id != TOKEN_KEY_ID:
        return "key is not the issuer's"
    if not signature_holds:
        return "signature does not hold"
    with lock:
        challenges_sent.discard(challenge_digest)
    return ""


class Handler(BaseHTTPRequestHandler):
    log_name = ""

    def log_message(self, format, *args):
        pass

    def send(self, status, body, content_type="text/plain", headers=()):
        self.send_response(status)
        for name, value in headers:
            self.send_header(name, value)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log(self, line):
        with lock:
            logs[self.log_name].append(line + "\n")

    def send_log(self):
        with lock:
            text = "".join(logs[self.log_name])
            logs[self.log_name].clear()
        self.send(200, text.encode())


class Front(Handler):
    log_name = "gate"

    def challenge(self, reason):
        challenge = (TOKEN_TYPE.to_bytes(2, "big") + len(ISSUER_NAME).to_bytes(2, "big") + ISSUER_NAME
                     + bytes([32]) + secrets.token_bytes(32) + len(ORIGIN_INFO).to_bytes(2, "big") + ORIGIN_INFO)
        with lock:
            challenges_sent.add(hashlib.sha256(challenge).digest())
        self.log(f"401 {reason}, challenge sent")
        self.send(401, b"", headers=[("WWW-Authenticate",
                                      f'PrivateToken challenge="{b64url(challenge)}", token-key="{b64url(TOKEN_KEY)}"')])

    def pass_to_surl(self, path):
        with open("upstream.txt", encoding="utf-8") as upstream:
            surl_address = upstream.read().strip().rstrip("/")
        try:
            with urllib.request.urlopen(surl_address + path) as answer:
                status, body = answer.status, answer.read()
        except urllib.error.HTTPError as error:
            status, body = error.code, b""
        self.log(f"{status} passed to surl")
        self.send(status, body)

    def do_GET(self):
        if self.path == "/gate/log":
            return self.send_log()
        if self.path == "/gate/token":
            return self.send(200, last_token.encode())
        if self.path.startswith("/open/"):
            return self.pass_to_surl(self.path[len("/open"):])
        scheme, _, parameters = (self.headers.get("Authorization") or "").partition(" ")
        if scheme != "PrivateToken":
            return self.challenge("no token")
        name, _, value = parameters.partition("=")
        try:
            token = unpadded(value.strip('"')) if name.strip() == "token" else b""
        except ValueError:
            token = b""
        fault = fault_in(token)
        if fault:
            return self.challenge(fault)
        self.pass_to_surl(self.path)


class Issuer(Handler):
    log_name = "issuer"

    def do_GET(self):
        if self.path == "/issuer/log":
            return self.send_log()
        if self.path == "/.well-known/private-token-issuer-directory":
            self.log("directory sent")
            directory = {"issuer-request-uri": "/token-request",
                         "token-keys": [{"token-type": TOKEN_TYPE, "token-key": b64url(TOKEN_KEY)}]}
            return self.send(200, json.dumps(directory).encode(), "application/private-token-issuer-directory")
        self.send(404, b"")

    def do_POST(self):
        request = self.rfile.read(int(self.headers.get("Content-Length") or 0))
        if self.path == "/refusing":
            self.log("403 refused")
            return self.send(403, b"")
        if self.path == "/forging":
            self.log("200 random bytes sent")
            return self.send(200, secrets.token_bytes(KEY_LENGTH), "application/private-token-response")
        if self.path != "/token-request":
            return self.send(404, b"")
        if (self.headers.get("Content-Type") != "application/private-token-request" or len(request) != 3 + KEY_LENGTH
                or int.from_bytes(request[:2], "big") != TOKEN_TYPE or request[2] != TOKEN_KEY_ID[-1]):
            self.log("400 not a token request for this key")
            return self.send(400, b"")
        blinded_message = request[3:]
        blind_signature = pow(int.from_bytes(blinded_message, "big"), D, N).to_bytes(KEY_LENGTH, "big")
        with lock:
            blinded_messages_seen.append(blinded_message + blind_signature)
        self.log("200 blind signature sent")
        self.send(200, blind_signature, "application/private-token-response")


issuer.RequestHandlerClass = Issuer
origin.RequestHandlerClass = Front
threading.Thread(target=issuer.serve_forever, daemon=True).start()
origin.serve_forever()
