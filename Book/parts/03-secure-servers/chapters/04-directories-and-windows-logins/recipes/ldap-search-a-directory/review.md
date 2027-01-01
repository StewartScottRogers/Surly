<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ldap-search-a-directory
Verdict: accept with fixes
Checked against local builds on 2026-11-18 (not releases): surl 1.0.0 (Surl commit a0236e175), Curl port 8.22.0 (Curl commit f4b30d981f): 11 of 11 cases pass on windows.
## Findings
1. Truth (4, 7): the default refusal (`confidentialityRequired`, exit 38) is a case against a second `surl` with no `--directory` (two `surl` cannot lock one data directory; the first draft tried and the second server never started). The prose names that second command under the Solution, since the generated listing shows only the server the solution talks to.
2. Platform: `curl` on Windows does LDAP through `WinLDAP` and always binds before a search. The Surl README's "every search but the root DSE's needs a bind" could not be shown as "the root DSE with no login": `-u :` sends an anonymous simple bind, refused `inappropriateAuthentication` (exit 38), and no `-u` binds Negotiate as the Windows user, refused `Authentication Method Not Supported` (exit 38). Both are cases, and the root DSE is read after a password bind. The "needs no bind" half is cited, not cased.
3. Platform: cases 9 and 10 (anonymous bind, no `-u`) and the exact error wording are `WinLDAP`'s; on Linux and macOS the Curl port's LDAP client will word them differently and may bind differently. Verify there before publishing; split or drop those two cases if they differ.
4. Truth (5): the start-up warning for `--allow-plaintext-auth` is cited to <<surl-readme>>, not cased (verify cannot read a server's log).
5. Reader: LDIF, DN, DSE and LDAP are spelled out on first use; the curl output format (tab-indented attributes, blank line after each) is shown verbatim in the Solution.
6. Updated 2026-11-19: CI on Linux and macOS (OpenLDAP under the Curl port) failed 6 cases on layout and wording, not behaviour. The Solution keeps the exact `WinLDAP` output, marked `platforms: [windows]`, with a twin `solution-on-linux-and-macos` holding the OpenLDAP output (one more blank line per entry); the other output cases match either layout (`\n\n\n?`, `DN: ?`); `missing-base` reads the error line case-insensitively via `2>&1`. Discussion says the layout is the library's. The bind cases (9, 10, wrong password, strict) passed everywhere, so finding 3 is settled and the "no `-u`" claim and prose no longer say Windows only. Program finding (to confirm): on Linux, no `-u` gets `Authentication Method Not Supported`, so the port does not send the anonymous simple bind upstream's OpenLDAP backend sends; and the root DSE prints `DN:` with no space where upstream writes `DN: `.
- Platform (2026-11-19, CI run 44662810792): wrong-password, strict-refuses-clear-password, anonymous-bind-refused, no-user-binds-as-windows read WinLDAP's result text: now [windows]; four [linux, macos] cases check OpenLDAP's exit 67 Login denied and exit 38 LDAP: cannot bind. Prose states both.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 5, wrong claim: "every bind the server refuses here exits 38"; on Linux and macOS a wrong password exits 67. Now limited to the refusals in that paragraph.
2. Item 14: split the long paragraphs.
3. The Linux and macOS cases were not run in this review (Windows only).
