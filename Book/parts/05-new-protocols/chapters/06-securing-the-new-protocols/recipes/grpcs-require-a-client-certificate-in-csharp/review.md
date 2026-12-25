<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpcs-require-a-client-certificate-in-csharp
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 7 cases pass.
## Findings
1. Fixed: 'the check is over before the first call' now says the server checks before it reads a call.
2. The log is a StringWriter read while the server may still write to it through TextWriter.Synchronized; the lock does not cover the read. Rare, and the same in other C# recipes that read the log. Open, for all of them together: a small writer that locks both sides.
