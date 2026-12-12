<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-log-in-with-an-oauth-token
Verdict: accept with fixes
Checked against Book/REVIEW.md items 1 to 14, recipe.yml (13 cases), recipe.adoc and verified.yml (status verified, surl 0.1.18, curl 8.23.0, 2026-12-11, windows only: all 13 cases pass). I did not re-run verify.py; lint reports nothing for this recipe.

## Findings

1. Fitness (1 to 3): the Solution does what the Problem states, and the options are the simplest the two programs offer. No change.
2. Truth (4, 5): the Discussion said the token is "therefore a master key for every mailbox". No case tests that; the case shows only that bob with the token sees an empty INBOX (exit 78). Fixed: the sentence now restates the case and says the recipe did not test whether the token opens a mailbox holding another user's mail.
3. Truth (4): the Discussion said "`surl` warns when it is on" and "nothing about the token is revealed". Neither has a case. Fixed: both removed.
4. Truth (6): the raw cases use `-T` with a `telnet://` URL, which the Discussion never explained. Fixed: one paragraph says how the raw commands are sent.
5. Truth (7): the plain-port refusal did not say why it is the default. Fixed: a token in clear is a password in clear; `--allow-plaintext-auth` is named as the loosening, with its use (a client that cannot do TLS).
6. Reader (9): SMTP, CRAM-MD5 and OAuth were not spelled out. Fixed on first use.
7. Reader (14): the first three Discussion paragraphs ran to about 100 words each. Fixed: split into one-idea paragraphs of 60 words or fewer. No claim was added or dropped except as in findings 2 to 5.
8. Machine (12): recipe.yml `curl-options` lacked `--ssl-reqd`, which the starttls-is-encryption case uses. Fixed (metadata only; no case changed).
9. When not to use (13): the Problem names no alternative. The See Also entry for the CRAM-MD5 recipe now says when it applies (a token is not what you need). Acceptable; the author may prefer a sentence in the Discussion.
10. Left alone: the previous review's note that the bibliography lacks RFC 7628 (OAUTHBEARER) still stands; the recipe cites rfc6750 for bearer tokens only. Needs the author.
11. Left alone: verified on Windows only; the Linux and macOS results are not in verified.yml yet, so the recipe is not published until they are.
