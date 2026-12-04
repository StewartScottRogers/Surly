<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-forward-mail-with-an-alias-in-csharp
Verdict: send back
Checked against the pinned builds in `.rel/p23` (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100) on windows, 2026-12-03: `verify.py` 11 of 11 after the fixes, `lint.py` 0 findings, both stored copies probed whole with a scratch copy of the program, and `surl --manual` on `--mail-alias`. `build.py` was not run.

## Findings

### Needs the author lane

1. Case `to-field-kept` claims "Each copy is the message as sent". That is not true as worded: each stored copy begins with a `Return-Path` line and a `Received` line that the form did not send. The case also reads only Ann's copy. A port built from this claim would expect the wrong bytes. A reviewer may not change an existing case. To satisfy: reword the claim to what its command shows, for example "Ann's copy keeps the To field as sent; it still names the alias, support@example.com, and no line names ann@ or bob@", and leave the added lines to `trace-lines-added`.
2. Rubric items 2 and 3: the Problem and the Solution give the alias through `AdditionalArguments`, but `SurlServerOptions.MailAliases` is the same option as a property, as the `property` case shows. A reader with this problem does not ask for `AdditionalArguments`, and `surl-pass-any-option-through-in-process` says to prefer the property when there is one. To satisfy: make `MailAliases` the way the Problem and the Solution do it, and drop the `AdditionalArguments` spelling or keep it as the variant case; or state in the Discussion a reason to prefer it. Changing which spelling the default run uses changes what the existing cases exercise, so it was not done here.
3. Rubric item 7: the Discussion gives one reason ("before any mail could vanish") for all three start refusals and does not say whether any option loosens them. The `--mail-alias` paragraph of `surl --manual` names none. To satisfy: give the reason for each refusal and say that no option allows it.
4. "Deliveries happening in the order the mails were sent" carries the `one-copy-per-mailbox` argument and has no case or citation of its own. To satisfy: cite where `surl` promises the order, or add a wait that does not depend on it.

### Added cases

5. Added `trace-lines-added` after `to-field-kept`, with program mode `trace`: Bob's stored copy is `Return-Path` naming the envelope sender, then a `Received` line, then the message byte for byte as sent. It passes. Ann's copy had the same two lines when probed by hand.
6. Added `store-read-sets-no-seen`, with program mode `seen`: `ReadMessageAsync` leaves the `\Seen` flag unset, and an IMAP fetch as ann@ with Ann's password is accepted and sets it. The Discussion claimed the first with no case. The accepted login is also the control `alias-is-not-an-account` lacked: without it, error 67 could have meant that no IMAP login worked at all. It passes.

### Minor, fixed

7. `recipe.adoc`: "The stored copy is the message as the form sent it" and "The server adds nothing to say it was forwarded" were wrong or unproved. It now names the two added lines on Bob's copy, citing `rfc5321`; the second sentence is removed. "Exact bytes" is now "stored bytes".
8. `recipe.adoc`: "An option that suits the test but has no property of its own goes in `AdditionalArguments`" contradicted the next sentence, since `--mail-alias` has a property. Now: "`AdditionalArguments` takes `surl` options as they are typed". Finding 2 still stands.
9. `recipe.adoc`: spelled out Uniform Resource Locator (URL), `CRAM-MD5` and unique identifier (UID) on first use.
10. `recipe.adoc`: explained the `example.com` path on the `smtp://` URL, the name the client greets the server with. Cited `surl-readme` for the `CRAM-MD5` offer.
11. `recipe.adoc`: "deliveries happen in order" is now worded as something the program relies on (see finding 4).
12. `forward-mail.cs`: removed the unused variable `smtp`; moved the sent text into a function `Text` so `trace` can compare with it; added the function `Seen`, the two new modes and their header comment lines. The existing cases are unchanged and pass.

### Noted, not changed

13. `build.py` has to be run so `.generated/` picks up the program, the two new cases and the prose. The Checked claims table does not yet list `trace-lines-added`.
14. `verified.yml` in this folder shows as untracked in git.
