<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sftp-refuse-the-first-login-in-csharp

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `deploy-with-retry.cs`, `verified.yml`, the XML documentation of the pinned packages, and `python3 Book/build/verify.py sftp-refuse-the-first-login-in-csharp` on 2026-12-04 with the `.rel/p23` pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100): 4 of 4 cases pass on windows.

## Findings

1. Fixed: "SSH File Transfer Protocol (SFTP)" used SSH before the Problem spelled it out, and "URL" was never spelled out (rubric 9).
2. Fixed: the Discussion said `FindEvents` throws `InvalidOperationException` without `RecordExchanges`. The package documentation says the record is needed, but no case shows the throw; the sentence now says only what `RecordExchanges` is for (rubric 4).
3. Fixed: "a login is refused whatever its password" read against `wrong-password`, where a wrong password is refused by the account check and never spends the rule. It now says a login that would have succeeded is refused (rubric 5).
4. Fixed: "`Curl.Api` has no retry option" had no case. Removed; the program's own loop is described as before (rubric 4).
5. Fixed: "`Curl.Api` does" try both methods is now "`Curl.Api` by default does". The earlier self-review dropped a case because `SshAuthenticationTypes.Password` did not stop the `keyboard-interactive` fallback. That is no longer so: a scratch copy of the program with `CurlSshOptions { AuthenticationTypes = SshAuthenticationTypes.Password }`, run as `one-attempt` on these pins, gave `try 1: LoginDenied`, one refused `password` login and exit 67. No case was added; the recipe's `Times = 2` is right for the default client. This is no longer a Curl finding.
6. Fixed: "the console twin" assumed the reader had the other recipe open (rubric 8).

No case was added or changed.
