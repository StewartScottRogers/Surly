<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: nats-join-two-names-with-a-topic-map-in-csharp
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, map-topics.cs and verified.yml, with lint.py (0 findings) and verify.py on windows with the `.rel/p23` pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, .NET 11.0.100): 6 of 6 cases pass after the fixes below. build.py was not run, so the rendered page was not looked at.
## Findings
1. Fixed: the Discussion said NATS keeps nothing for a late subscriber, and no case showed it. I added a missing case, `late-subscriber`, with a `late` mode in map-topics.cs and its line in the usage comment: an MQTT publish first, then a NATS subscriber that gets nothing in two seconds, although `Topics` holds `#;retain`. The sentence in the Discussion now says that and no more. The five cases that were there are unchanged.
2. Fixed: the Discussion said the NATS subscriber's body is the payload and a newline, but the program trimmed any number of newlines, none included, so `back` did not show it. The program now removes exactly one and prints `(no newline)` if there is none. The expected output of `back` is unchanged.
3. Fixed: in `back`, reading the subscriber's body had no time limit. It now takes the same ten-second token as the subscribe.
4. Fixed: URL was not spelled out on first use. It is now "Uniform Resource Locator (URL)".
