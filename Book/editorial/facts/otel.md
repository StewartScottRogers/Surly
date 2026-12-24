<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# otel facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl 0.4.0-preview.31 (Curl 1aacee858f), 2026-12-24, Windows.

- `surl --otlp-receiver` answers `POST /v1/traces`, `/v1/metrics`, `/v1/logs`. Needs `--allow-anonymous` or a login (401 without). Off, with `--allow-anonymous`, the `POST` is 405.
- `--otlp-path-prefix /otel` moves all three; the bare path is then 405. Without `--otlp-receiver`: exit 2. Git Bash rewrites `/otel`: `export MSYS_NO_PATHCONV=1`.
- Bad JSON: 400 `{"code":3,"message":"invalid json"}`. Other content type: 415. `GET`: 405. Accepted JSON: 200 `{}`.
- Read back from the store `otlp`: `read_spans` (filters `trace_id`, `status=error`, `service_name`, `name`, ...), `read_logs`, `list_exports`, `clear`. Control endpoint: `POST /v1/stores/otlp/operations/read_spans`, no body or `--json '{"arguments":{...}}'`; the token file needs 32 characters or more.
- `Surl.Api`: `OtlpReceiver`, `RunStoreOperationAsync(new StoreName("otlp"), ...)`; without the receiver, `SurlNotFoundException`. Wait with `SurlEventQuery { Kind = StoreChanged, StoreName = "otlp" }` (needs `RecordExchanges`). `surl-mcp`: `run_store_operation`; spans are under `result.spans`.
- `attributes` and `resource_attributes` are strings that hold JSON.
- `curl --otel-endpoint` does not retry a 503: it warns, exits with the transfer's code, and the span is lost.

## Recipes
otel-receive-spans-from-a-client, otel-trace-transfers-with-opentelemetry, and their `-in-csharp` and `-from-an-agent` twins.
