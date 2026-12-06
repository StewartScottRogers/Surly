<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-records-over-mqtt

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the generated Solution and claims blocks, and the pins in `.rel/p25` (surl 0.1.16 from Surl release v0.1.16; curl from Curl release v0.4.0-preview.10, which verify records as 8.23.0) on windows, 2026-12-05. After the fixes, lint has 0 findings, 12 of 12 cases pass and the book builds. Two probes outside the cases agreed with the prose: on a server with no `--topic`, a Kafka consumer read the produced record; with nothing listening on the port, `kafka://.../shop/orders` still ended with exit 3 and `Kafka partition in the URL is not a number`.

## Findings

All fixed by the reviewer. The cases that were there are unchanged.

1. The Discussion said that without `--topic` "the record is still produced", but `no-filter` could not show it: it expects empty output, and its exit code is that of the MQTT subscribe after `--next` (rubric 4 and 5). **Added case** `no-filter-log`, on the existing `plain` server: a Kafka consumer of `shop.orders` reads the record. The Discussion now says so, and says that nothing is kept for MQTT.
2. MQTT was used in the Problem before it was spelled out in the Discussion (rubric 9). The expansion moved to the Problem.
3. "Kafka names a topic with dots and MQTT with slashes" read as a rule of the two protocols. The cases show how this one bus matches the names. Reworded to say that.
4. `-m 10` is in the Solution command, which ends by itself, and the Discussion did not say what it does there (rubric 3 and 6). Added one sentence: it is a guard.

Nothing is left for the author.
