<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-records-over-mqtt

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml` and the pins in `.rel/p23` (surl 0.1.16 from Surl release v0.1.16, curl 8.22.0 from Curl release v0.4.0-preview.8) on windows, 2026-12-05: after the fixes, lint has 0 findings, 11 of 11 cases pass and the book builds.

## Findings

All fixed by the reviewer. The nine cases that were there are unchanged.

1. The Discussion said that `--mqtt5-disconnect-after-retained` is why the subscribe exits `0` instead of running until `-m 10` ends it, but no case showed what happens without the option (rubric 4). **Added case** `no-disconnect`, with a new server `listening` (ports `{{port7}}` and `{{port8}}`): the record is printed, then exit `28`. The Discussion now says so and says what `-m` counts.
2. The Discussion said `--allow-anonymous` lets both clients in, but only the Kafka refusal was tested. **Added case** `no-anonymous-subscribe`, on the existing `locked` server: the MQTT 5 subscriber is refused as `NotAuthorized`, exit `67`. The Discussion now says so.
3. `recipe.yml` header: `exit-codes` gained `28` and `67` for the two added cases, and the comment above `servers:` now describes `listening`.
4. The Discussion did not say why a client with no login is refused by default (rubric 7). Added one sentence.
5. `-s -S` appear twice in the Solution command and the Discussion did not say why (rubric 6). Added one sentence: `--next` starts a transfer with options of its own.
6. MQTT and URL were not spelled out (rubric 9). Both now are, in the Discussion.

Nothing is left for the author.
