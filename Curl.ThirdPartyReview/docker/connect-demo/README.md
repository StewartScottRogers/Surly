# curlreview/connect-demo:1

Native ConnectRPC server for `--connect-rpc` (and a third gRPC server): `connectrpc/examples-go` `cmd/demoserver` at
commit `3fcc92581590fb69e4ad9aaf5d590d155df0d7fc` (2026-11-30, connect-go v2.0.2), built with
`golang:1.27.4-alpine3.24`, run on `alpine:3.24.4`. Apache-2.0. Unlike podinfo behind Envoy, it speaks **Connect
JSON** as well as Connect proto, gRPC and gRPC-Web on one port, with reflection v1 and v1alpha.

- Port 8080 (`PORT` env), plaintext HTTP/1.1 and h2c. No TLS: put HAProxy or Caddy in front for https.
- Service `connectrpc.eliza.v1.ElizaService`: `Say` (unary, `NO_SIDE_EFFECTS` so Connect GET works), `Introduce`
  (server stream, `--server-stream-delay` between messages, set to 200ms here), `Converse` (bidi).
- Replies are picked at random by the Eliza bot: check the shape, not the exact sentence.

Build: `docker build -t curlreview/connect-demo:1 .` (the commit is the `EXAMPLES_SHA` build arg).

Run: `docker run -d --name connect -p 127.0.0.1:<PORT>:8080 curlreview/connect-demo:1`

Smoke (2026-12-02, all passed):

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"
"$C" -H 'Content-Type: application/json' --data '{"sentence":"hi"}' http://127.0.0.1:<PORT>/connectrpc.eliza.v1.ElizaService/Say
#  200 application/json {"sentence":"Hello, how are you feeling today?"}   (HTTP/1.1)
"$C" -H 'Content-Type: application/json' --data '{"sentence":' http://127.0.0.1:<PORT>/connectrpc.eliza.v1.ElizaService/Say
#  400 {"code":"invalid_argument","message":"unmarshal message: proto: unexpected EOF"}
"$C" -H 'Content-Type: application/json' --data '{}' http://127.0.0.1:<PORT>/connectrpc.eliza.v1.ElizaService/Nope
#  501 {"code":"unimplemented",...}
"$C" "http://127.0.0.1:<PORT>/connectrpc.eliza.v1.ElizaService/Say?encoding=json&message=%7B%22sentence%22%3A%22hi%22%7D&connect=v1"
#  200 (Connect GET)
wsl curl --http2-prior-knowledge -H 'Content-Type: application/json' --data '{"sentence":"hi"}' http://127.0.0.1:<PORT>/connectrpc.eliza.v1.ElizaService/Say
#  200 over h2c
docker run --rm --network host fullstorydev/grpcurl:v1.9.3-alpine -plaintext 127.0.0.1:<PORT> list
#  connectrpc.eliza.v1.ElizaService, grpc.reflection.v1.ServerReflection, grpc.reflection.v1alpha.ServerReflection
docker run --rm --network host fullstorydev/grpcurl:v1.9.3-alpine -plaintext -d '{"name":"x"}' 127.0.0.1:<PORT> connectrpc.eliza.v1.ElizaService/Introduce
#  stream of sentences (gRPC server streaming)
```

Gotchas:

- `grpc.health.v1.Health` is not in the reflection list at this commit, although the module depends on grpchealth.
- Connect streaming (`application/connect+json`) needs enveloped frames: reference curl can send them only from a
  prepared binary file.
- The build fetches the commit from GitHub at build time (no vendored source here).
