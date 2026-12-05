# curlreview/masque-udp:1 - quic-go/masque-go v0.6.0 CONNECT-UDP (RFC 9298) proxy plus the project's own client.
FROM golang:1.26.11-alpine3.24 AS build
RUN apk add --no-cache git
# v0.6.0 = c1cf0e4dd6439aea94d5491b27439a4736f00246
RUN git clone --depth 1 -b v0.6.0 https://github.com/quic-go/masque-go /src \
 && cd /src && test "$(git rev-parse HEAD)" = c1cf0e4dd6439aea94d5491b27439a4736f00246
WORKDIR /src
RUN CGO_ENABLED=0 go build -trimpath -o /out/masque-proxy ./cmd/proxy \
 && CGO_ENABLED=0 go build -trimpath -o /out/masque-client ./cmd/client

FROM alpine:3.24.4
RUN apk add --no-cache openssl
COPY --from=build /out/ /usr/local/bin/
COPY entrypoint.sh /entrypoint.sh
ENV TEMPLATE="https://localhost:4433/masque?h={target_host}&p={target_port}" BIND=0.0.0.0:4433 \
    QUIC_GO_DISABLE_RECEIVE_BUFFER_WARNING=true
EXPOSE 4433/udp
ENTRYPOINT ["/bin/sh", "/entrypoint.sh"]
