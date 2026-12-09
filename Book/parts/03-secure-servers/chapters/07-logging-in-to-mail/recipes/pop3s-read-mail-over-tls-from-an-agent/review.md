<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: pop3s-read-mail-over-tls-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all four cases pass, 2026-12-09, windows only; I did not re-run verify.py).

1. Fixed (item 4): the Discussion said "A `pop3s` URL with no certificate is refused at start". No case supports it. Removed the sentence.
2. Fixed (item 5): "that is fine on a loopback test" was an unproved judgment. Removed.
3. Fixed (item 9): SMTP was never spelled out although `smtp://` and the protocol appear; now spelled out where the listener is first described. CRAM-MD5 was not expanded; now expanded on first use.
4. Open (item 7, needs the author): the Discussion says why `curl` exits 60 (a self-signed certificate, nobody trusted) but does not name the loosening option, `--insecure`, nor say why refusal is the default. Adding it needs a case that runs it; I did not add one. Satisfied by a fifth case, `insecure-skips-the-check`, and one sentence in the Discussion.
5. Open (item 5, minor): the closing paragraph on using an authority-signed certificate for other machines has no case. Either cite <<rfc5280>> for it or drop it.
6. Open (item 12, minor): the solution case's stdout pattern pins "1 \d+" for the maildrop listing, which is good; the login case does not state the TLS-before-login ordering beyond the `untrusted` case. Acceptable, since the `untrusted` case proves it by zero judged logins.
7. Fitness (items 1 to 3, 8, 10, 11): Problem and Solution match; title and first sentence are searchable; no "just", "simply" or exclamation marks; cross-references are pointers only. No finding.

The cases that were there are unchanged.
