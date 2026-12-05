# ghcr.io/bavix/gripmock:3.23.8

Scripted gRPC server for the port's `grpc` / `grpcs` extended protocols: native TLS and mTLS (no proxy in front),
reflection v1 and v1alpha, health, YAML stubs with any status code, response headers, delays and server streaming.
No build: the image is used as is with `proto/greeter.proto` and `stubs/greeter.yaml` mounted. MIT.

Ports: 4770 gRPC, 4771 admin API/UI (HTTP), 4769 gateway (Connect / gRPC-Web, not smoke-tested).

Stubs (`review.v1.Greeter`):

| Call | Reply |
|---|---|
| `SayHello {"name":"alpha"}` | OK `{"message":"Hello Alpha","code":1}`, header `x-review-header: h1` |
| `SayHello {"name":"bad"}` | status 3 `InvalidArgument`, message `Validation failed`, header `x-request-id: req-123` |
| `SayHello {"name":"slow"}` | 3 s delay, then OK (deadline tests) |
| `SayHelloStream {"name":"alpha"}` | server stream `one`, `two`, `three` |

Certificates (throwaway, never committed; run in an empty folder):

```
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -keyout ca.key -out ca.crt -days 30 -subj "/CN=review gRPC CA"
openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -keyout server.key -out server.csr -subj "/CN=localhost"
printf "subjectAltName=DNS:localhost,IP:127.0.0.1\n" > ext.cnf
openssl x509 -req -in server.csr -CA ca.crt -CAkey ca.key -CAcreateserial -out server.crt -days 30 -extfile ext.cnf
openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -keyout client.key -out client.csr -subj "/CN=review-client"
openssl x509 -req -in client.csr -CA ca.crt -CAkey ca.key -CAcreateserial -out client.crt -days 30
chmod 644 *.key   # the container user must read them
```

Run (Git Bash, `MSYS_NO_PATHCONV=1`; `DW` = this folder as a Windows path, `CW` = the certificate folder):

```
docker run -d --name gm -p 127.0.0.1:<P>:4770 -v "$DW\proto:/proto:ro" -v "$DW\stubs:/stubs:ro" \
  ghcr.io/bavix/gripmock:3.23.8 --stub /stubs /proto/greeter.proto
# TLS: add -v "$CW:/certs:ro" -e GRPC_TLS_CERT_FILE=/certs/server.crt -e GRPC_TLS_KEY_FILE=/certs/server.key
# mTLS: also -e GRPC_TLS_CLIENT_AUTH=true -e GRPC_TLS_CA_FILE=/certs/ca.crt
```

Smoke with `fullstorydev/grpcurl:v1.9.3-alpine` (`docker run --rm --network host -v "$CW:/certs:ro" ...`), 2026-12-02,
all passed:

```
grpcurl -plaintext 127.0.0.1:<P> list          # Health, reflection v1 + v1alpha, review.v1.Greeter
grpcurl -plaintext -v -d '{"name":"alpha"}' 127.0.0.1:<P> review.v1.Greeter/SayHello   # OK + x-review-header
grpcurl -plaintext -d '{"name":"bad"}' 127.0.0.1:<P> review.v1.Greeter/SayHello        # InvalidArgument
grpcurl -plaintext -d '{"name":"alpha"}' 127.0.0.1:<P> review.v1.Greeter/SayHelloStream # 3 messages
grpcurl -plaintext -max-time 1 -d '{"name":"slow"}' 127.0.0.1:<P> review.v1.Greeter/SayHello # DeadlineExceeded
grpcurl -cacert /certs/ca.crt localhost:<PTLS> list                                     # TLS: same list
grpcurl localhost:<PTLS> list                    # x509: certificate signed by unknown authority
grpcurl -cacert /certs/ca.crt -cert /certs/client.crt -key /certs/client.key -d '{"name":"alpha"}' localhost:<PMTLS> review.v1.Greeter/SayHello  # OK
grpcurl -cacert /certs/ca.crt localhost:<PMTLS> list   # no client cert: handshake refused (deadline exceeded)
```

Gotchas:

- Stub `service` must be the fully qualified name (`review.v1.Greeter`).
- One container serves either plaintext or TLS on 4770, not both: run two containers for `grpc` and `grpcs`.
- Plaintext against the TLS port, or TLS without the client cert on the mTLS port, shows as a dial timeout in
  grpcurl, not a clear TLS error.
- The 4771 admin API can add stubs at run time (`POST /api/stubs`), handy for one-off status codes.
