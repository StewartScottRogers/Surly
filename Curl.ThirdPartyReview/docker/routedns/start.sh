#!/bin/sh
set -e
mkdir -p /tls
if [ ! -f /tls/server.key ]; then
  openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 30 -subj "/CN=localhost" \
    -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" -keyout /tls/server.key -out /tls/server.crt 2>/dev/null
fi
exec routedns "${@:-/etc/routedns/config.toml}"
