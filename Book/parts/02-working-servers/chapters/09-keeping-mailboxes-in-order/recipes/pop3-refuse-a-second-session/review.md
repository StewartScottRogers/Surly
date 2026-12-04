<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: pop3-refuse-a-second-session

Verdict: accept with fixes

Checked on 2026-12-03 against surl 0.1.16 and curl 8.22.0 (pins in `.rel/p23`) on Windows: `verify.py` (4 of 4 cases pass), `lint.py` (0 findings), Surl's README, ADR-0050 and ADR-0053 at the pinned source, and a separate hand run of the seed and script, twice, plus a first client killed in mid-download.

## Findings

All are minor and fixed in `recipe.adoc`. No case was changed or added.

1. Fixed: the Discussion said the seed retries "since delivery is asynchronous". No case showed it, and ADR-0053 says `surl` answers `250` only once the store has accepted the message. The claim is gone; the retry options are described as what they do if the `LIST 1` check fails.
2. Fixed: the Discussion said the lock lasts "until that client sends `QUIT`". ADR-0050 decision 4 releases it when the session ends however it ends, and in the hand run a new login succeeded after the first client was killed without `QUIT`. It now says the lock lasts as long as the session.
3. Fixed: Portable Operating System Interface (POSIX), Uniform Resource Locator (URL) and CRAM-MD5 (which the checked claims show) are now spelled out.
4. Fixed: `-o` on the seed's `LIST 1`, `-u` for Ann's logins and the file `again.eml` are now mentioned.
5. Fixed: "Before the cases" is now "Before the script runs", since a reader has not yet met any cases.
6. Noted, no change: the first session stays open because of `--limit-rate 100` on a 699-octet message (the script took about 6 seconds). If the log never shows the maildrop opened, the script carries on after ten seconds and the solution case fails on its output.
