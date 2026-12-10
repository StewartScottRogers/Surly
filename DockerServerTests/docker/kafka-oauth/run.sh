#!/bin/bash
# Entry point: fills the URLs into the configs, formats KRaft storage, starts Kafka.
# Env: KEYCLOAK_INTERNAL (e.g. http://keycloak:8080), KEYCLOAK_ISSUER_BASE (KC_HOSTNAME, e.g. http://127.0.0.1:39431),
#      REALM (default curlreview), EXTERNAL_PORT (host port mapped to 9094).
set -e
REALM=${REALM:-curlreview}
export LOG_DIR=${LOG_DIR:-/tmp/kafka-app-logs}   # /opt/kafka/logs does not exist and is not writable
ISSUER="$KEYCLOAK_ISSUER_BASE/realms/$REALM"
JWKS="$KEYCLOAK_INTERNAL/realms/$REALM/protocol/openid-connect/certs"
TOKEN="$KEYCLOAK_INTERNAL/realms/$REALM/protocol/openid-connect/token"
sed -e "s|ISSUER_URI|$ISSUER|g" -e "s|JWKS_URI|$JWKS|g" -e "s|EXTERNAL_PORT|${EXTERNAL_PORT:-9094}|g" /cfg/server.properties > /tmp/server.properties
sed -e "s|TOKEN_URI|$TOKEN|g" /cfg/client.properties > /tmp/client.properties
/opt/kafka/bin/kafka-storage.sh format -t "$(/opt/kafka/bin/kafka-storage.sh random-uuid)" -c /tmp/server.properties >/dev/null
exec /opt/kafka/bin/kafka-server-start.sh /tmp/server.properties
