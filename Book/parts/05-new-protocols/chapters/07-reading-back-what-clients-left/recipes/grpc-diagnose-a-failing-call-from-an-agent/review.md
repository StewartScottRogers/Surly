<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpc-diagnose-a-failing-call-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, read-status.cs and verified.yml, and a fresh `verify.py` run on windows on 2026-12-05 with the pins in `.rel/p26` (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.11, ModelContextProtocol.Core 2.4.0): 4 of 4 cases pass.

## Findings

1. Fixed (rubric 8, 9): the Solution said "both hosts" without naming them. It now names `surl-mcp` and `curl-mcp` and spells out Model Context Protocol (MCP).
2. Fixed (rubric 9): URL is now spelled out on first use, and HPACK is glossed as the header compression of HTTP/2.
3. Fixed (rubric 5): "answers with whatever status its request asks for" claimed more than the cases try. It now says "the status its request asks for".
4. Fixed (rubric 5): `wait_for_event` was said to make sure the exchange is over, but the program does not check its result. It now says it waits up to ten seconds.
5. Fixed (rubric 7): the login refusal now says why it is the default and names `--allow-anonymous` as the option that loosens it.
6. Noted, no change: the program reads only the first exchange `get_exchanges` answers. The cases show that both of `curl`'s calls are in it with these pins. A client that used a second connection would need a loop over `exchanges`.
7. Noted, no change: most of the program is the HTTP/2 and HPACK decoder, because the record holds raw bytes. It could be much shorter if `surl-mcp` answered decoded headers.
8. Noted, outside this recipe: `Book/build/packages.yml` pins curl-mcp 0.4.0-preview.8, and this run used preview.11 from the newest local pins. `verified.yml` records the version as 0.4.0.0, which does not tell the two apart. The run left `verified.yml` unchanged.

No case was added or changed.
