# curlreview/mcp-conformance:1

The official MCP conformance harness, npm `@modelcontextprotocol/conformance@0.1.16`, on `node:22.23.5-alpine`.
In `client` mode it **is the MCP server** (and, for `auth/*` scenarios, the OAuth authorization server) and grades the
client it launches: 26 client scenarios (`initialize`, `tools_call`, `sse-retry`, `elicitation-*`, 22 `auth/*`
covering PRM / RFC 8414 discovery, DCR, CIMD, PKCE, scopes, token endpoint auth basic/post/none, client credentials,
2025-03-26 back-compat). In `server` mode it grades an MCP server (32 scenarios). Apache-2.0 / MIT (see package).

Build: `docker build -t curlreview/mcp-conformance:1 .`

List scenarios: `docker run --rm curlreview/mcp-conformance:1 list`

How client mode works: for each scenario the harness starts its server on `http://localhost:<random port>[/mcp]`,
then runs `<--command> <serverUrl>` (the URL is appended as the last argument) with `MCP_CONFORMANCE_SCENARIO`
(and for some scenarios `MCP_CONFORMANCE_CONTEXT`, JSON) in the environment, and prints SUCCESS/FAILURE checks.
**The server binds localhost inside the harness's own network namespace on a random port**, so the client must run
where the harness runs.

Smoke (2026-12-02, passed) with `smoke-client.mjs`, a 40-line SDK-free Streamable HTTP client (initialize,
notifications/initialized, tools/list, and `add_numbers` for `tools_call`):

```
DW=$(cygpath -w <this folder>)
MSYS_NO_PATHCONV=1 docker run --rm -v "$DW:/c:ro" curlreview/mcp-conformance:1 client --scenario initialize --command "node /c/smoke-client.mjs"
#  [mcp-client-initialization] SUCCESS ... Passed: 1/1  OVERALL: PASSED
MSYS_NO_PATHCONV=1 docker run --rm -v "$DW:/c:ro" curlreview/mcp-conformance:1 client --scenario tools_call --command "node /c/smoke-client.mjs"
#  [tool-add-numbers] SUCCESS ... OVERALL: PASSED
MSYS_NO_PATHCONV=1 docker run --rm -v "$DW:/c:ro" curlreview/mcp-conformance:1 client --scenario auth/token-endpoint-auth-basic --command "node /c/smoke-client.mjs"
#  negative control: 0/3, "Client did not make a token request", OVERALL: FAILED
```

Same harness on the Windows host (Node 22 is installed), proven with the same client:
`npx -y @modelcontextprotocol/conformance@0.1.16 client --scenario tools_call --command "node Z:/.../smoke-client.mjs"`
→ PASSED.

Pointing it at the port (the port is never run in Docker, so run the harness **on the host** with `npx`, and in WSL
with WSL's node for the Linux build):

1. Write a wrapper (`port-mcp.cmd` on Windows, `port-mcp.sh` in WSL) that takes the server URL as its last argument
   and drives the port's `mcp` extended protocol against it, e.g. initialize + tools/list, and for `tools_call` a
   call of `add_numbers` with `{"a":5,"b":3}` (read `MCP_CONFORMANCE_SCENARIO` to choose). Take the exact command
   line from the port's `mcp` docs/help. Exit non-zero on failure.
2. `npx -y @modelcontextprotocol/conformance@0.1.16 client --scenario initialize --command "<path>\port-mcp.cmd" -o <dir>`
   and the same for `tools_call`, `sse-retry`, and `--suite auth` if the port claims MCP OAuth support.
3. Each FAILURE line (with the `-o` folder's `checks.json`, `stdout.txt`, `stderr.txt`) is a Part B finding source.

Gotchas:

- In the container the harness's server is unreachable from outside (random port, localhost): container use is for
  `list`, `server` mode, and SDK-free sanity checks like the smoke above.
- `server` mode (grading an MCP server, e.g. `curlreview/mcp:1`) needs `--url`; not used for the port.
- `dns-rebinding-protection` (server mode) needs a localhost URL.
