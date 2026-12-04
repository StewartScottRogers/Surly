<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-forward-mail-with-an-alias
Verdict: send back
Checked against the pinned builds in `.rel/p23` (surl 0.1.16, Surl d865bc0e1; curl 0.4.0-preview.8, which reports 8.22.0, Curl e3ec942795) on windows, 2026-12-03: `verify.py` 8 of 8 before the fixes and 9 of 9 after, `lint.py` 0 findings, the stored messages and the three start refusals probed by hand, and `surl --manual` on `--mail-alias`. `build.py` was not run.

## Findings

### Needs the author lane

1. Case `to-field-kept` claims "Each copy is the message as sent" and "no header names Ann or Bob". The first is not true as worded: each stored copy begins with a `Return-Path` line and a `Received` line that the form did not send. The case fetches only Ann's `To` field, so it proves neither "each copy" nor "no header". A port built from this claim would store the wrong bytes. A reviewer may not change an existing case. To satisfy: reword the claim to what its command shows, for example "Ann's copy keeps the To field as sent; it still names the alias, support@example.com", and leave the rest to the added case `trace-lines-added`. Then rebuild, so the Checked claims table matches.

### Added case

2. Added `trace-lines-added` after `to-field-kept`: Bob's whole stored copy is `Return-Path` naming the sender, `Received` added by `surl`, then the sent header and body unchanged, with no line naming Ann or Bob. It passes. Ann's copy had the same lines when probed by hand, but no case fetches it whole.

### Minor, fixed in `recipe.adoc`

3. "Pointed at port `8025`" was wrong: the Solution's SMTP listener is on `8080`. Changed to `8080`.
4. Simple Mail Transfer Protocol (SMTP) and Uniform Resource Locator (URL) were never spelled out. Both now are, on first use in the prose.
5. "The form mails `support@` before the cases run" was test-harness wording, and so was "the second `seed` line". The reader sees neither cases nor a seed at that point. Both now describe the Solution's commands.
6. The `/example.com` path on the `smtp://` URL was not explained. Added: it is the name `curl` greets the server with. The `Received` line in the new case shows it (`from example.com`).
7. "The IMAP checks are searches by subject" was true only of the Solution; other checks use `ALL` or fetch by UID. Narrowed to the Solution. Removed "Delivery is asynchronous", which has no case; the sentence now says only that the second command does not assume arrival.
8. "The stored copy is the message the form sent" now names the two added lines, citing `rfc5321`. "No header names Ann or Bob" is narrowed to Bob's copy, which the new case proves.
9. "Only the alias's targets receive the mail (<<rfc9051>>)": removed the citation from this sentence, since the IMAP specification says nothing about `surl` aliases. The key is still cited under See Also.
10. "Several routes to one mailbox" is now "Two routes", which is what `one-copy-per-mailbox` tests.
11. "Each prints one line, naming the address" was wrong for the alias-that-is-also-a-mailbox refusal, which prints a second line pointing at `surl --help`. Now: "The first line of each refusal names the address at fault."

### Noted, not changed

12. Rubric item 7: the Discussion gives one reason ("before any mail could vanish") for all three start refusals and does not say whether any option loosens them. I saw none in the `--mail-alias` paragraph of `surl --manual`. While revising for finding 1, the author could give the reason for each refusal and say that none is offered.
13. `build.py` still has to be run so `.generated/` picks up the new case and the prose changes. After my `verify.py` run, the Checked claims table did not yet list `trace-lines-added`.
14. `verified.yml` in this folder shows as untracked in git, and did before this review changed any file here.
