# Reflow the C# of part 2, retained messages and queues, for readability (8 recipes)
key: reflow-csharp-02-10-retained-messages-and-queues
kind: reflow
recipes: [mqtt-keep-a-retained-message-from-an-agent, mqtt-keep-a-retained-message-in-csharp, mqtt-keep-readings-across-restarts-from-an-agent, mqtt-keep-readings-across-restarts-in-csharp, mqtt-subscribe-with-a-wildcard-from-an-agent, mqtt-subscribe-with-a-wildcard-in-csharp, surl-browse-a-queue-from-an-agent, surl-keep-a-queue-across-restarts-in-process]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/10-retained-messages-and-queues`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 00:36 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote the eight programs (`program.cs` ×6, `browse.cs`, `keep-queue.cs`) under human-readable-csharp: `caseName`, `serverId`, `brokerUrl`, `lastSeenSequence`, topic constants (`KitchenTopic`, `HallTopic`, `OutsideTopic`, `JobsQueue`, `UndeclaredQueue`), booleans as questions (`isOpenToAnonymousClients`, `hasTopicFilter`, `isKeptOnDisk`, `shouldLeaveHashUnescaped`, `wasSecondServerRefused`), explicit types (`await using SurlServer`), one named method per case (switch expressions over `KeepAClientPublishUnderTheFilterAsync`, `CompareClientPublishWithSeedAsync`, …), guard clauses, `StartHostAsync` as in the earlier reflows, the two-byte-length parser split into `SplitIntoMessages`/`FindPayloadEnd`, one-operation-per-line LINQ, and the nested try/catch of keep-queue.cs flattened into `IsEnqueueRefusedAsync`, `IsQueueMissingAsync`, `TryEnqueueThreeJobsAsync`, `IsSecondServerRefusedAsync`. Every printed line, exit code and API call order kept. `recipe.adoc`: no change needed; the only program expression the prose names, `2 + topic.Length`, is still in the code. recipe.yml untouched. Gates (pins p28: Surl v0.1.16, Curl v0.4.0-preview.13, win-x64): lint 0 findings; verify all eight `verified`; build --only each key clean. The four from-an-agent `mcp.json` files show as modified by line endings only, rewritten by build.py; left as they are. Fresh reviewer: not started by this lane; left to the runner's reflow review (Acceptance box 5 waits on it). No default taken. Nothing staged or committed.
- 2026-12-07 00:47 lane-2: verify 8 recipes: 8 verified
- 2026-12-07 00:47 lane-2: reflow review of 8 recipes: a separate reviewer run started
- 2026-12-07 00:51 lane-2: reflow review written; the reviewer changed 3 recipe(s)
- 2026-12-07 00:52 lane-2: verify 8 recipes: 8 verified
- 2026-12-07 00:52 lane-2: gates passed; done
