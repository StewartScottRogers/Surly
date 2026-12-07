# Reflow the C# of part 5, reading back what clients left, for readability (7 recipes)
key: reflow-csharp-05-07-reading-back-what-clients-left
kind: reflow
recipes: [amqp-browse-a-queue-from-an-agent, amqp-check-what-a-queue-holds-in-process, grpc-diagnose-a-failing-call-from-an-agent, kafka-read-a-topic-log-from-an-agent, mqtt5-check-a-retained-message-from-an-agent, redis-list-keys-by-pattern-from-an-agent, s3-check-what-an-upload-stored-from-an-agent]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/07-reading-back-what-clients-left`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 08:46 lane-2: started as author
- 2026-12-07 lane-2: all seven programs rewritten under the human-readable-csharp skill (domain names such as `scenario`, `serverId`, `RunCurl`, `BrowseJobs`, `ReadLog`; one `StartHost` for both MCP hosts; booleans as questions; guard clauses; the gRPC frame reader, HPACK decoder and Huffman code split into `Http2HeaderReader`, `HpackDecoder` and `HpackHuffman`). Output, arguments, tool names, JSON keys, `#:package` lines and copyright lines unchanged; `recipe.yml` untouched. No recipe.adoc names a renamed identifier (the backticked `arguments` is the `start_server` parameter), so none changed. First verify: amqp-check-what-a-queue-holds-in-process failed to compile (`BoundUrls` holds `Uri`); the two locals are now `Uri`, and it verified. Gates: `lint.py <7 keys>` 0 findings; `verify.py <7 keys>` (p29 pins: Surl v0.1.17, Curl v0.4.0-preview.13; Windows) all seven `verified`; `build.py --only <key>` clean for each key, run once per key because `--only` takes one key. Fresh reviewer: `Factory/Reviews/reflow-csharp-05-07-reading-back-what-clients-left.md`, verdict accept, no fixes; two nits left as they are. No default taken. Nothing staged or committed. Memory: 77 GB free at the start; verify ran with `-j 2`.
- 2026-12-07 09:00 lane-2: verify 7 recipes: 7 verified
- 2026-12-07 09:00 lane-2: reflow review of 7 recipes: a separate reviewer run started
- 2026-12-07 09:01 lane-2: reflow review written; the reviewer changed 5 recipe(s)
- 2026-12-07 09:02 lane-2: verify 7 recipes: 7 verified
- 2026-12-07 09:02 lane-2: gates passed; done
