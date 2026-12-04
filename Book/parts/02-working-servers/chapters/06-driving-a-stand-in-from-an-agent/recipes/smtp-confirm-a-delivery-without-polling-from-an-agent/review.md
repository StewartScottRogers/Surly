<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-confirm-a-delivery-without-polling-from-an-agent
Verdict: accept with fixes
Checked against the pinned builds in `.rel/p23` (Surl v0.1.16, d865bc0e1, surl-mcp 0.1.16; Curl v0.4.0-preview.8, e3ec942795) on windows, 2026-12-04: `verify.py` verified, all 6 cases; `lint.py` 0 findings; `surl --help all` and `surl --manual` for `--mail-catch-all`; and the spec and program of `smtp-catch-mail-for-unknown-addresses-from-an-agent`, which the Discussion now points to.

## Findings

### Earlier send-back, now satisfied

1. The program asks `get_events` again after the last `sequence` until `has_more` is false. The Discussion says one answer is a page. `more-than-one-page` gets the new delivery at UID 122 with 120 older messages kept, and `first-page-only` shows the wrong answer (UID 101) from stopping at the first page.
2. The Discussion names `--mail-catch-all` and points to the recipe whose cases show it keeping stray mail and, without it, discarding it. That recipe's `verified.yml` is dated 2026-12-02 against surl-mcp 0.1.15, one pin behind this one; it was not re-run here.

### Fixed by the reviewer (minor, in `recipe.adoc`)

3. The new paragraph on pages used "UID 122" before "unique identifier (UID)" was spelled out in the next one (rubric 9). Spelled out at first use, with what the number is, and shortened at the second.
4. `--mail-from` was listed without saying what it does here (rubric 6). Added "for the sender", and "for the recipient" after `--mail-rcpt ann@example.com`.

### Noted, no change needed

5. The Solution listing carries the demonstration branches (`stale`, `one-page`, the 120 seeded messages) along with the solution. The default run takes none of them, and the header comment names each.
6. "Matching the start of an event's name a segment at a time" goes further than the cases, which show Ann's delivery matching and Bob's not. It restates the `name` property's description in the tool's input schema, as the earlier review recorded.
7. "At once" in `stale-without-after-sequence` is not timed; the case shows that an event kept before the send is what comes back, which is the point.
8. No case added, and none changed.
