<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-subprotocol-speak-a-subprotocol-over-websocket-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `program.cs`, `mcp.json` and `verified.yml` (all ten cases pass on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0). verify.py was not re-run: no case or program changed. `lint.py` passes after the fixes below.

1. Item 14, fixed. Three Discussion paragraphs ran past 60 words: the `v12.stomp` paragraph (69), the `get_exchanges` paragraph (91) and the back-to-back paragraph (62). Each is now split at its second idea: the NUL byte; the `101` naming no subprotocol; what `curl` writes after the opening messages.

2. Item 9, fixed. URL, TCP and HTTP were not spelled out on first use in the prose. Now: Uniform Resource Locator (URL), Transmission Control Protocol (TCP), Hypertext Transfer Protocol (HTTP).

3. Item 13, fixed. The when-not-to-use paragraph pointed at "the `stomp://` recipe in See Also" and "the GraphQL recipe" without links. It now links `stomp-send-to-a-queue` and `graphql-query-an-api-from-an-agent`, the agent-surface recipe for this reader. See Also gains `graphql-query-an-api-from-an-agent` beside the console recipe.

4. Item 5, fixed by citation. "It writes every message the server sends until the server closes" has no case: the echo server never closes, and `-m 2` ends every run. The sentence now cites `curl-adr-1085`, as the sentence before it does. A case with a server that closes after its echoes would prove it. surl 0.1.18 offers no such option, so no case was added.

5. Item 3, no change. `-sS` and `-m 2` are explained in the Discussion. `-m` is what a reader needs too, since `curl` listens until the server closes. `--ws-echo` stands in for a real subprotocol server and the Solution says so. No option is there only to make the test pass.

6. Items 1, 2, 4, 6, 7, 8, 10, 11, 12: no findings. Every claim in the Discussion is a case or restates one, or cites `curl-adr-1085`. The refusals are `curl`'s own, before any connection, and the Discussion says so. The Problem names all three subprotocols in the reader's words. The case ids are specific enough to port from. No cases were changed or added.
