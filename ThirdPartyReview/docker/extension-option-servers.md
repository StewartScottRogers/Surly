# h4 smoke configs (servers for the port's extended-protocol options)

Run from Git Bash with `export MSYS_NO_PATHCONV=1` (otherwise `/files/`-style args are mangled into Windows paths).

- tusd: no config. `docker run -d -p 127.0.0.1:PORT:8080 tusproject/tusd:v2.10.3 -port 8080 -base-path /files/ -enable-experimental-protocol`
  tus 1.0 (creation, creation-with-upload, termination, concatenation, creation-defer-length) plus IETF
  draft-ietf-httpbis-resumable-upload with Upload-Draft-Interop-Version 3..6 (7+ -> 412). No checksum/expiration extension.
- otel/config.yaml: OTLP HTTP 4318 + gRPC 4317 -> debug exporter (detailed). Mount at /etc/otelcol-contrib/config.yaml. otel/trace.json = valid export.
- prism/openapi.yaml: `prism mock -h 0.0.0.0 -m false /tmp/openapi.yaml` (`-m false` is REQUIRED: multiprocess mode crashes with "Cannot read properties of undefined (reading 'isPrimary')").
- mock-oauth2/config.json: JSON_CONFIG_PATH; issuer `short` gives expires_in 5; interactiveLogin false. No device flow.
- hasura/setup.sql: table `books`; then POST /v1/metadata {"type":"pg_track_table","args":{"source":"default","table":"books"}} with X-Hasura-Admin-Secret.
- envoy/envoy-grpcweb-connect.yaml: :8080 grpc_web, :8081 connect_grpc_bridge, upstream podinfo gRPC host `smoke-h4-podinfo:9999` (rename to match).
- envoy/envoy-h2-extconnect.yaml: h2c :8080 allow_connect + websocket upgrade -> `smoke-h4-echo:8080` (jmalloc/echo-server).
- envoy/h2_extconnect_probe.py: stdlib-only RFC 8441 client (prints SETTINGS, CONNECT :protocol=websocket, echoes a frame).
