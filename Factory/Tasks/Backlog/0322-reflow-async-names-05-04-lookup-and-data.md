# Name the Task-returning local functions of part 5, lookup and data, with the Async suffix (12 recipes)
key: reflow-async-names-05-04-lookup-and-data
kind: reflow
recipes: [dns-add-a-zone-from-an-agent, dns-read-answers-as-json-from-an-agent, dns-read-answers-as-json-in-csharp, dns-resolve-names-over-tls-from-an-agent, dns-resolve-names-over-tls-in-csharp, dns-seed-zones-for-a-test-class, dns-transfer-a-whole-zone-from-an-agent, redis-expire-a-key-from-an-agent, redis-expire-a-key-in-csharp, redis-keep-keys-apart-in-databases-from-an-agent, redis-keep-keys-apart-in-databases-in-csharp, redis-seed-keys-from-an-agent]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/04-lookup-and-data`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
