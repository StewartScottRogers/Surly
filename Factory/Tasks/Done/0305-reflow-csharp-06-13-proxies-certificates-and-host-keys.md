# Reflow the C# of part 6, proxies certificates and host keys, for readability (9 recipes)
key: reflow-csharp-06-13-proxies-certificates-and-host-keys
kind: reflow
recipes: [http-prove-a-client-uses-its-proxy-from-an-agent, http-prove-a-client-uses-its-proxy-in-csharp, http-record-what-a-proxy-passed-on, https-trust-a-test-ca-end-to-end-from-an-agent, https-trust-a-test-ca-end-to-end-in-csharp, sftp-keep-a-pinned-host-key-across-restarts-from-an-agent, sftp-keep-a-pinned-host-key-across-restarts-in-csharp, socks5-reach-test-services-through-socks-from-an-agent, socks5-reach-test-services-through-socks-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/13-proxies-certificates-and-host-keys`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 13:28 lane-1: started as author
- 2026-12-07 13:37 lane-1 (author): rewrote all 9 programs under the human-readable-csharp skill: guard clauses and named booleans, one-operation-per-line LINQ, short local functions per scenario (`RestartWithKeptKey`, `StartWithChangedKey`, `RestartWithThrowawayKeys`, `StartWithNoHostKey`), a shared `StartHost` for the two MCP hosts, records `RecordedRequest` and `CurlOutcome` in place of tuples, and guard-clause `DescribePort` helpers in place of the nested ternaries in the SOCKS5 and proxy programs. `#:package` lines, Surl/Curl API and MCP tool names, arguments, file names, output and exit codes unchanged; no `recipe.yml` touched. No `recipe.adoc` names a renamed local, so none changed. Gates against `.rel/p29` (Surl v0.1.17, Curl v0.4.0-preview.13), Windows: `lint.py <keys>` 0 findings; `verify.py -j 3 <keys>` 9 of 9 verified (`.rel/verify-0305.log`); `build.py --only` each key rendered (`.rel/build-0305.log`). Free memory 73 GB before verify. Fresh reviewer: `Factory/Reviews/reflow-csharp-06-13-proxies-certificates-and-host-keys.md`, verdict accept, no files changed; cosmetic nits left (`pendingHead!`, `keyFile!`, one four-call `foreach` header). Default taken: no `Async` suffix on local functions, matching most of the book; inboxed as a question. Nothing staged or committed.
- 2026-12-07 13:38 lane-1: verify 9 recipes: 9 verified
- 2026-12-07 13:38 lane-1: reflow review of 9 recipes: a separate reviewer run started
- 2026-12-07 13:40 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 13:41 lane-1: verify 9 recipes: 9 verified
- 2026-12-07 13:42 lane-1: gates passed; done
