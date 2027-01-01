<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ldap-search-with-a-filter-and-scope
Verdict: accept with fixes
Checked against local builds on 2026-11-19 (not releases): surl 1.0.0 (Surl commit 763754785), Curl port 8.22.0 (Curl commit b9ca725077): 11 of 11 cases pass on windows.
## Findings
1. Searches are anonymous (`-u :` against `--allow-anonymous`), so the recipe does not need `--allow-plaintext-auth`; the existing recipe covers the password bind. `-u :` works on Windows; the `strict` server shows the refusal without the option.
2. Patterns allow the OpenLDAP extra blank line (`\n?` after each entry); only Windows was run here. Linux and macOS not checked: if OpenLDAP words the anonymous-bind refusal differently from "Inappropriate Authentication", case `anonymous-refused` needs `platforms:`, as the existing recipe's identical case did not.
3. The start-up warning of `--allow-anonymous` is cited to the README.
- Platform (2026-11-19, CI run 44662810792): anonymous-refused is [windows] (Inappropriate Authentication); new [linux, macos] case checks exit 38 LDAP: cannot bind. Prose states both.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 5, wrong claim: `--allow-anonymous` was said to let a search run with no login, but `curl` on Windows with no `-u` binds with Negotiate and exits 38 even then. The Discussion now says so, with the new cases `no-user-on-windows` and `empty-login-on-windows`.
2. AI.md: added `kill %1`. Item 14: split the long paragraphs.
3. The Linux and macOS cases were not run in this review (Windows only).
