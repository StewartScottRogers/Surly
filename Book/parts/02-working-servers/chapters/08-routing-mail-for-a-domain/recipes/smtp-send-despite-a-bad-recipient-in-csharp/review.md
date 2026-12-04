<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-despite-a-bad-recipient-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, verified.yml, send-minutes.cs, the Curl.Api 0.4.0-preview.8 documentation file, and runs of verify.py on 2026-12-03 with the .rel/p23 pins (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8, dotnet 11.0.100) on windows: 7 of 7 cases passed as found, 9 of 9 after the fixes; lint.py reports no findings and build.py builds the book.

## Findings
1. Fixed (rubric 3, 4 and 5): "That 250 is the whole of what the app hears" was false at the pinned version. `CurlRequest.Debug` gives the app each server reply, including `550 5.7.1 Relaying denied` after Carol's `RCPT TO`. The earlier review's finding that Curl.Api has no debug callback was true of 0.2.0 only. The Discussion now explains the callback as the way to keep one message and still name the refused address, and says why the solution still sends one request per recipient.
2. Added a missing case, `client-trace` (rubric 4 and 5): one request with `MailRecipientAllowFails` and `Debug` hears the login answered `235` and each `RCPT TO` answered. It also covers "even for a sender that has logged in", which no case showed.
3. Added a missing case, `without-sends-no-data` (rubric 4): "one refusal abandons the message" and "Dee, accepted before Carol was refused" rested on an empty mailbox read at once, although delivery is asynchronous. The new case shows Dee accepted, Carol refused and no `DATA` sent.
4. Fixed, for the two new cases: send-minutes.cs gained the modes `trace` and `without-trace`, a `Hear` callback, `using Curl.Api.Callbacks` and two header comment lines. `CurlInfoType` was added to `api-types` and named in the Discussion. The seven earlier cases are unchanged.
5. Fixed (rubric 9): Uniform Resource Locator (URL) was not spelled out.
6. Fixed (rubric 5): "Delivery is asynchronous, so the program does not look in the store" had no case for its first half. It now says the program waits to be told of each delivery.
7. Fixed (rubric 5): "The copies do not say either" went further than `headers-unchanged`, which reads Ann's copy only. The prose now says Ann's copy.
8. Left as is: the claim of `headers-unchanged` opens "The copies say nothing of the refusal" but reads only the To header of Ann's copy, and the claim of `without-allowfails` says "Dee, accepted first", which only the new `without-sends-no-data` shows. A reviewer must not change an existing case. A later revision could narrow the first.
9. For the author: the solution case could instead send one request with `MailRecipientAllowFails` and `Debug`, which delivers one message and reports the refusal from the server's reply. The present solution answers the Problem and needs no trace parsing, so it stands.
