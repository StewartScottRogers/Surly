#!/bin/sh
# Starts the masque-go proxy. Uses /certs/cert.pem + /certs/key.pem if mounted, else makes a
# throw-away self-signed P-256 cert (SAN localhost, 127.0.0.1, masque.test.local) in /tmp.
# Any arguments other than "proxy" are executed instead (e.g. masque-client ...).
set -e
if [ "$#" -gt 0 ] && [ "$1" != proxy ]; then exec "$@"; fi
if [ -f /certs/cert.pem ]; then CERT=/certs/cert.pem KEY=/certs/key.pem; else
  CERT=/tmp/cert.pem KEY=/tmp/key.pem
  openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 10 -subj /CN=localhost \
    -addext "subjectAltName=DNS:localhost,DNS:masque.test.local,IP:127.0.0.1" -keyout $KEY -out $CERT 2>/dev/null
  echo "generated self-signed cert sha256=$(openssl x509 -in $CERT -noout -fingerprint -sha256 | cut -d= -f2)"
fi
echo "masque-proxy bind=$BIND template=$TEMPLATE"
exec masque-proxy -b "$BIND" -t "$TEMPLATE" -c "$CERT" -k "$KEY"
