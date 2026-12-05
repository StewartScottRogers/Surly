#!/bin/sh
# Makes a throw-away CA and a localhost/127.0.0.1 certificate at every start (/tls/ca.pem is the trust anchor; copy it
# out with `docker cp`), then runs issuer, origin and attester. The issuer's RSA token key is generated in memory by
# pat-app at every start. Any other command runs instead (e.g. pat-app fetch ...).
set -e
if [ "$#" -gt 0 ]; then exec "$@"; fi
D=/tls; mkdir -p $D; cd $D
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 10 -subj /CN=pat-app-test-ca \
  -keyout ca.key -out ca.pem 2>/dev/null
openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -subj /CN=localhost -keyout srv.key -out srv.csr 2>/dev/null
printf 'subjectAltName=DNS:localhost,IP:127.0.0.1\n' > ext
openssl x509 -req -in srv.csr -CA ca.pem -CAkey ca.key -CAcreateserial -days 10 -extfile ext -out srv.pem 2>/dev/null
chmod 644 ca.pem srv.pem srv.key
export SSL_CERT_FILE=$D/ca.pem
I=localhost:$ISSUER_PORT; O=localhost:$ORIGIN_PORT
pat-app issuer -c srv.pem -k srv.key --port $ISSUER_PORT --name $I --origins $O --log debug &
i=0; until openssl s_client -connect 127.0.0.1:$ISSUER_PORT </dev/null >/dev/null 2>&1 || [ $i -gt 50 ]; do sleep 0.2; i=$((i+1)); done
pat-app attester -c srv.pem -k srv.key --port $ATTESTER_PORT --log debug &
echo "pat-app issuer https://$I  origin https://$O  attester https://localhost:$ATTESTER_PORT"
exec pat-app origin -c srv.pem -k srv.key --port $ORIGIN_PORT --issuer $I --name $O --log debug
