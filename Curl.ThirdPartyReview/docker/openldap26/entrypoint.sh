#!/bin/sh
# Env: LDAP_ADMIN_PASSWORD (default "admin", osixia's published default), HOST (cert CN, default localhost),
# DEBUG (slapd -d level, default 0 = no debug output but stay in foreground; use 256 for stats).
set -e
R=/etc/openldap/review
mkdir -p /run/openldap /var/lib/openldap/openldap-data /tls
if [ ! -f /tls/cert.pem ]; then
  openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=${HOST:-localhost}" \
    -addext "subjectAltName=DNS:${HOST:-localhost},DNS:localhost,IP:127.0.0.1" \
    -keyout /tls/key.pem -out /tls/cert.pem 2>/dev/null
fi
chown ldap:ldap /tls/key.pem 2>/dev/null || true
HASH=$(slappasswd -s "${LDAP_ADMIN_PASSWORD:-admin}")
sed "s#ROOTPW_PLACEHOLDER#$HASH#" $R/slapd.conf > /etc/openldap/slapd.conf
if [ ! -f /var/lib/openldap/openldap-data/data.mdb ]; then
  slapadd -f /etc/openldap/slapd.conf -l $R/seed.ldif
fi
chown -R ldap:ldap /var/lib/openldap /run/openldap
exec slapd -u ldap -g ldap -f /etc/openldap/slapd.conf -h "ldap:/// ldaps:///" -d "${DEBUG:-0}"
