#!/bin/sh
printf 'From: alice@test.local\r\nTo: =?UTF-8?Q?j=C3=B6rg?= <jörg@test.local>\r\nSubject: utf8 smoke\r\n\r\nhallo jörg\r\n' > /tmp/h2utf8.eml
curl -v -sS --mail-from alice@test.local --mail-rcpt 'jörg@test.local' -u alice@test.local:secret -T /tmp/h2utf8.eml smtp://127.0.0.1:39387 2>&1 | grep -E '^[<>] |^\* (STARTTLS|SSL)|curl:'
echo "send exit=$?"
curl -sS -u 'jörg@test.local:secret' 'imap://127.0.0.1:39343/INBOX;UID=1'; echo "imap fetch exit=$?"
curl -sS -k --ssl-reqd -u alice@test.local:secret --mail-from alice@test.local --mail-rcpt alice@test.local -T /tmp/h2utf8.eml smtp://127.0.0.1:39387; echo "starttls send exit=$?"
curl -sS -k -u alice@test.local:secret --mail-from alice@test.local --mail-rcpt alice@test.local -T /tmp/h2utf8.eml smtps://127.0.0.1:39365; echo "smtps send exit=$?"
curl -sS -u alice@test.local:wrong --mail-from alice@test.local --mail-rcpt alice@test.local -T /tmp/h2utf8.eml smtp://127.0.0.1:39387; echo "wrongpw exit=$?"
