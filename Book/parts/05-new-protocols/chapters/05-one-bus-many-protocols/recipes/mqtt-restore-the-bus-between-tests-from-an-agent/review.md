<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt-restore-the-bus-between-tests-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, restore-bus.cs and the surl-mcp README, with `verify.py` on the `.rel/p25` pins (Surl v0.1.16, Curl v0.4.0-preview.10) on windows: 7 of 7 cases pass after the fixes; lint 0 findings; build.py ran.

## Findings

All fixed by this reviewer.

1. Rubric 4: "keeps a server's newest four snapshots" had no case that dropped one; `unknown-snapshot` only quotes the error text. Added a missing case, `fifth-snapshot-drops-first`, with a new `dropped` mode (and its header comment line) in restore-bus.cs: four more snapshots, then restoring `p1` is a tool error and exit 1. The Discussion now says so. The six earlier cases are unchanged.
2. Rubric 8 and 9: the Solution said "both hosts" without naming them. It now names `surl-mcp` and `curl-mcp` and spells out Model Context Protocol (MCP).
3. Rubric 9: spelled out Uniform Resource Locator (URL) and Connection Acknowledgment (CONNACK).
4. Rubric 4 and 5: "answers `retained` false" for the hall's topic is not what any case prints; changed to "finds nothing retained". "A seeded starting point needs the snapshot" claimed more than was tested (an agent could seed again after a reset); changed to "To get the seed back with one call, restore the snapshot."
5. Rubric 6 and 7: added that port 0 asks for any free port, what CONNACK 5 means (not authorized, cited to mqtt311), what `exitCode` 8 means, and that the program exits 1 on a refusal.
