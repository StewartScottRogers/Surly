#!/bin/sh
# Wrapper for mailserver/docker-mailserver:17.0.0. Makes a throw-away self-signed certificate (SSL_TYPE=manual) and
# the test account before DMS starts, so no key or password hash is stored anywhere.
# Test values only: user test@example.test, password test123.
set -e
mkdir -p /tmp/dms-ssl /tmp/docker-mailserver
if [ ! -f /tmp/dms-ssl/key.pem ]; then
  openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=mail.example.test" \
    -addext "subjectAltName=DNS:mail.example.test,DNS:localhost,IP:127.0.0.1" \
    -keyout /tmp/dms-ssl/key.pem -out /tmp/dms-ssl/cert.pem 2>/dev/null
fi
if [ ! -s /tmp/docker-mailserver/postfix-accounts.cf ]; then
  echo "test@example.test|$(doveadm pw -s SHA512-CRYPT -p "${TEST_PASSWORD:-test123}")" \
    > /tmp/docker-mailserver/postfix-accounts.cf
fi
exec /usr/bin/dumb-init -- supervisord -c /etc/supervisor/supervisord.conf
