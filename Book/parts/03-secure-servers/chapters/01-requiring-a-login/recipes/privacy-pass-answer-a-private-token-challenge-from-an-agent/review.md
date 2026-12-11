<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: privacy-pass-answer-a-private-token-challenge-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, reading `recipe.yml`, `recipe.adoc`, `answer-the-challenge.cs`, `mcp.json` and `verified.yml` (all 13 cases pass on Windows, 2026-12-11, surl-mcp 0.1.18, curl-mcp 0.4.0.0); `lint.py` passes after the fixes. verify.py was not re-run: the fixes touch prose only.

1. Fixed (item 14). The paragraph on token type 2 and blinding ran to 70 words with two ideas. Split it after the citation of RFC 9474: blinding in one paragraph, "So the issuer signs without seeing what it signed" and the stand-in's evidence for it (case `token-contents`) in the next.
2. Fixed (items 4 and 6). "`-o` sends the body to a file inside the folder, where only those lines matter" was unclear about what `-o` does here. Now "`-o` sends the body to a file inside the folder, out of the way of those lines", which says only what case `verbose-shows-both-tries` shows.
3. Note, no change (item 8). See Also links `privacy-pass-answer-a-private-token-challenge-in-csharp`, which is not written yet (task 0460 is parked). Lint reports it as pointing at no recipe yet, and the site shows such a link as a planned title marked to come, so it is a pointer, not a prerequisite. Drop or keep it when task 0460 is decided.
4. Note, no change (item 5). The claim of case `issuer-refuses` says "anything but success, here 403", but only 403 is run. The Discussion says only 403, which is right; the claim's "anything but success" is wider than its case. Cases are not the reviewer's to change; the author may narrow the claim in a revision.
5. Fitness, truth, reader and machine items otherwise hold. The Solution solves the Problem as stated; every option used (`--privacy-pass`, `-s`, `-S`, `-f`, `-v`, `-o`) and both tools (`curl`, `transfer`) are explained as they act here; each Discussion claim maps to a case; acronyms (AI, MCP, SDK, URL, RSA, PSS, SHA, HTTPS) are spelled out on first use; the stand-in is stated plainly as a stand-in, with what the recipe does and does not claim; when-not-to-use names the OAuth 2.0 agent recipe and the `transfer` tool's limit. No exclamation marks, no "simply" or "just".
