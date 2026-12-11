<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: checksum-verify-a-download-against-its-digest-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, recipe.yml (5 cases), recipe.adoc, fetch-checked.cs, mcp.json and verified.yml (all 5 cases pass, 2026-12-11, Windows only, curl-mcp 0.4.0.0, surl-mcp 0.1.18). verify.py was not re-run: verified.yml is from today against the current pins and the fixes below touch prose only. The console twin's recipe.yml was read to check the claims the Discussion borrows from it.

1. Fixed (item 4, item 5). The Discussion said `--remove-on-error` deletes "even a good copy saved there earlier". No case in this recipe proves it. The console twin's case `good-copy-overwritten` does, so the sentence now cites it with a link to <<checksum-verify-a-download-against-its-digest>>.
2. Fixed (item 4). "Without it the error page would be hashed and refused as a mismatch" has no case here. It now cites the console twin's case `missing-file-without-f`.
3. Fixed (item 5). "So every option of the console twin works here unchanged" was an "every" with no case. It now reads "so it takes the same options as the console twin."
4. Fixed (item 14). The `-f` / `-s` / `-S` / exit-code paragraph ran about 70 words on two ideas. It is now split in two: the `-f` paragraph, then `-s`, `-S` and the exit codes the program returns.
5. Not fixed, noted (item 8). See Also links <<checksum-verify-a-download-against-its-digest-in-csharp>>, which does not exist yet. lint.py reports it as pointing at no recipe. site.py shows it as "to come", so it does not block this recipe, but the link stays unresolved until that twin is written.

Items 1 to 3, 6, 7 and 9 to 13 hold. The Solution solves the Problem: the download goes to a `.part` file, `--remove-on-error` cleans it up, and the file moves into place only on exit 0. Every option is explained for this use. Every acronym (AI, SHA, MCP, SDK, JSON, HTTPS) is spelled out. The last Discussion paragraph says when to use <<http-verify-a-download-checksum-from-an-agent>> instead. No case was added and no case was changed.
