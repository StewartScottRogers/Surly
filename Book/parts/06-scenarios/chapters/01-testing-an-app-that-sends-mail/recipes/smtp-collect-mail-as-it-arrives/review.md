<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-collect-mail-as-it-arrives
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `collect-mail.cs`, `verified.yml`, the `Surl.Api` 0.1.16 XML documentation (`OnEvent`, `ReadMessageAsync`, `StartAsync`, `MailCatchAlls`), and a fresh `verify.py` run on Windows with the `.rel/p23` pins (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8, dotnet 11.0.100): 3 of 3 cases pass, `lint.py` reports 0 findings, and the recipe renders.

## Findings

1. Fixed: the Discussion said `curl`'s engine logs in with `CRAM-MD5`, which never sends the password. No case here observes the mechanism, and the acronym was not spelled out. Replaced with what the solution case shows: the program sets no loosening option, and the server's defaults take the app's login and mail.
2. Fixed: the `/example.com` path of the SMTP URL was not explained. Added that it is the name the client gives in `EHLO`, citing `curl-manual`. No case in this recipe observes it; other recipes in the book have a case for it with the `curl` program.
3. Fixed: URL was not spelled out on first use.
4. Fixed: added `curl-manual` to `references` in `recipe.yml`, for finding 2. No case was changed or added.
5. No change: the Discussion's statements on `OnEvent` (from then on, stopped by disposing, off the serving path, one at a time) and `ReadMessageAsync` (sets no flag) match the package's XML documentation. A callback slower than the events loses the oldest; with at most three deliveries here, that does not arise.
6. No change: mail to an unknown address is discarded rather than refused. `MailCatchAlls` (`--mail-catch-all`) would deliver it to a named mailbox; the recipe does not need it and has no case for it, so the Discussion does not mention it.
