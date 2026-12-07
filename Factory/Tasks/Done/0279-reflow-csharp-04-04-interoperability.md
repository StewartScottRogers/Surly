# Reflow the C# of part 4, interoperability, for readability (2 recipes)
key: reflow-csharp-04-04-interoperability
kind: reflow
recipes: [sftp-offer-a-single-cipher-from-an-agent, sftp-offer-a-single-cipher-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/04-advanced/chapters/04-interoperability`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 04:50 lane-2: started as author
- 2026-12-07 04:50 lane-2: failed (stopped by the operator for a reboot; not counted): agent exited 4294967295: Warning: this sign-in ends between 2026-12-08 and 2026-12-11 (in 1 day at the earliest). Renewing it does not move those dates. Run claude auth login before then, or use claude setup-token for unattended jobs. 
- 2026-12-07 operator: runner stopped at 04:50 for a reboot before this task changed anything; back to Backlog.
- 2026-12-07 05:04 lane-1: started as author
- 2026-12-07 lane-1 (author): rewrote both offer.cs programs under human-readable-csharp. from-an-agent: the scenario switch extracted to `AlgorithmArgumentsFor`, the two host starts to `StartHost`, the refusal-line one-liner to `SurlRefusalLine`, the fetch to `FetchFile`, the chunk loop (with its `continue` and inline ternary) to a one-operation-per-line LINQ chain in `BytesTheServerSent` plus `DecodeChunk` with `isBase64`, the name-list parse to `ReadKeyExchangeNameLists` (`at`/`i` named `position`/`listNumber`, the 4+1+1+16 named `PacketHeaderAndCookieLength`), the output switch to `PrintWhatTheScenarioAsks` and `PrintDefaultOffer` (one statement per case, named booleans); `here`/`server`/`url`/`text`/`extra` named `workingFolder`/`serverId`/`fileUrl`/`fetchedText`/`algorithmArguments`; `IsError == true` to `is true`. in-csharp: the same `AlgorithmArgumentsFor`, `ReadKeyExchangeNameLists`, `PrintWhatTheScenarioAsks`, `PrintDefaultOffer`; the fetch to `FetchFileAsAlice(Uri)` (its `await using` client is closed when it returns, before the record is read, as the old explicit `DisposeAsync` did, so the redundant second dispose is gone); `e` named `refusal`; braces on the foreach. recipe.adoc: neither changed; both name only API members, tool names and `server.Exchanges`, all kept. recipe.yml untouched. Gates: `lint.py` 0 findings; `verify.py` both `verified` first run (.rel/verify-0279.log); `build.py --only` each key clean. Fresh review (Factory/Reviews/reflow-csharp-04-04-interoperability.md) left to the runner's review lane; that half of the gates box is not ticked. Noted, not touched: an empty stray folder `Rogers/AppData/Local/Temp` sits untracked in sftp-offer-a-single-cipher-in-csharp from some earlier run. No defaults taken. Nothing staged or committed.
- 2026-12-07 05:08 lane-1: verify 2 recipes: 2 verified
- 2026-12-07 05:08 lane-1: reflow review of 2 recipes: a separate reviewer run started
- 2026-12-07 05:09 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 05:09 lane-1: gates passed; done
