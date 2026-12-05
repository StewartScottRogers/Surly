# curlreview/mcp-python:1

The official MCP **Python SDK v2.3.0** example servers (`mcp==2.3.0` from PyPI, examples from the v2.3.0 source
tarball): a second MCP implementation beside `curlreview/mcp:1` (TypeScript server-everything) and `spring-mcp` (Java).

- `MODE=everything` (default): `everything-server`, the SDK's conformance server. Streamable HTTP on `/mcp`, SSE
  replies with event ids and `retry: 100`, sessions (`mcp-session-id`), 28 tools (text, image, audio, embedded resource,
  logging, progress, sampling, elicitation, `test_reconnection`, `input_required` multi-round, …), prompts, resources.
- `MODE=auth`: `simple-auth`: an OAuth 2.0 Authorization Server (DCR, PKCE S256, login form, `/introspect`) and a
  separate Resource Server (RFC 9728 `/.well-known/oauth-protected-resource/mcp`, tool `get_time`).

The Dockerfile patches the bind address of the three servers from `localhost` to `0.0.0.0` (the build fails if
upstream changes the lines). Advertised URLs stay `http://localhost:<port>`, so **publish each port on the same host
port number** and use `localhost` in client URLs.

Test values (published in the SDK source): user `demo_user`, password `demo_password`. No keys or secrets are stored;
client ids and secrets come from dynamic registration at run time.

Build: `docker build -t curlreview/mcp-python:1 .`

Run:

    docker run -d --name <id>-mcpev -e PORT=<P> -p 127.0.0.1:<P>:<P> curlreview/mcp-python:1
    docker run -d --name <id>-mcpauth -e MODE=auth -e RS_PORT=<R> -e AS_PORT=<A> \
      -p 127.0.0.1:<R>:<R> -p 127.0.0.1:<A>:<A> curlreview/mcp-python:1      # add -e OAUTH_STRICT=1 for RFC 8707

Smoke (2026-12-02, Git for Windows curl 8.22; WSL curl 8.18 initialize identical). Headers on every POST:
`Content-Type: application/json`, `Accept: application/json, text/event-stream`.

    initialize (protocolVersion 2025-11-25)       -> 200 text/event-stream, mcp-session-id, serverInfo mcp-conformance-test-server
    notifications/initialized (with session)      -> 202
    tools/list                                    -> 28 tools
    tools/call test_simple_text                   -> "This is a simple text response for testing."
    tools/list with unknown mcp-session-id        -> 404 {"code":-32600,"message":"Session not found"}
    DELETE /mcp with session                      -> 200

    auth: POST RS /mcp without token              -> 401, WWW-Authenticate: Bearer error="invalid_token", resource_metadata=".../.well-known/oauth-protected-resource/mcp"
          GET /.well-known/oauth-protected-resource/mcp, /.well-known/oauth-authorization-server -> metadata (S256, DCR)
          POST AS /register -> client_id + secret; GET /authorize (PKCE, resource=) -> 302 /login?state=
          POST /login/callback wrong password -> 401; right -> 302 redirect_uri?code=
          POST /token (code_verifier, resource) -> Bearer token; initialize + tools/call get_time with it -> 200
          tampered token -> 401; reused code -> 400 invalid_grant

Gotchas:
- The everything-server's first SSE event is an empty `data:` priming event with `id` and `retry: 100` (for resumability).
- Without `notifications/initialized` most calls still work; the server is lenient there.
- The AS issuer has a trailing slash (`http://localhost:<A>/`).
- No TLS.

Re-checked 2026-12-04: everything-server initialize -> SSE + session id, initialized -> 202, `test_simple_text` ok, unknown session -> 404 -32600; unchanged (auth mode not re-run).
