<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-to-several-recipients
Verdict: send back
Checked against Book/REVIEW.md; recipe.yml, recipe.adoc and verified.yml; the pinned releases surl 0.1.16 and Curl v0.4.0-preview.8 (reports curl 8.22.0) on windows, where verify.py passes all 12 cases (the 8 of the author and 4 added here) and lint.py has 0 findings; the Surl README, manual and SMTP server source at the pinned commit (d865bc0e1).

## Findings for the author

1. **"Delivery is asynchronous" is false (rubric 4, 5).** `SmtpSession.DeliverAsync` awaits the mail store's delivery, writes the `Message stored` line, saves the store, and only then returns `250 2.0.0 Message accepted`. The message is in every recipient's `INBOX` before `curl` exits. The added case `stored-before-reply` searches straight after a send, with no retry, and finds it. To satisfy: remove the paragraph's claim that mail may not have arrived, and say, with that case, that the message is stored before the `250`.
2. **The retry fetch is not needed (rubric 1, 3).** `--retry 10 --retry-all-errors --retry-delay 1 -o` and the extra fetch of Cy's UID 1 wait for something that has already happened. They make up much of the Solution command and a paragraph of the Discussion. To satisfy: take the wait out of `solution`, `allowfails`, `unknown-in-domain` and `same-address-twice`; update those claims ("after Ivy's copy has arrived"), the Solution sentence ("waits until the last mailbox can be read"), the `curl-options` list and the Discussion. The reviewer may not change those cases.
3. **"Deliveries happen in order, so Ivy's arrival shows that nothing for Hal is still on its way" has no case and rests on finding 1 (rubric 4).** To satisfy: delete it. Hal's count is final once `curl` has its `250`.
4. **The relay refusal does not say why it is the default or what loosens it (rubric 7).** The Discussion gives the `550 5.7.1 Relaying denied` reply only. To satisfy: say that with `--mail-domain` given, `surl` takes mail only for the domains named, and that naming another with a further `--mail-domain` is what admits it, with a case for the loosened form (it needs a second server) or a citation of `surl-readme` that covers what is said.

## Minor fixes made in recipe.adoc

5. "pointed at port `8025`" did not match the Solution block, which uses `8080` for `smtp://`. Corrected.
6. The refused-recipient paragraph cited `rfc9051` (IMAP) for SMTP behaviour. It now cites `rfc5321` and `curl-manual`; `rfc9051` moved to the sentence about the search and UID 1.
7. Spelled out Uniform Resource Locator (URL) on first use (rubric 9).
8. Added a `surl-readme` citation to the statement that a sender cannot learn which addresses exist.
9. "which one claim reads" (the log) is now "which two claims read", because of case 11 below; added one sentence saying what `curl -v` does, because of case 12 below.

## Cases added (the existing eight are unchanged)

10. `stored-before-reply`: a send followed at once by a search, no retry, finds the message. One passing run does not prove the ordering; the source cited in finding 1 does.
11. `no-header-names-bob` and `unknown-copy-discarded`: the Discussion's "no header names him" had only the To field behind it, and "discards that copy" had no check at all. The first reads Bob's whole header; the second reads the log line `Mail for nobody@example.com discarded: no such account`.
12. `refusal-reply`: the Discussion quotes `550 5.7.1 Relaying denied`, and the existing case checks only `RCPT failed: 550`. Added `-v` to `curl-options` for it.

## Outside this recipe

13. The `-in-csharp` and `-from-an-agent` twins also open a paragraph with "Delivery is asynchronous". Their reviews should check it against finding 1.
