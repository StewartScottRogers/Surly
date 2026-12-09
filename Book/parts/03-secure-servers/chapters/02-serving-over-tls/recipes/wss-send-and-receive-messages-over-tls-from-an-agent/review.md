<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wss-send-and-receive-messages-over-tls-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, reading recipe.yml, recipe.adoc, program.cs, mcp.json and verified.yml (status verified, 2026-12-09, windows, all three cases pass). I did not re-run verify.py.

Minor fixes I made in recipe.adoc:

1. Item 5: "makes the server send each message it receives straight back" became "the message it receives". The test sent one message; "each" had no case.
2. Item 4: "a WebSocket stays open until someone closes it" is a general claim with no case. It now says that after the echo the connection stays open and `curl` keeps listening, which the `exitCode` 28 case shows.
3. Item 5: "no message was sent" (untrusted) became "so no reply came back". The case proves empty standardOutput, not that nothing was sent.
4. Item 5: "must not use it" became "should not use it"; it is advice, not something a case proves.

Findings left for the author (no change made):

5. Item 4: the `-s` option has no case and no claim; the Discussion only says what it does in general. It is harmless but could be dropped from program.cs, or given a case.
6. Item 4: the claim that `SURL_MCP_ROOT` and `CURL_MCP_ROOT` "confine" the hosts to the folder is not tested here (no case reads a file outside it). It is a plain description of the program's setup; a case would settle it.
7. Item 5/12: the untrusted case's own claim ends "so no message was sent". Its test proves only exitCode 60 and empty output. I may not change cases; consider rewording the claim to match the Discussion.
8. Item 4: rfc8446 (TLS 1.3) is cited for TLS in general; no case shows which TLS version was negotiated.

Items 1, 2, 3, 6 (the refusal and the loosening options `--cacert` and `-k` are named), 8, 9 (acronyms spelled out on first use), 10, 11 and 12 pass.
