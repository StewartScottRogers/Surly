<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5-share-a-subscription-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, share.cs, the console recipe mqtt5-share-a-subscription and its review, Surl's MQTT 5 decision record (ADR-0093, which quotes section 4.8.2 of the standard) and curl's MQTT 5 client source in .rel/, with the pins in .rel/p23 (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8) on 2026-12-05: lint, verify (4 of 4 cases on windows) and build.

## Findings

All are fixed, in recipe.adoc only. The four cases are unchanged; none was added.

1. Wrong section cited. That retained messages are not sent for a shared subscription is in section 4.8.2 of the standard; the recipe cited 3.3.1.3. Changed to 4.8.2.
2. "`UrlMalformat`, before anything is sent" said more than the case `no-share-topic`, whose claim is "before it subscribes". Now uses the claim's words.
3. The at-least-one check read as if it followed from the standard, which leaves the choice of member to the broker. The Discussion now says it is also a check on this broker.
4. The refusal of a client with no login did not say why it is the default. Added the reason beside `AllowAnonymous`.
5. "A worker that joins the group after the run" now says the first two workers are gone by then, which is the situation the case `late` tests.
6. `%24` appeared in the Discussion's code without being explained there, and URL was not spelled out. Both done.
7. Exit codes were not discussed, and the two refusal runs exiting `0` could surprise. Added. `0x87` is now named Not authorized.

## Left as it is

* That `SendAsync` returns once the first message arrives has no case of its own. It is why the program publishes `ping`, and is cited to curl-protocols.
* share.cs stops the subscriptions as soon as the workers hold six jobs between them and the monitor six. A seventh, duplicate delivery arriving after that would not be seen. A duplicate among the first six fails the test.
* The `return 1` paths (not all subscribed, or a failed check) have no case.
* Verified on windows only. The recipe stays in `new-protocols` until it has been verified on all three platforms.
