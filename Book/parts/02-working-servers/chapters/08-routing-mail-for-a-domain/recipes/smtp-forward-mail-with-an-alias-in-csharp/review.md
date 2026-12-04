<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-forward-mail-with-an-alias-in-csharp
Verdict: accept with fixes
Checked against the pinned builds in `.rel/p23` (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100) on windows, 2026-12-04: `verify.py` 15 of 15 after the fixes, `lint.py` 0 findings, `build.py --only` for this recipe, `surl --manual` on the mail options, the Surl README and `Surl.Api` README, the pinned source of `MailDomainRouter` and `SmtpSession.DeliverAsync`, and scratch programs for `MailCatchAlls` and `AllowAnonymous`.

## Findings

The four findings of the earlier review are satisfied.

### Added cases

1. Added `catch-all-takes-the-typo` before `target-inside-the-domain`, with program mode `catch-all`: with `MailCatchAlls` `example.com=bob@example.com`, an alias for `support@` to `ann@` and the mistyped `anne@` starts, and one mail leaves one copy with Ann and one with Bob. It passes. No existing case was changed.

### Minor, fixed

2. Rubric item 7: `recipe.adoc` said the `--mail-alias` documentation names no option that allows any of the three mistakes. A reader would conclude that a target naming no mailbox is always refused, but `--mail-catch-all`, described in the same manual paragraph, makes such a target resolve to the catch-all. The sentence now covers only the alias that is also a mailbox, and two new sentences after the second mistake say what `MailCatchAlls` does, as case `catch-all-takes-the-typo` shows.
3. `forward-mail.cs`: added the mode `catch-all`, its header comment line, its alias and its `MailCatchAlls` entry. It prints the counts with no wait, on the same path as `stored`.

### Noted, not changed

4. `AllowAnonymous` also changes these results and the Discussion does not mention it. In a scratch program with it set, an alias with the target `anne@example.com` or `ann@elsewhere.org` started, and the form's, Ann's and Bob's mailboxes each listed the one message sent. A running server then answered mail to `x@elsewhere.org` `250`. The alias that is also a mailbox was still refused. The manual says "Under --allow-anonymous the domains are not applied". It is left out because a test with it set can no longer tell whose mailbox got a copy, so it is no way to meet this Problem.
