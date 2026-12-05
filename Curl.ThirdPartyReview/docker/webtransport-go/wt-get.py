"""aioquic WebTransport client for the webtransport-go interop server (TESTCASE=transfer).
Opens a session on /<endpoint> (offering WT-Available-Protocols), sends "GET <file>" on a bidi stream,
prints the negotiated protocol, the reply size and its SHA-256.
Usage: python wt-get.py HOST PORT ENDPOINT FILE [protocols...]   (run in curlreview/webtransport:1)"""
import asyncio, hashlib, ssl, sys
from aioquic.asyncio import connect, QuicConnectionProtocol
from aioquic.h3.connection import H3_ALPN, H3Connection
from aioquic.h3.events import HeadersReceived, WebTransportStreamDataReceived
from aioquic.quic.configuration import QuicConfiguration


class C(QuicConnectionProtocol):
    def __init__(self, *a, **kw):
        super().__init__(*a, **kw)
        self.h3 = H3Connection(self._quic, enable_webtransport=True)
        self.q = asyncio.Queue()

    def quic_event_received(self, e):
        for ev in self.h3.handle_event(e):
            self.q.put_nowait(ev)

    async def wait(self, pred):
        while True:
            ev = await asyncio.wait_for(self.q.get(), 10)
            if pred(ev):
                return ev


async def main(host, port, endpoint, filename, protos):
    cfg = QuicConfiguration(is_client=True, alpn_protocols=H3_ALPN, verify_mode=ssl.CERT_NONE,
                            max_datagram_frame_size=65536, server_name="localhost")
    async with connect(host, port, configuration=cfg, create_protocol=C) as c:
        sess = c._quic.get_next_available_stream_id()
        hdrs = [(b":method", b"CONNECT"), (b":protocol", b"webtransport"), (b":scheme", b"https"),
                (b":authority", f"{host}:{port}".encode()), (b":path", f"/{endpoint}".encode()),
                (b"origin", b"https://localhost")]
        if protos:
            hdrs.append((b"wt-available-protocols", ", ".join(f'"{p}"' for p in protos).encode()))
        c.h3.send_headers(sess, hdrs)
        c.transmit()
        h = dict((await c.wait(lambda e: isinstance(e, HeadersReceived) and e.stream_id == sess)).headers)
        print("CONNECT status:", h[b":status"].decode(), "wt-protocol:", h.get(b"wt-protocol", b"-").decode())
        bs = c.h3.create_webtransport_stream(sess)
        c._quic.send_stream_data(bs, f"GET {filename}".encode(), end_stream=True)
        c.transmit()
        data = b""
        while True:
            e = await c.wait(lambda e: isinstance(e, WebTransportStreamDataReceived) and e.stream_id == bs)
            data += e.data
            if e.stream_ended:
                break
        print(f"bidi GET {filename}: {len(data)} bytes sha256={hashlib.sha256(data).hexdigest()}")

asyncio.run(main(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4], sys.argv[5:]))
