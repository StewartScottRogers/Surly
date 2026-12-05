<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-records-over-mqtt-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `kafka-to-mqtt.cs` and `verified.yml`, with the `.rel/p23` pins (Surl release v0.1.16, surl-mcp 0.1.16; Curl release v0.4.0-preview.8, curl-mcp 0.4.0-preview.8) on windows, 2026-12-05: after the fixes, lint has 0 findings, 5 of 5 cases pass, and `build.py --only` renders the recipe.

## Findings

All are fixed. The four cases that were there are unchanged.

1. Truth (4, 5): the Solution sentence said the program reads the store with `read_retained_message` and `read_log`, but the solution case runs `transfer`, which does neither. Fixed: the sentence now says what `transfer` does. The store reads stay in the Discussion, under the `store` case.
2. Truth (4): the Discussion says `--mqtt5-disconnect-after-retained` ends the subscribe, so the subscriber's `curl` ends. No case showed it: the program printed the subscriber's output and not its exit code, so a subscribe that ran to `-m 10` could have printed the same record. Added a missing case, `subscriber-ends` (exit `0`), and the `ends` mode it needs in `kafka-to-mqtt.cs`. The output of the other modes is unchanged.
3. Reading alone (8): the prose said "both hosts" without naming `surl-mcp` or `curl-mcp`, and did not say how the program finds them, what confines them, what `mcp.json` is or what the argument after `--` does. Fixed with a first Discussion paragraph, and `start_server` is now named as `surl-mcp`'s.
4. Acronyms (9): Model Context Protocol (MCP) and Uniform Resource Locator (URL) were not spelled out. Fixed.
5. Refusal (7): the refusal of a producer with no login was stated without why it is the default. Fixed with one sentence naming `--allow-anonymous` as the loosening.
6. Voice (10): "the test's own publish" did not say who publishes. Fixed: "a publish by the agent itself with no MQTT client".
