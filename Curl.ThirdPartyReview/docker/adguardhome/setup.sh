#!/bin/sh
# Configure a fresh adguard/adguardhome:v0.107.80 container for DoH tests (run from Git Bash or WSL).
# Usage: setup.sh <container> <setup-port (container 3000)> <web-port (container 80)>
# Result: admin/adguard-test-1 (test value), rewrite www.example.test -> 127.0.0.1, block rule for
# blocked.example.test, TLS (DoH 443, DoT/DoQ 853) with a self-signed cert made now in a temp dir and then deleted,
# and DoH over plain HTTP (http.doh.insecure_enabled) on the web port.
set -e
N=$1; SP=$2; WP=$3; AUTH=admin:adguard-test-1
curl -fsS -X POST "http://127.0.0.1:$SP/control/install/configure" -H 'Content-Type: application/json' \
  -d '{"web":{"ip":"0.0.0.0","port":80},"dns":{"ip":"0.0.0.0","port":53},"username":"admin","password":"adguard-test-1"}'
i=0; until curl -fsS -o /dev/null -u $AUTH "http://127.0.0.1:$WP/control/status" 2>/dev/null; do
  i=$((i+1)); [ $i -lt 30 ] || { echo "web UI not up" >&2; exit 1; }; sleep 1; done
curl -fsS -u $AUTH -X POST "http://127.0.0.1:$WP/control/rewrite/add" -H 'Content-Type: application/json' \
  -d '{"domain":"www.example.test","answer":"127.0.0.1"}'
curl -fsS -u $AUTH -X POST "http://127.0.0.1:$WP/control/filtering/set_rules" -H 'Content-Type: application/json' \
  -d '{"rules":["||blocked.example.test^"]}'
T=$(mktemp -d)
# Relative output paths: Windows openssl does not understand /tmp when MSYS_NO_PATHCONV is set.
(cd "$T" && MSYS_NO_PATHCONV=1 openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 30 -subj /CN=localhost \
  -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" -keyout k.pem -out c.pem 2>/dev/null)
printf '{"enabled":true,"server_name":"localhost","force_https":false,"port_https":443,"port_dns_over_tls":853,"port_dns_over_quic":853,"certificate_chain":"%s","private_key":"%s"}' \
  "$(base64 -w0 "$T/c.pem")" "$(base64 -w0 "$T/k.pem")" > "$T/tls.json"
curl -fsS -u $AUTH -X POST "http://127.0.0.1:$WP/control/tls/configure" -H 'Content-Type: application/json' \
  --data-binary @"$T/tls.json" -o /dev/null
rm -rf "$T"
sleep 2
MSYS_NO_PATHCONV=1 docker exec "$N" sed -i 's/insecure_enabled: false/insecure_enabled: true/' /opt/adguardhome/conf/AdGuardHome.yaml
docker restart "$N" >/dev/null
i=0; until curl -fsS -o /dev/null -u $AUTH "http://127.0.0.1:$WP/control/status" 2>/dev/null; do
  i=$((i+1)); [ $i -lt 30 ] || { echo "web UI not up after restart" >&2; exit 1; }; sleep 1; done
echo "configured $N"
