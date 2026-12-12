# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Plays the two Oblivious DoH servers (RFC 9230) with Python's standard library alone.
#   proxy:  takes each sealed query POSTed to /proxy?targethost=...&targetpath=... and passes
#           its bytes on to that target, carrying none of the client's headers.
#   target: serves its configs at /.well-known/odohconfigs, opens each sealed query POSTed to
#           /dns-query, asks the DNS server it was given over UDP, and seals the answer back.
# Each appends one line to odoh.log saying what it saw: the proxy who asked, the target what.
# One config: DHKEM(X25519, HKDF-SHA256), HKDF-SHA256, ChaCha20-Poly1305 (RFC 9180).
# It is a test pair, not a service: one fixed key, no key rotation.
# Usage: python3 odoh.py proxy <port> [--https <host:port> --cacert <file>]
#        python3 odoh.py target <port> <DNS server host:port> [--tls <cert> <key>]
import hashlib, hmac, http.client, http.server, os, socket, ssl, struct, sys, urllib.parse
import socketserver
# HTTPServer looks up this machine's full host name between binding and listening, which can take
# longer than a client waits (on macOS); nothing here uses that name, so bind as plain TCP.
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
PRIVATE_KEY = bytes.fromhex("5a8aa0d2476b28521588e0c704b14db82cdd4970d340d293a9576deaee9ec1c0")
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
    """The key, base nonce and exporter for the sender whose encapsulated key is enc."""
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


# --- Oblivious DoH (RFC 9230 sections 5 to 6) -------------------------------------------------
QUERY, RESPONSE = 0x01, 0x02


def vector(data):
    return struct.pack("!H", len(data)) + data


def read_vector(data, at):
    length = struct.unpack("!H", data[at:at + 2])[0]
    if at + 2 + length > len(data):
        raise ValueError("vector runs past the end")
    return data[at + 2:at + 2 + length], at + 2 + length


CONFIG_CONTENTS = struct.pack("!HHH", KEM, KDF, AEAD) + vector(PUBLIC_KEY)
KEY_ID = expand(extract(b"", CONFIG_CONTENTS), b"odoh key id", 32)


def configs():
    """ObliviousDoHConfigs: one version 0x0001 config, the list preceded by its length."""
    return vector(struct.pack("!H", 0x0001) + vector(CONFIG_CONTENTS))


def padded(dns_message):
    unpadded = 2 + len(dns_message) + 2
    return vector(dns_message) + vector(b"\x00" * (-unpadded % 128))


def open_query(message):
    """Gives (DNS query, function that seals a DNS answer)."""
    if not message or message[0] != QUERY:
        raise ValueError("not an Oblivious DoH query")
    key_id, at = read_vector(message, 1)
    encrypted, at = read_vector(message, at)
    if key_id != KEY_ID or at != len(message) or len(encrypted) < 32 + 16:
        raise ValueError("not sealed to this target's config")
    enc, sealed = encrypted[:32], encrypted[32:]
    key, base_nonce, export = hpke_receiver(enc, b"odoh query")
    query_plain = open_sealed(key, base_nonce, sealed, bytes([QUERY]) + vector(key_id))
    dns_query, _ = read_vector(query_plain, 0)

    def seal_answer(dns_answer):
        secret = export(b"odoh response", 32)
        response_nonce = os.urandom(32)
        prk = extract(query_plain + vector(response_nonce), secret)
        aad = bytes([RESPONSE]) + vector(response_nonce)
        sealed_answer = seal(expand(prk, b"odoh key", 32), expand(prk, b"odoh nonce", 12), padded(dns_answer), aad)
        return bytes([RESPONSE]) + vector(response_nonce) + vector(sealed_answer)

    return dns_query, seal_answer


def question_of(dns_query):
    """The type and name a DNS query asks about, for the log."""
    labels, at = [], 12
    while dns_query[at]:
        labels.append(dns_query[at + 1:at + 1 + dns_query[at]].decode("ascii"))
        at += 1 + dns_query[at]
    record_type = struct.unpack("!H", dns_query[at + 1:at + 3])[0]
    return {1: "A", 28: "AAAA"}.get(record_type, str(record_type)), ".".join(labels)


# --- The two servers --------------------------------------------------------------------------
MEDIA_TYPE = "application/oblivious-dns-message"


def log(line):
    with open("odoh.log", "a") as file:
        file.write(line + "\n")


class Proxy(http.server.BaseHTTPRequestHandler):
    https_targets, cacert = set(), None

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        path, _, query = self.path.partition("?")
        arguments = urllib.parse.parse_qs(query)
        if path != "/proxy" or "targethost" not in arguments or "targetpath" not in arguments:
            return self.answer(404, "text/plain", b"no proxy here\n")
        target_host, target_path = arguments["targethost"][0], arguments["targetpath"][0]
        log(f"proxy: sealed query from {self.client_address[0]} for {target_host}{target_path}")
        host, _, port = target_host.rpartition(":")
        if target_host in self.https_targets:
            context = ssl.create_default_context(cafile=self.cacert)
            target = http.client.HTTPSConnection(host, int(port), timeout=30, context=context)
        else:
            target = http.client.HTTPConnection(host, int(port), timeout=30)
        target.request("POST", target_path, body=body, headers={"Content-Type": MEDIA_TYPE, "Accept": MEDIA_TYPE})
        reply = target.getresponse()
        self.answer(reply.status, reply.getheader("Content-Type"), reply.read())

    def answer(self, status, content_type, body):
        self.send_response(status)
        self.send_header("Content-Type", content_type or "application/octet-stream")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *arguments):
        pass


class Target(Proxy):
    dns_server = ("127.0.0.1", 53)

    def do_GET(self):
        if self.path != "/.well-known/odohconfigs":
            return self.answer(404, "text/plain", b"no such resource\n")
        log(f"target: configs to {self.client_address[0]}")
        self.answer(200, "application/octet-stream", configs())

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path != "/dns-query":
            return self.answer(404, "text/plain", b"no target here\n")
        if self.headers.get("Content-Type") != MEDIA_TYPE:
            return self.answer(415, "text/plain", b"not " + MEDIA_TYPE.encode() + b"\n")
        try:
            dns_query, seal_answer = open_query(body)
        except ValueError:
            return self.answer(400, "text/plain", b"cannot open that query\n")
        log("target: query {} {}".format(*question_of(dns_query)))
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as resolver:
            resolver.settimeout(10)
            resolver.sendto(dns_query, self.dns_server)
            dns_answer = resolver.recv(65535)
        self.answer(200, MEDIA_TYPE, seal_answer(dns_answer))


class Server(http.server.ThreadingHTTPServer):
    def shutdown_request(self, request):
        """Ends TLS with close_notify before closing, so the client sees a clean end."""
        if isinstance(request, ssl.SSLSocket):
            try:
                request.settimeout(2)
                request = request.unwrap()
            except (OSError, ValueError):
                pass
        super().shutdown_request(request)


def main():
    role, port, arguments = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
    if role == "proxy":
        handler = Proxy
        if "--https" in arguments:
            Proxy.https_targets = {arguments[arguments.index("--https") + 1]}
            Proxy.cacert = arguments[arguments.index("--cacert") + 1]
    else:
        handler = Target
        host, _, dns_port = arguments[0].rpartition(":")
        Target.dns_server = (host, int(dns_port))
    server = Server(("127.0.0.1", port), handler)
    scheme = "http"
    if role == "target" and "--tls" in arguments:
        at = arguments.index("--tls")
        context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        context.load_cert_chain(arguments[at + 1], arguments[at + 2])
        server.socket = context.wrap_socket(server.socket, server_side=True)
        scheme = "https"
    print(f"Oblivious DoH {role} on {scheme}://127.0.0.1:{port}/", flush=True)
    server.serve_forever()


if __name__ == "__main__":
    main()
