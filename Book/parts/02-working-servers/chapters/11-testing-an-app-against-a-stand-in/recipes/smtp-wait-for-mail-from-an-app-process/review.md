<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-wait-for-mail-from-an-app-process

Verdict: accept with fixes

Checked against: Book/REVIEW.md; recipe.yml, recipe.adoc, wait-for-app.cs and verified.yml; the XML documentation of Surly.Surl.Api 0.1.16; and a run of `build/verify.py` with the `.rel/p23` pins on 2026-12-04 (5 of 5 cases pass on windows), with `build/lint.py` at 0 findings.

## Findings

1. Fixed: "URL" was not spelled out. It is now, at its first use in the Solution.
2. Fixed: the Discussion did not say what the URL path `shop.example.com` does. It now says it is the name `curl` gives in `EHLO`, citing the curl manual.
3. Fixed: "matches any of her mailboxes" went past the cases, which show only `INBOX`. The sentence now states the whole-segment prefix match that the API documentation gives, with the `INBOX` delivery as the instance.
4. Fixed: "UID" in the event's name was not spelled out. The Discussion now names the mailbox, folder and unique identifier (UID).
5. Fixed: "the order of starting things does not matter" overstated the `late` case, since the server must start before the app can be given its URL. The sentence now says the test need not begin waiting before the app sends.
6. Fixed: added `SurlEventKind` and `StoreKind`, which the program uses, to `api-types` in recipe.yml, and named both in the Discussion where the query is described. No case was changed or added.
7. Noted, not changed: if the app delivered the mail and then exited with an error before `Task.WhenAny` saw the delivery complete, the program would print "before any mail". No case covers an app that fails after sending, and the window is small. A later revision could also test `mail.IsCompleted` in that branch.
