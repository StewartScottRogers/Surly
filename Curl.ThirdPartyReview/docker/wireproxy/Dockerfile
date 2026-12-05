# curlreview/wireproxy:1 - windtf/wireproxy v1.1.3 (userspace WireGuard, no NET_ADMIN) plus `wg` for key generation.
FROM golang:1.26.11-alpine3.24 AS build
RUN apk add --no-cache git make
# v1.1.3 = 31a9a34498267d7fb8aeff05aba79d929b15eb39
RUN git clone --depth 1 -b v1.1.3 https://github.com/windtf/wireproxy /src \
 && cd /src && test "$(git rev-parse HEAD)" = 31a9a34498267d7fb8aeff05aba79d929b15eb39
WORKDIR /src
RUN CGO_ENABLED=0 go build -trimpath -ldflags "-s -w -X main.version=v1.1.3" -o /out/wireproxy ./cmd/wireproxy

FROM alpine:3.24.4
RUN apk add --no-cache wireguard-tools-wg
COPY --from=build /out/wireproxy /usr/bin/wireproxy
COPY server.conf client.conf /etc/wireproxy/
# Keys come from the environment (WG_PRIVATE_KEY, WG_PEER_PUBLIC_KEY); never baked into the image.
ENTRYPOINT ["/usr/bin/wireproxy"]
CMD ["-c", "/etc/wireproxy/server.conf"]
