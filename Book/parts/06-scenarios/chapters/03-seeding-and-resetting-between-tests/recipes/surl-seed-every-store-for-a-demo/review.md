<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-seed-every-store-for-a-demo

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. "For the next MQTT subscriber" had no case; now says it is kept as the retained message.
2. Item 14: split long paragraphs.
3. Note: the LDIF refusal says "a parent DN that is not in the file" although a parent already in the directory is accepted (Surl wording).

## Earlier review

Verdict: accept
Checked against local builds on 2026-11-20 (not releases): surl 1.0.0 (Surl commit 9ad60d80c), Curl port 8.22.0 (Curl commit 7d167fa10a), surl-mcp 1.0.0, curl-mcp 0.1.0.0, dotnet 11.0.100, ModelContextProtocol.Core 2.2.0: 5 of 5 cases pass on windows.
### Findings
1. Program finding (wording, fixed in Surl BL-1484): add_ldap_entries refusal text now reads 'The LDIF was refused'.
2. Redis, LDAP and MQTT clients are shown refused without a login rather than logged in; the demo's logins are other recipes' subject (linked).
Re-pinned to Surl a423807a5d / Curl 0680b97577: the LDIF refusal reads 'The LDIF was refused' (Surl BL-1484).
