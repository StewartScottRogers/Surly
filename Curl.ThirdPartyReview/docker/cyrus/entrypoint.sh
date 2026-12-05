#!/bin/sh
# USERS: space separated user:password pairs (default "test:test alice:alicepw"), stored in sasldb so that
# CRAM-MD5, DIGEST-MD5, NTLM and SCRAM all work. A self-signed cert for STARTTLS/imaps/pop3s is made at start.
set -e
: "${USERS:=test:test alice:alicepw}"
REALM=mail.test.local
mkdir -p /run/cyrus/socket /run/cyrus/proc /run/cyrus/lock /etc/cyrus-tls
chown -R cyrus:mail /run/cyrus
openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj "/CN=$REALM" \
  -addext "subjectAltName=DNS:$REALM,DNS:localhost,IP:127.0.0.1" \
  -keyout /etc/cyrus-tls/key.pem -out /etc/cyrus-tls/cert.pem 2>/dev/null
chown -R cyrus:mail /etc/cyrus-tls && chmod 600 /etc/cyrus-tls/key.pem
rm -f /etc/sasldb2
for up in $USERS; do
  u=${up%%:*}; p=${up#*:}
  printf '%s' "$p" | saslpasswd2 -c -p -u "$REALM" -f /etc/sasldb2 "$u"
done
chown cyrus:mail /etc/sasldb2 && chmod 640 /etc/sasldb2
busybox syslogd -n -O /dev/stdout &
/usr/lib/cyrus/bin/master -C /etc/imapd.conf -M /etc/cyrus.conf &
MASTER=$!
for i in $(seq 1 30); do [ -S /run/cyrus/socket/lmtp ] && break; sleep 1; done
for up in $USERS; do
  u=${up%%:*}
  printf 'From: sender@test.local\r\nTo: %s@test.local\r\nSubject: hello %s\r\nDate: Wed, 02 Dec 2026 10:00:00 +0000\r\nMessage-ID: <hello-%s@test.local>\r\n\r\nhello from cyrus\r\n' "$u" "$u" "$u" \
    | su -s /bin/sh cyrus -c "/usr/lib/cyrus/bin/deliver -a $u $u" || echo "delivery to $u failed"
done
echo "cyrus ready"
wait $MASTER
