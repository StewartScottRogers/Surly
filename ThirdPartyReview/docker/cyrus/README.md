# curlreview/cyrus:1

Cyrus IMAP 3.10.2 (`cyrus-imapd` / `cyrus-pop3d` `3.10.2-1+deb13u2`) with Cyrus SASL 2.1.28 (`sasl2-bin`,
`libsasl2-modules` `2.1.28+dfsg1-9`) on Debian trixie (digest-pinned): a third IMAP/POP3 stack, and the only one here
that offers **AUTH NTLM** (Dovecot removed it in 2.3.13). Mechanisms: PLAIN LOGIN CRAM-MD5 DIGEST-MD5 NTLM
SCRAM-SHA-1 SCRAM-SHA-256, all from sasldb (`/etc/sasldb2`, realm `mail.test.local`).

Ports: 143 IMAP (STARTTLS), 993 IMAPS, 110 POP3 (STLS), 995 POP3S. Self-signed certificate made at every start.
Users (env `USERS`, default `test:test alice:alicepw`); each INBOX gets one message at start
(`Subject: hello <user>`, body `hello from cyrus`). Logs (syslog via busybox) go to `docker logs`.

Build: `docker build -t curlreview/cyrus:1 .`

Run: `docker run -d --name <id>-cyrus -p 127.0.0.1:<P>:143 -p 127.0.0.1:<Q>:993 -p 127.0.0.1:<R>:110 -p 127.0.0.1:<S>:995 curlreview/cyrus:1`
(ready when the log says `cyrus ready`, ~5 s)

Smoke (2026-12-02):

| Command | Git for Windows 8.22 | WSL 8.18 |
|---|---|---|
| `curl -sS -u test:test "imap://127.0.0.1:<P>/INBOX/;UID=1"` (and `pop3://127.0.0.1:<R>/1`) | hello from cyrus | hello from cyrus |
| same with `--login-options AUTH=PLAIN`, `LOGIN`, `CRAM-MD5`, `DIGEST-MD5` | hello from cyrus | hello from cyrus |
| same with `--login-options AUTH=NTLM` | `(94) An authentication function returned an error` | hello from cyrus (log: `test NTLM User logged in`) |
| same with `--login-options AUTH=SCRAM-SHA-1` / `SCRAM-SHA-256` | `(67) Login denied` | `(67) Login denied` |
| `-u test:wrong --login-options AUTH=NTLM` / `AUTH=CRAM-MD5` | | `(67) Login denied` |
| `-k "imaps://127.0.0.1:<Q>/INBOX/;UID=1"`, `-k "pop3s://127.0.0.1:<S>/1"` | hello from cyrus | |
| `-k --ssl-reqd` on imap:// and pop3:// (STARTTLS / STLS) | hello from cyrus | hello from cyrus (with AUTH=NTLM) |

Gotchas:
- **Git for Windows curl's NTLM (SSPI) fails against Cyrus SASL**: `NTLM handshake failure (type-3 message):
  Status=0x80090302`. Cyrus's type-2 message has no target information, so Windows (NTLMv2 only) cannot answer it;
  `sasl_ntlm_v2: yes` does not help. **Use WSL curl as the NTLM reference** (its own NTLM code works).
- Neither reference curl implements SCRAM; the server offers it, so `AUTH=SCRAM-*` with C curl is `(67)`. The
  SCRAM mechanisms are there for the port only (no reference comparison possible).
- Cyrus 3.10 does not offer STARTTLS unless `allowstarttls: yes` (set in `imapd.conf`).
- Mailbox names use `.` as the hierarchy separator (`unixhierarchysep: no`).
