# Reflow the C# of part 3, serving over tls, for readability (12 recipes)
key: reflow-csharp-03-02-serving-over-tls
kind: reflow
recipes: [https-log-in-with-tls-srp-from-an-agent, https-log-in-with-tls-srp-in-csharp, https-refuse-clients-below-tls-1-3-from-an-agent, https-refuse-clients-below-tls-1-3-in-csharp, https-require-a-client-certificate-from-an-agent, https-require-a-client-certificate-in-csharp, https-serve-a-certificate-chain-from-an-agent, https-serve-a-certificate-chain-in-csharp, https-serve-a-pfx-certificate-from-an-agent, https-serve-a-pfx-certificate-in-csharp, mqtts-log-in-over-tls-from-an-agent, mqtts-log-in-over-tls-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/03-secure-servers/chapters/02-serving-over-tls`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 02:22 lane-1: started as author
- 2026-12-07 lane-1: rewrote the twelve C# programs under human-readable-csharp: domain names (workingFolder, baseUrl/helloUrl, lowestVersion, presentedCertificate, serverId, refusal/failure), booleans as questions (shouldRefuseBelowTls13, shouldAskForClientCertificate, shouldTrustRoot, shouldLogIn, isTls, wasPublished, wasFetched, isCertificateLoadFailure), short static local functions (StartHostAsync, ServerArgumentsFor, CurlArgumentsFor, ReportRefusedStart, ReportEndedExchangeAsync, FetchAsAsync, TryFetchWithTlsSrpAsync, ClientTlsFor, CertificateAndKeyFor, TrustedRootFor, WaitForLogLineAsync, WithoutLogPrefix, ReadRetainedMessageAsync, IsNothingRetained, TextOf), guard clauses, the mqtts poll as a plain while loop, one-operation-per-line LINQ for the stderr and log filters, explicit types for `await using` (SurlServer, not var). `#:package` lines, API and MCP tool names, arguments, file names, copyright lines and recipe.yml unchanged. recipe.adoc: no change needed; it names none of the programs' own variables or methods (it names `server.BoundUrl`, so `server` kept its name). Gates: lint.py 0 findings; verify.py -j 2 (pins .rel/p29, win-x64) all twelve `verified`; build.py --only the twelve keys clean. Default taken: the reflow reviewer is the runner's separate run (as in task 0248), so this lane wrote no Factory/Reviews file and left that part of the fifth box to it. Nothing staged or committed.
- 2026-12-07 02:33 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 02:33 lane-1: reflow review of 12 recipes: a separate reviewer run started
- 2026-12-07 02:36 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 02:37 lane-1: verify 12 recipes: 12 verified
- 2026-12-07 02:37 lane-1: gates passed; done
