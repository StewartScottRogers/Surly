<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks4-reach-a-server-through-a-socks4-proxy-from-an-agent
Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc, socks.cs and verified.yml (status verified, all six cases pass, Windows only). I did not re-run verify.py; the recorded result is dated 2026-12-09.

1. Fixed (item 5): the Discussion said the server "connects only to loopback origins". The cases show loopback origins connecting and one outside address (192.0.2.1) refused; "only" generalised past that. Now: "It connected to loopback origins in these cases".
2. Fixed (item 5): "`curl`'s code for every SOCKS failure" claimed more than the two failing cases show. Now "for a SOCKS failure".
3. Fixed (item 5): "SOCKS hides nothing from whoever runs the server" was a general claim. Now "here the server's exchange holds the whole request", which is what `relayed-in-clear` proves.
4. Open, for the author (item 7): the Discussion says the server is surly about non-loopback origins but not why that is the default, nor whether any option loosens it. `surl-options` is empty and neither the case set nor the sibling console recipe names one. I did not invent an answer. Satisfied by: a sentence giving the reason, plus a case for the loosening option if one exists, or a sentence saying no option is exercised here.
5. Open, minor (item 4): the bytes `04 01` (version and connect command) in the Discussion are not asserted by any case; the cases assert the address in the output and the reply `00 5A`. Satisfied by a case on the request chunk, or by dropping `04 01`.
6. Observed, not a defect: the Discussion's opening paragraph on `SURL_MCP_ROOT` and `CURL_MCP_ROOT` describes socks.cs rather than a case; it is visible in the generated Solution block, so I left it.
7. Fitness, reader and voice (items 1, 2, 8 to 11): Problem and Solution match; acronyms (AI, MCP, SDK, SOCKS, HTTP) are spelled out on first use; no exclamation marks, "simply" or "just"; See Also links are pointers only.
