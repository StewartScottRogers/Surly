<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-check-a-mail-attachment-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, check-attachment.cs and verified.yml, with `verify.py` re-run on the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, dotnet 11.0.100, ModelContextProtocol.Core 2.4.0) on windows, 2026-12-05: verified, 3 of 3 cases pass; `lint.py` reports 0 findings. No case was added or changed.

## Findings
All are minor and fixed in recipe.adoc.

1. Rubric 4: "`read_message` ... sets no flag" had no case; no case reads the flags. Removed the clause.
2. Rubric 5: "only the comparison finds them" was wrong for the mail with no attachment, which the empty-part check (and the missing `Content-Disposition` line) finds before any comparison. Now says that sending succeeds and the test has to find both mistakes.
3. Rubric 5: "fetching a part that is not there is not an error" was general; the `no-attachment` case proves it for part 2 of that mail. Narrowed to that.
4. Rubric 4 and 5: no case tests that the root variables confine the two hosts. Reworded to say the variables name the program's folder as each root.
5. Rubric 5: `mcp.json` was called "the same configuration", but it starts the servers with `dnx`, while the program starts them by name from the path. Now says so.
6. Rubric 9: spelled out Uniform Resource Locator (URL) and unique identifier (UID) on first use.
