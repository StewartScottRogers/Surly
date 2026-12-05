# springdocdemos/demo-spring-boot-mcp + demo-spring-boot-mcp-authorization-server

Second MCP implementation (Spring AI / MCP Java SDK, Java 17) for the port's `mcp` extended protocol, with `/mcp`
protected by OAuth 2 (Spring Authorization Server). No build: both images are used as is, pinned to the same tag:

- `springdocdemos/demo-spring-boot-mcp:fbdd92b97265424f9db85b1a59749b6cdb198b6d` (port 8080, Streamable HTTP at `/mcp`)
- `springdocdemos/demo-spring-boot-mcp-authorization-server:fbdd92b97265424f9db85b1a59749b6cdb198b6d` (port 9000)

Test client (baked into the image config): `mcp-demo-client` / `mcp-demo-secret`, grants `client_credentials` and
`authorization_code` (basic, post and `none` auth). Form login user `user` / `password`. Tokens live 1 hour.

Run (Git Bash, `MSYS_NO_PATHCONV=1`):

```
docker network create mcpnet
docker run -d --name mcp-auth --network mcpnet -p 127.0.0.1:<PA>:9000 \
  springdocdemos/demo-spring-boot-mcp-authorization-server:fbdd92b97265424f9db85b1a59749b6cdb198b6d
docker run -d --name mcp-spring --network mcpnet -p 127.0.0.1:<PM>:8080 -e OAUTH2_ISSUER_URI=http://mcp-auth:9000 \
  springdocdemos/demo-spring-boot-mcp:fbdd92b97265424f9db85b1a59749b6cdb198b6d
```

Both start in ~4 s.

Smoke (Git for Windows curl 8.22, 2026-12-02, all passed):

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"; H=(-H "Content-Type: application/json" -H "Accept: application/json, text/event-stream")
INIT='{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"smoke","version":"1"}}}'
"$C" -i "${H[@]}" -d "$INIT" http://127.0.0.1:<PM>/mcp
#  401, WWW-Authenticate: Bearer resource_metadata=http://127.0.0.1:<PM>/.well-known/oauth-protected-resource/mcp
"$C" http://127.0.0.1:<PM>/.well-known/oauth-protected-resource/mcp
#  200 {"resource":".../mcp","authorization_servers":["http://mcp-auth:9000"],...}
TOK=$("$C" -s -u mcp-demo-client:mcp-demo-secret -d grant_type=client_credentials \
  --connect-to mcp-auth:9000:127.0.0.1:<PA> http://mcp-auth:9000/oauth2/token | sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')
"$C" -i -H "Authorization: Bearer $TOK" "${H[@]}" -d "$INIT" http://127.0.0.1:<PM>/mcp
#  200 application/json, Mcp-Session-Id, serverInfo conference-sessions-mcp 0.0.1
# then with -H "mcp-session-id: <id>" -H "mcp-protocol-version: 2025-06-18":
#  notifications/initialized -> 202; tools/list -> SSE event with conference-sessions, current-temperature, ...;
#  tools/call conference-sessions-by-date -> {"2026-04-15":8,"2026-04-14":17}
# a corrupted token -> 401
```

Gotchas:

- **Issuer must match.** The authorization server puts the URL it was reached by into `iss`. The MCP server only
  accepts `iss = OAUTH2_ISSUER_URI`. A token fetched from `http://127.0.0.1:<PA>` is rejected with
  `401 invalid_token "The iss claim is not valid"`. Fetch the token as `http://mcp-auth:9000` (`--connect-to`) or set
  `OAUTH2_ISSUER_URI` to the host-visible URL and give the MCP server a way to reach it.
- The protected-resource metadata advertises `http://mcp-auth:9000`, which the host cannot resolve: a client doing
  full discovery needs `--connect-to`/`--resolve` or a hosts entry.
- The `initialize` reply is plain JSON; later replies (`tools/list`, `tools/call`) are SSE (`id:`, `event:message`,
  `data:`). Good for testing that the port handles both on one session.
- `current-temperature` calls an internet weather API; avoid it in offline runs.
- No TLS. `tls_client_certificate_bound_access_tokens: true` is advertised but cannot be exercised without TLS.
