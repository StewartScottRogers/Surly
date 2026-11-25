#!/bin/sh
# Generates the throwaway self-signed TLS material that coredns, unbound and docker-auth mount.
# Keys are never committed (see .gitignore); run this once before starting those containers.
set -e
export MSYS_NO_PATHCONV=1  # Git Bash would rewrite "/CN=..." as a Windows path
cd "$(dirname "$0")"
mk() { # dir certfile keyfile CN
  mkdir -p "$1"
  openssl req -x509 -newkey rsa:2048 -nodes -days 3650 -subj "/CN=$4" \
    -addext "subjectAltName=DNS:localhost,DNS:$4,IP:127.0.0.1" \
    -keyout "$1/$3" -out "$1/$2" 2>/dev/null
  echo "wrote $1/$2 and $1/$3"
}
mk coredns cert.pem key.pem dns.test.local
mk unbound/certs cert.pem key.pem dns.test.local
mk docker-auth/certs auth.crt auth.key auth.test.local
