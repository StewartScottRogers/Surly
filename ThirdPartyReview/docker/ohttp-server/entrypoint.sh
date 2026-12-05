#!/bin/sh
# Makes a throw-away self-signed TLS cert (SAN localhost, ohttp-server, 127.0.0.1) at every start, then runs
# ohttp-server on 0.0.0.0:9443 (HTTPS only; POST / with message/ohttp-req). The KeyConfig (key id 0, X25519,
# HKDF-SHA256 with AES-128-GCM and ChaCha20-Poly1305) is new at every start; it is printed as
# "Config: <hex>" (an application/ohttp-keys list) and also served at https://<host>:9444/ohttp-keys.
# INDETERMINATE=1 makes replies use indeterminate-length binary HTTP (-n).
# Any other command runs instead (e.g. ohttp-client ...).
set -e
if [ "$#" -gt 0 ]; then exec "$@"; fi
D=/tmp/tls; mkdir -p $D
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 10 -subj /CN=ohttp-server \
  -addext "subjectAltName=DNS:localhost,DNS:ohttp-server,IP:127.0.0.1" -keyout $D/key.pem -out $D/cert.pem 2>/dev/null
echo "tls cert sha256=$(openssl x509 -in $D/cert.pem -noout -fingerprint -sha256 | cut -d= -f2)"
N=""; [ "${INDETERMINATE:-0}" = 1 ] && N=-n
ohttp-server $N -c $D/cert.pem -k $D/key.pem 0.0.0.0:9443 > /tmp/out.log 2>&1 &
PID=$!
i=0; while ! grep -q '^Config:' /tmp/out.log && [ $i -lt 50 ]; do sleep 0.2; i=$((i+1)); done
mkdir -p /tmp/keys/www
grep '^Config:' /tmp/out.log | head -1 | cut -d' ' -f2 | xxd -r -p > /tmp/keys/www/ohttp-keys
# tiny static server for the key list on 9444 (openssl s_server -WWW serves files from the cwd over TLS)
( cd /tmp/keys/www && exec openssl s_server -quiet -accept 9444 -cert $D/cert.pem -key $D/key.pem -WWW ) &
tail -n +1 -f /tmp/out.log --pid=$PID &
wait $PID
