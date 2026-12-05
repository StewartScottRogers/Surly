# curlreview/opensmtpd:1

OpenSMTPD 7.8.0 (from 🟢 `wodby/opensmtpd:7.8.0-r19`,
`sha256:577c523d1fa18bd2ca41170db2e7ac2a07fd74ee2c25c6af026726f255976243`) with our own `smtpd.conf`: a third
independent SMTP implementation (OpenBSD's) next to Postfix and Exim. The upstream image is only an open relay and has
no openssl, so the build adds openssl and a local user `test`; `start.sh` makes a throw-away certificate and the
credentials table (`smtpctl encrypt`) at every start. Test values only: user `test`, password `test123`.

Listeners: 25 (STARTTLS offered, no AUTH, mail for `example.test` only), 587 (`tls-require` + AUTH), 465 (smtps + AUTH).
Mail for `test@example.test` lands in `/home/test/Maildir/new`.

Build: `docker build -t curlreview/opensmtpd:1 .`

Run: `docker run -d --name <id>-opensmtpd -p 127.0.0.1:<P25>:25 -p 127.0.0.1:<P587>:587 -p 127.0.0.1:<P465>:465 curlreview/opensmtpd:1`

Smoke (2026-12-02, Git for Windows curl 8.22 and WSL curl 8.18):

    smtp://…:<P25>/m4 --mail-from x@remote.test --mail-rcpt test@example.test -T m.txt   -> 0
    same with --ssl-reqd -k (STARTTLS)                                                    -> 0
    --mail-rcpt a@elsewhere.test (relay)                                                  -> 55 (RCPT 550)
    --mail-rcpt nouser@example.test                                                       -> 55 (RCPT 550)
    smtp://…:<P587>/m4 --ssl-reqd -k -u test:test123 …                                    -> 0
    same with -u test:bad                                                                 -> 67
    smtp://…:<P587> without --ssl-reqd                                                    -> 55 (MAIL 530)
    smtps://…:<P465>/m4 -k --login-options AUTH=LOGIN -u test:test123 …                   -> 0
    WSL: smtps … --mail-rcpt test@example.test --mail-rcpt nouser@example.test --mail-rcpt-allowfails -> 0
    docker exec <name> sh -c 'ls /home/test/Maildir/new | wc -l'                         -> one file per accepted mail

Gotchas:
- AUTH user names are local user names (`test`), not addresses.
- `smtpd.conf` action names must be quoted (`action "local" …`), or smtpd reports "syntax error".
