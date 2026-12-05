import time, stomp
H="smoke-s3-artemis"; got=[]
class L(stomp.ConnectionListener):
    def on_message(self, f): got.append(f.body)
    def on_error(self, f): print("ERROR frame:", f.headers, f.body)
c=stomp.Connection([(H,61613)]); c.set_listener("",L()); c.connect("artemis","artemis",wait=True)
print("CONNECTED, server:", c.transport.vhost if False else "ok")
c.subscribe("smoke.stomp", id=1, ack="auto", headers={"subscription-type":"ANYCAST"})
time.sleep(0.5)
c.send("smoke.stomp","hello-stomp", headers={"destination-type":"ANYCAST"}); time.sleep(1.5); c.disconnect()
print("STOMP received:", got)
