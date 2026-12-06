# Reflow the C# of part 6, retries back off and faults, for readability (24 recipes)
key: reflow-csharp-06-06-retries-back-off-and-faults
kind: reflow
recipes: [ftp-retry-after-a-refused-login-from-an-agent, ftp-retry-after-a-refused-login-in-csharp, http-assert-a-clients-back-off-schedule, http-catch-a-hook-that-runs-too-long, http-fail-only-the-third-request, http-find-the-fault-that-broke-a-run, http-give-up-within-a-time-budget-from-an-agent, http-give-up-within-a-time-budget-in-csharp, http-retry-a-flaky-endpoint-from-an-agent, http-retry-a-flaky-endpoint-in-csharp, http-tell-a-clean-close-from-a-reset-from-an-agent, http-tell-a-clean-close-from-a-reset-in-csharp, http-tell-transient-from-permanent-errors-from-an-agent, http-tell-transient-from-permanent-errors-in-csharp, http-time-out-a-hanging-server-from-an-agent, http-time-out-a-hanging-server-in-csharp, http-tune-a-retry-policy-by-experiment, smtp-catch-a-duplicate-from-a-lost-reply-from-an-agent, smtp-catch-a-duplicate-from-a-lost-reply-in-csharp, smtp-chaos-test-a-mail-sender, smtp-fail-delivery-for-one-recipient, smtp-resend-after-a-dropped-connection-from-an-agent, smtp-resend-after-a-dropped-connection-in-csharp, surl-count-the-faults-that-fired]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/06-retries-back-off-and-faults`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
