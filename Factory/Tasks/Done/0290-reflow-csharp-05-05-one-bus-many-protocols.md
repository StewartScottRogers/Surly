# Reflow the C# of part 5, one bus many protocols, for readability (7 recipes)
key: reflow-csharp-05-05-one-bus-many-protocols
kind: reflow
recipes: [kafka-read-records-over-mqtt-from-an-agent, kafka-read-records-over-mqtt-in-csharp, mqtt-restore-the-bus-between-tests-from-an-agent, nats-join-two-names-with-a-topic-map-from-an-agent, nats-join-two-names-with-a-topic-map-in-csharp, stomp-send-and-read-over-mqtt-from-an-agent, stomp-send-and-read-over-mqtt-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/05-one-bus-many-protocols`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 08:14 lane-2: started as author
- 2026-12-07 08:25 lane-2: done as author. Rewrote all seven programs under human-readable-csharp: domain names (`scenario`, `serverId`, `kafkaBaseUrl`, `lastEventSequence`, `lastToolResult`), question booleans (`shouldAllowAnonymous`, `shouldMapTheTwoNames`, `hasRetainedMessage`), a shared `StartHost` for the two MCP hosts, each scenario in its own method, the MQTT retained-output loop as `DecodeRetainedMessages`, one LINQ step per line. No `#:package`, API, MCP tool or argument name, command-line argument or copyright line changed. No `recipe.adoc` changed: none names a renamed local or helper. Gates: `lint.py` 0 findings; `verify.py -j 2` all 7 verified on win-x64 against the p29 pins (Surl 0.1.17, Curl 0.4.0-preview.13), log `.rel/verify-0290.log`; `build.py --only` each key clean; fresh reviewer wrote `Factory/Reviews/reflow-csharp-05-05-one-bus-many-protocols.md`, verdict accept, no fixes. Memory: 79 GB free before verify, lane share 32 GB. Defaults taken: none. Nothing staged or committed.
- 2026-12-07 08:22 lane-2: verify 7 recipes: 7 verified
- 2026-12-07 08:22 lane-2: reflow review of 7 recipes: a separate reviewer run started
- 2026-12-07 08:24 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 08:24 lane-2: gates passed; done
