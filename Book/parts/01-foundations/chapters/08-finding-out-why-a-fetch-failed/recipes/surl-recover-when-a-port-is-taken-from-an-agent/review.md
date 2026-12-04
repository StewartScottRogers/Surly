<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-when-a-port-is-taken-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, recover-port.cs and verified.yml, with verify.py re-run on windows on 2026-12-03 using the pins in .rel/p23 (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8): verified.
## Findings
1. Fixed in recipe.adoc: the Discussion said `45` means the port is taken. `45` is any failed bind; `surl http://192.0.2.1:0` on the pinned build exits 45 with `Address not available`, which port 0 does not cure. The sentence now says the bind failed, the message says why, and port 0 gets round an address already in use. No case was added.
2. Fixed in recipe.adoc: "Only `45` is worth that retry" claimed more than the cases show. It now says the program retries only on `45`.
3. Fixed in recipe.adoc: URL was not spelled out. The Solution sentence now says Uniform Resource Locator (URL) on first use, reordered so that `transfer` reads correctly.
