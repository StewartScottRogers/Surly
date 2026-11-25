"""Raw Kafka wire check: ApiVersions v0 then Metadata v1 (all topics). usage: kafka_meta.py host port"""
import socket, struct, sys

s = socket.create_connection((sys.argv[1], int(sys.argv[2])), timeout=10)


def req(key, ver, cid, body):
    cl = b"smoke"
    hdr = struct.pack(">hhih", key, ver, cid, len(cl)) + cl
    m = hdr + body
    s.sendall(struct.pack(">i", len(m)) + m)
    n = struct.unpack(">i", s.recv(4))[0]
    buf = b""
    while len(buf) < n:
        buf += s.recv(n - len(buf))
    return buf[4:]  # drop correlation id


r = req(18, 0, 1, b"")
err, cnt = struct.unpack(">hi", r[:6])
vers = {}
for i in range(cnt):
    k, lo, hi = struct.unpack(">hhh", r[6 + 6 * i:12 + 6 * i])
    vers[k] = (lo, hi)
print("ApiVersions err=%d Produce=%s Fetch=%s Metadata=%s ApiVersions=%s" % (err, vers.get(0), vers.get(1), vers.get(3), vers.get(18)))
r = req(3, 1, 2, struct.pack(">i", -1))
nb = struct.unpack(">i", r[:4])[0]; p = 4
for _ in range(nb):
    nid, hl = struct.unpack(">ih", r[p:p + 6]); p += 6
    host = r[p:p + hl].decode(); p += hl
    port = struct.unpack(">i", r[p:p + 4])[0]; p += 4
    rl = struct.unpack(">h", r[p:p + 2])[0]; p += 2 + max(rl, 0)
    print("Metadata v1 broker", nid, "%s:%d" % (host, port))
