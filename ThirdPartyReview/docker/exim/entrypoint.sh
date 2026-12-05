#!/bin/sh
# Self-signed certificate made at every start; exim runs in the foreground; its main/reject/panic logs are tailed
# to stdout. Delivered mail: /var/mail/<user> (docker exec <ctr> cat /var/mail/test).
set -e
mkdir -p /etc/exim-tls /var/log/exim4 /var/mail
openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=mail.test.local" \
  -addext "subjectAltName=DNS:mail.test.local,DNS:localhost,IP:127.0.0.1" \
  -keyout /etc/exim-tls/key.pem -out /etc/exim-tls/cert.pem 2>/dev/null
chown -R Debian-exim /etc/exim-tls && chmod 600 /etc/exim-tls/key.pem
chown Debian-exim:adm /var/log/exim4 && chmod 2775 /var/mail && chgrp mail /var/mail
touch /var/log/exim4/mainlog /var/log/exim4/rejectlog /var/log/exim4/paniclog
chown Debian-exim:adm /var/log/exim4/*
tail -F /var/log/exim4/mainlog /var/log/exim4/rejectlog /var/log/exim4/paniclog &
exim4 -bV | grep -i -E '^Exim version|^Authenticators'
exec exim4 -bdf -q1m
