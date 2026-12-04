<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-page-through-messages-from-an-agent
Verdict: accept with fixes
Checked against the pins in `.rel/p23` on 2026-12-03: surl and surl-mcp 0.1.16 (Surl d865bc0e1), curl and curl-mcp 0.4.0-preview.8 (Curl e3ec942795), ModelContextProtocol.Core 2.4.0, dotnet 11.0.100; `Book/REVIEW.md`, the `list_messages` schema from `tools/list` and `surl --help all`. After the fixes, `verify.py` passes 6 of 6 cases on windows, `lint.py` reports 0 findings and `build.py --only` renders the recipe.

## Findings

1. Fixed: three Discussion claims had no case (the fields of each message, the default `limit` of 100, the upper bound of 1000). **Added a case, `bounds`**: 101 messages, a page with no `limit` returns 100 with `has_more` true, each message carries `uid`, `size`, `flags` and `internal_date`, and a `limit` of 1001 is refused. The five earlier cases are unchanged.
2. Fixed, to support finding 1: `walk-mailbox.cs` gained the `bounds` mode and its header line, a message count of 101 for that mode, and a `Page` function that can leave `limit` out. The other modes send the same calls as before.
3. Fixed: the Discussion sentence "`limit` is 1 to 1000, 100 if left out" now states what `bounds` and `limit` show. "The date the store took it in" is now the field name, `internal_date`.
4. Fixed: the Solution said "both hosts" without naming them. It now names `surl-mcp` and `curl-mcp`, spells out Model Context Protocol (MCP) there, and says which one starts the IMAP server.
5. Fixed: Uniform Resource Locator (URL) is spelled out on first use.
6. Fixed: `--mail-domain` and `--mailbox` now say what they do here.
7. Note, no change: the program does not read the results of the two `curl` tool calls in the `deleted` mode. The deletion is still proved, because the 26th message by position becomes UID 27.
8. Note, no change: no case deletes the message whose UID is the cursor (UID 25 after page 1), and the Discussion makes no claim about it.
9. Note, no change: the title, "Paging Through Messages", does not name IMAP or the agent. The Problem sentence names the three terms a search or an index reader would need (`list_messages`, `after_uid`, `limit`), and the key carries the protocol.
