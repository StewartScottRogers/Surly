# curlreview/connect-ip:1 - quic-go/connect-ip-go v0.8.0 integration/ proxy, server and client in one image.
# ROLE=proxy|server|client selects the part (see README.md). Needs --cap-add NET_ADMIN --device /dev/net/tun.
FROM golang:1.26.11-alpine3.24 AS build
RUN apk add --no-cache git
# v0.8.0 = 792d1202c4f6d662e9d704fe1eff8c5bf4b0bfc8
RUN git clone --depth 1 -b v0.8.0 https://github.com/quic-go/connect-ip-go /src \
 && cd /src && test "$(git rev-parse HEAD)" = 792d1202c4f6d662e9d704fe1eff8c5bf4b0bfc8
WORKDIR /src/integration
RUN CGO_ENABLED=0 go build -trimpath -o /out/proxy/proxy ./proxy \
 && CGO_ENABLED=0 go build -trimpath -o /out/server/server ./server \
 && CGO_ENABLED=0 go build -trimpath -o /out/client/client ./client \
 && cp proxy/run.sh /out/proxy/run.sh && cp server/run.sh /out/server/run.sh

FROM debian:trixie-slim
RUN apt-get update \
 && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends iproute2 iptables ethtool iputils-ping tcpdump openssl \
 && rm -rf /var/lib/apt/lists/*
COPY --from=build /out/ /opt/
COPY entrypoint.sh /entrypoint.sh
ENV QUIC_GO_DISABLE_RECEIVE_BUFFER_WARNING=true QUIC_GO_DISABLE_GSO=true
EXPOSE 443/udp
ENTRYPOINT ["/bin/bash", "/entrypoint.sh"]
