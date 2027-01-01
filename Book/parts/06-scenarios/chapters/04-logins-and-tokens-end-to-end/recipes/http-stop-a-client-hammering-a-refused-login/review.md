<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-stop-a-client-hammering-a-refused-login

Verdict: accept

Checked against local builds on 2026-11-20 (not releases): surl 1.0.0 (Surl commit 9ad60d80c), Curl port 8.22.0 (Curl commit 7d167fa10a), Surl.Api 1.0.0, Curl.Api 0.2.0, surl-mcp 1.0.0, curl-mcp 0.1.0.0: 6 of 6 cases pass on windows.

## Findings

1. The refusal is `--fault refuse-login;account=app`; the count of tries is read from the server's verbose log (`grep -c`), one server and log per client so counts do not mix.
2. `--retry-delay 1` is there only to keep the hammering case short (the Discussion says so).

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4, wrong claim: a retry does not answer "the new" challenge. Every login answers the first challenge with a rising `nc`, as curl 8.23.0 does. Rewritten, with the new cases `hammering-again-traced` and `every-login-answers-the-first-challenge`.
2. Rendering: a paragraph began with a space, which AsciiDoc sets as a literal block. Fixed.
3. Item 14: split the long paragraphs.

Follow-up, 2027-01-01 (Surly Cookbook Author): verify run 53115466854 showed item 1 holds on Windows only. On Linux the original curl 8.24.0 and Curl both count nc 1, 1, 2, 1, 2, 1, 2. The prose no longer names the count, and two cases now check eight requests and seven logins.
