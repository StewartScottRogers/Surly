# docker-mailserver 17.0.0 — `mailserver/docker-mailserver:17.0.0`

Pulled image (🟢, `mailserver/docker-mailserver@sha256:95c253916e477c3dcd5caadf182978489f40cfdb29d694ca2bc6a0…`):
Postfix 3.10.13 (submission with AUTH via Dovecot SASL) + Dovecot 2.4.1 (IMAP, POP3) in one container, the common
production layout. `start.sh` makes a throw-away self-signed certificate (`SSL_TYPE=manual`) and the test account
`test@example.test` / `test123` (hash made with `doveadm pw` at start), then starts DMS as the image would.

Run (anti-spam, AV, DKIM, fail2ban off; ~40 s to "is up and running"):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-dms --hostname mail.example.test \
      -e SSL_TYPE=manual -e SSL_CERT_PATH=/tmp/dms-ssl/cert.pem -e SSL_KEY_PATH=/tmp/dms-ssl/key.pem -e ENABLE_POP3=1 \
      -e ENABLE_CLAMAV=0 -e ENABLE_SPAMASSASSIN=0 -e ENABLE_RSPAMD=0 -e ENABLE_AMAVIS=0 -e ENABLE_OPENDKIM=0 \
      -e ENABLE_OPENDMARC=0 -e ENABLE_POLICYD_SPF=0 -e ENABLE_FAIL2BAN=0 -e PERMIT_DOCKER=none \
      -v "<repo>/docker/docker-mailserver/start.sh:/start.sh:ro" --entrypoint sh \
      -p 127.0.0.1:<P>:25 -p …:143 -p …:110 -p …:587 -p …:993 -p …:465 -p …:995 mailserver/docker-mailserver:17.0.0 /start.sh

Smoke (2026-12-02, Git for Windows curl 8.22; WSL curl 8.18 for imaps AUTH=PLAIN):

    smtp://…:587 --ssl-reqd -k -u test@example.test:test123 … -T m.txt     -> 0, delivered by LMTP
    smtps://…:465 -k --login-options AUTH=LOGIN -u …                       -> 0
    587 with a wrong password                                              -> 67
    587 without --ssl-reqd                                                 -> 55 (530: AUTH only after STARTTLS)
    smtp://…:25 from x@remote.test to test@example.test                    -> 55 (RCPT 450: unknown sender domain)
    smtp://…:25 to someone@elsewhere.test                                  -> 55 (RCPT 554: relay denied)
    "imaps://…:993/INBOX?ALL" / "imap://…:143/INBOX;UID=1" --ssl-reqd      -> * SEARCH 1 2 / the message
    imap://…:143 without TLS                                               -> 67 (plaintext auth disabled)
    pop3s://…:995/ ; pop3://…:110/ --ssl-reqd                              -> "1 337 / 2 337"

Gotchas:
- DMS will not start without at least one account; `start.sh` writes `postfix-accounts.cf` before supervisord.
- Port 25 refuses senders whose domain does not resolve (450); use a resolvable sender or the submission ports.
- 1 GB image.
