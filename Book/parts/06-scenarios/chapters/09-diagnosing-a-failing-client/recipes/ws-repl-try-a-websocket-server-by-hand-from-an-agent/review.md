<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-repl-try-a-websocket-server-by-hand-from-an-agent

Verdict: send back

Checked against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, reading `recipe.yml` (5 cases), `recipe.adoc`, `verified.yml` and the generated Solution block; I ran `verify.py` for this key with the newest `.rel` pins: verified, about 25 seconds. This replaces the earlier review.

1. **The Solution does not solve the Problem (items 1, 3, 12).** The Problem is to send a message, read the reply and decide the next one. Through `curl-mcp` 0.4.0-preview.19 the reply never comes back; `solution` and `one-exchange-per-call` record the fault (empty `standardOutput`, `exitCode` 28, no frames). When Curl is fixed those cases fail and the Discussion turns false, and a Rust port would implement the fault. Satisfied by either: (a) a Curl release in which `--ws-repl` reads the tool's `stdin`, then re-pin, rewrite `solution` to expect `reply: hello` and the Discussion to match; or (b) hold the recipe back from `published` until then, with the fault filed as a Curl bug report. I did not change any case.
2. **Fixed (item 14): two ideas in one paragraph.** The `get_exchanges` paragraph ran into "The fault looks to be in `curl-mcp`..." with no blank line, so it read as one paragraph of about 75 words. I put a blank line between them.
3. **Not fixed (items 4, 5): claims with no case.** "`-sS` keeps `curl` quiet except for that line" (only `refused-upgrade` shows the line; no case runs without `-sS`), and "port `0` takes a free port" (used by every case, never claimed). The `--ws-repl` description (reads a line at a time, one text message each) restates the console twin, not a case here. Satisfied by trimming the `-sS` clause or adding a case; the rest can cite the twin or `<<surl-readme>>`.
4. **Not fixed (item 14): "Two failures stop a session..." holds two ideas** (the 404 refusal, and `-sS`). Split it, ideally with finding 3.
5. **Noted (item 7):** the 404 names why (no `--ws-echo`, so the path is looked up as a file) and the loosening option. Good.
6. **No change (items 2, 6, 8 to 11, 13).** The Problem is in the reader's words and the title is findable. Options used appear with what they do here. AI, MCP, SDK and JSON are spelled out; `--ws-subprotocol` and `-m` are explained. No exclamation marks, "simply" or "just". The last Discussion paragraph says when not to use it and links three alternatives, all of which exist.
