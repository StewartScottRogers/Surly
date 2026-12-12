<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-open-a-websocket-over-http2-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml (all ten cases pass, but on Windows only; I did not re-run verify.py).

1. Item 9 (acronyms), fixed: "TLS" and "UDP" were used or implied without being spelled out. "Transport Layer Security (TLS)" is now spelled in the h3 paragraph, and QUIC is glossed as built on User Datagram Protocol (UDP).
2. Item 14 (paragraph length), fixed: the `start_server` paragraph ran to about 75 words; split in two at the echo scenario.
3. Items 4 and 5 (claims with no case), fixed: "No `curl` option makes it ask anyway; the fix is on the server" claimed a negative no case proves; now "`curl` does not ask anyway", which `setting-not-advertised` shows. "Neither `surl-mcp` nor this front speaks extended CONNECT over HTTP/3" had no case (it lived only in a recipe.yml comment); replaced by what the recipe does show: HTTP/3 only as the refusal.
4. Item 1, not changed: the Solution is three sentences before the generated block, where AI.md asks for one. It needs the front explained, so I left it for the author.
5. Item 8, not changed: the recipe is readable alone; the See Also and the closing pointer to the console and C# twins are pointers only.
6. Not blocking: status is `verified` on Windows alone; Linux and macOS are still to come before `published`.

No cases were added or changed.
