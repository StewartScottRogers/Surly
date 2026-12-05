# Kafka smoke against the Event Hubs emulator with confluent-kafka 2.12.0 (librdkafka): SASL PLAIN over plaintext,
# user "$ConnectionString", password = connection string. Produce 3 records to eh1, consume them, then a wrong key.
# argv: bootstrap  [connection-string]
import sys, time, uuid
from confluent_kafka import Producer, Consumer, KafkaException
bs = sys.argv[1]
cs = sys.argv[2] if len(sys.argv) > 2 else "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;"
def conf(pw): return {"bootstrap.servers": bs, "security.protocol": "SASL_PLAINTEXT", "sasl.mechanism": "PLAIN",
                      "sasl.username": "$ConnectionString", "sasl.password": pw}
p = Producer(conf(cs)); tag = uuid.uuid4().hex[:8]; dr = []
for i in range(3): p.produce("eh1", key=f"k{i}", value=f"hello kafka {tag} {i}", headers=[("h", b"v")], on_delivery=lambda e, m: dr.append((e, m.partition() if m else None)))
p.flush(15); print("delivery reports:", [(str(e) if e else "ok", part) for e, part in dr])
md = p.list_topics(timeout=10); print("brokers:", {b.id: f"{b.host}:{b.port}" for b in md.brokers.values()}, "topics:", list(md.topics))
c = Consumer({**conf(cs), "group.id": "cg1", "auto.offset.reset": "earliest", "enable.auto.commit": False})
c.subscribe(["eh1"]); got = []; t0 = time.time()
while time.time() - t0 < 30 and len([g for g in got if tag in g]) < 3:
    m = c.poll(1)
    if m is not None and not m.error(): got.append(m.value().decode()); print("consumed:", m.partition(), m.key(), m.value(), m.headers())
    elif m is not None: print("consumer error:", m.error())
c.close()
bad = cs.replace("SAS_KEY_VALUE", "WRONG_KEY") if "SAS_KEY_VALUE" in cs else cs + "x"
pb = Producer({**conf(bad), "message.timeout.ms": 8000}); errs = []
pb.produce("eh1", value=b"should fail", on_delivery=lambda e, m: errs.append(str(e)))
pb.flush(12); print("wrong key:", errs or "DELIVERED (no auth check)")
