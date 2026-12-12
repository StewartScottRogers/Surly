# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# A stand-in DPoP resource server (RFC 9449) in Python's standard library alone, in front of
# surl. It takes a request only with Authorization: DPoP and a DPoP proof that is signed with
# ES256 by the key in its jwk, has typ dpop+jwt, this request's method and URL, the token's
# hash in ath, a jti it has not seen, and the nonce it gave last. Missing or stale nonce: 401
# with a fresh DPoP-Nonce. Any other fault: 401 with WWW-Authenticate: DPoP error="invalid_dpop_proof"
# or "invalid_token". A request it takes goes on to surl with the token as Bearer, and surl's
# answer comes back.
# GET /gate/log answers one line per request since the last GET /gate/log: status and reason.
# GET /gate/last-proof answers the last proof taken, as the field holds it, for a test to replay.
# GET /gate/proof answers the last proof's header and payload claims, one per line.
# Usage: python3 dpop-gate.py <port> <surl port> <certificate> <key>
import base64
import hashlib
import json
import secrets
import ssl
import sys
import time
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

PORT, SURL_PORT, CERTIFICATE, KEY = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3], sys.argv[4]

# The P-256 curve (FIPS 186-4 D.1.2.3), for checking ES256 signatures.
P = 0xFFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF
N = 0xFFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551
A = P - 3
G = (0x6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296,
     0x4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5)

nonce = secrets.token_urlsafe(16)
seen_jtis = set()
log_lines = []
last_proof = ""
last_proof_text = ""


def add(first, second):
    if first is None:
        return second
    if second is None:
        return first
    (x1, y1), (x2, y2) = first, second
    if x1 == x2 and (y1 + y2) % P == 0:
        return None
    if first == second:
        slope = (3 * x1 * x1 + A) * pow(2 * y1, -1, P) % P
    else:
        slope = (y2 - y1) * pow(x2 - x1, -1, P) % P
    x3 = (slope * slope - x1 - x2) % P
    return x3, (slope * (x1 - x3) - y1) % P


def multiply(scalar, point):
    result = None
    while scalar:
        if scalar & 1:
            result = add(result, point)
        point = add(point, point)
        scalar >>= 1
    return result


def es256_signature_holds(signing_input, signature, public_point):
    if len(signature) != 64:
        return False
    r, s = int.from_bytes(signature[:32], "big"), int.from_bytes(signature[32:], "big")
    if not (0 < r < N and 0 < s < N):
        return False
    digest = int.from_bytes(hashlib.sha256(signing_input).digest(), "big")
    inverse = pow(s, -1, N)
    point = add(multiply(digest * inverse % N, G), multiply(r * inverse % N, public_point))
    return point is not None and point[0] % N == r


def unpadded(text):
    return base64.urlsafe_b64decode(text + "=" * (-len(text) % 4))


def b64url(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode()


def fault_in(proof, method, url, token):
    """What is wrong with the proof, or "" when it holds; "nonce" when only the nonce is."""
    global last_proof, last_proof_text
    last_proof_text = proof
    try:
        header_part, payload_part, signature_part = proof.split(".")
        header = json.loads(unpadded(header_part))
        payload = json.loads(unpadded(payload_part))
        jwk = header["jwk"]
        public_point = (int.from_bytes(unpadded(jwk["x"]), "big"), int.from_bytes(unpadded(jwk["y"]), "big"))
    except (ValueError, KeyError, TypeError):
        return "proof is not a JWT with a jwk"
    last_proof = "".join(f"{name}={header.get(name)}\n" for name in ("typ", "alg")) + \
        f"jwk={jwk.get('kty')} {jwk.get('crv')} private member: {'d' in jwk}\n" + \
        "".join(f"{name}={payload.get(name)}\n" for name in ("htm", "htu")) + \
        f"ath matches the token: {payload.get('ath') == b64url(hashlib.sha256(token.encode()).digest())}\n" + \
        f"nonce matches: {payload.get('nonce') == nonce}\n"
    if header.get("typ") != "dpop+jwt" or header.get("alg") != "ES256" or jwk.get("crv") != "P-256":
        return "not an ES256 dpop+jwt"
    if not es256_signature_holds(f"{header_part}.{payload_part}".encode(), unpadded(signature_part), public_point):
        return "signature does not hold"
    if payload.get("htm") != method or payload.get("htu") != url:
        return "htm or htu is not this request"
    if payload.get("ath") != b64url(hashlib.sha256(token.encode()).digest()):
        return "ath is not this token"
    if abs(time.time() - payload.get("iat", 0)) > 60:
        return "iat is not now"
    if payload.get("jti") in seen_jtis:
        return "jti was used before"
    seen_jtis.add(payload.get("jti"))
    if payload.get("nonce") != nonce:
        return "nonce"
    return ""


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def send(self, status, text, headers=()):
        body = text.encode()
        self.send_response(status)
        for name, value in headers:
            self.send_header(name, value)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def refuse(self, reason, error, extra=()):
        log_lines.append(f"401 {reason}\n")
        self.send(401, "", [("WWW-Authenticate", f'DPoP error="{error}", algs="ES256"'), *extra])

    def do_GET(self):
        global log_lines, nonce
        if self.path == "/gate/log":
            self.send(200, "".join(log_lines))
            log_lines = []
            return
        if self.path == "/gate/last-proof":
            self.send(200, last_proof_text)
            return
        if self.path == "/gate/proof":
            self.send(200, last_proof)
            return
        scheme, _, token = (self.headers.get("Authorization") or "").partition(" ")
        proofs = self.headers.get_all("DPoP") or []
        if scheme != "DPoP" or not token:
            return self.refuse(f"Authorization is {scheme or 'missing'}, not DPoP", "invalid_token")
        if len(proofs) != 1:
            return self.refuse("no DPoP proof", "invalid_dpop_proof")
        url = f"https://127.0.0.1:{PORT}{self.path.partition('?')[0]}"
        fault = fault_in(proofs[0], "GET", url, token)
        if fault == "nonce":
            nonce = secrets.token_urlsafe(16)
            return self.refuse("nonce missing or stale, new one sent", "use_dpop_nonce", [("DPoP-Nonce", nonce)])
        if fault:
            return self.refuse(fault, "invalid_dpop_proof")
        request = urllib.request.Request(f"https://127.0.0.1:{SURL_PORT}{self.path}",
                                         headers={"Authorization": f"Bearer {token}"})
        try:
            with urllib.request.urlopen(request, context=ssl.create_default_context(cafile=CERTIFICATE)) as answer:
                status, text = answer.status, answer.read().decode()
        except urllib.error.HTTPError as error:
            status, text = error.code, ""
        log_lines.append(f"{status} passed to surl\n")
        self.send(status, text)


server = ThreadingHTTPServer(("127.0.0.1", PORT), Handler)
context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
context.load_cert_chain(CERTIFICATE, KEY)
server.socket = context.wrap_socket(server.socket, server_side=True)
server.serve_forever()
