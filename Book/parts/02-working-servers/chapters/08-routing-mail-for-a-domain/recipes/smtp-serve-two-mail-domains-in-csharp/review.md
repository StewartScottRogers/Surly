<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-serve-two-mail-domains-in-csharp
Verdict: accept with fixes
Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (the .rel/p23 pins), dotnet 11.0.100, on 2026-12-03: after the fixes, lint reports 0 findings, 9 of 9 cases pass on windows, and the book builds. Linux and macOS were not run.
## Findings
All fixed by the reviewer.

1. The two refused-login cases had no successful login beside them, so they would also pass if every IMAP login failed. Added a missing case, `right-password` (`ann@two.test` with its own password; the search of its empty INBOX answers `* SEARCH`), a `right-password` mode in `serve-brands.cs`, and a clause in the Discussion.
2. Rubric 7: the Discussion called the third-domain refusal the default and named no option that loosens it. Added a missing case, `allow-anonymous` (a send with no login to `ann@three.test` is answered `250`), and for it, in `serve-brands.cs`, an `anonymous` mode, a line setting `options.AllowAnonymous` for that mode only, and a `login` parameter on `Send`. Added two Discussion sentences naming `AllowAnonymous` and `--allow-anonymous`.
3. Rubric 5: "A server that took mail for any domain would be an open relay" had no case or citation. Replaced with "Once domains are named, refusing the rest is the default."
4. Rubric 5: "so a sender cannot use the server to learn which addresses exist" claimed more than the `unknown-in-domain` case shows. It now reads "so the reply does not tell the sender that there is no such mailbox", as the console recipe does.
5. Rubric 9: URL and SMTP were not spelled out. Both now are, and the IMAP expansion moved up to its first use in the Discussion.

The seven cases that were there are unchanged. `verified.yml` was rewritten by `verify.py`.
