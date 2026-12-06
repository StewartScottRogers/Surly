# Reflow the C# of part 6, moving a client to another protocol, for readability (18 recipes)
key: reflow-csharp-06-07-moving-a-client-to-another-protocol
kind: reflow
recipes: [ftp-move-a-client-to-sftp-from-an-agent, ftp-move-a-client-to-sftp-in-csharp, ftp-plan-a-move-from-recorded-traffic, ftp-port-an-ftp-job-to-curl-api, http-check-a-ported-client-matches, http-move-a-client-to-https-from-an-agent, http-move-a-client-to-https-in-csharp, http-move-logins-from-basic-to-digest-from-an-agent, http-move-logins-from-basic-to-digest-in-csharp, http-move-uploads-to-s3-from-an-agent, http-move-uploads-to-s3-in-csharp, http-run-old-and-new-clients-side-by-side, mqtt-move-a-device-to-mqtt5-from-an-agent, mqtt-move-a-device-to-mqtt5-in-csharp, pop3-move-a-mail-client-to-imap-from-an-agent, pop3-move-a-mail-client-to-imap-in-csharp, tftp-move-a-firmware-fetch-to-http-from-an-agent, tftp-move-a-firmware-fetch-to-http-in-csharp]
depends: []
status: ready
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/07-moving-a-client-to-another-protocol`.
## Acceptance
- [ ] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [ ] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [ ] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [ ] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
