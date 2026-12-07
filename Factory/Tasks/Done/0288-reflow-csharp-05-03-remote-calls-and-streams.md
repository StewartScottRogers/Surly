# Reflow the C# of part 5, remote calls and streams, for readability (16 recipes)
key: reflow-csharp-05-03-remote-calls-and-streams
kind: reflow
recipes: [coap-watch-a-resource-change-from-an-agent, coap-watch-a-resource-change-in-csharp, grpc-call-with-a-proto-file-from-an-agent, grpc-call-with-a-proto-file-in-csharp, grpc-read-a-server-stream-from-an-agent, grpc-read-a-server-stream-in-csharp, grpc-test-a-failing-call-from-an-agent, grpc-test-a-failing-call-in-csharp, grpc-time-out-a-slow-call-from-an-agent, grpc-time-out-a-slow-call-in-csharp, mcp-start-an-mcp-server-as-a-program-from-an-agent, mcp-start-an-mcp-server-as-a-program-in-csharp, signalr-stream-items-from-a-hub-from-an-agent, signalr-stream-items-from-a-hub-in-csharp, webtransport-send-datagrams-and-streams-from-an-agent, webtransport-send-datagrams-and-streams-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/03-remote-calls-and-streams`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 07:23 lane-2: started as author
- 2026-12-07 lane-2 author: rewrote all 16 programs under human-readable-csharp (domain names, guard clauses, one method per step, named consts for protocol numbers, records for multi-value returns; hand-rolled big-endian framing replaced by BinaryPrimitives, same bytes). recipe.adoc changed in three places only, each naming a renamed method: coap-watch-a-resource-change-in-csharp (`Receive` -> `ReceiveTheNextMessage`), grpc-call-with-a-proto-file-in-csharp (`Text(1, "hello")` -> `EncodeTextField(1, "hello")`), grpc-test-a-failing-call-in-csharp (`Text`/`Number` -> `EncodeTextField`/`EncodeNumberField`). recipe.yml, #:package lines, API and tool names, arguments, file names untouched. Gates: lint.py <16 keys> 0 findings; verify.py -j 2 <16 keys> (pins .rel/p29) 16 of 16 verified; build.py --only each key rendered. Gate box left open: the fresh reviewer (Factory/Reviews/<key>.md) is the runner's to start. No defaults taken. Nothing staged or committed.
- 2026-12-07 07:42 lane-2: verify 16 recipes: 16 verified
- 2026-12-07 07:42 lane-2: reflow review of 16 recipes: a separate reviewer run started
- 2026-12-07 07:44 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 07:44 lane-2: gates passed; done
