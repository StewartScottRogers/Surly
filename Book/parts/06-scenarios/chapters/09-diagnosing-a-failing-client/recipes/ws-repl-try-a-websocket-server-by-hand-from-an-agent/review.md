<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-repl-try-a-websocket-server-by-hand-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, reading `recipe.yml` (9 cases), `recipe.adoc`, `verified.yml` and `try-websocket.cs`; I ran `verify.py` for this key with the `.rel/p35` pins: verified (Windows). This replaces the earlier review, whose finding 1 (the reply never came back) no longer applies: `solution` now expects `reply: hello`, `616263` and the empty ping reply.

1. **Fixed (item 14): long paragraphs split.** The first Discussion paragraph (about 65 words, two ideas: how the server is started, why an echo) is now two. "Two failures stop a session..." held the 404 refusal, the `-sS` remark and the opening sentence together; it is now three short paragraphs.
2. **Fixed (item 5): overclaim.** "Pings, pongs and closes never reach `standardOutput`" had cases only for the ping and the no-stdin close. It now reads "In these runs a pong or a close does not reach `standardOutput`".
3. **Fixed (items 4, 6): `-sS` clause.** "`-sS` keeps `curl` quiet except for that line" had no case without `-sS`. It is now its own sentence saying what the option does on these calls (silent, errors still printed, so `standardError` holds only the refusal line), which `refused-upgrade` shows. I added no case.
4. **Not fixed (items 4, 5): the `-m 10` guard.** "A guard, so a server that never answers cannot hold the agent" has no case; only `no-ws-repl` (`-m 3`, exit 28) shows `-m` firing. Satisfied by trimming the sentence to "`-m 10` bounds each call" or adding a case with a silent server.
5. **Not fixed (item 7): `--ws-repl` with `--ws-subprotocol`.** The refusal is stated but not why it is the default (the loop sends text lines and has no subprotocol framing is a guess; the Discussion rightly does not guess). Satisfied by one sentence from the Curl documentation, with a citation key, saying why.
6. **Noted (item 7):** the 404 refusal names why (without `--ws-echo` the path is looked up as a file) and the option that changes it.
7. **No change (items 1 to 3, 8 to 13).** The Solution solves the stated Problem, and the title and first sentence are findable. Options used appear with what they do here. AI, MCP, SDK and JSON are spelled out on first use. The voice is plain, with no exclamation marks, "simply" or "just". The last paragraph says when not to use it and links two recipes; the console twin is in See Also; all three linked recipes exist. Cases carry specific stdout, exit codes and frame records, enough for a port to implement.
