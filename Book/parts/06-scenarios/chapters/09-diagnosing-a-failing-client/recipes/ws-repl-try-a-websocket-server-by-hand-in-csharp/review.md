<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-repl-try-a-websocket-server-by-hand-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with recipe.yml, recipe.adoc, program.cs and verified.yml read, and `verify.py` re-run (verified, all seven cases pass, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19). No case was changed or added. Lint reports nothing for this recipe (the 39 lint findings elsewhere in the book are other recipes' links).

1. Fixed (items 4, 5): the Discussion said `/close` "sends a close frame with code 1000, normal closure, and nothing typed after it is sent". No case proves the code or the dropped lines. Reworded to what the cases show: `/close` ends the session and prints nothing.
2. Fixed (items 4, 5): "pings, pongs and closes are never shown" used "never" with no case for pongs. Reworded to the ping and the close, which the solution case shows print nothing.
3. Fixed (item 5): "the client refuses anything but `101 Switching Protocols`" generalised from the one `404` case. Reworded to the refused upgrade, which should answer 101.
4. Fixed (item 4): the `--no-ws-repl` "that undoes `--ws-repl` on a command line" had no case on the command line. Now says only that `Curl.Api` has no `no-ws-repl` option, which `no-ws-repl-unknown` proves.
5. Fixed (item 9): "URL" was used unexpanded; now Uniform Resource Locator (URL).
6. Fixed (item 14): the first, third, fifth and sixth Discussion paragraphs ran past 60 words with more than one idea; split at the idea boundaries. Paragraph text is otherwise unchanged.
7. Left, for the author (item 7): the `--max-message` refusal says what happens but not what the default limit is or that raising `--max-message` loosens it. No case states the default, so none can be claimed; a case that sends a line within a raised limit would let the Discussion say it.
