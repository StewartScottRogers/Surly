# RouteDNS v1.0.4 binary from the official image (scratch-based) on Alpine, so a self-signed
# certificate can be made at every start (no key in the image or the repo).
FROM folbricht/routedns:v1.0.4@sha256:4def37c0ef5a47c0195376f455137c3e7adbf6b4d3fe709f6a18004819615a79 AS rd
FROM alpine:3.24.4
RUN apk add --no-cache openssl
COPY --from=rd /routedns /usr/local/bin/routedns
COPY config.toml /etc/routedns/config.toml
COPY start.sh /start.sh
RUN chmod 755 /start.sh
ENTRYPOINT ["/start.sh"]
