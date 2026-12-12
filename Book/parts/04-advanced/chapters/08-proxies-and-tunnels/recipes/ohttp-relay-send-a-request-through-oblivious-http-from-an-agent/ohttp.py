# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Plays the two Oblivious HTTP servers (RFC 9458) with Python's standard library alone.
#   relay:   takes each message/ohttp-req POSTed to /relay and passes its bytes on to the
#            gateway, carrying none of the client's headers.
#   gateway: serves its key configuration at /ohttp-keys (application/ohttp-keys), opens each
#            message/ohttp-req POSTed to /gateway, sends the request inside to the server its
#            authority names (--host maps a name to an address), and seals the answer.
# Each appends one line to ohttp.log saying what it saw: the relay who asked, the gateway what.
# One key configuration: DHKEM(X25519, HKDF-SHA256), HKDF-SHA256, ChaCha20-Poly1305 (RFC 9180).
# It is a test pair, not a service: one fixed key, no key rotation, no chunked messages.
# Usage: python3 ohttp.py relay <port> <gateway URL>
#        python3 ohttp.py gateway <port> [--host <name>=<address>:<port>]...
import hashlib, hmac, http.client, http.server, os, struct, sys, urllib.request
import socketserver

# ThreadingHTTPServer looks up this machine's full host name between binding and listening, which
# can take longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
http.server.ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind

# --- X25519 (RFC 7748) ------------------------------------------------------------------------
PRIME = 2**255 - 19


def x25519(scalar_bytes, u_bytes):
    scalar = bytearray(scalar_bytes)
    scalar[0] &= 248
    scalar[31] = (scalar[31] & 127) | 64
    k = int.from_bytes(scalar, "little")
    x1 = int.from_bytes(u_bytes, "little") & ((1 << 255) - 1)
    x2, z2, x3, z3, swap = 1, 0, x1, 1, 0
    for bit_index in reversed(range(255)):
        bit = (k >> bit_index) & 1
        if swap ^ bit:
            x2, x3, z2, z3 = x3, x2, z3, z2
        swap = bit
        a, b, c, d = x2 + z2, x2 - z2, x3 + z3, x3 - z3
        aa, bb = a * a % PRIME, b * b % PRIME
        e = aa - bb
        da, cb = d * a % PRIME, c * b % PRIME
        x3, z3 = (da + cb) ** 2 % PRIME, x1 * (da - cb) ** 2 % PRIME
        x2, z2 = aa * bb % PRIME, e * (aa + 121665 * e) % PRIME
    if swap:
        x2, z2 = x3, z3
    return (x2 * pow(z2, PRIME - 2, PRIME) % PRIME).to_bytes(32, "little")


# --- ChaCha20-Poly1305 (RFC 8439) -------------------------------------------------------------
def chacha20_block(key, counter, nonce):
    def rotate(v, n):
        return ((v << n) & 0xFFFFFFFF) | (v >> (32 - n))

    def quarter(s, a, b, c, d):
        s[a] = (s[a] + s[b]) & 0xFFFFFFFF; s[d] = rotate(s[d] ^ s[a], 16)
        s[c] = (s[c] + s[d]) & 0xFFFFFFFF; s[b] = rotate(s[b] ^ s[c], 12)
        s[a] = (s[a] + s[b]) & 0xFFFFFFFF; s[d] = rotate(s[d] ^ s[a], 8)
        s[c] = (s[c] + s[d]) & 0xFFFFFFFF; s[b] = rotate(s[b] ^ s[c], 7)

    start = [0x61707865, 0x3320646E, 0x79622D32, 0x6B206574, *struct.unpack("<8I", key),
             counter, *struct.unpack("<3I", nonce)]
    state = list(start)
    for _ in range(10):
        quarter(state, 0, 4, 8, 12); quarter(state, 1, 5, 9, 13)
        quarter(state, 2, 6, 10, 14); quarter(state, 3, 7, 11, 15)
        quarter(state, 0, 5, 10, 15); quarter(state, 1, 6, 11, 12)
        quarter(state, 2, 7, 8, 13); quarter(state, 3, 4, 9, 14)
    return struct.pack("<16I", *((x + y) & 0xFFFFFFFF for x, y in zip(state, start)))


def chacha20(key, counter, nonce, data):
    out = bytearray()
    for offset in range(0, len(data), 64):
        block = chacha20_block(key, counter + offset // 64, nonce)
        out += bytes(x ^ y for x, y in zip(data[offset:offset + 64], block))
    return bytes(out)


def poly1305(key, message):
    r = int.from_bytes(key[:16], "little") & 0x0FFFFFFC0FFFFFFC0FFFFFFC0FFFFFFF
    s = int.from_bytes(key[16:], "little")
    accumulator, p = 0, (1 << 130) - 5
    for offset in range(0, len(message), 16):
        chunk = message[offset:offset + 16] + b"\x01"
        accumulator = (accumulator + int.from_bytes(chunk, "little")) * r % p
    return ((accumulator + s) & ((1 << 128) - 1)).to_bytes(16, "little")


def aead_tag(key, nonce, aad, ciphertext):
    one_time_key = chacha20_block(key, 0, nonce)[:32]
    def pad(b): return b"\x00" * (-len(b) % 16)
    mac_data = aad + pad(aad) + ciphertext + pad(ciphertext) + struct.pack("<QQ", len(aad), len(ciphertext))
    return poly1305(one_time_key, mac_data)


def seal(key, nonce, plaintext, aad=b""):
    ciphertext = chacha20(key, 1, nonce, plaintext)
    return ciphertext + aead_tag(key, nonce, aad, ciphertext)


def open_sealed(key, nonce, sealed, aad=b""):
    ciphertext, tag = sealed[:-16], sealed[-16:]
    if not hmac.compare_digest(aead_tag(key, nonce, aad, ciphertext), tag):
        raise ValueError("authentication failed")
    return chacha20(key, 1, nonce, ciphertext)


# --- HPKE base mode, the receiver's side (RFC 9180) -------------------------------------------
KEM, KDF, AEAD = 0x0020, 0x0001, 0x0003          # DHKEM(X25519, HKDF-SHA256), HKDF-SHA256, ChaCha20Poly1305
KEY_ID = 1
PRIVATE_KEY = bytes.fromhex("3c168975674b2fa8e465970b79c8dcf09f1c741626480bd4c6162fc5b6a98e1a")
PUBLIC_KEY = x25519(PRIVATE_KEY, (9).to_bytes(32, "little"))


def extract(salt, ikm):
    return hmac.new(salt or b"\x00" * 32, ikm, hashlib.sha256).digest()


def expand(prk, info, length):
    out, block = b"", b""
    for index in range(1, -(-length // 32) + 1):
        block = hmac.new(prk, block + info + bytes([index]), hashlib.sha256).digest()
        out += block
    return out[:length]


def labeled_extract(suite, salt, label, ikm):
    return extract(salt, b"HPKE-v1" + suite + label + ikm)


def labeled_expand(suite, prk, label, info, length):
    return expand(prk, struct.pack("!H", length) + b"HPKE-v1" + suite + label + info, length)


def hpke_receiver(enc, info):
    """The key, base nonce and exporter secret for the sender whose encapsulated key is enc."""
    kem_suite = b"KEM" + struct.pack("!H", KEM)
    dh = x25519(PRIVATE_KEY, enc)
    eae_prk = labeled_extract(kem_suite, b"", b"eae_prk", dh)
    shared_secret = labeled_expand(kem_suite, eae_prk, b"shared_secret", enc + PUBLIC_KEY, 32)
    suite = b"HPKE" + struct.pack("!HHH", KEM, KDF, AEAD)
    context = b"\x00" + labeled_extract(suite, b"", b"psk_id_hash", b"") + labeled_extract(suite, b"", b"info_hash", info)
    secret = labeled_extract(suite, shared_secret, b"secret", b"")
    key = labeled_expand(suite, secret, b"key", context, 32)
    base_nonce = labeled_expand(suite, secret, b"base_nonce", context, 12)
    exporter = labeled_expand(suite, secret, b"exp", context, 32)
    return key, base_nonce, lambda exporter_context, length: labeled_expand(suite, exporter, b"sec", exporter_context, length)


# --- Oblivious HTTP (RFC 9458 sections 3 and 4) -----------------------------------------------
def key_configurations():
    """application/ohttp-keys: each configuration preceded by its two-byte length."""
    configuration = struct.pack("!BH", KEY_ID, KEM) + PUBLIC_KEY + struct.pack("!HHH", 4, KDF, AEAD)
    return struct.pack("!H", len(configuration)) + configuration


def open_request(message):
    """Gives (Binary HTTP request, function that seals a Binary HTTP response)."""
    header, enc, sealed = message[:7], message[7:39], message[39:]
    if len(message) < 39 + 16 or header != struct.pack("!BHHH", KEY_ID, KEM, KDF, AEAD):
        raise ValueError("not encapsulated to this gateway's key configuration")
    key, base_nonce, export = hpke_receiver(enc, b"message/bhttp request\x00" + header)
    request = open_sealed(key, base_nonce, sealed)

    def seal_response(response):
        secret = export(b"message/bhttp response", 32)
        response_nonce = os.urandom(32)
        prk = extract(enc + response_nonce, secret)
        return response_nonce + seal(expand(prk, b"key", 32), expand(prk, b"nonce", 12), response)

    return request, seal_response


# --- Binary HTTP, known-length messages (RFC 9292) --------------------------------------------
def read_integer(data, at):
    length = 1 << (data[at] >> 6)
    value = data[at] & 0x3F
    for byte in data[at + 1:at + length]:
        value = (value << 8) | byte
    return value, at + length


def read_bytes(data, at):
    length, at = read_integer(data, at)
    return data[at:at + length], at + length


def integer(value):
    for length, prefix in ((1, 0), (2, 0x4000), (4, 0x80000000), (8, 0xC000000000000000)):
        if value < 1 << (8 * length - 2):
            return (prefix | value).to_bytes(length, "big")


def length_prefixed(data):
    return integer(len(data)) + data


def decode_request(data):
    """Gives (method, scheme, authority, path, [(name, value)], content) of a known-length request."""
    framing, at = read_integer(data, 0)
    if framing != 0:
        raise ValueError("not a known-length Binary HTTP request")
    control = []
    for _ in range(4):
        field, at = read_bytes(data, at)
        control.append(field.decode("latin-1"))
    fields, at = read_bytes(data, at) if at < len(data) else (b"", at)
    headers, field_at = [], 0
    while field_at < len(fields):
        name, field_at = read_bytes(fields, field_at)
        value, field_at = read_bytes(fields, field_at)
        headers.append((name.decode("latin-1"), value.decode("latin-1")))
    content = read_bytes(data, at)[0] if at < len(data) else b""
    return (*control, headers, content)


def encode_response(status, headers, content):
    fields = b"".join(length_prefixed(name.lower().encode("latin-1")) + length_prefixed(value.encode("latin-1"))
                      for name, value in headers)
    return integer(1) + integer(status) + length_prefixed(fields) + length_prefixed(content) + integer(0)


# --- The two servers --------------------------------------------------------------------------
def log(line):
    with open("ohttp.log", "a") as file:
        file.write(line + "\n")


HOP_BY_HOP = {"connection", "keep-alive", "transfer-encoding", "content-length", "date", "server"}


class Relay(http.server.BaseHTTPRequestHandler):
    gateway = ""

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path != "/relay":
            return self.answer(404, "text/plain", b"no relay here\n")
        names = ", ".join(sorted(name.lower() for name in self.headers))
        log(f"relay: sealed bytes from {self.client_address[0]}; headers: {names}")
        forward = urllib.request.Request(self.gateway, data=body, method="POST",
                                         headers={"Content-Type": self.headers.get("Content-Type", "")})
        try:
            with urllib.request.urlopen(forward) as answer:
                self.answer(answer.status, answer.headers.get("Content-Type"), answer.read())
        except urllib.error.HTTPError as error:
            self.answer(error.code, error.headers.get("Content-Type"), error.read())

    def answer(self, status, content_type, body):
        self.send_response(status)
        self.send_header("Content-Type", content_type or "application/octet-stream")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *arguments):
        pass


class Gateway(Relay):
    hosts = {}

    def do_GET(self):
        if self.path != "/ohttp-keys":
            return self.answer(404, "text/plain", b"no such resource\n")
        self.answer(200, "application/ohttp-keys", key_configurations())

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path != "/gateway":
            return self.answer(404, "text/plain", b"no gateway here\n")
        if self.headers.get("Content-Type") != "message/ohttp-req":
            return self.answer(415, "text/plain", b"not message/ohttp-req\n")
        try:
            request, seal_response = open_request(body)
            method, scheme, authority, path, headers, content = decode_request(request)
        except ValueError:
            return self.answer(400, "text/plain", b"cannot open that request\n")
        names = ", ".join(sorted(name.lower() for name, _ in headers))
        log(f"gateway: {method} {scheme}://{authority}{path} from {self.client_address[0]}; headers: {names}")
        target = self.hosts.get(authority.split(":")[0], authority)
        host, _, port = target.partition(":")
        server = http.client.HTTPConnection(host, int(port or 80), timeout=30)
        outbound = {name: value for name, value in headers if name.lower() != "host"}
        server.request(method, path, body=content or None, headers={"Host": authority, **outbound})
        reply = server.getresponse()
        kept = [(name, value) for name, value in reply.getheaders() if name.lower() not in HOP_BY_HOP]
        self.answer(200, "message/ohttp-res", seal_response(encode_response(reply.status, kept, reply.read())))


def main():
    role, port = sys.argv[1], int(sys.argv[2])
    if role == "relay":
        Relay.gateway = sys.argv[3]
        handler = Relay
    else:
        arguments = sys.argv[3:]
        Gateway.hosts = dict(arguments[i + 1].split("=", 1) for i in range(0, len(arguments), 2))
        handler = Gateway
    server = http.server.ThreadingHTTPServer(("127.0.0.1", port), handler)
    print(f"Oblivious HTTP {role} on http://127.0.0.1:{port}/", flush=True)
    server.serve_forever()


if __name__ == "__main__":
    main()
