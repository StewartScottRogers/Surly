// Minimal MCP Streamable HTTP client (no SDK) used to prove the conformance harness works in client mode.
// The harness runs: node smoke-client.mjs <serverUrl>, with MCP_CONFORMANCE_SCENARIO set.
const url = process.argv[2];
const scenario = process.env.MCP_CONFORMANCE_SCENARIO || "";
let session = null;
let nextId = 1;

async function rpc(method, params, notify = false) {
  const body = { jsonrpc: "2.0", method, ...(params ? { params } : {}), ...(notify ? {} : { id: nextId++ }) };
  const headers = { "Content-Type": "application/json", Accept: "application/json, text/event-stream" };
  if (session) headers["mcp-session-id"] = session;
  if (method !== "initialize") headers["mcp-protocol-version"] = "2025-06-18";
  const res = await fetch(url, { method: "POST", headers, body: JSON.stringify(body) });
  session = res.headers.get("mcp-session-id") || session;
  if (notify) return res.status;
  const text = await res.text();
  if ((res.headers.get("content-type") || "").includes("text/event-stream")) {
    const data = text.split("\n").filter((l) => l.startsWith("data:")).map((l) => JSON.parse(l.slice(5)));
    return data.find((m) => m.id === body.id);
  }
  return JSON.parse(text);
}

const init = await rpc("initialize", {
  protocolVersion: "2025-06-18", capabilities: {}, clientInfo: { name: "review-smoke", version: "1" },
});
console.log("initialize ->", JSON.stringify(init.result.serverInfo));
console.log("initialized ->", await rpc("notifications/initialized", null, true));
const tools = await rpc("tools/list", {});
console.log("tools ->", tools.result.tools.map((t) => t.name).join(","));
if (scenario === "tools_call") {
  const r = await rpc("tools/call", { name: "add_numbers", arguments: { a: 5, b: 3 } });
  console.log("add_numbers ->", JSON.stringify(r.result));
}
