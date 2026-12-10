// Minimal Socket.IO v4 test server for curl fitness reviews.
// Path: /socket.io/  Namespaces: "/" and "/admin" (admin requires auth {token:"secret"}).
// Events: "echo" (server emits "echo" back with same args), "ack" (calls the ack callback with {ok:true, got:args}),
//         "broadcast" (emits "broadcast" to every client in the namespace).
// On connect the server emits "welcome" {id}.
const http = require("http");
const { Server } = require("socket.io");
const port = parseInt(process.env.PORT || "3000", 10);
const srv = http.createServer((req, res) => {
  if (req.url === "/health") { res.writeHead(200, {"content-type": "text/plain"}); res.end("ok\n"); return; }
  res.writeHead(404); res.end();
});
const io = new Server(srv, { cors: { origin: "*" }, maxHttpBufferSize: 1e7 });
function wire(nsp) {
  nsp.on("connection", (s) => {
    console.log(`connect ${nsp.name} ${s.id} transport=${s.conn.transport.name}`);
    s.emit("welcome", { id: s.id, nsp: nsp.name });
    s.on("echo", (...args) => { const cb = typeof args[args.length-1] === "function" ? args.pop() : null; s.emit("echo", ...args); if (cb) cb(...args); });
    s.on("ack", (...args) => { const cb = typeof args[args.length-1] === "function" ? args.pop() : null; if (cb) cb({ ok: true, got: args }); });
    s.on("broadcast", (...args) => { nsp.emit("broadcast", ...args.filter(a => typeof a !== "function")); });
    s.on("disconnect", (r) => console.log(`disconnect ${s.id} ${r}`));
  });
}
wire(io.of("/"));
const admin = io.of("/admin");
admin.use((s, next) => (s.handshake.auth && s.handshake.auth.token === "secret") ? next() : next(new Error("unauthorized")));
wire(admin);
srv.listen(port, () => console.log(`socket.io ${require("socket.io/package.json").version} listening on ${port}`));
