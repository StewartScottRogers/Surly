#!/bin/sh
# Throw-away certificate and credentials table at every start. Test values only: user test, password test123.
set -e
mkdir -p /tmp/ssl && chmod 700 /tmp/ssl
openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=mail.example.test" \
  -addext "subjectAltName=DNS:mail.example.test,DNS:localhost,IP:127.0.0.1" \
  -keyout /tmp/ssl/key.pem -out /tmp/ssl/cert.pem 2>/dev/null
chmod 600 /tmp/ssl/key.pem
echo "test $(smtpctl encrypt "${TEST_PASSWORD:-test123}")" > /tmp/creds
chmod 640 /tmp/creds; chgrp _smtpd /tmp/creds 2>/dev/null || true
chmod 711 /var/spool/smtpd
smtpd -n -f /etc/smtpd/smtpd.conf
exec smtpd -dv -f /etc/smtpd/smtpd.conf
