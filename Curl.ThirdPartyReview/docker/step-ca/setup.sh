#!/bin/sh
# Start smallstep/step-ca as a CA that serves its CRL over plain HTTP, issue a revoked and a good server
# certificate plus a client certificate, and write everything a --crlfile test needs into OUTDIR.
# Run from Git Bash. Needs Docker and WSL (openssl, for the root CRL). No key is written to the repo:
# OUTDIR must be a scratch folder.
#
#   sh setup.sh <name> <P> <outdir>
#     <name>   container name (e.g. m1-stepca)
#     <P>      host port for the CA (HTTPS, 9000); <P+1> serves http://localhost:<P+1>/crl
#     <outdir> scratch folder for certificates, keys and CRLs
set -eu
NAME=$1; P=$2; OUT=$3
H=$((P + 1))
IMG=smallstep/step-ca:0.30.2
export MSYS_NO_PATHCONV=1

docker run -d --name "$NAME" -p 127.0.0.1:$P:9000 -p 127.0.0.1:$H:8080 \
  -e DOCKER_STEPCA_INIT_NAME=curlreview -e DOCKER_STEPCA_INIT_DNS_NAMES=localhost,127.0.0.1 \
  -e DOCKER_STEPCA_INIT_PROVISIONER_NAME=admin $IMG >/dev/null
sleep 8

# CRL on, plain-HTTP listener, and a CRL distribution point in every issued certificate (OpenSSL rejects the
# CRL with "different CRL scope (44)" when the CRL's IDP names a URL the certificate does not carry).
docker exec -e H="$H" "$NAME" sh -c '
cd /home/step/config
T="{\"subject\": {{ toJson .Subject }}, \"sans\": {{ toJson .SANs }}, \"keyUsage\": [\"digitalSignature\"], \"extKeyUsage\": [\"serverAuth\",\"clientAuth\"], \"crlDistributionPoints\": [\"http://localhost:$H/crl\"]}"
jq --arg t "$T" --arg u "http://localhost:$H/crl" \
  ".crl={enabled:true,generateOnRevoke:true,cacheDuration:\"24h\",idpURL:\$u} | .insecureAddress=\":8080\" | .authority.provisioners[0].options={x509:{template:\$t}}" \
  ca.json > /tmp/c && cat /tmp/c > ca.json && rm /tmp/c'
docker restart "$NAME" >/dev/null
sleep 6

# The provisioner password is generated at init and printed once in the log.
PW=$(docker logs "$NAME" 2>&1 | sed -n 's/.*administrative password is: //p')
docker exec -w /home/step -e PW="$PW" "$NAME" sh -c '
set -e
printf %s "$PW" > /tmp/pp
R="--provisioner admin --provisioner-password-file /tmp/pp --ca-url https://localhost:9000 --root certs/root_ca.crt -f"
step ca certificate localhost revoked.crt revoked.key --san localhost --san 127.0.0.1 $R >/dev/null 2>&1
step ca certificate localhost good.crt good.key --san localhost --san 127.0.0.1 $R >/dev/null 2>&1
step ca certificate alice alice.crt alice.key $R >/dev/null 2>&1
step ca revoke --cert revoked.crt --key revoked.key --ca-url https://localhost:9000 --root certs/root_ca.crt >/dev/null 2>&1
step crypto change-pass secrets/root_ca_key --password-file secrets/password --out /tmp/rk.pem --no-password --insecure -f >/dev/null 2>&1
rm /tmp/pp; chmod 644 *.key /tmp/rk.pem'

mkdir -p "$OUT"
OUTW=$(cygpath -m "$OUT")   # docker cp needs a Windows path when MSYS_NO_PATHCONV is set
for f in revoked.crt revoked.key good.crt good.key alice.crt alice.key certs/root_ca.crt certs/intermediate_ca.crt /tmp/rk.pem; do
  case $f in /*) src=$f ;; *) src=/home/step/$f ;; esac
  docker cp "$NAME:$src" "$OUTW/" >/dev/null
done
docker exec "$NAME" rm -f /tmp/rk.pem

# curl's OpenSSL backend sets X509_V_FLAG_CRL_CHECK_ALL with --crlfile, so the file also needs a CRL from the
# root (for the intermediate). step-ca makes none: sign an empty one with openssl, then delete the root key.
cd "$OUT"
wsl -e sh -c "
set -e
cat revoked.crt intermediate_ca.crt > revoked-full.crt
cat good.crt intermediate_ca.crt > good-full.crt
curl -s -o crl.der http://127.0.0.1:$H/crl
openssl crl -inform DER -in crl.der -out intermediate.crl.pem
mkdir -p rca; : > rca/index.txt; echo 01 > rca/crlnumber
printf '[ca]\ndefault_ca=c\n[c]\ndatabase=rca/index.txt\ncrlnumber=rca/crlnumber\ndefault_md=sha256\ndefault_crl_days=2\n' > rca/c.cnf
openssl ca -config rca/c.cnf -gencrl -keyfile rk.pem -cert root_ca.crt -out root.crl.pem 2>/dev/null
rm -rf rk.pem rca crl.der
cat intermediate.crl.pem root.crl.pem > crls.pem
chmod 644 *"
ls "$OUT"
