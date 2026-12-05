#!/bin/sh
# Throw-away test CA + leaf certs (never commit the output). usage: mkcerts.sh DIR NAME... -> DIR/ca.pem, DIR/NAME.pem, DIR/NAME.key
set -e; d=$1; shift; cd $d
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 5 -subj /CN=h4-test-ca -keyout ca.key -out ca.pem 2>/dev/null
for n in "$@"; do
 openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -subj /CN=$n -keyout $n.key -out $n.csr 2>/dev/null
 printf "subjectAltName=DNS:%s,DNS:localhost,IP:127.0.0.1\n" $n > ext
 openssl x509 -req -in $n.csr -CA ca.pem -CAkey ca.key -CAcreateserial -days 5 -extfile ext -out $n.pem 2>/dev/null
done; chmod 644 *; ls
