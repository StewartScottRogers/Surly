#!/bin/sh
# Generates four throw-away chains in /certs at every container start (SAN localhost, mldsa.test, 127.0.0.1):
#   pure    ML-DSA-87 root -> ML-DSA-65 intermediate -> ML-DSA-44 leaf          (port 8443; must pass)
#   ecleaf  same root/intermediate -> P-256 leaf key, ML-DSA-65 signature        (port 8444; must pass)
#   classic P-256 root -> P-256 leaf (ECDSA-SHA256 signatures only)                (port 8445; must fail, exit 60)
#   mixed   P-256 root -> ML-DSA-44 leaf key with an ECDSA signature              (port 8446; must fail, exit 60)
# Trust anchors: /certs/root-mldsa.pem (8443, 8444) and /certs/root-ec.pem (8445, 8446). Copy them out with
# `docker cp <container>:/certs/root-mldsa.pem .`
set -e
D=/certs; mkdir -p $D; cd $D
openssl ecparam -name prime256v1 -out p256.param
SAN="subjectAltName=DNS:localhost,DNS:mldsa.test,IP:127.0.0.1"
LEAFEXT="basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature
extendedKeyUsage=serverAuth
$SAN"
CAEXT="basicConstraints=critical,CA:TRUE,pathlen:0
keyUsage=critical,keyCertSign,cRLSign"
ca() { # name newkey-arg CN
  openssl req -x509 -newkey "$2" -nodes -days 30 -subj "/CN=$3" -keyout $1.key -out $1.pem \
    -addext basicConstraints=critical,CA:TRUE -addext keyUsage=critical,keyCertSign,cRLSign 2>/dev/null; }
cert() { # name newkey-arg issuer extensions
  openssl req -new -newkey "$2" -nodes -subj "/CN=$1.mldsa.test" -keyout $1.key -out $1.csr 2>/dev/null
  printf '%s\n' "$4" > $1.ext
  openssl x509 -req -in $1.csr -CA $3.pem -CAkey $3.key -CAcreateserial -days 30 -extfile $1.ext -out $1.pem 2>/dev/null
  rm -f $1.csr $1.ext; }
ca   root-mldsa ML-DSA-87     "curlreview ML-DSA-87 root"
cert int-mldsa  ML-DSA-65     root-mldsa "$CAEXT"
cert pure       ML-DSA-44     int-mldsa  "$LEAFEXT"
cert ecleaf     ec:p256.param int-mldsa  "$LEAFEXT"
ca   root-ec    ec:p256.param "curlreview P-256 root"
cert classic    ec:p256.param root-ec    "$LEAFEXT"
cert mixed      ML-DSA-44     root-ec    "$LEAFEXT"
cat pure.pem   int-mldsa.pem > pure-chain.pem
cat ecleaf.pem int-mldsa.pem > ecleaf-chain.pem
chmod 644 *.pem; chmod 640 *.key; chgrp nginx *.key 2>/dev/null || true
for c in root-mldsa int-mldsa pure ecleaf root-ec classic mixed; do
  printf '%-11s key=%-10s sig=%s\n' $c "$(openssl x509 -in $c.pem -noout -text | sed -n 's/^ *Public Key Algorithm: //p' | head -1)" \
    "$(openssl x509 -in $c.pem -noout -text | sed -n 's/^ *Signature Algorithm: //p' | head -1)"
done
