<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-give-up-within-a-time-budget-from-an-agent
Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, with `lint.py` (0 findings) and `verify.py` re-run on the pinned programs (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0): verified, 9 of 9 cases pass, one claim per case.

1. Fitness: the Problem is the reader's (a retrying client that must finish in bounded time) and the Solution delivers it: `--retry-max-time 5` ends in 5 to under 15 s with exit 22. Nothing in the program is only there to pass a test; the untimed warm-up is explained. No change.
2. Truth, minor fix: the Discussion said the first `curl-mcp` transfer "pays a one-time set-up". No case proves that. Reworded to say what the program does and why (the clock times the retry loop, not the first transfer).
3. Truth, minor fix: "each confined to the folder it runs in" claimed confinement, which no case tests. Reworded to "each told the folder it runs in".
4. Truth, noted, not changed: the sentence on how `--retry-max-time` is checked ("after each failed try ... time since the first try began") restates the curl manual, which is cited, and the cases prove only the range of 1 to 3 retries. Acceptable; a port should rely on the case ranges, not on that sentence.
5. Reader: acronyms (AI, HTTP, MCP, SDK, JSON) are spelled out on first use; no "just", "simply" or exclamation marks; the recipe reads alone, and See Also holds pointers only.
6. Machine: case ids and claims are specific, with ranges stated, so a port can implement from them.
7. Accuracy check on the cases: no case was changed or added; none was missing for a Discussion claim after the fixes above.
