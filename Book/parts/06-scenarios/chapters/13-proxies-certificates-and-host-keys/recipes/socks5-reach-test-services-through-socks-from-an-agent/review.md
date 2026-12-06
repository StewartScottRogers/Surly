<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks5-reach-test-services-through-socks-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, reading recipe.yml, recipe.adoc, through-socks.cs and verified.yml (verified 2026-12-06 on windows: surl-mcp 0.1.16, curl-mcp 0.4.0.0, both cases pass); I did not re-run verify.py.
## Findings
1. Fitness (1-3): the Problem is the reader's, the Solution answers it and nothing more; `--allow-anonymous` is needed by the FTP service and is explained. No finding.
2. Minor fix (rubric 9): the Problem said "SOCKS5" with no expansion. It now reads "Socket Secure version 5 (SOCKS5)".
3. Minor fix (rubric 4): the Discussion said "the proxy asks for no login". No case checks the method negotiation, so it was a guess; removed.
4. Minor fix (rubric 7): the refused-call paragraph named the refusal but not why it is the default. It now says surl takes no anonymous login unless asked, and that `--allow-anonymous` is the loosening option. The case `refused-call-recorded` supports the refusal itself.
5. Cases left unchanged. The earlier review.md was a self-review; this one replaces it.
6. Not changed, for the author: the title and the chapter heading still use "SOCKS" unexpanded; titles are index keys, so expanding them is the author's call.
