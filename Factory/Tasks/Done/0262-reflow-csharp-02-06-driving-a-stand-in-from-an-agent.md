# Reflow the C# of part 2, driving a stand in from an agent, for readability (21 recipes)
key: reflow-csharp-02-06-driving-a-stand-in-from-an-agent
kind: reflow
recipes: [ftp-list-and-upload-from-an-agent, ftp-upload-and-fetch-over-http-from-an-agent, http-accept-uploads-from-an-agent, http-follow-events-as-they-come-from-an-agent, http-hand-a-file-between-two-servers-from-an-agent, http-put-and-delete-files-from-an-agent, http-reset-and-snapshot-from-an-agent, http-seed-binary-files-from-an-agent, http-share-a-folder-read-only-from-an-agent, http-wait-for-an-event-from-an-agent, imap-list-mailboxes-and-counts-from-an-agent, imap-page-through-messages-from-an-agent, imap-search-a-mailbox-from-an-agent, imap-seed-a-thread-of-replies-from-an-agent, mqtt-publish-from-an-agent, mqtt-read-a-retained-message-from-an-agent, pop3-retrieve-and-delete-from-an-agent, smtp-catch-a-refused-seed-from-an-agent, smtp-confirm-a-delivery-without-polling-from-an-agent, smtp-seed-mail-from-an-agent, smtp-serve-a-mail-domain-from-an-agent]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/06-driving-a-stand-in-from-an-agent`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 18:58 lane-1: started as author
- 2026-12-06 19:10 lane-1: verify 21 recipes: 21 verified
- 2026-12-06 19:10 lane-1: reflow review of 21 recipes: a separate reviewer run started
- 2026-12-06 19:28 lane-1: reflow review written; the reviewer changed 3 recipe(s)
- 2026-12-06 19:30 lane-1: verify 21 recipes: 21 verified
- 2026-12-06 19:30 lane-1: gates passed; done
