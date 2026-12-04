# Apache James 3.9.1 (memory) — `apache/james:memory-3.9.1`

Pulled image (🟢, `apache/james@sha256:093b35e8e11ab63b379799d42cf4a1b095ba43f49da28de5c729c9e848b52e8e`), started
through `start.sh`: a Java mail server, the fourth IMAP/SMTP stack (besides Dovecot, Stalwart, GreenMail, Cyrus).
IMAP4rev1 with many extensions, SMTP submission with AUTH, POP3.

`start.sh` exists because the image ships **no TLS keystore** and dies at start (`NoSuchFileException:
/root/conf/keystore`). It makes a throw-away self-signed PKCS12 keystore at every start (password `james72laBalle`
= the image's published default) and switches POP3 on (disabled in the image). `setup.sh` adds the test user
`test@localhost` / `test123` through WebAdmin.

Run:

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-james -v "<repo>/docker/james/start.sh:/start.sh:ro" --entrypoint sh \
      -p 127.0.0.1:<P25>:25 -p 127.0.0.1:<P143>:143 -p 127.0.0.1:<P110>:110 -p 127.0.0.1:<P587>:587 \
      -p 127.0.0.1:<P993>:993 -p 127.0.0.1:<P465>:465 -p 127.0.0.1:<P8000>:8000 apache/james:memory-3.9.1 /start.sh
    # wait ~25 s for "JAMES server started"
    sh setup.sh <id>-james <P8000>          -> domain 204 / user 204

Smoke (2026-12-02, Git for Windows curl 8.22 and WSL curl 8.18):

    curl smtp://…:<P587>/m4 --ssl-reqd -k -u test@localhost:test123 --mail-from test@localhost --mail-rcpt test@localhost -T m.txt  -> 0
    curl smtps://…:<P465>/m4 -k -u … (PLAIN, and --login-options AUTH=LOGIN)                                           -> 0
    same with a wrong password                                                                                          -> 67
    smtp://…:<P587> without --ssl-reqd                                                                                  -> 55 (530: AUTH only after TLS)
    smtp://…:<P25> unauthenticated                                                                                      -> 55 (530)
    curl "imaps://…:<P993>/INBOX;UID=1" -k -u test@localhost:test123                                                   -> message with Received: ... ESMTPSA
    curl "imap://…:<P143>/INBOX?ALL" --ssl-reqd -k -u …                                                                -> * SEARCH 1 2
    curl imap://…:<P143>/INBOX -u … (no TLS)                                                                           -> 67 (plainAuthDisallowed)
    curl pop3://…:<P110>/ -u test@localhost:test123                                                                    -> 67 (see gotcha)

Gotchas:
- **The From: header must match the authenticated user**, or James answers `503 5.7.1 Incorrect Authentication for
  Specified Email Address` after DATA; curl then exits 8 ("Weird server reply").
- Port 25 only accepts mail from 127.0.0.0/8 without AUTH; Docker NAT makes every client 172.17.0.1, so use 587/465.
- **POP3: no reference curl can log in.** James's greeting carries an APOP timestamp, curl always prefers APOP when
  it sees one, James answers `-ERR` (it stores hashed passwords), and curl has no way to force USER/PASS
  (`--login-options AUTH=PLAIN` → "Login denied"). Useful only as an APOP-failure case.
- James answers `AUTH PLAIN` (no initial response) with `334 VXNlcm5hbWU6` ("Username:"), not an empty `334`; curl
  copes.
- WebAdmin needs the random password James prints at each start (`Generated WebAdmin password: …`); `setup.sh` reads
  it from `docker logs`. User creation needs `Content-Type: application/json`.
- 679 MB.
