# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Plays the team's side of a WireGuard tunnel, with Python's standard library alone: it answers
# a WireGuard handshake on a UDP port, opens the IPv4 packets that come through the tunnel, and
# hands each TCP connection in them, whatever its address and port, to a TCP port on 127.0.0.1.
# It is a test peer, not a WireGuard server: one peer, no cookies, no rekeying, no retransmission.
# Usage: python3 wg-peer.py <peer.conf> <UDP port> <TCP port>
import base64, hashlib, hmac, os, select, socket, struct, sys, time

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


def public_key(private):
    return x25519(private, (9).to_bytes(32, "little"))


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


def seal(key, counter, plaintext, aad=b""):
    nonce = struct.pack("<IQ", 0, counter)
    ciphertext = chacha20(key, 1, nonce, plaintext)
    return ciphertext + aead_tag(key, nonce, aad, ciphertext)


def open_sealed(key, counter, sealed, aad=b""):
    nonce = struct.pack("<IQ", 0, counter)
    ciphertext, tag = sealed[:-16], sealed[-16:]
    if not hmac.compare_digest(aead_tag(key, nonce, aad, ciphertext), tag):
        raise ValueError("authentication failed")
    return chacha20(key, 1, nonce, ciphertext)


# --- The WireGuard handshake (Noise_IKpsk2_25519_ChaChaPoly_BLAKE2s), responder's side ---------
def blake2s(*parts):
    return hashlib.blake2s(b"".join(parts)).digest()


def kdf(chaining_key, data, outputs):
    secret = hmac.new(chaining_key, data, hashlib.blake2s).digest()
    keys, previous = [], b""
    for index in range(1, outputs + 1):
        previous = hmac.new(secret, previous + bytes([index]), hashlib.blake2s).digest()
        keys.append(previous)
    return keys


def mac1(public, message):
    return hashlib.blake2s(message, key=blake2s(b"mac1----", public), digest_size=16).digest()


CONSTRUCTION = blake2s(b"Noise_IKpsk2_25519_ChaChaPoly_BLAKE2s")
IDENTIFIER = b"WireGuard v1 zx2c4 Jason@zx2c4.com"


def answer_initiation(message, own_private, own_public, allowed_public):
    """Check an initiation and return (response, receive key, send key, their index) or None."""
    if len(message) != 148 or mac1(own_public, message[:116]) != message[116:132]:
        return None
    their_index, their_ephemeral = struct.unpack("<I", message[4:8])[0], message[8:40]
    chaining = CONSTRUCTION
    hashed = blake2s(blake2s(chaining, IDENTIFIER), own_public)
    chaining = kdf(chaining, their_ephemeral, 1)[0]
    hashed = blake2s(hashed, their_ephemeral)
    chaining, key = kdf(chaining, x25519(own_private, their_ephemeral), 2)
    their_static = open_sealed(key, 0, message[40:88], hashed)
    hashed = blake2s(hashed, message[40:88])
    if their_static != allowed_public:
        return None
    chaining, key = kdf(chaining, x25519(own_private, their_static), 2)
    open_sealed(key, 0, message[88:116], hashed)                 # the timestamp, not checked
    hashed = blake2s(hashed, message[88:116])

    own_ephemeral_private = os.urandom(32)
    own_ephemeral = public_key(own_ephemeral_private)
    own_index = struct.unpack("<I", os.urandom(4))[0]
    chaining = kdf(chaining, own_ephemeral, 1)[0]
    hashed = blake2s(hashed, own_ephemeral)
    chaining = kdf(chaining, x25519(own_ephemeral_private, their_ephemeral), 1)[0]
    chaining = kdf(chaining, x25519(own_ephemeral_private, their_static), 1)[0]
    chaining, tau, key = kdf(chaining, b"\x00" * 32, 3)          # no preshared key
    hashed = blake2s(hashed, tau)
    empty = seal(key, 0, b"", hashed)
    response = struct.pack("<I2I", 2, own_index, their_index) + own_ephemeral + empty
    response += mac1(their_static, response) + b"\x00" * 16
    receive_key, send_key = kdf(chaining, b"", 2)
    return response, receive_key, send_key, their_index


# --- A small TCP: enough to carry one HTTP exchange per connection ----------------------------
def checksum(data):
    if len(data) % 2:
        data += b"\x00"
    total = sum(struct.unpack(f"!{len(data) // 2}H", data))
    while total >> 16:
        total = (total & 0xFFFF) + (total >> 16)
    return ~total & 0xFFFF


def ip_packet(source, destination, source_port, destination_port, seq, ack, flags, payload=b""):
    tcp = struct.pack("!HHIIBBHHH", source_port, destination_port, seq, ack, 5 << 4, flags, 65535, 0, 0) + payload
    pseudo = source + destination + struct.pack("!BBH", 0, 6, len(tcp))
    tcp = tcp[:16] + struct.pack("!H", checksum(pseudo + tcp)) + tcp[18:]
    header = struct.pack("!BBHHHBBH4s4s", 0x45, 0, 20 + len(tcp), 0, 0x4000, 64, 6, 0, source, destination)
    header = header[:10] + struct.pack("!H", checksum(header)) + header[12:]
    return header + tcp


FIN, SYN, RST, PSH, ACK = 0x01, 0x02, 0x04, 0x08, 0x10


def main():
    conf_path, udp_port, tcp_port = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    settings = dict(line.split("=", 1) for line in open(conf_path).read().splitlines() if "=" in line)
    settings = {name.strip(): value.strip() for name, value in settings.items()}
    own_private = base64.b64decode(settings["PrivateKey"])
    own_public = public_key(own_private)
    allowed_public = base64.b64decode(settings["PublicKey"])

    udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    udp.bind(("127.0.0.1", udp_port))
    print(f"WireGuard peer on UDP 127.0.0.1:{udp_port}, relaying TCP to 127.0.0.1:{tcp_port}", flush=True)

    session = None                     # [receive key, send key, their index, send counter, endpoint]
    connections = {}                   # (their address, their port, our address, our port) -> state

    def send_packet(packet):
        packet += b"\x00" * (-len(packet) % 16)
        counter = session[3]
        session[3] += 1
        header = struct.pack("<IIQ", 4, session[2], counter)
        udp.sendto(header + seal(session[1], counter, packet), session[4])

    def send_segment(key, flags, payload=b""):
        state = connections[key]
        send_packet(ip_packet(key[2], key[0], key[3], key[1], state["seq"], state["ack"], flags, payload))
        state["seq"] += len(payload) + (1 if flags & (SYN | FIN) else 0)

    while True:
        upstreams = {state["socket"]: key for key, state in connections.items() if state["socket"]}
        readable, _, _ = select.select([udp, *upstreams], [], [], 1.0)
        for ready in readable:
            if ready is not udp:
                key = upstreams[ready]
                data = ready.recv(1000)
                if data:
                    send_segment(key, PSH | ACK, data)
                else:
                    send_segment(key, FIN | ACK)
                    ready.close()
                    connections[key]["socket"] = None
                continue

            try:
                message, endpoint = udp.recvfrom(65535)
            except ConnectionResetError:
                continue            # Windows: a packet sent to a client that has since exited
            if message[:4] == b"\x01\x00\x00\x00":
                answer = answer_initiation(message, own_private, own_public, allowed_public)
                if answer:
                    response, receive_key, send_key, their_index = answer
                    session = [receive_key, send_key, their_index, 0, endpoint]
                    udp.sendto(response, endpoint)
                continue
            if message[:4] != b"\x04\x00\x00\x00" or not session:
                continue
            counter = struct.unpack("<Q", message[8:16])[0]
            try:
                packet = open_sealed(session[0], counter, message[16:])
            except ValueError:
                continue
            if len(packet) < 40 or packet[0] >> 4 != 4 or packet[9] != 6:
                continue                                        # a keepalive, or not IPv4 TCP
            header_length = (packet[0] & 0x0F) * 4
            total_length = struct.unpack("!H", packet[2:4])[0]
            tcp = packet[header_length:total_length]
            their_port, our_port, seq = struct.unpack("!HHI", tcp[:8])
            flags, payload = tcp[13], tcp[(tcp[12] >> 4) * 4:]
            key = (packet[12:16], their_port, packet[16:20], our_port)

            if flags & SYN:
                upstream = socket.create_connection(("127.0.0.1", tcp_port))
                connections[key] = {"socket": upstream, "seq": struct.unpack("<I", os.urandom(4))[0],
                                    "ack": seq + 1}
                send_segment(key, SYN | ACK)
                continue
            state = connections.get(key)
            if not state:
                continue
            if flags & RST:
                if state["socket"]:
                    state["socket"].close()
                del connections[key]
                continue
            if payload and seq == state["ack"]:
                state["ack"] += len(payload)
                if state["socket"]:
                    state["socket"].sendall(payload)
            if flags & FIN and seq + len(payload) == state["ack"]:
                state["ack"] += 1
                if state["socket"]:
                    state["socket"].shutdown(socket.SHUT_WR)
            if payload or flags & FIN:
                send_segment(key, ACK)


if __name__ == "__main__":
    main()
