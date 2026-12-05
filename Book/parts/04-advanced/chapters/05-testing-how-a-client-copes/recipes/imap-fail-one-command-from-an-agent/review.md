<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-fail-one-command-from-an-agent
Verdict: accept with fixes
Checked against the pinned releases in `.rel/p23` (surl-mcp 0.1.16, release v0.1.16; curl-mcp 0.4.0.0, release v0.4.0-preview.8; ModelContextProtocol.Core 2.4.0) on windows, 2026-12-04: verify 10 of 10 cases before the fixes and 11 of 11 after; lint 0 findings after; `build.py` run; a scratch copy of the program for the exchanges behind the absent message, the `SEARCH` and the refused `SELECT`.

## Findings
1. Fixed. The Discussion said a missing message gives the same exit `78`, with no case. Added the missing case `absent-message` (UID 99 as Ann after Ann's rule is spent), with an `absent` mode in `fail-a-fetch.cs` that shares the code of `reply`. No existing case changed.
2. Fixed. It also said "only the response code in the server's text" tells a refused fetch from an absent message. The absent one is answered `A004 OK FETCH completed` and the refused one `A004 NO`. Rewritten to say that.
3. Fixed. "A `NO` refuses one command and the session stays, so a `SEARCH` ... is answered" gave the wrong reason: each `curl` tool call is its own connection, so the `search-unaffected` case says nothing about a session. It now says the rule covers `FETCH` alone.
4. Fixed. Claims with no case were removed: a non-zero exit "is also marked as a tool error"; `SELECT` refused "before any search is sent"; `chunks` "byte for byte". The first two held in the scratch run (`isError True`; no `SEARCH` on the wire). "The search after it works" now says "the same search again".
5. Fixed. "A mistyped rule cannot start a server that fails some other way" is wider than the test, which tries one reply of the wrong shape. Now "that mistake shows before any test runs".
6. Fixed. The Solution did not show the client's error, which the Problem asks to see, ahead of the long listing. Added the error line to the Solution sentence.
7. Fixed. Not spelled out or not explained: agent, Model Context Protocol (MCP), Uniform Resource Locator (URL), JavaScript Object Notation (JSON), unique identifier (UID), `;SECTION=TEXT`, `INBOX?ALL`, and `imap://127.0.0.1:0` with `bound_urls`.
8. Fixed. The Discussion did not say why the program waits before `get_exchanges`. Added one sentence on the bounded wait of 10 seconds.
9. Left, because cases are not the reviewer's to change: the claim of `select-fails` says "the first SELECT is answered NO", and its output shows only exit `67` and `Select failed`. The scratch run showed `A003 NO [UNAVAILABLE] store busy`, so the claim is true; an author revision could print that line in the case.
