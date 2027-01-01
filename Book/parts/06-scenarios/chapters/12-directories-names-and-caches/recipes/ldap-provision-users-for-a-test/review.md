<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ldap-provision-users-for-a-test

Verdict: accept

Checked against local builds on 2026-11-22 (not releases): surl 1.0.0 (Surl commit 5da5b3eaf), Curl port (Curl commit c84035f797), Surl.Api, Curl.Api, surl-mcp and curl-mcp of the same commits: 6 of 6 cases pass on windows.

## Findings

1. add_ldap_entries is all or none; reset_server empties a directory that started empty (search exit 39 after).
2. read_directory is read after wait_for_event store_changed for the last user (bounded).

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 5: "any login or none" overstated what the recipe tests; now "any name and password".
2. Wording: "`curl` runs `curl`" now names the tool. Item 14: split the long paragraphs.
