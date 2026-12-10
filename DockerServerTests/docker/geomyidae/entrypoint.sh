#!/bin/sh
# HOST: name used in menus and the certificate (default localhost); GPORT: port written into menus (set it to the
# published host port so menu links work from the host). A self-signed cert/key is made at start unless
# /tls/key.pem and /tls/cert.pem are mounted (readable by user gopher). Keys are never stored in the image.
set -e
: "${HOST:=localhost}" "${GPORT:=70}"
if [ ! -f /tls/key.pem ] || [ ! -f /tls/cert.pem ]; then
  mkdir -p /tls
  openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=$HOST" \
    -addext "subjectAltName=DNS:$HOST,DNS:localhost,IP:127.0.0.1" \
    -keyout /tls/key.pem -out /tls/cert.pem 2>/dev/null
  chown -R gopher /tls
fi
exec geomyidae -d -v 3 -b /srv/gopher -p 70 -o "$GPORT" -h "$HOST" -u gopher -g gopher -t /tls/key.pem /tls/cert.pem "$@"
