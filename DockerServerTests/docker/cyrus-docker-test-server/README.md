# Cyrus test server — `ghcr.io/cyrusimap/cyrus-docker-test-server`

Pulled image (🟢, no version tag: pin
`ghcr.io/cyrusimap/cyrus-docker-test-server@sha256:41454bbd1501a1400f318b03d80cd49269ebf706b607182817d1677c1a923325`,
created 2026-11-13). The Cyrus project's own test container: Cyrus IMAPd **3.13.8-650-g373ea661b** (development
master; `curlreview/cyrus:1` is Debian's 3.10.2), Postfix submission relaying to an internal Mailpit, LMTP, ManageSieve,
JMAP/CalDAV/CardDAV over HTTP, and a user-admin web app. Users `user1` … `user5` exist at start and **any password is
accepted** (fakesaslauthd). Hierarchy separator `/` (unixhierarchysep).

Run:

    docker run -d --name <id>-cyrustest -p 127.0.0.1:<P>:8143 -p 127.0.0.1:<P>:8110 -p 127.0.0.1:<P>:8587 \
      -p 127.0.0.1:<P>:8080 -p 127.0.0.1:<P>:8001 -p 127.0.0.1:<P>:8024 -p 127.0.0.1:<P>:4190 \
      ghcr.io/cyrusimap/cyrus-docker-test-server@sha256:41454bbd1501a1400f318b03d80cd49269ebf706b607182817d1677c1a923325

(8143 imap, 8110 pop3, 8587 smtp, 8080 http/JMAP, 8001 admin web, 8024 lmtp, 4190 sieve; ready in ~20 s.)

Smoke (2026-12-02, Git for Windows curl 8.22):

    curl imap://…:8143/ -u user1:anything               -> LIST INBOX, Archive, Drafts, Sent, Spam, Trash
    curl imap://…:8143/ -u user1:x -X CAPABILITY        -> IMAP4rev1 IMAP4rev2 … URL-PARTIAL UIDBATCHES … LOGINDISABLED
    curl smtp://…:8587/m4 --mail-from a@example.com --mail-rcpt user1@example.com -T m.txt -> 0, delivered locally
    curl "imap://…:8143/INBOX?ALL" -u user1:x           -> * SEARCH 1
    curl "imap://…:8143/INBOX/;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)" -u user1:x -> Subject line
    curl imap://…:8143/ -u user1:x -X "CREATE INBOX/sub" ; EXAMINE INBOX/sub -> 0 EXISTS
    curl pop3://…:8110/ -u user1:x                      -> 1 686
    curl -u user1:x http://…:8080/.well-known/jmap     -> 301

What it adds over `curlreview/cyrus:1`: a current development Cyrus (IMAP4rev2, newer extensions), JMAP/CalDAV/CardDAV
on the same accounts, a `/` hierarchy separator (Debian's build uses `.`), and zero set-up. What it lacks: real
password checking (wrong passwords are accepted, so no 67 test), TLS, and NTLM/CRAM/DIGEST — keep `cyrus:1` for SASL.

Gotchas:
- `LOGINDISABLED` is advertised on plain 8143, but curl authenticates with `AUTHENTICATE PLAIN`, which works.
- Outbound mail goes to the internal Mailpit (web UI on container port 8025), never to the internet.
- 551 MB.
