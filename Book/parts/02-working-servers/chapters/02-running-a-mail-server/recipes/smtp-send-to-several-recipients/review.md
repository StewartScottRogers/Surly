<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-to-several-recipients
Verdict: accept with fixes
Checked against Book/REVIEW.md; recipe.yml, recipe.adoc and verified.yml; surl 0.1.16 and Curl v0.4.0-preview.8 (reports curl 8.22.0) from `.rel/p23` on windows, where verify.py passes all 14 cases (13 as received and 1 added here), lint.py has 0 findings and `build.py --only` is clean; the Surl README and `SmtpSession.cs` in the `.rel/p23` source tree.

## Findings, all fixed here (recipe.adoc)

1. **The Problem did not name the protocol (rubric 2, 11).** It now reads "over Simple Mail Transfer Protocol (SMTP)", which also spells out the acronym (rubric 9).
2. **"Every case uses mailboxes of its own" was false (rubric 5).** Dee, Bob and the app appear in more than one case. It now says that no two sends store mail in the same mailbox of a server.
3. **The `/example.com` path in the `smtp://` URL was not explained (rubric 6).** Added one sentence: it is the name `curl` gives in `EHLO`, citing `curl-manual`; checked by the case in finding 6. The sentence on `curl -v` now says two claims read it.
4. **The reason for the relay refusal rested on `rfc5321` alone (rubric 7).** Added the `surl-readme` citation, which states the `550 5.7.1 Relaying denied` reply with a mail domain set.
5. **"Discards that copy, as it would for any address" was unclear (rubric 10).** It now says the server answers `250` "as it does for a mailbox".

## Case added (the thirteen received are unchanged)

6. `ehlo-name`: `curl -v` with the path `example.com` shows `> EHLO example.com`. It sends to the refused recipient only, so it stores no mail and changes no other case's count. `.generated/` and `verified.yml` were rewritten by build.py and verify.py.

## The earlier send-back

7. Its findings 1 to 4 are satisfied: the "asynchronous" paragraph, the retry waits and the ordering sentence are gone, and the relay refusal now has its reason, its loosening option and the case `second-domain-admits`.

## Outside this recipe

8. The `-in-csharp` and `-from-an-agent` twins were reported to open a paragraph with "Delivery is asynchronous". The author's Log for task 0226 says they were not touched. I did not check them.
