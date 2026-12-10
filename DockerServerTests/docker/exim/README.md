# curlreview/exim:1

Exim 4.98.2 (`exim4-daemon-heavy=4.98.2-1+deb13u6`, Debian trixie, digest-pinned base): a fourth SMTP stack and the
only one here with **SMTP AUTH NTLM** (the `spa` authenticator). Authenticators: PLAIN, LOGIN, CRAM-MD5, NTLM.
Every message needs AUTH (`550 authentication required` otherwise); recipients must be users in `passwd`
(`test` / `test`, `alice` / `alicepw`), unknown local parts get 550 at RCPT. Mail is appended to `/var/mail/<user>`.

Ports: 25 (SMTP + STARTTLS), 587 (same), 465 (SMTPS). Self-signed certificate made at every start.
`docker logs` shows Exim's main/reject/panic logs (each accepted message logs `A=<authenticator>:<user>`).

Build: `docker build -t curlreview/exim:1 .`

Run: `docker run -d --name <id>-exim -p 127.0.0.1:<P>:25 -p 127.0.0.1:<Q>:465 -p 127.0.0.1:<R>:587 curlreview/exim:1`

Smoke (2026-12-02; `mail.txt` is a small RFC 5322 message):

    curl -sS -u test:test [--login-options AUTH=X] --mail-from sender@test.local --mail-rcpt test@test.local \
         -T mail.txt smtp://127.0.0.1:<P>/client.test.local

| `--login-options` | Git for Windows 8.22 | WSL 8.18 |
|---|---|---|
| none (picks CRAM-MD5 over TLS, PLAIN in clear) / `AUTH=PLAIN` / `LOGIN` / `CRAM-MD5` | rc 0, delivered | rc 0, delivered |
| `AUTH=NTLM` | `(94) An authentication function returned an error` | rc 0, log `A=ntlm:test` |
| `-u test:wrong` with `AUTH=NTLM` or `AUTH=CRAM-MD5` | | `(67)`, log `535 Incorrect authentication data` |
| no `-u` | | `(55)` (RCPT refused) |
| `--mail-rcpt nobody@test.local` | | `(55)` |
| `-k smtps://127.0.0.1:<Q>/...`, `-k --ssl-reqd smtp://127.0.0.1:<R>/...` | rc 0, log `X=TLS1.3` | rc 0 (also with AUTH=NTLM) |

Check delivery: `docker exec <id>-exim cat /var/mail/test`.

Gotchas:
- **Git for Windows curl's NTLM (SSPI) fails against Exim's `spa`**: `NTLM handshake failure (type-3 message):
  Status=0x80090302`. Exim's type-2 message has no target information, which Windows (NTLMv2 only) needs.
  **Use WSL curl as the NTLM reference.**
- Put a path in the URL (`smtp://host:port/client.test.local`): it is the EHLO name. Without one, curl appends the
  `-T` file name to the URL and sends `EHLO mail.txt`.
- Exim's taint checks: the mailbox file name comes from `lsearch,ret=key` on `passwd` (`$local_part_data`), not from
  `$local_part`.
