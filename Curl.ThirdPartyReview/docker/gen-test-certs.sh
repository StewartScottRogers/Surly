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
mk maddy cert.pem key.pem localhost
mk sftpgo cert.pem key.pem localhost
# dnsdist runs as uid 953 and must read the key; P-256 like the smoke test.
mkdir -p dnsdist/certs
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 3650 -subj "/CN=localhost" \
  -addext "subjectAltName=DNS:localhost,DNS:smoke-h3-dnsdist,DNS:smoke-h3-dnsproxy,IP:127.0.0.1" \
  -keyout dnsdist/certs/key.pem -out dnsdist/certs/cert.pem 2>/dev/null && chmod 644 dnsdist/certs/key.pem
echo "wrote dnsdist/certs/cert.pem and dnsdist/certs/key.pem (also used by dnsproxy)"
# haproxy wants certificate and key in one file.
mk haproxy site-cert.pem site-key.pem localhost
cat haproxy/site-cert.pem haproxy/site-key.pem > haproxy/site.pem && rm haproxy/site-cert.pem haproxy/site-key.pem
echo "wrote haproxy/site.pem"
