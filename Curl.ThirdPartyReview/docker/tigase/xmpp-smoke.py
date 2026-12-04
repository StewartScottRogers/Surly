# XMPP smoke with slixmpp 1.10.0: STARTTLS (self-signed accepted), SASL login, a message to itself, then report.
# argv: host port jid password [sasl-mech, default SCRAM-SHA-256]   (exit 0 = message echoed, 1 = failed)
# slixmpp 1.10 picks SCRAM-*-PLUS first but sends the "n,," header (no channel binding), which Tigase rightly refuses.
import sys, asyncio, ssl, slixmpp
host, port, jid, pw = sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4]
mech = sys.argv[5] if len(sys.argv) > 5 else "SCRAM-SHA-256"
class C(slixmpp.ClientXMPP):
    def __init__(s):
        super().__init__(jid, pw, sasl_mech=mech); s.ok = False
        s.ssl_context.check_hostname = False; s.ssl_context.verify_mode = ssl.CERT_NONE
        s.add_event_handler("session_start", s.start); s.add_event_handler("failed_auth", s.fail)
        s.add_event_handler("message", s.msg)
        s.add_event_handler("auth_success", lambda e: print("SASL success, mech:", s.plugin["feature_mechanisms"].mech.name if s.plugin["feature_mechanisms"].mech else "?"))
        s.add_event_handler("stream_negotiated", lambda e: print("bound jid:", s.boundjid))
    async def start(s, e):
        s.send_presence(); print("session started")
        s.send_message(mto=s.boundjid.bare, mbody="hello xmpp", mtype="chat")
    def msg(s, m):
        print("message from", m["from"], ":", m["body"]); s.ok = True; s.disconnect()
    def fail(s, e): print("auth failed"); s.disconnect()
c = C(); c.register_plugin("xep_0030"); c.register_plugin("xep_0199")
c.connect(host=host, port=port); asyncio.get_event_loop().run_until_complete(asyncio.wait_for(c.disconnected, 20))
sys.exit(0 if c.ok else 1)
