# Reflow the C# of part 2, routing mail for a domain, for readability (18 recipes)
key: reflow-csharp-02-08-routing-mail-for-a-domain
kind: reflow
recipes: [imap-enforce-a-mailbox-quota-from-an-agent, imap-enforce-a-mailbox-quota-in-csharp, imap-share-a-folder-between-mailboxes-from-an-agent, imap-share-a-folder-between-mailboxes-in-csharp, imap-start-a-mailbox-with-folders-from-an-agent, imap-start-a-mailbox-with-folders-in-csharp, pop3-limit-a-mailbox-to-imap-from-an-agent, pop3-limit-a-mailbox-to-imap-in-csharp, smtp-catch-mail-for-unknown-addresses-from-an-agent, smtp-catch-mail-for-unknown-addresses-in-csharp, smtp-forward-mail-with-an-alias-from-an-agent, smtp-forward-mail-with-an-alias-in-csharp, smtp-load-mailboxes-from-a-csv-file-from-an-agent, smtp-load-mailboxes-from-a-csv-file-in-csharp, smtp-send-despite-a-bad-recipient-from-an-agent, smtp-send-despite-a-bad-recipient-in-csharp, smtp-serve-two-mail-domains-from-an-agent, smtp-serve-two-mail-domains-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/08-routing-mail-for-a-domain`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
