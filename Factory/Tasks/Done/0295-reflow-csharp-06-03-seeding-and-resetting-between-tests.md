# Reflow the C# of part 6, seeding and resetting between tests, for readability (15 recipes)
key: reflow-csharp-06-03-seeding-and-resetting-between-tests
kind: reflow
recipes: [amqp-check-what-a-queue-still-holds, amqp-seed-a-queue-and-browse-what-is-left, http-restore-a-snapshot-before-each-test, http-seed-a-site-from-fixture-files-from-an-agent, http-seed-a-site-from-fixture-files-in-csharp, http-snapshot-before-a-risky-step, mqtt-change-retained-config-mid-test-from-an-agent, mqtt-change-retained-config-mid-test-in-csharp, redis-seed-a-cache-for-a-test-from-an-agent, redis-seed-a-cache-for-a-test-in-csharp, surl-catch-a-seed-the-server-refuses, surl-reset-keys-directory-and-zones, surl-seed-a-mailbox-before-a-test-from-an-agent, surl-seed-a-mailbox-before-a-test-in-csharp, surl-seed-every-store-for-a-demo]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/03-seeding-and-resetting-between-tests`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 09:40 lane-1: started as author
- 2026-12-07 lane-1 (author): rewrote all 15 programs under the human-readable-csharp skill: StartHost for the MCP hosts, scenario/serverId/URL names, guard clauses, named booleans, explicit types for method results, one-operation-per-line LINQ, each case moved into a short method (seeding, waiting, reporting). Printed lines, their order and exit codes unchanged (the on-disk case of http-seed-a-site-from-fixture-files-in-csharp still falls through if the start is not refused; the C# mailbox client still closes before the wait); `#:package` lines, API and MCP tool names, file names and arguments unchanged. recipe.adoc: no change needed (every backticked name it uses is an API, tool, JSON field or a kept name such as `Show` and `2 + topic.Length`). lint.py <15 keys>: 0 findings. verify.py -j 2 <15 keys> on .rel/p29 (Surl v0.1.17, Curl v0.4.0-preview.13), Windows: all 15 verified (.rel/verify-0295.log). build.py --only <15 keys>: clean. Review box left for the runner's fresh reviewer (Factory/Reviews/ is not the author lane's to write). Defaults taken: none. Nothing staged or committed.
- 2026-12-07 09:50 lane-1: verify 15 recipes: 15 verified
- 2026-12-07 09:50 lane-1: reflow review of 15 recipes: a separate reviewer run started
- 2026-12-07 10:03 lane-1: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-07 10:05 lane-1: verify 15 recipes: 15 verified
- 2026-12-07 10:05 lane-1: gates passed; done
