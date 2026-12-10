#!/usr/bin/env bash
# Configures a running technitium/dns-server:15.6.2 container for the review:
# zone review.test with test records, DoH over plain HTTP from any client, and DoT/DoH/DoQ/DoH3 with a
# throwaway self-signed certificate (generated here, never committed).
# usage: MSYS_NO_PATHCONV=1 ./setup.sh <container-name> <web-console-port on 127.0.0.1> [admin-password]
set -euo pipefail
NAME=$1; WEB=http://127.0.0.1:$2/api; PASS=${3:-reviewadmin}
C=${CURL:-curl}
TMP=$(mktemp -d ./tdns.XXXXXX)   # relative: docker.exe cannot see Git Bash /tmp
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -keyout "$TMP/dns.key" -out "$TMP/dns.crt" \
  -days 30 -subj "/CN=dns.review.test" -addext "subjectAltName=DNS:dns.review.test,DNS:localhost,IP:127.0.0.1" 2>/dev/null
openssl pkcs12 -export -out "$TMP/dns.pfx" -inkey "$TMP/dns.key" -in "$TMP/dns.crt" -passout pass:reviewpfx
docker cp "$TMP/dns.pfx" "$NAME:/etc/dns/dns.pfx"
cp "$TMP/dns.crt" ./technitium-dns.crt   # CA file for --doh-url without --doh-insecure
rm -rf "$TMP"
T=$("$C" -s "$WEB/user/login?user=admin&pass=$PASS" | sed -n 's/.*"token":"\([^"]*\)".*/\1/p')
"$C" -s "$WEB/zones/create?token=$T&zone=review.test&type=Primary" >/dev/null
add() { "$C" -s "$WEB/zones/records/add?token=$T&zone=review.test&ttl=300&$1"; } >/dev/null
add "domain=www.review.test&type=A&ipAddress=192.0.2.10"
add "domain=www.review.test&type=AAAA&ipAddress=2001:db8::10"
add "domain=local.review.test&type=A&ipAddress=127.0.0.1"
add "domain=txt.review.test&type=TXT&text=hello-doh"
"$C" -s "$WEB/settings/set?token=$T&dnsReverseProxyNetworkACL=0.0.0.0/0,::/0&enableDnsOverTls=true&enableDnsOverHttps=true&enableDnsOverQuic=true&enableDnsOverHttp3=true&dnsTlsCertificatePath=/etc/dns/dns.pfx&dnsTlsCertificatePassword=reviewpfx" \
  | grep -o '"status":"[a-z]*"'
