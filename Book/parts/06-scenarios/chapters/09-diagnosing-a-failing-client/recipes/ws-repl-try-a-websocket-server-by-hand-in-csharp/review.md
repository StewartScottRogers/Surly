<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-repl-try-a-websocket-server-by-hand-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with recipe.yml, recipe.adoc, program.cs and verified.yml read (verified 2026-12-12, all seven cases pass on Windows, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.22). I did not re-run verify.py. No case was changed or added.

1. Fixed (items 4, 5): the Discussion said the client "prints [the exception] on its error output and answers exit `1`". The program prints `client said:` on standard output and chooses the `1` itself; no case shows anything on an error stream. Reworded to what the cases show.
2. Fixed (item 14): that paragraph held two ideas and ran about 65 words. Split in two: the exception handling, then the 404 refusal.
3. Left, for the author (item 7): the `--max-message` paragraph says what happens (the session closes, the line is not echoed) but not what the default limit is or that raising `--max-message` loosens it. No case states the default or a raised limit, so none can be claimed. A case that sends a line within a raised limit would let the Discussion say it.
4. Left (item 5): "a tool of your own keeps its real console input and needs no second process" is a design remark with no case, though the solution case runs in one process. Acceptable as a plain restatement; cut it if the author wants the strict reading.
5. Note: `verified.yml` lists Windows only. The recipe is not passing on Linux and macOS until CI writes those platforms.

Items 1 to 3, 6 and 8 to 13 are met: the Problem and title are findable, the options used are each explained, acronyms are spelled out, the voice is dry, and the recipe names `ConnectWebSocketAsync` and links the test recipe for when a test, not a person, is the client.
