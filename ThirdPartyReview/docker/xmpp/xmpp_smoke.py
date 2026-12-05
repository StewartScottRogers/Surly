"""Minimal XMPP c2s smoke: STARTTLS, list SASL mechanisms, SCRAM login, bind, ping.
usage: python -I xmpp_smoke.py host port domain user password [mech]
"""
import base64, hashlib, hmac, os, re, socket, ssl, sys

host, port, domain, user, pw = sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4], sys.argv[5]
want = sys.argv[6] if len(sys.argv) > 6 else "SCRAM-SHA-256"


def rd(s, until):
    buf = b""
    while not re.search(until, buf):
        d = s.recv(65536)
        if not d:
            raise SystemExit("EOF; got: " + buf.decode(errors="replace"))
        buf += d
    return buf.decode()


def opn(s):
    s.sendall(("<?xml version='1.0'?><stream:stream to='%s' xmlns='jabber:client' "
               "xmlns:stream='http://etherx.jabber.org/streams' version='1.0'>" % domain).encode())
    return rd(s, rb"</stream:features>")


s = socket.create_connection((host, port), timeout=10)
f = opn(s)
print("pre-TLS features:", "starttls" in f)
s.sendall(b"<starttls xmlns='urn:ietf:params:xml:ns:xmpp-tls'/>")
print(rd(s, rb"<proceed[^>]*/>|<failure"))
ctx = ssl.create_default_context(); ctx.check_hostname = False; ctx.verify_mode = ssl.CERT_NONE
s = ctx.wrap_socket(s, server_hostname=domain)
print("TLS:", s.version(), s.cipher()[0])
f = opn(s)
mechs = re.findall(r"<mechanism>([^<]+)</mechanism>", f)
print("SASL mechanisms:", mechs)
if want not in mechs:
    raise SystemExit("mechanism %s not offered" % want)
hname = {"SCRAM-SHA-1": "sha1", "SCRAM-SHA-256": "sha256", "SCRAM-SHA-512": "sha512"}[want]
H = lambda b: hashlib.new(hname, b).digest()
HM = lambda k, m: hmac.new(k, m, hname).digest()
cnonce = base64.b64encode(os.urandom(18)).decode()
bare = "n=%s,r=%s" % (user, cnonce)
s.sendall(("<auth xmlns='urn:ietf:params:xml:ns:xmpp-sasl' mechanism='%s'>%s</auth>"
           % (want, base64.b64encode(("n,," + bare).encode()).decode())).encode())
ch = rd(s, rb"</challenge>|</failure>|<failure[^>]*/>")
sf = base64.b64decode(re.search(r"<challenge[^>]*>([^<]*)</challenge>", ch).group(1)).decode()
a = dict(x.split("=", 1) for x in sf.split(","))
salted = hashlib.pbkdf2_hmac(hname, pw.encode(), base64.b64decode(a["s"]), int(a["i"]))
ck = HM(salted, b"Client Key")
final_wo = "c=biws,r=" + a["r"]
am = ",".join([bare, sf, final_wo]).encode()
proof = bytes(x ^ y for x, y in zip(ck, HM(H(ck), am)))
s.sendall(("<response xmlns='urn:ietf:params:xml:ns:xmpp-sasl'>%s</response>" % base64.b64encode(
    (final_wo + ",p=" + base64.b64encode(proof).decode()).encode()).decode()).encode())
r = rd(s, rb"</success>|<success[^>]*/>|</failure>")
print("auth:", "success" if "<success" in r else r)
opn(s)
s.sendall(b"<iq type='set' id='b1'><bind xmlns='urn:ietf:params:xml:ns:xmpp-bind'><resource>smoke</resource></bind></iq>")
print("bind:", re.search(r"<jid>([^<]+)</jid>", rd(s, rb"</iq>")).group(1))
s.sendall(("<iq type='get' id='p1' to='%s'><ping xmlns='urn:xmpp:ping'/></iq>" % domain).encode())
print("ping:", rd(s, rb"id=.p1.[^>]*(/>|>.*?</iq>)").strip()[:200])
s.sendall(b"</stream:stream>")
