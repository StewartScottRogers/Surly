# curlreview/mcp:1

MCP reference server `@modelcontextprotocol/server-everything@2.3.1` (on `node:22.23.5-alpine`) over Streamable HTTP, for the port's `mcp` extension protocol.

- Port: 3001/tcp, endpoint `/mcp`. No TLS (`mcps` needs a TLS proxy). The image sets `HOST=0.0.0.0`; the server binds 127.0.0.1 by default.
- One URL serves 2025-era clients (`initialize` handshake, `mcp-session-id` sessions, SSE responses) and 2026-07-28 clients (`server/discover`, stateless, per-request envelope).
- A request whose `Origin` header is not localhost gets 403. No auth.
- Tools include `echo`, `get-sum`, `get-env` (shows the container environment), `trigger-long-running-operation` and others.
- stdio mode: `docker run -i --rm curlreview/mcp:1 stdio`.

Build: `docker build -t curlreview/mcp:1 .`

Run: `docker run -d --name mcp -p 127.0.0.1:<PORT>:3001 curlreview/mcp:1`

Smoke:

```
curl -si http://127.0.0.1:<PORT>/mcp -H "Content-Type: application/json" -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"smoke","version":"1"}}}'
```

Expected: `200`, `mcp-session-id: <uuid>`, and SSE `data: {"result":{"protocolVersion":"2025-06-18",...,"serverInfo":{"name":"mcp-servers/everything",...`.

Then, with `-H "mcp-session-id: <id>" -H "mcp-protocol-version: 2025-06-18"`: POST `{"jsonrpc":"2.0","method":"notifications/initialized"}` returns 202, and
`tools/call` of `echo` with `{"message":"hi-mcp"}` returns `"Echo: hi-mcp"`.
