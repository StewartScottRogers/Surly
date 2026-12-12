# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# An HTTP/2 front for this recipe, in Python's standard library alone. It takes WebSockets by
# extended CONNECT (RFC 8441) and hands each one to a WebSocket server behind it with the
# HTTP/1.1 upgrade (RFC 6455), then relays the frames both ways unchanged.
#   It advertises SETTINGS_ENABLE_CONNECT_PROTOCOL unless given --no-connect-protocol.
#   A CONNECT with :protocol websocket opens GET <:path> on the server behind; its 101 is
#   answered :status 200, and any other status is passed on as it is.
#   Each extended CONNECT is logged as one line in ws-front.log.
# Usage: python3 ws-h2-front.py <port> <backend port> [--cert FILE --key FILE] [--no-connect-protocol]
import socket
import ssl
import struct
import sys
import threading

DATA, HEADERS, RST_STREAM, SETTINGS, PING, GOAWAY, WINDOW_UPDATE, CONTINUATION = 0, 1, 3, 4, 6, 7, 8, 9
END_STREAM, ACK, END_HEADERS, PADDED, PRIORITY = 0x1, 0x1, 0x4, 0x8, 0x20
ENABLE_CONNECT_PROTOCOL = 0x8
PREFACE = b"PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n"

# HPACK (RFC 7541): the static table of appendix A, and the Huffman code of appendix B as
# code lengths; the code is canonical, so the codes follow from the lengths.
STATIC = [(":authority", ""), (":method", "GET"), (":method", "POST"), (":path", "/"),
          (":path", "/index.html"), (":scheme", "http"), (":scheme", "https"), (":status", "200"),
          (":status", "204"), (":status", "206"), (":status", "304"), (":status", "400"),
          (":status", "404"), (":status", "500"), ("accept-charset", ""),
          ("accept-encoding", "gzip, deflate")] + [(name, "") for name in (
    "accept-language accept-ranges accept access-control-allow-origin age allow authorization "
    "cache-control content-disposition content-encoding content-language content-length "
    "content-location content-range content-type cookie date etag expect expires from host "
    "if-match if-modified-since if-none-match if-range if-unmodified-since last-modified link "
    "location max-forwards proxy-authenticate proxy-authorization range referer refresh "
    "retry-after server set-cookie strict-transport-security transfer-encoding user-agent vary "
    "via www-authenticate").split()]
LENGTHS = [
    13, 23, 28, 28, 28, 28, 28, 28, 28, 24, 30, 28, 28, 30, 28, 28,
    28, 28, 28, 28, 28, 28, 30, 28, 28, 28, 28, 28, 28, 28, 28, 28,
    6, 10, 10, 12, 13, 6, 8, 11, 10, 10, 8, 11, 8, 6, 6, 6,
    5, 5, 5, 6, 6, 6, 6, 6, 6, 6, 7, 8, 15, 6, 12, 10,
    13, 6, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
    7, 7, 7, 7, 7, 7, 7, 7, 8, 7, 8, 13, 19, 13, 14, 6,
    15, 5, 6, 5, 6, 5, 6, 6, 6, 5, 7, 7, 6, 6, 6, 5,
    6, 7, 6, 5, 5, 6, 7, 7, 7, 7, 7, 15, 11, 14, 13, 28,
    20, 22, 20, 20, 22, 22, 22, 23, 22, 23, 23, 23, 23, 23, 24, 23,
    24, 24, 22, 23, 24, 23, 23, 23, 23, 21, 22, 23, 22, 23, 23, 24,
    22, 21, 20, 22, 22, 23, 23, 21, 23, 22, 22, 24, 21, 22, 23, 23,
    21, 21, 22, 21, 23, 22, 23, 23, 20, 22, 22, 22, 23, 22, 22, 23,
    26, 26, 20, 19, 22, 23, 22, 25, 26, 26, 26, 27, 27, 26, 24, 25,
    19, 21, 26, 27, 27, 26, 27, 24, 21, 21, 26, 26, 28, 27, 27, 27,
    20, 24, 20, 21, 22, 21, 21, 23, 22, 22, 25, 25, 24, 24, 26, 23,
    26, 27, 26, 26, 27, 27, 27, 27, 27, 28, 27, 27, 27, 27, 27, 26,
    30]


def huffman_codes():
    codes, code, previous = {}, 0, 0
    for symbol in sorted(range(len(LENGTHS)), key=lambda s: (LENGTHS[s], s)):
        code <<= LENGTHS[symbol] - previous
        previous = LENGTHS[symbol]
        codes[(previous, code)] = symbol
        code += 1
    return codes


HUFFMAN = huffman_codes()


def huffman_decode(data):
    out, code, length = bytearray(), 0, 0
    for byte in data:
        for bit in range(7, -1, -1):
            code, length = (code << 1) | ((byte >> bit) & 1), length + 1
            symbol = HUFFMAN.get((length, code))
            if symbol is not None:
                out.append(symbol)
                code, length = 0, 0
    return out.decode("latin-1")      # what is left over is the padding, all ones


class Decoder:
    def __init__(self):
        self.dynamic = []

    @staticmethod
    def integer(block, at, prefix):
        value = block[at] & ((1 << prefix) - 1)
        at += 1
        if value < (1 << prefix) - 1:
            return value, at
        shift = 0
        while True:
            value += (block[at] & 0x7F) << shift
            shift += 7
            at += 1
            if not block[at - 1] & 0x80:
                return value, at

    def string(self, block, at):
        huffman = block[at] & 0x80
        length, at = self.integer(block, at, 7)
        raw = block[at:at + length]
        return (huffman_decode(raw) if huffman else raw.decode("latin-1")), at + length

    def entry(self, index):
        return STATIC[index - 1] if index <= len(STATIC) else self.dynamic[index - len(STATIC) - 1]

    def decode(self, block):
        fields, at = [], 0
        while at < len(block):
            first = block[at]
            if first & 0x80:                                  # indexed field
                index, at = self.integer(block, at, 7)
                fields.append(self.entry(index))
                continue
            if first & 0xE0 == 0x20:                          # dynamic table size update
                size, at = self.integer(block, at, 5)
                if size == 0:
                    self.dynamic = []
                continue
            prefix = 6 if first & 0x40 else 4                 # with indexing, or without / never
            index, at = self.integer(block, at, prefix)
            if index:
                name = self.entry(index)[0]
            else:
                name, at = self.string(block, at)
            value, at = self.string(block, at)
            fields.append((name, value))
            if prefix == 6:
                self.dynamic.insert(0, (name, value))
        return fields


def status_block(status):
    """A HEADERS block holding :status alone: indexed when the static table has it."""
    indexed = {"200": 0x88, "204": 0x89, "206": 0x8A, "304": 0x8B, "400": 0x8C, "404": 0x8D, "500": 0x8E}
    if status in indexed:
        return bytes([indexed[status]])
    return bytes([0x08, len(status)]) + status.encode()   # literal without indexing, name :status


class Connection:
    def __init__(self, client, backend_port, connect_protocol):
        self.client = client
        self.backend_port = backend_port
        self.connect_protocol = connect_protocol
        self.lock = threading.Lock()
        self.decoder = Decoder()
        self.streams = {}                                     # stream id -> socket to the backend

    def send(self, kind, flags, stream, payload=b""):
        with self.lock:
            self.client.sendall(struct.pack("!I", len(payload))[1:] + bytes([kind, flags]) +
                                struct.pack("!I", stream) + payload)

    def read_exactly(self, count):
        data = b""
        while len(data) < count:
            chunk = self.client.recv(count - len(data))
            if not chunk:
                raise EOFError
            data += chunk
        return data

    def read_frame(self):
        head = self.read_exactly(9)
        length = int.from_bytes(head[:3], "big")
        stream = struct.unpack("!I", head[5:9])[0] & 0x7FFFFFFF
        return head[3], head[4], stream, self.read_exactly(length) if length else b""

    def run(self):
        if self.read_exactly(len(PREFACE)) != PREFACE:
            return
        settings = struct.pack("!HI", ENABLE_CONNECT_PROTOCOL, 1) if self.connect_protocol else b""
        self.send(SETTINGS, 0, 0, settings)
        while True:
            kind, flags, stream, payload = self.read_frame()
            if kind == SETTINGS and not flags & ACK:
                self.send(SETTINGS, ACK, 0)
            elif kind == PING and not flags & ACK:
                self.send(PING, ACK, 0, payload)
            elif kind == HEADERS:
                block = payload
                if flags & PADDED:
                    block = block[1:len(block) - block[0]]
                if flags & PRIORITY:
                    block = block[5:]
                while not flags & END_HEADERS:
                    kind, flags, _, more = self.read_frame()
                    block += more
                self.open(stream, dict(self.decoder.decode(block)))
            elif kind == DATA:
                if flags & PADDED:
                    payload = payload[1:len(payload) - payload[0]]
                if payload:
                    self.send(WINDOW_UPDATE, 0, 0, struct.pack("!I", len(payload)))
                    self.send(WINDOW_UPDATE, 0, stream, struct.pack("!I", len(payload)))
                backend = self.streams.get(stream)
                if backend:
                    backend.sendall(payload)
                    if flags & END_STREAM:
                        backend.shutdown(socket.SHUT_WR)
            elif kind in (RST_STREAM, GOAWAY):
                for backend in self.streams.values():
                    backend.close()
                if kind == GOAWAY:
                    return

    def open(self, stream, fields):
        with open("ws-front.log", "a") as log:
            log.write(" ".join(f"{name}={fields[name]}" for name in
                               (":method", ":protocol", ":scheme", ":path", "sec-websocket-version")
                               if name in fields) + "\n")
        if fields.get(":method") != "CONNECT" or fields.get(":protocol") != "websocket":
            self.send(HEADERS, END_HEADERS | END_STREAM, stream, status_block("400"))
            return
        backend = socket.create_connection(("127.0.0.1", self.backend_port))
        backend.sendall((f"GET {fields.get(':path', '/')} HTTP/1.1\r\nHost: 127.0.0.1:{self.backend_port}\r\n"
                         "Upgrade: websocket\r\nConnection: Upgrade\r\n"
                         "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\nSec-WebSocket-Version: 13\r\n\r\n").encode())
        answer = b""
        while b"\r\n\r\n" not in answer:
            chunk = backend.recv(65536)
            if not chunk:
                break
            answer += chunk
        head, _, rest = answer.partition(b"\r\n\r\n")
        status = head.split(b" ")[1].decode() if head.startswith(b"HTTP/1.1 ") else "502"
        if status != "101":
            backend.close()
            self.send(HEADERS, END_HEADERS | END_STREAM, stream, status_block(status))
            return
        self.send(HEADERS, END_HEADERS, stream, status_block("200"))
        self.streams[stream] = backend
        threading.Thread(target=self.relay, args=(stream, backend, rest), daemon=True).start()

    def relay(self, stream, backend, first):
        """Everything the backend sends after its 101 goes to the client as DATA on the stream."""
        try:
            data = first
            while True:
                if data:
                    self.send(DATA, 0, stream, data)
                data = backend.recv(16384)
                if not data:
                    break
            self.send(DATA, END_STREAM, stream)
        except OSError:
            pass


def serve(client, backend_port, connect_protocol):
    try:
        Connection(client, backend_port, connect_protocol).run()
    except (EOFError, OSError, ssl.SSLError):
        pass
    finally:
        client.close()


def main():
    port, backend_port = int(sys.argv[1]), int(sys.argv[2])
    options = sys.argv[3:]
    connect_protocol = "--no-connect-protocol" not in options
    context = None
    if "--cert" in options:
        context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        context.load_cert_chain(options[options.index("--cert") + 1], options[options.index("--key") + 1])
        context.set_alpn_protocols(["h2"])
    listener = socket.create_server(("127.0.0.1", port))
    print(f"HTTP/2 WebSocket front on 127.0.0.1:{port}", flush=True)
    while True:
        client, _ = listener.accept()
        if context:
            try:
                client = context.wrap_socket(client, server_side=True)
            except (OSError, ssl.SSLError):
                client.close()
                continue
        threading.Thread(target=serve, args=(client, backend_port, connect_protocol), daemon=True).start()


main()
