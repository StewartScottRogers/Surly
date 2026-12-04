<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-search-a-mailbox-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, search-mailbox.cs and verified.yml, with `build/verify.py` re-run on windows on 2026-12-03 using the `.rel/p23` pins (Surl v0.1.16, surl-mcp 0.1.16; Curl v0.4.0-preview.8): 6 of 6 cases pass; `build/lint.py` reports 0 findings after the fixes.

## Findings

1. Fixed. The Discussion said an agent testing a mail client's unread count "should fetch before the client looks". That is backwards: the fetch marks messages `\Seen` (case `fetch-marks-seen`), so fetching first changes the count. It now says to fetch only after the count has been checked, or not at all.
2. Fixed (rubric 8 and 9). "Both hosts" was never named in the prose. The Solution now names `surl-mcp` and `curl-mcp` and spells out Model Context Protocol (MCP). Uniform Resource Locator (URL) and JavaScript Object Notation (JSON) are now spelled out on first use.
3. Fixed (rubric 5). "The agent reads the list, not the exit code" implied an exit code for an empty search, which no case prints: the program does not show the exit code of `UID SEARCH`. The sentence now says only that there is nothing to fetch. "And nothing else" became "with no numbers after it".
4. Fixed. Message numbers close up when a message is expunged, not when it is only flagged deleted; "deleted" became "expunged" in that sentence.
5. No change needed. The last two inferences in the Discussion (message number 2 read as a UID names the expunged message; 4 names the lunch invitation) restate case `numbers-not-uids` and the seeding order in the program.

No case added or changed.
