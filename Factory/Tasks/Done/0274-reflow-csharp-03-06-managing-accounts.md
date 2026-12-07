# Reflow the C# of part 3, managing accounts, for readability (12 recipes)
key: reflow-csharp-03-06-managing-accounts
kind: reflow
recipes: [http-check-logins-against-ldap-from-an-agent, http-check-logins-against-ldap-in-csharp, http-find-who-failed-to-log-in-from-an-agent, http-rotate-a-fixed-bearer-token-from-an-agent, http-rotate-a-fixed-bearer-token-in-csharp, http-rotate-a-password-in-process, http-tell-clients-apart-by-account-from-an-agent, http-tell-clients-apart-by-account-in-csharp, mqtt-grant-topics-to-a-group-from-an-agent, mqtt-grant-topics-to-a-group-in-csharp, surl-share-one-account-file-from-an-agent, surl-share-one-account-file-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/06-managing-accounts`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 03:27 lane-1: started as author
- 2026-12-07 lane-1: done. Rewrote the 12 programs under human-readable-csharp: scenario switches call short Print* methods, StartHost/StartedServer/StarterLogins/LoginOutcome replace repeated setup and tuples, guard clauses replace ternaries and the retry loop (pick-up-password now sends at most twice by name), one-operation-per-line LINQ, explicit types for factory calls. Kept `Get` in http-rotate-a-fixed-bearer-token-in-csharp and the literal `Accounts.Add("", ...)` calls because recipe.adoc names them; no recipe.adoc or recipe.yml change was needed (every other backticked name in the prose is an API member or JSON field). One build error on the way (`LoginJudgedEvent.ExchangeId` is `long?`), fixed. Gates: `lint.py <12 keys>` 0 findings; `verify.py --no-write` against .rel/p29 (Surl v0.1.17, Curl v0.4.0-preview.13): all 12 verified (.rel/verify-0274-a..f.log); `build.py --only` x12 clean. Fresh reviewer: accept with fixes (F1 who-fetched agent output line split into locals, F2 mqtt agent bad-grant locals), re-verified; Factory/Reviews/reflow-csharp-03-06-managing-accounts.md. Default taken: `verify.py --no-write`, as the earlier reflow reviews did, so verified.yml is left to the verifier role. Nothing staged or committed.
- 2026-12-07 03:47 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 03:47 lane-1: reflow review of 12 recipes: a separate reviewer run started
- 2026-12-07 03:52 lane-1: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-07 03:54 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 03:54 lane-1: gates passed; done
