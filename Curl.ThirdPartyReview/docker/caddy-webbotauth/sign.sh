#!/bin/sh
# Signs one request for the web-bot-auth profile with the PUBLISHED RFC 9421 Appendix B.1.4 ed25519 test key and
# prints two header lines (Signature-Input, Signature) for reference curl to send.
# usage: sign.sh AUTHORITY [TAG] [TTL]    AUTHORITY = the exact Host header value the client will send (host:port)
# Needs openssl >= 3.0 (ed25519 -rawin). Run it e.g. in `alpine:3.24.4` after `apk add openssl`.
set -e
AUTH=$1; TAG=${2:-web-bot-auth}; TTL=${3:-60}
K=$(mktemp); trap 'rm -f $K $K.b' EXIT
cat > $K <<'KEY'
-----BEGIN PRIVATE KEY-----
MC4CAQAwBQYDK2VwBCIEIJ+DYvh6SEqVTm50DFtMDoQikTmiCqirVv9mWG9qfSnF
-----END PRIVATE KEY-----
KEY
# keyid = RFC 7638 JWK SHA-256 thumbprint of the public key (base64url, no padding)
KID=$(printf '{"crv":"Ed25519","kty":"OKP","x":"JrQLj5P_89iXES9-vFgrIy29clF9CC_oPPsw3c5D0bs"}' \
  | openssl dgst -sha256 -binary | openssl base64 -A | tr '+/' '-_' | tr -d '=')
NOW=$(date +%s); EXP=$((NOW + TTL))
PARAMS="(\"@authority\");created=$NOW;expires=$EXP;keyid=\"$KID\";alg=\"ed25519\";tag=\"$TAG\""
printf '"@authority": %s\n"@signature-params": %s' "$AUTH" "$PARAMS" > $K.b
SIG=$(openssl pkeyutl -sign -rawin -inkey $K -in $K.b | openssl base64 -A)
echo "Signature-Input: sig1=$PARAMS"
echo "Signature: sig1=:$SIG:"
