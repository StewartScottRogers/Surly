# boky/postfix:5.2.1-alpine (config only, image is pulled)

Postfix 3.11.7 that rejects `bad@test.local` at RCPT (`554 5.1.1`) and accepts other recipients, for
`--mail-rcpt-allowfails`. Accepted mail is discarded (no outbound relay, no MX lookups). Listens on 587 (no auth).

    docker run -d --name postfix -p 127.0.0.1:<P>:587 -v <this folder>/rcpt_access:/etc/postfix/rcpt_access:ro \
      -e ALLOWED_SENDER_DOMAINS=test.local \
      -e "POSTFIX_smtpd_recipient_restrictions=check_recipient_access texthash:/etc/postfix/rcpt_access, permit_mynetworks, reject" \
      -e POSTFIX_default_transport=discard -e POSTFIX_relay_transport=discard boky/postfix:5.2.1-alpine

Wait ~12 s for start. Note: an `inline:{...}` map in the env var does not parse; use the texthash file.

Smoke (mail.txt = a small RFC 5322 message):

    curl smtp://127.0.0.1:<P> --mail-from a@test.local --mail-rcpt good@test.local --mail-rcpt bad@test.local -T mail.txt
      -> curl: (55) RCPT failed: 554
    same + --mail-rcpt-allowfails -v
      -> < 554 5.1.1 <bad@test.local>: Recipient address rejected: rejected by smoke test ... < 250 2.0.0 Ok: queued ; exit 0
