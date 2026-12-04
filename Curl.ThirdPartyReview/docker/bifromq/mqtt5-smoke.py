# MQTT 5 smoke with paho-mqtt 2.1.0: CONNECT v5 (user/pass), SUBSCRIBE QoS 1, PUBLISH QoS 1 with user properties,
# content type and message expiry, retained message, then a wrong-password CONNECT.  argv: host port user pass
import sys, time, paho.mqtt.client as mqtt
from paho.mqtt.properties import Properties
from paho.mqtt.packettypes import PacketTypes
host, port, user, pw = sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4]
got = []
def mk(cid, p):
    c = mqtt.Client(mqtt.CallbackAPIVersion.VERSION2, client_id=cid, protocol=mqtt.MQTTv5)
    c.username_pw_set(user, p); return c
c = mk("m4-smoke-sub", pw)
res = {}
c.on_connect = lambda cl, u, f, rc, props: res.update(rc=str(rc), props=props.json() if props else None)
c.on_message = lambda cl, u, m: got.append((m.topic, m.payload, m.retain, m.properties.json() if m.properties else None))
c.connect(host, port); c.loop_start(); time.sleep(1.5)
print("CONNACK:", res)
c.subscribe("smoke/#", qos=1); time.sleep(0.5)
pp = Properties(PacketTypes.PUBLISH); pp.UserProperty = [("k", "v")]; pp.ContentType = "text/plain"; pp.MessageExpiryInterval = 60
r = c.publish("smoke/a", b"hello mqtt5", qos=1, properties=pp); r.wait_for_publish(3); print("PUBACK rc:", r.rc)
c.publish("smoke/r", b"retained", qos=1, retain=True).wait_for_publish(3)
time.sleep(1); c.loop_stop(); c.disconnect()
for g in got: print("MSG:", g)
c2 = mk("m4-smoke-ret", pw); c2.on_message = lambda cl, u, m: print("RETAINED on new sub:", m.topic, m.payload, "retain flag", m.retain)
c2.connect(host, port); c2.loop_start(); time.sleep(1); c2.subscribe("smoke/r", qos=1); time.sleep(1.5); c2.loop_stop(); c2.disconnect()
c3 = mk("m4-smoke-bad", "WRONG"); res3 = {}
c3.on_connect = lambda cl, u, f, rc, props: res3.update(rc=str(rc), value=getattr(rc, "value", rc))
c3.connect(host, port); c3.loop_start(); time.sleep(1.5); c3.loop_stop()
print("bad password CONNACK:", res3)
