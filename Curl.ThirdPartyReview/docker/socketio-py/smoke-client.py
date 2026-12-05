# python-socketio client smoke for curlreview/socketio-py:1 (or any server with the same events).
# usage: python smoke-client.py <base-url> [cafile]   e.g. http://sio:5000, or https://localhost:5443 /ca.crt
# (the built-in certificate names only localhost/127.0.0.1: run the TLS check with --network container:<server>)
import sys
import socketio

url = sys.argv[1]
verify = sys.argv[2] if len(sys.argv) > 2 else True
http_session = None
if url.startswith("https") and verify is not True:
    import requests
    http_session = requests.Session()
    http_session.verify = verify

sio = socketio.Client(http_session=http_session, ssl_verify=verify)
got = {}


@sio.on("echo")
def on_echo(data):
    got["echo"] = data


sio.connect(url, transports=["websocket"])
print("transport:", sio.transport())
print("ack reply:", sio.call("ack", ("ping", 42)))
print("echo ack:", sio.call("echo", {"hello": "world"}), "echo event:", got.get("echo"))
sio.disconnect()
bad = socketio.Client(http_session=http_session, ssl_verify=verify)
try:
    bad.connect(url, namespaces=["/admin"], auth={"token": "bad"}, transports=["websocket"], wait_timeout=3)
    print("admin bad token: UNEXPECTEDLY CONNECTED")
except socketio.exceptions.ConnectionError as e:
    print("admin bad token refused:", e)
admin = socketio.Client(http_session=http_session, ssl_verify=verify)
admin.connect(url, namespaces=["/admin"], auth={"token": "secret"}, transports=["websocket"])
print("admin ack:", admin.call("ack", "x", namespace="/admin"))
admin.disconnect()
