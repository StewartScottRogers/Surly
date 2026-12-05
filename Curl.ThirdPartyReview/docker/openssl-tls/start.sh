#!/bin/sh
# Generates a fresh CA, server, revoked-server and OCSP-signer certificate at every start (nothing stored in the image),
# then runs, all on fixed container ports:
#   4410  s_server TLS 1.0 only          4411  s_server TLS 1.1 only     (SECLEVEL=0, legacy ciphers)
#   4412  s_server TLS 1.2+, fixed "good" OCSP staple (-status_file)
#   4413  s_server TLS 1.2+, fixed "revoked" OCSP staple (revoked server cert)
#   4414  s_server TLS 1.2+, no staple (curl --cert-status must fail)
#   2560  openssl ocsp responder (real responder; POST and GET)
# Files are served with -WWW from /srv (hello.txt). /pki/ca.crt is the CA to pass with --cacert (docker cp it out).
# Env: HOST (certificate name, default localhost); OCSP_URL (AIA OCSP URL written into the server certificates,
# default http://127.0.0.1:2560: set it to the host-published responder port so host clients can reach it).
set -e
H=${HOST:-localhost}
mkdir -p /pki /srv && cd /pki
echo "hello from openssl s_server" > /srv/hello.txt
cat > ext.cnf <<X
[req]
distinguished_name=dn
[dn]
[srv]
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=DNS:$H,DNS:localhost,IP:127.0.0.1
authorityInfoAccess=OCSP;URI:${OCSP_URL:-http://127.0.0.1:2560}
[ocsp]
basicConstraints=CA:FALSE
keyUsage=digitalSignature
extendedKeyUsage=OCSPSigning
[ca]
basicConstraints=critical,CA:TRUE
keyUsage=critical,keyCertSign,cRLSign
X
openssl req -x509 -newkey rsa:2048 -nodes -keyout ca.key -out ca.crt -days 30 -subj "/CN=curlreview openssl-tls CA" -config ext.cnf -extensions ca 2>/dev/null
for n in server revoked; do
  openssl req -newkey rsa:2048 -nodes -keyout $n.key -out $n.csr -subj "/CN=$H" 2>/dev/null
  openssl x509 -req -in $n.csr -CA ca.crt -CAkey ca.key -CAcreateserial -days 30 -extfile ext.cnf -extensions srv -out $n.crt 2>/dev/null
done
openssl req -newkey rsa:2048 -nodes -keyout ocsp.key -out ocsp.csr -subj "/CN=curlreview OCSP signer" 2>/dev/null
openssl x509 -req -in ocsp.csr -CA ca.crt -CAkey ca.key -CAcreateserial -days 30 -extfile ext.cnf -extensions ocsp -out ocsp.crt 2>/dev/null
# index.txt: server = V (valid), revoked = R
exp=$(date -u -d @$(( $(date +%s) + 2592000 )) +%y%m%d%H%M%SZ 2>/dev/null || date -u +%y%m%d%H%M%SZ)
now=$(date -u +%y%m%d%H%M%SZ)
s1=$(openssl x509 -in server.crt -noout -serial | cut -d= -f2)
s2=$(openssl x509 -in revoked.crt -noout -serial | cut -d= -f2)
printf 'V\t%s\t\t%s\tunknown\t/CN=%s\n' "$exp" "$s1" "$H" > index.txt
printf 'R\t%s\t%s,keyCompromise\t%s\tunknown\t/CN=%s\n' "$exp" "$now" "$s2" "$H" >> index.txt
echo 'unique_subject = no' > index.txt.attr
for n in server revoked; do
  openssl ocsp -index index.txt -rsigner ocsp.crt -rkey ocsp.key -CA ca.crt -issuer ca.crt -cert $n.crt -ndays 7 -respout $n-staple.der >/dev/null 2>&1
  openssl ocsp -respin $n-staple.der -resp_text -noverify 2>/dev/null | grep -m1 "Cert Status"
done
cd /srv
S="openssl s_server -quiet -WWW -cert /pki/server.crt -key /pki/server.key -CAfile /pki/ca.crt"
$S -accept 4410 -tls1   -cipher 'DEFAULT@SECLEVEL=0' &
$S -accept 4411 -tls1_1 -cipher 'DEFAULT@SECLEVEL=0' &
$S -accept 4412 -status_file /pki/server-staple.der &
openssl s_server -quiet -WWW -cert /pki/revoked.crt -key /pki/revoked.key -CAfile /pki/ca.crt -accept 4413 -status_file /pki/revoked-staple.der &
$S -accept 4414 &
cd /pki
echo "ready: tls1=4410 tls1_1=4411 staple-good=4412 staple-revoked=4413 no-staple=4414 ocsp=2560"
exec openssl ocsp -port 2560 -index index.txt -rsigner ocsp.crt -rkey ocsp.key -CA ca.crt -ndays 7 -ignore_err
