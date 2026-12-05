# curlreview/ohttp-gateway:1 - worldcoin/oblivious-gateway-rs v0.3.1 (RFC 9458 gateway, RFC 9540 /ohttp-keys)
# plus martinthomson/ohttp v0.8.0 ohttp-client (independent OHTTP client) for smoke tests.
# Builder base = the one pinned in the upstream v0.3.1 Dockerfile.
FROM rust:1.99.0-slim-bookworm@sha256:2c3a22f0a5533ea2dd5a16627bc841228151faa2d4de2644ac9987e4a2f1f2fa AS builder
RUN apt-get update && apt-get install -y --no-install-recommends build-essential cmake clang pkg-config git ca-certificates \
 && rm -rf /var/lib/apt/lists/*
# v0.3.1 = d7bfe79b6c4576d9947012262fa7558ebae9095d
RUN git clone --depth 1 -b v0.3.1 https://github.com/worldcoin/oblivious-gateway-rs /gw \
 && cd /gw && test "$(git rev-parse HEAD)" = d7bfe79b6c4576d9947012262fa7558ebae9095d \
 && RUSTUP_TOOLCHAIN=1.99.0 cargo build --release --locked
# ohttp v0.8.0 = 84f59d09163a534eb39ac70b03f48558a78bd125 (no Cargo.lock upstream: its crate deps resolve at build time)
RUN git clone -b v0.8.0 https://github.com/martinthomson/ohttp /ohttp \
 && cd /ohttp && test "$(git rev-parse HEAD)" = 84f59d09163a534eb39ac70b03f48558a78bd125 \
 && RUSTUP_TOOLCHAIN=1.99.0 cargo build --release -p ohttp-client

FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates xxd && rm -rf /var/lib/apt/lists/*
COPY --from=builder /gw/target/release/oblivious-gateway /usr/local/bin/oblivious-gateway
COPY --from=builder /ohttp/target/release/ohttp-client /usr/local/bin/ohttp-client
COPY gateway.toml /etc/oblivious-gateway/gateway.toml
COPY entrypoint.sh /entrypoint.sh
ENV OBLIVIOUS_GATEWAY_CONFIG=/etc/oblivious-gateway/gateway.toml RUST_LOG=info
EXPOSE 8080
USER nobody
ENTRYPOINT ["/bin/sh", "/entrypoint.sh"]
