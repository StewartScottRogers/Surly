<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-diagnose-a-login-loop
Verdict: accept
Checked against local builds on 2026-11-22 (not releases): surl 1.0.0 (Surl v0.1.5, commit d64faa4bb), Curl port 8.22.0 (Curl commit 2145a49eae), surl-mcp 1.0.0, curl-mcp, dotnet 11.0.100, ModelContextProtocol.Core: 6 of 6 cases pass on windows.
## Findings
1. Wrong user and wrong password are refused alike by surl; the agent tells them apart only with its own list of accounts, which the Discussion says.
2. NTLM against a default server and a client with no -u leave no login_judged event; the exchanges (Authorization sent, WWW-Authenticate offered) tell them apart.
3. The loop is curl -f --retry 2 --retry-all-errors: three connections each ending 401. The record is read after polling exchange_started = exchange_ended (bounded, 10 s).

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4, wrong claim: the Discussion said a retried login answers the old challenge and then the new one. A trace with `curl -v` shows every login answers the first challenge, with a rising `nc`, as curl 8.23.0 does. The mechanism is removed here and the console recipe, which now has a case for it, is linked.
2. Item 9: NTLM was not spelled out.
3. Item 14: split the long paragraphs.
