# Reflow the C# of part 6, testing an app that sends mail, for readability (21 recipes)
key: reflow-csharp-06-01-testing-an-app-that-sends-mail
kind: reflow
recipes: [imap-test-a-shared-team-folder-from-an-agent, imap-test-a-shared-team-folder-in-csharp, pop3-empty-mailboxes-after-a-run, smtp-assert-mail-in-an-mstest-fixture, smtp-catch-every-address-in-one-mailbox-from-an-agent, smtp-catch-every-address-in-one-mailbox-in-csharp, smtp-check-a-mail-attachment-from-an-agent, smtp-check-a-mail-attachment-in-csharp, smtp-check-the-mail-an-app-sent-from-an-agent, smtp-check-the-mail-an-app-sent-in-csharp, smtp-collect-mail-as-it-arrives, smtp-fail-a-test-on-a-wrong-recipient-from-an-agent, smtp-fail-a-test-on-a-wrong-recipient-in-csharp, smtp-review-an-apps-mail-against-rules, smtp-route-mail-through-aliases-from-an-agent, smtp-route-mail-through-aliases-in-csharp, smtp-survive-a-temporary-rcpt-failure-from-an-agent, smtp-survive-a-temporary-rcpt-failure-in-csharp, smtp-test-a-password-reset-mail-from-an-agent, smtp-test-a-password-reset-mail-in-csharp, smtp-wait-for-mail-on-a-fake-clock]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/01-testing-an-app-that-sends-mail`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 09:02 lane-1: started as author
- 2026-12-07 09:14 lane-1: verify 21 recipes: 21 verified
- 2026-12-07 09:14 lane-1: reflow review of 21 recipes: a separate reviewer run started
- 2026-12-07 09:18 lane-1: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-07 09:20 lane-1: verify 21 recipes: 21 verified
- 2026-12-07 09:20 lane-1: gates passed; done
