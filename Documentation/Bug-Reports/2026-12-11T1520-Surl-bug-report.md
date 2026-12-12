# Surl feature requests, 2026-12-11 15:20: additions to the handed-over request

These are requests, not bugs. Build: Surl v0.1.18 (5d6d81c42). They add recipes to rows of `Completed/2026-12-10T2320-Surl-bug-report.md`; the row numbers are that file's.

| # | Request | Book recipe that waits | Found |
|---|---|---|---|
| 2 | An HTTP answer with a body of the test's choosing to a POST (a canned response per path) | `jsonrpc-call-a-method-in-csharp` (a Surl.Api option, so the C# program need not host its own `HttpListener` as the service) | 2026-12-11 |
| 11 | gRPC-Web on the gRPC server, or a Surl.Api response override that answers a POST with frames and a trailers frame | `grpc-web-call-a-grpc-web-service-in-csharp` (the C# program hosts its own `HttpListener` as the service) | 2026-12-11 |
| 3 | Extra response header fields per path (for example `--add-header <path>=<field>`), as a `SurlServerOptions` setting for Surl.Api | `content-digest-check-a-body-with-digest-fields-in-csharp` (`Content-Digest` and `Repr-Digest` on served files, right or wrong on purpose; the C# program hosts its own `HttpListener` as the API) | 2026-12-11 |
| 23 | An OpenTelemetry (OTLP/HTTP) receiver: accept `POST /v1/traces`, answer `200`, and keep what arrived for the test to read (a `SurlServerOptions` setting for Surl.Api) | `otel-trace-transfers-with-opentelemetry-in-csharp` (the C# program hosts its own `HttpListener` as the collector) | 2026-12-11 |
| 7 | WebSocket by extended CONNECT over HTTP/2 (RFC 8441) and HTTP/3 (RFC 9220), in surl-mcp's `start_server` too | `ws-extended-connect-open-a-websocket-over-http2-from-an-agent` (a Python HTTP/2 front fixture stands in, with surl-mcp serving the WebSocket behind it) | 2026-12-11 |
