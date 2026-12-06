<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-time-out-a-hanging-server-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, hang.cs and verified.yml (status verified 2026-12-05, surl-mcp 0.1.16, curl-mcp 0.4.0.0, Windows, 3 of 3 cases pass); I did not re-run verify.py.

1. Fixed (minor): "URL" was not spelled out on first use; the Discussion now says Uniform Resource Locator (URL) at `bound_urls`.
2. Fixed (minor): "For one, the program uses" read oddly; now "To retry, the program uses".
3. Open, not blocking: the Discussion says `stage=command` waits until a request has arrived so the connection is accepted at once. No case separates this from other stages, so it is an explanation rather than a proven claim (rubric 4). Either drop the clause or add a case.
4. Open, not blocking: the third scenario (`curl` tool with `--retry`) goes beyond the stated Problem and Solution, which cover only `transfer` timing out. Its case is sound and the Discussion is honest about it, but a one-clause mention in the Problem or Solution would match rubric 1.
5. Checked and fine: the three cases back the Discussion's claims (exit 28 with `CurlExit`, wait-out at 200 without a limit, one retry with `200 1`, one `delay` event on `/hello.txt`, `f1` remaining 0); case ids are specific enough for a port; no exclamation marks, "simply" or "just".
