# Socket.IO v5 / Engine.IO v4 test server (python-socketio + aiohttp) for curl fitness reviews.
# Same behaviour as docker/socketio (Node): path /socket.io/, namespaces "/" and "/admin"
# (admin needs handshake auth {"token":"secret"}). Events: "echo" (emit "echo" back with the same args and
# return them as the ack), "ack" (ack {"ok":true,"got":[args]}), "broadcast" (emit to the whole namespace).
# On connect the server emits "welcome" {"id","nsp"}. GET /health -> ok.
# Ports: PORT (plain, default 5000) and TLS_PORT (default 5443, cert from /certs, made at build time).
import asyncio, os, ssl
import socketio
from importlib.metadata import version
from aiohttp import web

sio = socketio.AsyncServer(async_mode="aiohttp", cors_allowed_origins="*", max_http_buffer_size=10_000_000)
app = web.Application()
sio.attach(app)


async def health(_request):
    return web.Response(text="ok\n")

app.router.add_get("/health", health)


def wire(nsp):
    @sio.on("connect", namespace=nsp)
    async def connect(sid, environ, auth):
        if nsp == "/admin" and not (isinstance(auth, dict) and auth.get("token") == "secret"):
            raise socketio.exceptions.ConnectionRefusedError("unauthorized")
        print(f"connect {nsp} {sid}", flush=True)
        # Emit after the handler returns, so the CONNECT reply goes out before the first event.
        sio.start_background_task(sio.emit, "welcome", {"id": sid, "nsp": nsp}, to=sid, namespace=nsp)

    @sio.on("echo", namespace=nsp)
    async def echo(sid, *args):
        await sio.emit("echo", args if len(args) != 1 else args[0], to=sid, namespace=nsp)
        return args

    @sio.on("ack", namespace=nsp)
    async def ack(sid, *args):
        return {"ok": True, "got": list(args)}

    @sio.on("broadcast", namespace=nsp)
    async def broadcast(sid, *args):
        await sio.emit("broadcast", args if len(args) != 1 else args[0], namespace=nsp)

    @sio.on("disconnect", namespace=nsp)
    async def disconnect(sid, reason=None):
        print(f"disconnect {nsp} {sid} {reason}", flush=True)


wire("/")
wire("/admin")


async def main():
    runner = web.AppRunner(app)
    await runner.setup()
    await web.TCPSite(runner, "0.0.0.0", int(os.environ.get("PORT", "5000"))).start()
    ctx = ssl.create_default_context(ssl.Purpose.CLIENT_AUTH)
    ctx.load_cert_chain("/certs/server.crt", "/certs/server.key")
    await web.TCPSite(runner, "0.0.0.0", int(os.environ.get("TLS_PORT", "5443")), ssl_context=ctx).start()
    print(f"python-socketio {version('python-socketio')} listening", flush=True)
    await asyncio.Event().wait()

asyncio.run(main())
