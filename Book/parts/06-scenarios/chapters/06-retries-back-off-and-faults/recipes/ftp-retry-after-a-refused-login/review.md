<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-retry-after-a-refused-login

Verdict: accept with fixes

Checked against surl 0.1.16 and curl 8.22.0 (`.rel/p23`) on windows, 2026-12-05: `verify.py` passes 16 of 16 cases (the 12 that were there and 4 added here), `lint.py` reports 0 findings, `build.py` builds. The server replies were also read with `curl -v` against throwaway servers.

## Findings

All fixed by the reviewer. None of the 12 original cases was changed.

1. Added case `wrong-password-reply`: the Discussion said a wrong password gets "the same 530", but `wrong-password-stays-refused` checks only the exit code and retry count.
2. Added case `plaintext-refused-reply`: the reply without `--allow-plaintext-auth` is `530 Login needs TLS first: send AUTH TLS`, a different text from the rule's, and no case showed it. The Discussion now quotes it, spells out Transport Layer Security (TLS), says why the refusal is the default, and no longer says the login is refused "unread", which no case shows.
3. Added case `password-not-logged`: `password-withheld` counts `PASS ****` but does not show that `s3cret` is absent from the log.
4. Added case `warns-on-plaintext`: the Discussion says each loosening option writes a warning, and only the fault rule's warning had a case.
5. The Discussion now says what the 3 in `--retry 3` does here.
6. "`-v` logs every command and reply and every login judged" claimed more than the cases show; "every" removed.
7. "A login refused by the rule looks like any refused login" compared two log entries that no case compares; it now says only that no line says the rule refused the login.
8. The paragraph on `--retry-all-errors` had "So is a password over plain `ftp://`" after a sentence it did not follow from; reordered.

## Not shown by a case

* That `curl` retries a `4xx` FTP reply, a timeout and some HTTP statuses is cited from the curl manual.

## Note on the commit

Commit `8a0aefd5` ("Factory: review shift 2 of the loop") was made while this review was running and took in an unfinished state of these fixes: `password-not-logged` and `warns-on-plaintext` had a broken `stdout` string and fail at that commit. The working tree is correct and needs committing.
