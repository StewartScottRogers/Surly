<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-stop-a-client-hammering-a-refused-login-from-an-agent

Verdict: accept

Checked against local builds on 2026-11-20 (not releases): surl 1.0.0 (Surl commit 9ad60d80c), Curl port 8.22.0 (Curl commit 7d167fa10a), Surl.Api 1.0.0, Curl.Api 0.2.0, surl-mcp 1.0.0, curl-mcp 0.1.0.0: 4 of 4 cases pass on windows.

## Findings

1. curl-mcp's curl tool runs the real retry options; get_events gives the count. remove_fault shows the same client logging in once the rule is gone.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4, wrong claim: the same explanation of the two logins per retry; removed, with a link to the console recipe.
2. Item 5, wrong claim: `curl-mcp`'s `curl` tool runs in process, so each call is not its own process.
3. Item 14: split the long paragraphs.
