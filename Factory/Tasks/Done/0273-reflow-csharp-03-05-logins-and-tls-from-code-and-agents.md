# Reflow the C# of part 3, logins and tls from code and agents, for readability (2 recipes)
key: reflow-csharp-03-05-logins-and-tls-from-code-and-agents
kind: reflow
recipes: [http-add-an-account-from-an-agent, https-serve-self-signed-in-process]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/05-logins-and-tls-from-code-and-agents`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 03:13 lane-2: started as author
- 2026-12-07 lane-2: rewrote the 2 C# programs under human-readable-csharp. accounts.cs: StartHostAsync(command, rootVariable, rootFolder) as in the earlier reflowed chapters; StartServerWithAliceAsync; domain names (scenario, workingFolder, serverId, serverUrl, serverIdThatIsNotRunning, loginArguments, statusCode, body); the case switch is now a switch expression onto one local function per scenario (RefuseAddLetInRemoveAndRefuseBobAsync and eight more) with the unknown-case guard first; AddAccountAsync, RemoveAccountAsync(targetServerId, user), ReportAccountCall with isToolError and a guard clause in place of the ternary; FetchHelloAsync with one-operation-per-line argument building and the status/body line split into named steps (same TrimEnd order). login-over-tls.cs: aliceLogin, wrongPasswordLogin, skipVerification; three local functions for the three stages (TryToStartWithoutCertificateAsync, FetchFromSelfSignedServerAsync, FetchFromServerWithOwnCertificateAsync), each server still disposed before the next starts and the temporary folder deleted after its server stops; FetchAsync, explicit SurlServer types, certificateFolder/certificateFile/keyFile, validFrom/validUntil with a why-comment for the five minutes back. `#:package` lines, copyright lines, API and MCP tool names, arguments, file names, exit codes, recipe.yml unchanged; MSTest not used. recipe.adoc: no edits; neither names a variable or method the programs renamed. Gates: lint.py on both keys 0 findings; verify.py --no-write (pins .rel/p29, win-x64) both `verified`; build.py --only each key clean. Default taken: the reflow reviewer is the runner's separate run (factory.py reflow_review_lane), as for 0248 to 0272, so this lane wrote no Factory/Reviews file and left the fifth box for that review. Nothing staged or committed.
- 2026-12-07 03:21 lane-2: verify 2 recipes: 2 verified
- 2026-12-07 03:21 lane-2: reflow review of 2 recipes: a separate reviewer run started
- 2026-12-07 03:25 lane-2: reflow review written; the reviewer changed 2 recipe(s)
- 2026-12-07 03:27 lane-2: verify 2 recipes: 2 verified
- 2026-12-07 03:27 lane-2: gates passed; done
