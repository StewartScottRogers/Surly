# Reflow the C# of part 3, requiring a login, for readability (6 recipes)
key: reflow-csharp-03-01-requiring-a-login
kind: reflow
recipes: [http-accept-basic-only-over-https-from-an-agent, http-accept-basic-only-over-https-in-csharp, http-lock-out-one-account-from-an-agent, http-lock-out-one-account-in-csharp, http-sign-requests-with-aws-sigv4-from-an-agent, http-sign-requests-with-aws-sigv4-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/01-requiring-a-login`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 02:08 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote the six programs (`program.cs` x2, `lock-out.cs` x2, `sign.cs` x2) under human-readable-csharp: domain names (`scenario`, `workingFolder`, `serverId`, `fileUrl`, `httpsFileUrl`, `offeredMethods`), booleans as questions (`shouldLockOutBob`, `shouldApplyRuleOnce`, `shouldOfferOtherLogins`, `wasFileServed`, `hasDigestChallenge`), explicit types, the two MCP hosts started by a `StartHost` helper, each scenario's multi-line work moved into a named method (`LockOutAndLift`, `ShowEvents`, `ShowUnsignedRequest`, `ShowPasswordLogins`, `ShowWrongSecretWithOtherLoginsOffered`, ...), one-operation-per-line LINQ, no `is var` trick, no shared mutable `lastBody` (sigv4 in-csharp now returns the body with the response). `recipe.adoc` changed in two places only: basic-in-csharp `Show` -> `ShowLoginAttempt`; lock-out-in-csharp `Faults.Remove(id)` -> `Faults.Remove(faultId)`. recipe.yml untouched. Gates (pins p29: Surl v0.1.17, Curl v0.4.0-preview.13, win-x64; 84 GB free before verify): lint 0 findings; verify all six `verified` (.rel/verify-0269.log); build --only each key clean. The reviewer gate is the runner's, so its box is left for that run. No default taken. Nothing staged or committed.
- 2026-12-07 02:17 lane-2: verify 6 recipes: 6 verified
- 2026-12-07 02:17 lane-2: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-07 02:21 lane-2: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-07 02:22 lane-2: verify 6 recipes: 6 verified
- 2026-12-07 02:22 lane-2: gates passed; done
