# Reflow the C# of part 6, standing up a test environment, for readability (15 recipes)
key: reflow-csharp-06-02-standing-up-a-test-environment
kind: reflow
recipes: [http-wait-for-an-apps-background-work, smtp-wait-for-an-apps-mail, surl-add-an-account-per-test, surl-build-an-environment-from-a-spec, surl-clean-up-leftover-servers, surl-give-each-task-its-own-account, surl-hand-bound-ports-to-the-app-from-an-agent, surl-hand-bound-ports-to-the-app-in-csharp, surl-host-a-whole-environment-in-process, surl-run-a-fixture-from-a-config-file-from-an-agent, surl-run-a-fixture-from-a-config-file-in-csharp, surl-run-beside-a-web-application-factory, surl-share-one-server-across-a-test-class, surl-stand-up-mail-files-and-messages-from-an-agent, surl-stand-up-mail-files-and-messages-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/02-standing-up-a-test-environment`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 09:20 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote all 15 programs under the human-readable-csharp skill: StartHost for the MCP hosts, scenario/serverId/URL names, guard clauses, named booleans, one-operation-per-line LINQ, cases moved into short methods. Printed lines, their order and exit codes unchanged; `#:package`/`#:sdk` lines, API and MCP tool names, test method names, file names and arguments unchanged. recipe.adoc: no change needed (every backticked name it uses is an API, tool, JSON field or a kept name: OrderApp, PlaceOrder, RunApp, App.StartAsync, ServerFixture, ShopApp, ResetAsync). lint.py <15 keys>: 0 findings. verify.py -j 2 <15 keys> on .rel/p29 (Surl v0.1.17, Curl v0.4.0-preview.13), Windows: all 15 verified (.rel/verify-0294.log). build.py --only <15 keys>: clean. Review box left for the runner's fresh reviewer (Factory/Reviews/ is not the author lane's to write). Defaults taken: none. Nothing staged or committed.
- 2026-12-07 09:39 lane-2: verify 15 recipes: 15 verified
- 2026-12-07 09:39 lane-2: reflow review of 15 recipes: a separate reviewer run started
- 2026-12-07 09:40 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 09:40 lane-2: gates passed; done
