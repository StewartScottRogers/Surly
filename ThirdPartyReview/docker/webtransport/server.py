"""HTTP/3 + WebTransport echo server (aioquic) for curl fitness reviews.

UDP 4433. Certificate: /certs/cert.pem + /certs/key.pem if mounted, else a fresh self-signed
ECDSA P-256 cert (10-day validity, SAN localhost/127.0.0.1/wt.test.local) is generated at start;
its SHA-256 fingerprint is printed and written to /tmp/cert.pem for `docker cp`.

HTTP/3:      GET any path -> 200 text "hello from h3 <path>"; POST /echo -> echoes body.
WebTransport: extended CONNECT :protocol=webtransport on /wt (or /echo):
              bidi streams echoed back on the same stream, uni streams echoed on a new server uni stream,
              datagrams echoed. Any other path -> 404.
"""
import asyncio, datetime, hashlib, os, sys
from aioquic.asyncio import QuicConnectionProtocol, serve
from aioquic.h3.connection import H3_ALPN, H3Connection
from aioquic.h3.events import (DatagramReceived, DataReceived, HeadersReceived, WebTransportStreamDataReceived)
from aioquic.quic.configuration import QuicConfiguration
from aioquic.quic.events import ProtocolNegotiated, StreamReset, QuicEvent

WT_PATHS = {b"/wt", b"/echo"}

def ensure_cert():
    if os.path.exists("/certs/cert.pem"):
        return "/certs/cert.pem", "/certs/key.pem"
    from cryptography import x509
    from cryptography.x509.oid import NameOID
    from cryptography.hazmat.primitives import hashes, serialization
    from cryptography.hazmat.primitives.asymmetric import ec
    import ipaddress
    key = ec.generate_private_key(ec.SECP256R1())
    name = x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, "localhost")])
    now = datetime.datetime.now(datetime.timezone.utc)
    cert = (x509.CertificateBuilder().subject_name(name).issuer_name(name).public_key(key.public_key())
            .serial_number(x509.random_serial_number()).not_valid_before(now - datetime.timedelta(minutes=5))
            .not_valid_after(now + datetime.timedelta(days=10))
            .add_extension(x509.SubjectAlternativeName([x509.DNSName("localhost"), x509.DNSName("wt.test.local"),
                           x509.IPAddress(ipaddress.ip_address("127.0.0.1"))]), critical=False)
            .sign(key, hashes.SHA256()))
    open("/tmp/cert.pem", "wb").write(cert.public_bytes(serialization.Encoding.PEM))
    open("/tmp/key.pem", "wb").write(key.private_bytes(serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8,
                                                       serialization.NoEncryption()))
    fp = hashlib.sha256(cert.public_bytes(serialization.Encoding.DER)).hexdigest()
    print(f"generated self-signed cert sha256={fp}", flush=True)
    return "/tmp/cert.pem", "/tmp/key.pem"

class H3Server(QuicConnectionProtocol):
    def __init__(self, *a, **kw):
        super().__init__(*a, **kw)
        self._h3 = None
        self._sessions = set()   # session ids (CONNECT stream ids)
        self._bodies = {}

    def quic_event_received(self, event: QuicEvent):
        if isinstance(event, ProtocolNegotiated) and event.alpn_protocol in H3_ALPN:
            self._h3 = H3Connection(self._quic, enable_webtransport=True)
        if self._h3 is None:
            return
        for ev in self._h3.handle_event(event):
            self.h3_event(ev)

    def send_headers(self, sid, status, extra=(), end=False):
        self._h3.send_headers(sid, [(b":status", status), (b"server", b"curlreview-aioquic")] + list(extra), end_stream=end)

    def h3_event(self, ev):
        if isinstance(ev, HeadersReceived):
            h = dict(ev.headers)
            method, path, proto = h.get(b":method"), h.get(b":path", b"/"), h.get(b":protocol")
            print(f"request {method} {path} protocol={proto}", flush=True)
            if method == b"CONNECT" and proto == b"webtransport":
                if path.split(b"?")[0] in WT_PATHS:
                    self._sessions.add(ev.stream_id)
                    self.send_headers(ev.stream_id, b"200", [(b"sec-webtransport-http3-draft", b"draft02")])
                else:
                    self.send_headers(ev.stream_id, b"404", end=True)
            elif method == b"POST" and path == b"/echo":
                self._bodies[ev.stream_id] = b""
                if ev.stream_ended:
                    self.finish_echo(ev.stream_id)
            else:
                body = b"hello from h3 " + path + b"\n"
                self.send_headers(ev.stream_id, b"200", [(b"content-type", b"text/plain"), (b"content-length", str(len(body)).encode())])
                self._h3.send_data(ev.stream_id, body, end_stream=True)
            self.transmit()
        elif isinstance(ev, DataReceived) and ev.stream_id in self._bodies:
            self._bodies[ev.stream_id] += ev.data
            if ev.stream_ended:
                self.finish_echo(ev.stream_id)
        elif isinstance(ev, DatagramReceived) and ev.stream_id in self._sessions:
            self._h3.send_datagram(ev.stream_id, ev.data)
            self.transmit()
        elif isinstance(ev, WebTransportStreamDataReceived) and ev.session_id in self._sessions:
            if ev.stream_id % 4 == 0 or ev.stream_id % 4 == 1:  # bidirectional
                if ev.data or ev.stream_ended:
                    self._quic.send_stream_data(ev.stream_id, ev.data, end_stream=ev.stream_ended)
            else:  # client uni stream: answer on a new server uni stream
                buf = self._bodies.setdefault(("uni", ev.stream_id), b"") + ev.data
                self._bodies[("uni", ev.stream_id)] = buf
                if ev.stream_ended:
                    out = self._h3.create_webtransport_stream(ev.session_id, is_unidirectional=True)
                    self._quic.send_stream_data(out, buf, end_stream=True)
            self.transmit()

    def finish_echo(self, sid):
        body = self._bodies.pop(sid)
        self.send_headers(sid, b"200", [(b"content-type", b"application/octet-stream"), (b"content-length", str(len(body)).encode())])
        self._h3.send_data(sid, body, end_stream=True)
        self.transmit()

async def main():
    port = int(os.environ.get("PORT", "4433"))
    cert, key = ensure_cert()
    cfg = QuicConfiguration(alpn_protocols=H3_ALPN, is_client=False, max_datagram_frame_size=65536)
    cfg.load_cert_chain(cert, key)
    await serve("0.0.0.0", port, configuration=cfg, create_protocol=H3Server)
    print(f"HTTP/3 + WebTransport listening on udp/{port}", flush=True)
    await asyncio.Future()

if __name__ == "__main__":
    asyncio.run(main())
