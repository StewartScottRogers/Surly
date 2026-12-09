<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: pop3s-read-mail-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, with recipe.yml, recipe.adoc and verified.yml read in full (verified 2026-12-09, surl 0.1.18, curl 8.23.0, windows only). verify.py was not re-run.

1. Fixed (minor, item 9): "SMTP" was used in the Discussion without being spelled out. It now reads "Simple Mail Transfer Protocol (SMTP)" on first use.
2. Fixed (minor, item 9): "`STLS` upgrade" was unexplained. It now reads "an upgrade to TLS by the `STLS` command".
3. Item 7, left for the author: the Discussion says why curl refuses the self-signed certificate but not which loosening option changes it (curl `-k`/`--insecure`). The recipe has no case for it, so the Discussion must not claim it as is. Satisfied by either a case using `-k` (expect exit 0 and the listing) with a sentence in the Discussion saying it skips the check and why `--cacert` is better, or a deliberate decision to leave it out.
4. Item 5: the claim that curl exits 60 "before it sends the password" (case `untrusted-without-cacert` and the Discussion) is not proven by the test, which checks only exit 60, empty stdout and the error line. Satisfied by saying "refuses the connection and exits 60", or by a server-side assertion if the schema ever allows one. The case claim was not changed.
5. Items 4 and 5: the last paragraph (a certificate from a trusted authority needs no `--cacert`) has no case and no citation. Satisfied by citing `rfc5280` or `curl-readme` there, or by cutting the paragraph. The same applies to "a mailbox starts empty", which the seed step implies but no case shows.
6. Items 1 to 3, 6, 8, 10 to 12: no findings. The Solution solves the stated Problem. The options used (`--mail-domain`, `--mailbox`, `--cert`, `--key`, `--cacert`, `--crlf`, `-u`, `--mail-from`, `--mail-rcpt`, `-T`, `-s`, `-S`) are all explained, and the SMTP seed is needed because a mailbox starts empty. Case ids are specific, the exit codes (0, 58, 60, 67) each have a case, and the voice is plain with no exclamation marks, "simply" or "just".
