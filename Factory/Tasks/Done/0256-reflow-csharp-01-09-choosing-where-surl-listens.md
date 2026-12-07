# Reflow the C# of part 1, choosing where surl listens, for readability (6 recipes)
key: reflow-csharp-01-09-choosing-where-surl-listens
kind: reflow
recipes: [http-listen-on-a-unix-socket-from-an-agent, http-listen-on-a-unix-socket-in-csharp, http-listen-on-ipv6-loopback-from-an-agent, http-listen-on-ipv6-loopback-in-csharp, surl-find-the-port-it-chose-from-an-agent, surl-find-the-port-it-chose-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/01-foundations/chapters/09-choosing-where-surl-listens`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 17:31 lane-1: started as author
- 2026-12-06 lane-1 (author): rewrote the six programs under human-readable-csharp. Agent programs: hosts start through `StartHostAsync`; `which`→`scenario`, `here`→`workingFolder`, `socket`→`socketPath`; tool calls, refusals and printing split into named static local functions (`StartServerOnSocketAsync`, `FetchThroughSocketAsync`, `FetchWithTransferToolAsync`, `PrintWhatTheServerSawAsync`, `StopServerAsync`, `ReportToolError`, `TryFetchAsync`, `DescribeFailure`, `PrintServerFoundAgainAsync`, `FetchFileAsync`); `RecordedAsync` became `GetSettledExchangesAsync` (same 100 ms / 10 s polling); `EndsWithReply` uses guard clauses; the nested `if`/`else` chains became guard clauses with early returns that print the same `tool error:` line. C# programs: `switch` statements with several statements on one line became `ListenUrlsFor`/`FileUrlsFor`/`SocketPathFor` switch expressions; fetches moved into `FetchAsync`/`TryFetchEachAsync`/`FetchFileAsync`, client still disposed before the server. `http-listen-on-a-unix-socket-in-csharp` gained `using Surl.Protocol.Abstractions;` to name `SurlExitCode` explicitly (a `using`, not a package line). No recipe.adoc names a renamed identifier, so none changed; recipe.yml untouched. No defaults taken.
  Gates: `lint.py` (6 keys) 0 findings; `verify.py -j 2` all 6 verified (unix-socket-in-csharp verified after the `using` fix; first run failed to compile, CS0246); `build.py --only` ×6 rendered; fresh reviewer: `Factory/Reviews/reflow-csharp-01-09-choosing-where-surl-listens.md`, verdict accept, no fixes. Nothing staged or committed.
  Note: surl-69 announced Surl v0.1.17 on nuget.org (2026-12-07 00:33 UTC) during this run; an author lane may not re-pin (other recipes, `packages.yml`), so it is left to the operator. Verified here against the current pins, Surl 0.1.16 / Curl 0.4.0-preview.13.
- 2026-12-06 17:42 lane-1: verify 6 recipes: 6 verified
- 2026-12-06 17:42 lane-1: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-06 17:46 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-06 17:46 lane-1: gates passed; done
