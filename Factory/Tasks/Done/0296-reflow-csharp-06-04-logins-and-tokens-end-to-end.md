# Reflow the C# of part 6, logins and tokens end to end, for readability (17 recipes)
key: reflow-csharp-06-04-logins-and-tokens-end-to-end
kind: reflow
recipes: [http-exchange-a-password-for-a-token-from-an-agent, http-exchange-a-password-for-a-token-in-csharp, http-expire-a-token-mid-session-from-an-agent, http-expire-a-token-mid-session-in-csharp, http-expire-tokens-with-a-response-override, http-rotate-a-password-without-downtime-from-an-agent, http-rotate-a-password-without-downtime-in-csharp, http-rotate-a-proxy-account, http-stop-a-client-hammering-a-refused-login-from-an-agent, http-stop-a-client-hammering-a-refused-login-in-csharp, http-test-an-httpclient-app-against-surl, http-try-every-login-method-in-turn, imap-log-in-to-mail-with-a-token-from-an-agent, imap-log-in-to-mail-with-a-token-in-csharp, s3-refuse-a-request-from-a-skewed-clock, s3-sign-a-run-of-s3-requests-from-an-agent, s3-sign-a-run-of-s3-requests-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/04-logins-and-tokens-end-to-end`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 10:05 lane-2: started as author
- 2026-12-07 lane-2 (author): rewrote all 17 programs under the human-readable-csharp skill: StartHost for the MCP hosts, serverId/workingFolder/URL names in place of id/here/url, guard clauses in place of if/else (CallApi, RunLoginFlow, Send, Read, FetchOverFtp), named booleans (isGuessing, shouldCallTwice, hasTokenExpired, isOwnClient), explicit types for method results, collection expressions in place of Concat/Append chains, one-operation-per-line LINQ, and each mode or report moved into a short method (ShowTheTokenEndpoint, PrintRecordedLogins, WaitForEveryLogin, DescribeFailure, FindS3ErrorCode). The response override in http-expire-tokens-with-a-response-override is now a named local function, ExpireTheTokenAfterItsLifetime, still counting through Interlocked. Printed lines, their order and exit codes unchanged; `#:package` lines, API and MCP tool names, file names, arguments and the kept class names `TokenClient`, `OrdersApp` and `OffsetClock` unchanged. recipe.adoc: no change needed (every backticked name it uses is an API, tool, JSON field or a kept class name). lint.py <17 keys>: 0 findings. verify.py -j 3 <17 keys> on .rel/p29 (Surl v0.1.17, Curl v0.4.0-preview.13), Windows: all 17 verified (.rel/verify-0296-a.log, -b.log, -c.log). build.py --only <17 keys>: clean (.rel/build-0296.log). Review box left for the runner's fresh reviewer (Factory/Reviews/ is not the author lane's to write). Defaults taken: none. Nothing staged or committed.
- 2026-12-07 10:16 lane-2: verify 17 recipes: 17 verified
- 2026-12-07 10:16 lane-2: reflow review of 17 recipes: a separate reviewer run started
- 2026-12-07 10:20 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 10:22 lane-2: verify 17 recipes: 17 verified
- 2026-12-07 10:23 lane-2: gates passed; done
