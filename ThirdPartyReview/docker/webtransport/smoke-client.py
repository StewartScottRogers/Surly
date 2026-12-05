"""aioquic client: HTTP/3 GET + POST /echo, then a WebTransport session on /wt with bidi echo, uni echo, datagram echo.
Usage: python smoke-client.py HOST PORT"""
import asyncio, ssl, sys
from aioquic.asyncio import connect, QuicConnectionProtocol
from aioquic.h3.connection import H3_ALPN, H3Connection
from aioquic.h3.events import DataReceived, HeadersReceived, DatagramReceived, WebTransportStreamDataReceived
from aioquic.quic.configuration import QuicConfiguration

class C(QuicConnectionProtocol):
    def __init__(self, *a, **kw):
        super().__init__(*a, **kw); self.h3 = H3Connection(self._quic, enable_webtransport=True); self.q = asyncio.Queue()
    def quic_event_received(self, e):
        for ev in self.h3.handle_event(e): self.q.put_nowait(ev)
    async def wait(self, pred):
        while True:
            ev = await asyncio.wait_for(self.q.get(), 5)
            if pred(ev): return ev

async def main(host, port):
    cfg = QuicConfiguration(is_client=True, alpn_protocols=H3_ALPN, verify_mode=ssl.CERT_NONE, max_datagram_frame_size=65536, server_name="localhost")
    async with connect(host, port, configuration=cfg, create_protocol=C) as c:
        auth = f"{host}:{port}".encode()
        s = c._quic.get_next_available_stream_id()
        c.h3.send_headers(s, [(b":method", b"GET"), (b":scheme", b"https"), (b":authority", auth), (b":path", b"/hello")], end_stream=True); c.transmit()
        h = await c.wait(lambda e: isinstance(e, HeadersReceived) and e.stream_id == s)
        d = await c.wait(lambda e: isinstance(e, DataReceived) and e.stream_id == s)
        print("H3 GET:", dict(h.headers)[b":status"].decode(), d.data.decode().strip())
        s = c._quic.get_next_available_stream_id()
        c.h3.send_headers(s, [(b":method", b"POST"), (b":scheme", b"https"), (b":authority", auth), (b":path", b"/echo")])
        c.h3.send_data(s, b"posted-body", end_stream=True); c.transmit()
        d = await c.wait(lambda e: isinstance(e, DataReceived) and e.stream_id == s and e.data)
        print("H3 POST echo:", d.data.decode())
        sess = c._quic.get_next_available_stream_id()
        c.h3.send_headers(sess, [(b":method", b"CONNECT"), (b":protocol", b"webtransport"), (b":scheme", b"https"),
                                 (b":authority", auth), (b":path", b"/wt"), (b"origin", b"https://localhost")]); c.transmit()
        h = await c.wait(lambda e: isinstance(e, HeadersReceived) and e.stream_id == sess)
        print("WT CONNECT status:", dict(h.headers)[b":status"].decode())
        bs = c.h3.create_webtransport_stream(sess); c._quic.send_stream_data(bs, b"wt-bidi-hello", end_stream=True); c.transmit()
        e = await c.wait(lambda e: isinstance(e, WebTransportStreamDataReceived) and e.stream_id == bs and e.data)
        print("WT bidi echo:", e.data.decode())
        us = c.h3.create_webtransport_stream(sess, is_unidirectional=True); c._quic.send_stream_data(us, b"wt-uni-hello", end_stream=True); c.transmit()
        e = await c.wait(lambda e: isinstance(e, WebTransportStreamDataReceived) and e.stream_id != bs and e.data)
        print("WT uni echo:", e.data.decode())
        c.h3.send_datagram(sess, b"wt-dgram-hello"); c.transmit()
        e = await c.wait(lambda e: isinstance(e, DatagramReceived))
        print("WT datagram echo:", e.data.decode())
        s404 = c._quic.get_next_available_stream_id()
        c.h3.send_headers(s404, [(b":method", b"CONNECT"), (b":protocol", b"webtransport"), (b":scheme", b"https"), (b":authority", auth), (b":path", b"/nope")]); c.transmit()
        h = await c.wait(lambda e: isinstance(e, HeadersReceived) and e.stream_id == s404)
        print("WT CONNECT /nope status:", dict(h.headers)[b":status"].decode())

asyncio.run(main(sys.argv[1], int(sys.argv[2])))
