#!/bin/sh
# Starts `openssl s_server -WWW` on :443 serving /www, with ECH enabled.
#   /ech/good.pem   ECH key pair the server decrypts with (its ECHConfig is the one clients should use)
#   /ech/other.pem  a second key pair the server does NOT load: give its ECHConfigList to a client to force a
#                   "wrong config" failure; the server then answers with retry_configs (= good.pem's config)
#   /ech/good.ecl, /ech/other.ecl   base64 ECHConfigList for `curl --ech ecl:<base64>`
#   /ech/ca.crt     CA for --cacert; the server cert covers $PUBLIC_NAME and $BACKEND_NAME
# MODE=www (default): s_server -WWW (files from /www). MODE=status: s_server -www (status page).
# MODE=nginx: nginx 1.30.7 with ssl_ech_file /ech/good.pem (also h2); body reports $ssl_ech_status.
set -e
mkdir -p /ech && cd /ech
if [ ! -f good.pem ]; then
  openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 30 -subj "/CN=curlreview ECH test CA" \
    -keyout ca.key -out ca.crt 2>/dev/null
  openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -subj "/CN=$BACKEND_NAME" \
    -keyout server.key -out server.csr 2>/dev/null
  printf 'subjectAltName=DNS:%s,DNS:%s,DNS:localhost\nextendedKeyUsage=serverAuth\n' "$BACKEND_NAME" "$PUBLIC_NAME" > server.ext
  openssl x509 -req -in server.csr -CA ca.crt -CAkey ca.key -CAcreateserial -days 30 -extfile server.ext \
    -out server.crt 2>/dev/null
  openssl ech -public_name "$PUBLIC_NAME" -out good.pem >/dev/null
  openssl ech -public_name "$PUBLIC_NAME" -out other.pem >/dev/null
  for k in good other; do
    sed -n '/BEGIN ECHCONFIG/,/END ECHCONFIG/p' $k.pem | grep -v ECHCONFIG | tr -d '\n' > $k.ecl
  done
  chmod 644 /ech/*
fi
echo "ECHConfigList (good): $(cat /ech/good.ecl)"
cd /www
if [ "${MODE:-www}" = nginx ]; then exec nginx -c /etc/nginx/ech.conf -g "daemon off;"; fi
if [ "${MODE:-www}" = status ]; then W=-www; else W=-WWW; fi
exec openssl s_server -accept 443 -cert /ech/server.crt -key /ech/server.key -ech_key /ech/good.pem \
  $W -tls1_3 "$@"
