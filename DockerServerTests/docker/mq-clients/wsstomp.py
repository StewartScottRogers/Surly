import sys, websocket
url = sys.argv[1]
ws = websocket.create_connection(url, subprotocols=["v12.stomp"], timeout=10)
print("subprotocol:", ws.subprotocol)
def send(f): ws.send(f + "\x00")
send("CONNECT\naccept-version:1.2\nhost:/\nlogin:guest\npasscode:guest\n\n")
print(repr(ws.recv()[:120]))
send("SUBSCRIBE\nid:0\ndestination:/queue/smoke\nack:auto\n\n")
send("SEND\ndestination:/queue/smoke\ncontent-type:text/plain\n\nhello web-stomp")
print(repr(ws.recv()[:300]))
ws.close()
ws = websocket.create_connection(url, subprotocols=["v12.stomp"], timeout=10)
send("CONNECT\naccept-version:1.2\nhost:/\nlogin:guest\npasscode:wrong\n\n")
print("badpw:", repr(ws.recv()[:120]))
