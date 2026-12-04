<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-confirm-a-delivery-without-polling-from-an-agent
Verdict: send back
Checked against the pinned builds in `.rel/p23` (Surl v0.1.16, d865bc0e1, surl-mcp 0.1.16; Curl v0.4.0-preview.8, e3ec942795) on windows, 2026-12-03: `verify.py` 4 of 4 cases pass, `lint.py` 0 findings, the surl-mcp event tools' source, and one probe of a scratch copy of the program.

## Findings

### To fix before accept

1. **The Solution reports the wrong message once the server has kept more than 100 events.** `get_events` answers the oldest events first, 100 at most unless `max_events` says otherwise (500 at most), with `has_more` true when there are more. `confirm-delivery.cs` reads one answer and takes its largest `sequence`, so in a longer session that is not the last kept event. Probe: the same program with 120 messages seeded into Ann's INBOX before the `get_events` call printed `last=100 has_more=True`, then `curl to ann@example.com: exit 0`, `event: seeded ann@example.com/INBOX/;UID=101`, `Subject: Old`, exit 0. That is the false delivery the Discussion warns against. The Discussion's "asks `get_events` for them and keeps the largest `sequence`" is true only of a short session (rubric 1, 4, 5).
   To satisfy: have the program ask again with `after_sequence` set to the last `sequence` it got until `has_more` is false (narrowing with `kinds`, `store` and `name` shortens the walk but does not remove the need); say in the Discussion that one answer is a page; add a case that keeps more than 100 matching events before the send and still gets the new delivery.

2. **Refused or discarded: the loosening option is not named (rubric 7).** The Discussion says why mail to `cy@example.com` is discarded but not which option changes what happens to it.
   To satisfy: name the option (`--mail-catch-all` keeps a copy, by the book's mail facts) with a case for it, or point to a recipe that proves it.

### Fixed by the reviewer (minor, in `recipe.adoc`)

3. `surl-mcp`, `curl-mcp` and Model Context Protocol (MCP) were never named in the prose, so "both hosts" did not read alone (rubric 8, 9). Named in the Solution sentence.
4. URL was not spelled out, and port `0` in the listen URL was not explained. Both added.
5. The path `shop.example.com` on the URL `curl` sends to was unexplained. Added: it is the name `curl` greets the server with.
6. "Delivery into the store comes a moment later" had no case and the test does not measure it. Replaced with "The exit code alone does not say the message reached a mailbox", which `never-delivered` shows.
7. The reason for discarding unknown in-domain addresses was cited to RFC 5321. The reason given is Surl's, stated in its README; the citation is now `surl-readme`. RFC 5321 stays in `references` and See Also.

### Noted, no change needed

8. "matching the start of an event's name a segment at a time" goes further than the cases, which show Ann's delivery matching and Bob's not. It restates the `name` property's own description in the tool's input schema in the pinned source.
9. "At once" in `stale-without-after-sequence` is not timed; the case shows that an event kept before the send is what comes back, which is the point.
10. No case added by this review: the one finding 1 needs also needs a change to the program the existing cases run, which is the author lane's work.
