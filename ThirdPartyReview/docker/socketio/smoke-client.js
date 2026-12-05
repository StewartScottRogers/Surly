// Usage: node smoke-client.js http://host:3000   (needs socket.io-client@4.8.4)
const { io } = require("socket.io-client");
const url = process.argv[2];
const fail = (m) => { console.error("FAIL", m); process.exit(1); };
setTimeout(() => fail("timeout"), 10000);
const s = io(url, { transports: ["polling", "websocket"] });
s.on("connect_error", (e) => fail(e.message));
s.on("welcome", (w) => console.log("welcome", JSON.stringify(w)));
s.on("connect", () => {
  s.once("echo", (m) => {
    console.log("echo event:", JSON.stringify(m));
    s.emit("ack", "ping", 42, (resp) => {
      console.log("ack reply:", JSON.stringify(resp), "transport:", s.io.engine.transport.name);
      const a = io(url + "/admin", { auth: { token: "secret" } });
      a.on("connect", () => { console.log("admin namespace auth ok"); a.close(); s.close(); process.exit(0); });
      a.on("connect_error", (e) => fail("admin " + e.message));
    });
  });
  s.emit("echo", { hello: "world" });
});
