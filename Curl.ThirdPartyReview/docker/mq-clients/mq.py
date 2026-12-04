import sys, socket, time
mode, host, port, user, pw = sys.argv[1:6]; port = int(port)
if mode == "stomp":
    def frames(s, n=1, t=5):
        s.settimeout(t); buf=b""
        while buf.count(b"\x00") < n:
            d = s.recv(65536)
            if not d: break
            buf += d
        return buf.decode(errors="replace")
    s = socket.create_connection((host, port))
    s.sendall(f"CONNECT\naccept-version:1.0,1.1,1.2\nhost:/\nlogin:{user}\npasscode:{pw}\n\n\x00".encode())
    print("CONNECT ->", repr(frames(s)[:160]))
    s.sendall(b"SUBSCRIBE\nid:1\ndestination:/queue/smoke\nack:client-individual\n\n\x00")
    s.sendall(b"SEND\ndestination:/queue/smoke\nreceipt:r1\ncontent-type:text/plain\n\nhello stomp\x00")
    print("SEND/MSG ->", repr(frames(s, 2)[:400]))
    s.close()
    s = socket.create_connection((host, port))
    s.sendall(f"CONNECT\naccept-version:1.2\nhost:/\nlogin:{user}\npasscode:WRONG\n\n\x00".encode())
    print("bad pw ->", repr(frames(s)[:200]))
elif mode == "amqp091":
    import pika
    p = pika.ConnectionParameters(host, port, credentials=pika.PlainCredentials(user, pw))
    c = pika.BlockingConnection(p); ch = c.channel()
    print("server:", c._impl.server_properties.get("product"), c._impl.server_properties.get("version"))
    ch.queue_declare("smoke091", durable=True)
    ch.basic_publish("", "smoke091", b"hello 0-9-1")
    for i in range(20):
        m = ch.basic_get("smoke091", auto_ack=True)
        if m[0]: print("got:", m[2]); break
        time.sleep(0.2)
    c.close()
    try:
        pika.BlockingConnection(pika.ConnectionParameters(host, port, credentials=pika.PlainCredentials(user, "WRONG"), connection_attempts=1))
        print("bad pw: ACCEPTED?!")
    except Exception as e: print("bad pw ->", type(e).__name__, str(e)[:120])
elif mode == "amqp10":
    from proton.utils import BlockingConnection
    from proton import Message
    url = f"amqp://{user}:{pw}@{host}:{port}"
    addr = sys.argv[6] if len(sys.argv) > 6 else "smoke10"
    c = BlockingConnection(url, timeout=10, allowed_mechs="PLAIN")
    print("container:", c.conn.remote_container, "props:", c.conn.remote_properties)
    snd = c.create_sender(addr); snd.send(Message(body="hello amqp1.0")); 
    rcv = c.create_receiver(addr); m = rcv.receive(timeout=10); rcv.accept(); print("got:", m.body); c.close()
    try:
        BlockingConnection(f"amqp://{user}:WRONG@{host}:{port}", timeout=5, allowed_mechs="PLAIN"); print("bad pw: ACCEPTED?!")
    except Exception as e: print("bad pw ->", type(e).__name__, str(e)[:150])
