<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ipfs-fetch-content-through-a-gateway-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), recipe.yml, recipe.adoc, program.cs and verified.yml (all six cases pass, Windows, surl-mcp 0.1.18, curl-mcp 0.4.0.0). I did not re-run verify.py.

1. Fixed (item 9): `MCP` and `JSON` were not spelled out. The Problem now spells out Model Context Protocol (MCP) and the Discussion spells out JavaScript Object Notation (JSON).
2. Fixed (items 4, 5): "in memory" had no case behind it. Removed.
3. Fixed (items 4, 5): "`surl-mcp` does not check that the names are content identifiers ... the bytes served are not checked" had no case. Replaced by a sentence saying only that the recipe does not show such a check.
4. Fixed (items 6, 8): the closing line on `-s` and `-S` was orphaned, and `-o` was described without naming its file. Both are now stated with what they do in these cases, including that `-o` writes `gateway-body.txt`.
5. Open, needs the author (rule "no file appears unannounced"): the `address` case writes `gateway-body.txt` beside the recipe through `-o`, and it is not a declared fixture. It is untracked and not ignored; do not commit it. Satisfied by a `.gitignore` entry or by the case writing to a throwaway path. I did not change the case.
6. Open, minor (item 5): the Problem says "so nothing reaches the public IPFS network". No case watches the network; it follows only from every case passing an explicit loopback gateway. Acceptable as a restatement, but the author may prefer "so the request goes to your gateway".
7. Open, minor (item 7): the `no-gateway` refusal (exit 37) says why it happens but not which option loosens it. It does: `--ipfs-gateway`, mentioned in the last sentence of that paragraph. Satisfied; noted only because the case depends on the machine having no gateway configured, which the Discussion already says.

Fitness, voice and machine items (1 to 3, 10 to 12) are met: the Solution is the simplest call, the title and Problem are searchable, no exclamation marks, "simply" or "just", and case ids and claims are specific enough to port. The See Also targets both exist.
