<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sse-read-a-server-sent-events-stream-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), reading `recipe.yml`, `recipe.adoc`, `verified.yml` (all seven cases `pass` on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18) and `watch-the-stream.cs`; `lint.py` reports nothing for this recipe after the fixes.

1. Item 14, fixed. The Discussion paragraph on `--sse` ran to 63 words and held two ideas: that `--sse` has no scheme of its own, and what `curl` writes for each event. Split into two paragraphs at "With it,"; no words changed.
2. Item 5, fixed. "runs `curl` in the same process, exactly as the command line would" claimed more than any case proves; `request-fields` shows only that the first request's fields match the console's. Dropped "exactly".
3. Item 12, not changed (cases are not the reviewer's to change). The claim of `surl-has-no-event-server` reads "a file of event text a server surl-mcp started serves comes as text/plain", which is hard to parse. A plainer wording for the author's next revision: "a server started by surl-mcp serves a file of event text as text/plain".
4. Items 1 to 4, 6 to 11 and 13 hold. The Solution does what the Problem asks and no more; `-m 20` is named in the prose as a guard only. Every option used (`--sse`, `-s`, `-S`, `-v`, `-f`, `-m`) appears with what it does here. The 404 is explained as not a stream, so not repeated, and the 204 as the server's stop. Every acronym is spelled out on first use. The last Discussion paragraph says when to use the console or C# recipe instead. The 3-second default is cited to `curl-adr-1067`, not claimed from a case.
5. Item 5, note only. The recipe has run only on Windows (`verified.yml`, `platforms: [windows]`), and the header comment in `recipe.yml` says so. The prose makes no platform claim, so nothing needs to change. Re-verify on Linux and macOS before the recipe moves out of `new-protocols`.
