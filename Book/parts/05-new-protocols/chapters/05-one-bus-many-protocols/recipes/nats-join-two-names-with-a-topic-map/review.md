<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: nats-join-two-names-with-a-topic-map
Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, verified.yml, `surl --manual`, and `verify.py` with the .rel/p23 pins (surl 0.1.16, Curl v0.4.0-preview.8) on windows, 2026-12-05: 8 of 8 cases pass; lint.py reports 0 findings.

## Findings
1. Fixed. The Discussion said "NATS keeps nothing for a subscriber that arrives late" with no case and no citation. Reworded to what surl does here. Probed by hand: after a retained MQTT publish to shop/orders/new, a later NATS subscriber to orders.created got nothing in 3 s (curl exit 28). No case in recipe.yml covers this; none added.
2. Fixed. "the second `surl`, `live`" used a server name from recipe.yml that the reader never sees. It now names the ports shown in the generated block, 8082 and 8083.
3. Fixed. --fault is there only to order the two transfers in the test (rubric 3). The Discussion now says so.
4. Not claimed, left for the author. Probed by hand with the map in place: a NATS subscriber to orders.> was sent nothing for an MQTT publish to shop/orders/new, and a NATS subscriber to orders.created was sent nothing for an MQTT publish to orders/created (each curl exit 28 after 5 s). The first may surprise a team that subscribes by wildcard. It does not affect the stated Problem, which names two exact names. Whether it is intended is not settled here, so no case was added.
5. Note, no change. old-topic-empty depends on the solution case having run first on the same server; run alone, it would pass without proving anything.
6. Note, no change. No case was added or changed.
