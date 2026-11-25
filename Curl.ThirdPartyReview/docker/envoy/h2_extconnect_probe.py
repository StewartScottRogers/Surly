# Stdlib-only RFC 8441 probe: prints server SETTINGS, does an extended CONNECT websocket, echoes one frame.
import socket, struct, sys, os
host, port = sys.argv[1], int(sys.argv[2])
s = socket.create_connection((host, port), timeout=5)
def frame(t, f, sid, payload): return struct.pack(">I", len(payload))[1:] + bytes([t, f]) + struct.pack(">I", sid) + payload
def readframe():
    h = b""
    while len(h) < 9: h += s.recv(9 - len(h))
    ln = int.from_bytes(h[:3], "big"); t, f = h[3], h[4]; sid = int.from_bytes(h[5:9], "big") & 0x7fffffff
    p = b""
    while len(p) < ln: p += s.recv(ln - len(p))
    return t, f, sid, p
s.sendall(b"PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n" + frame(4, 0, 0, b""))
names = {1:"HEADER_TABLE_SIZE",2:"ENABLE_PUSH",3:"MAX_CONCURRENT_STREAMS",4:"INITIAL_WINDOW_SIZE",5:"MAX_FRAME_SIZE",6:"MAX_HEADER_LIST_SIZE",8:"ENABLE_CONNECT_PROTOCOL"}
t, f, sid, p = readframe()
assert t == 4, t
for i in range(0, len(p), 6):
    k, v = struct.unpack(">HI", p[i:i+6]); print("SETTINGS", names.get(k, k), "=", v)
s.sendall(frame(4, 1, 0, b""))
def lit(n, v): return b"\x00" + bytes([len(n)]) + n + bytes([len(v)]) + v
hdrs = lit(b":method", b"CONNECT") + lit(b":protocol", b"websocket") + lit(b":scheme", b"http") + lit(b":path", b"/") + lit(b":authority", b"smoke") + lit(b"sec-websocket-version", b"13") + lit(b"sec-websocket-key", b"dGhlIHNhbXBsZSBub25jZQ==")
s.sendall(frame(1, 4, 1, hdrs))
msg = b"hello-rfc8441"; mask = os.urandom(4)
sent = False; got = []
while True:
    t, f, sid, p = readframe()
    if t == 1 and sid == 1:
        print("RESPONSE HEADERS first byte", hex(p[0]), "(0x88 = :status 200)" if p[0] == 0x88 else "")
        if not sent:
            ws = bytes([0x81, 0x80 | len(msg)]) + mask + bytes(b ^ mask[i % 4] for i, b in enumerate(msg))
            s.sendall(frame(0, 0, 1, ws)); sent = True
    elif t == 0 and sid == 1:
        # one or more unmasked server ws frames
        i = 0
        while i < len(p):
            ln = p[i+1] & 0x7f; data = p[i+2:i+2+ln]; i += 2 + ln
            print("WS TEXT FRAME:", data.decode(errors="replace")); got.append(data)
        if msg in got: print("ECHO OK"); break
    elif t == 3 or t == 7:
        print("RST/GOAWAY", t, p.hex()); break
    elif t == 4 and not (f & 1):
        s.sendall(frame(4, 1, 0, b""))
