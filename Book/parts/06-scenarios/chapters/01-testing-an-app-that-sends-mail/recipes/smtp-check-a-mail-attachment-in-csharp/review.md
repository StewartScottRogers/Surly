<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-check-a-mail-attachment-in-csharp
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `check-attachment.cs`, `verified.yml`, and a fresh run of `verify.py` on 2026-12-05 on windows with the `.rel/p23` pins (dotnet 11.0.100, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8): verified, 4 of 4 cases pass. `lint.py` after the fixes: 0 findings. A temporary copy of the program, outside the repository, was used to look at what the cases do not print.

## Findings
1. Fixed: URL was not spelled out on first use. It now reads "Uniform Resource Locator (URL)".
2. Fixed: "the note as part 1" had no case; the program never fetches part 1. The words are removed. (The probe did find the note in part 1.)
3. No change: "without TLS `surl` offers only `CRAM-MD5`" is in the claim of `smtpclient-needs-plaintext`, but that case prints only the refusal. The probe's `EHLO` with `AllowPlaintextAuthentication` off answered `250 AUTH CRAM-MD5`, so the statement is true.
4. No change: "both fetches succeed with empty bodies" for mail with no attachment holds. In the probe, a missing message threw `CurlException: Remote file not found` and a wrong password threw `CurlException: Login denied`, so an empty body is not a hidden failure.
5. No change: `smtpclient-needs-plaintext` checks .NET's own exception text exactly; a new .NET version may change it.

No cases were added or changed.
