# mox v0.0.17 — `r.xmox.nl/mox:v0.0.17`

Pulled image (🟢, `r.xmox.nl/mox@sha256:8889e7b48fdd5b0b07b51dd11a6d06536334ec442652f2ffb1e1df3a9d45074e`), run in
`localserve` mode (no config files, no DNS): a Go mail server with **IMAP4rev2** (RFC 9051) and IMAP4rev1, SASL
PLAIN, CRAM-MD5, SCRAM-SHA-1/256 and their `-PLUS` (channel-binding) variants, CONDSTORE/QRESYNC, NOTIFY, UIDONLY.
localserve makes the account `mox@localhost` / `moxmoxmox` (mox's published default) and a self-signed certificate
at first start. Ports are the usual ones + 1000.

Run:

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-mox --entrypoint /bin/mox \
      -p 127.0.0.1:<P>:1025 -p 127.0.0.1:<P>:1587 -p 127.0.0.1:<P>:1465 -p 127.0.0.1:<P>:1143 -p 127.0.0.1:<P>:1993 \
      r.xmox.nl/mox:v0.0.17 localserve -ip 0.0.0.0

(1025 smtp, 1587 submission, 1465 submissions, 1143 imap, 1993 imaps; 1080/1443 web UI if wanted.)

Smoke (2026-12-02, Git for Windows curl 8.22 and WSL curl 8.18):

    smtp://…:1587 --ssl-reqd -k -u mox@localhost:moxmoxmox … -T m.txt    -> 0 (also without TLS: localserve allows it)
    smtps://…:1465 -k -u …                                              -> 0; wrong password -> 67
    smtp://…:1025 --mail-rcpt permerror@localhost                       -> 55 (MAIL 550: "permerror" local part)
    imaps://…:1993/Inbox -T m.txt (APPEND)                              -> 0
    "imaps://…:1993/Inbox;UID=1" ; "imap://…:1143/Inbox;UID=1;SECTION=1" -> the message / its body
    Git curl picks AUTH CRAM-MD5 by itself; WSL --login-options AUTH=PLAIN -> 0
    --login-options AUTH=SCRAM-SHA-256 (WSL)                            -> 67 "Login denied" (C curl has no SCRAM)

Gotchas:
- **C curl has no SCRAM** (and no `-PLUS` channel binding): SCRAM and SCRAM-PLUS are testable for the port only.
- With `-ip 0.0.0.0`, mail submitted on 1587/1465 is queued and re-delivered to `0.0.0.0:1025`, where mox's own junk
  checks refuse it (451 "error processing", iprev fail); it never reaches the Inbox. Put test messages in with IMAP
  APPEND (`curl -T … imaps://…/Inbox`) instead. SMTP still proves AUTH, TLS and the reply codes.
- Mailbox is `Inbox` (mixed case), separator `/`.
- Local parts `temperror` / `permerror` force 4xx / 5xx replies (see `mox localserve -help`).
