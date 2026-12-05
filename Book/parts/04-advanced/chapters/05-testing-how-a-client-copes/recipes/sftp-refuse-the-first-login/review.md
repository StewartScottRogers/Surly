<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sftp-refuse-the-first-login
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the `--fault` entry of `surl --manual`, and the pinned release programs in `.rel/p23` (surl 0.1.16, curl 8.22.0 from Curl v0.4.0-preview.8) on Windows on 2026-12-04. The six original cases passed before the fixes; all seven pass after them. Lint reports 0 findings and the build succeeds. A hand run of the Solution server with `-v` showed the password and keyboard-interactive logins both refused on the first connection and the password login accepted on the second. Linux and macOS were not run.

## Findings

1. Fixed: the Discussion said `surl` warns about its fault rules, but no case checked it. Added the missing case `server-warns-of-the-fault-rule`, which finds the warning in `once.log`. The existing cases are unchanged.
2. Fixed: "warns on every start" is now "warns at start", since one case cannot show "every".
3. Fixed: the second sentence of the Problem now says the server is wanted to test the script's retry, so a reader or a machine can tell this recipe is about making a test server.
4. Fixed: "URL" is now spelled out as Uniform Resource Locator on first use.
5. Fixed: "HTTP" in See Also is now spelled out as Hypertext Transfer Protocol.
