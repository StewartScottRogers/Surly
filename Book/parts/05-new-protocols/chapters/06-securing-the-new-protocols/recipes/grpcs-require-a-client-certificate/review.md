<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpcs-require-a-client-certificate
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 12 of 13 cases pass; pem-elsewhere is for Linux and macOS and has not been run.
## Findings
1. Fixed: 'before the password is sent' was not shown and need not be true, since in TLS 1.3 a client can send before it learns of the refusal. The text now says the server never reads it.
2. Fixed: login-without-certificate passed on any failure. The login server now keeps a log, and a new case finds the reason in it.
3. Fixed: 'only the signature differs' was untrue, as the key and the issuer differ too.
4. Fixed: the log cases wait a second, so a slow server has written its line.
5. The log wording is surl's own text, not the TLS library's, but has been seen on Windows only.
