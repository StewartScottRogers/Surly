# Surl feature requests, 2026-12-11 15:20: additions to the handed-over request

These are requests, not bugs. Build: Surl v0.1.18 (5d6d81c42). They add recipes to rows of `Completed/2026-12-10T2320-Surl-bug-report.md`; the row numbers are that file's.

| # | Request | Book recipe that waits | Found |
|---|---|---|---|
| 2 | An HTTP answer with a body of the test's choosing to a POST (a canned response per path) | `jsonrpc-call-a-method-in-csharp` (a Surl.Api option, so the C# program need not host its own `HttpListener` as the service) | 2026-12-11 |
| 11 | gRPC-Web on the gRPC server, or a Surl.Api response override that answers a POST with frames and a trailers frame | `grpc-web-call-a-grpc-web-service-in-csharp` (the C# program hosts its own `HttpListener` as the service) | 2026-12-11 |
| 3 | Extra response header fields per path (for example `--add-header <path>=<field>`), as a `SurlServerOptions` setting for Surl.Api | `content-digest-check-a-body-with-digest-fields-in-csharp` (`Content-Digest` and `Repr-Digest` on served files, right or wrong on purpose; the C# program hosts its own `HttpListener` as the API) | 2026-12-11 |
| 23 | An OpenTelemetry (OTLP/HTTP) receiver: accept `POST /v1/traces`, answer `200`, and keep what arrived for the test to read (a `SurlServerOptions` setting for Surl.Api) | `otel-trace-transfers-with-opentelemetry-in-csharp` (the C# program hosts its own `HttpListener` as the collector) | 2026-12-11 |
| 7 | WebSocket by extended CONNECT over HTTP/2 (RFC 8441) and HTTP/3 (RFC 9220), in surl-mcp's `start_server` too | `ws-extended-connect-open-a-websocket-over-http2-from-an-agent` (a Python HTTP/2 front fixture stands in, with surl-mcp serving the WebSocket behind it) | 2026-12-11 |
| 26 | An HTTP redirect of the test's choosing: a 3xx status with a `Location` per path, from the command line and `SurlServerOptions` (`--fault error` refuses `reply=302 Found`, exit 2) | `http-follow-a-redirect-safely` (a Python stand-in issues the redirects; `surl` is where they lead) | 2026-12-13 |
| 27 | A header field on a `--fault error` answer (for example `header=Retry-After: 2`), from the command line and `SurlServerOptions`, with the HTTP-date form too | `http-wait-as-long-as-retry-after-says` (a Python stand-in sends `Retry-After`; `surl` shows only the 429 without one) | 2026-12-13 |

## Filed

2026-12-12, by the Surl session on factory/phase-1 (Surl commit 5f072b8af); the file was not copied into Surl.

| # | Book recipe | Surl task | State |
|---|---|---|---|
| 2 | `jsonrpc-call-a-method-in-csharp` | BL-2897 | Built: scripted routes with exact bodies and `SurlServerOptions.Seeds` (BL-2609 to BL-2614), on master after v0.1.18 |
| 11 | `grpc-web-call-a-grpc-web-service-in-csharp` | BL-2898 | Built: gRPC-Web over HTTP/1.1 and HTTP/2 with trailers frames (BL-2757 to BL-2760, BL-2871, BL-2877), on master after v0.1.18 |
| 3 | `content-digest-check-a-body-with-digest-fields-in-csharp` | BL-2899 | Built: `--add-header` and its `SurlServerOptions` member (BL-2616 to BL-2621), on master after v0.1.18 |
| 23 | `otel-trace-transfers-with-opentelemetry-in-csharp` | BL-2900 | Waits on the OTLP receiver, BL-2644 to BL-2647 (backlog) |
| 7 | `ws-extended-connect-open-a-websocket-over-http2-from-an-agent` | BL-2901 | Waits on BL-2780 to BL-2782 and BL-2881 (extended CONNECT over HTTP/2 and HTTP/3) |

Rows 2, 11 and 3 reach a release with the next Surl tag after v0.1.18; Surl will message the tag and commit.
