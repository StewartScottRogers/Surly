# curlreview/ohttp-server:1 - martinthomson/ohttp v0.8.0 ohttp-server (a second OHTTP gateway: RFC 9458 test server
# that echoes the decapsulated request) plus ohttp-client from the same tag for smoke tests.
FROM rust:1.99.0-slim-bookworm@sha256:2c3a22f0a5533ea2dd5a16627bc841228151faa2d4de2644ac9987e4a2f1f2fa AS builder
RUN apt-get update && apt-get install -y --no-install-recommends build-essential pkg-config git ca-certificates \
 && rm -rf /var/lib/apt/lists/*
# ohttp v0.8.0 = 84f59d09163a534eb39ac70b03f48558a78bd125 (no Cargo.lock upstream: crate deps resolve at build time)
RUN git clone -b v0.8.0 https://github.com/martinthomson/ohttp /ohttp \
 && cd /ohttp && test "$(git rev-parse HEAD)" = 84f59d09163a534eb39ac70b03f48558a78bd125 \
 && cargo build --release -p ohttp-server -p ohttp-client

FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates openssl xxd && rm -rf /var/lib/apt/lists/*
COPY --from=builder /ohttp/target/release/ohttp-server /ohttp/target/release/ohttp-client /usr/local/bin/
COPY entrypoint.sh /entrypoint.sh
ENV RUST_LOG=info
EXPOSE 9443
ENTRYPOINT ["/bin/sh", "/entrypoint.sh"]
