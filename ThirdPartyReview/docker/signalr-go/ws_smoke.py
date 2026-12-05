import asyncio, json, sys, urllib.request, msgpack, websockets
BASE = sys.argv[1]  # http://host:port/chat
RS = b"\x1e"
def varint(n):
    out = bytearray()
    while True:
        b = n & 0x7f; n >>= 7
        out.append(b | (0x80 if n else 0))
        if not n: return bytes(out)
def frames(buf):
    msgs = []
    while buf:
        n = 0; shift = 0; i = 0
        while True:
            b = buf[i]; n |= (b & 0x7f) << shift; i += 1; shift += 7
            if not b & 0x80: break
        msgs.append(msgpack.unpackb(buf[i:i+n], raw=False)); buf = buf[i+n:]
    return msgs
async def run(proto):
    neg = json.load(urllib.request.urlopen(urllib.request.Request(BASE + "/negotiate?negotiateVersion=1", method="POST")))
    url = BASE.replace("http", "ws", 1) + "?id=" + neg["connectionToken"]
    async with websockets.connect(url) as ws:
        await ws.send(json.dumps({"protocol": proto, "version": 1}) + "\x1e")
        hs = await ws.recv(); print(proto, "handshake:", hs if isinstance(hs, str) else hs)
        if proto == "json":
            await ws.send('{"type":1,"invocationId":"1","target":"upper","arguments":["abc"]}\x1e')
            while True:
                m = await ws.recv()
                for part in m.split("\x1e"):
                    if part and '"type":3' in part: print("json result:", part); return
        else:
            inv = msgpack.packb([1, {}, "1", "add", [40, 2], []])
            st = msgpack.packb([4, {}, "2", "count", [3], []])
            await ws.send(varint(len(inv)) + inv + varint(len(st)) + st)
            done = 0
            while done < 2:
                m = await ws.recv()
                assert isinstance(m, bytes), m
                for f in frames(m):
                    print("msgpack:", f)
                    if f[0] == 3: done += 1
asyncio.run(run("json")); asyncio.run(run("messagepack"))
