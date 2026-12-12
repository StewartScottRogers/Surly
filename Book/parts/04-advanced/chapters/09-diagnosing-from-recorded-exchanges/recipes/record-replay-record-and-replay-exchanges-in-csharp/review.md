<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: record-replay-record-and-replay-exchanges-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading AI.md, recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all 7 cases pass on Windows only, dotnet 11.0.101, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19, 2026-12-11); I did not re-run verify.py. The three See Also recipes and the bibliography keys exist.

1. Item 14 (fixed): the last Discussion paragraph joined two ideas, the program's output lines and when this recipe is the wrong choice, at about 60 words. Split into two paragraphs. No wording changed.
2. Items 1 to 3 met: the Solution is the record run plus the replay run, using only the two extension options; `RecordExchanges` and `ConnectTo` are in the program for the server count and for reaching the server, and the Discussion says so.
3. Items 4 to 7 met: each Discussion claim restates a case (solution, replay, no-replay, not-recorded, method-in-key, record-404, replay-404). The refusals (no recording, wrong method) say what is thrown and with which `Code`. There is no loosening option to name; the recipe states that a miss is an error rather than a fall-through to the network.
4. Items 8 to 13 met: readable alone, CI spelled out, voice plain, no exclamation marks, "simply" or "just". The wrong-choice case (needs live server behaviour; wants a human-readable trace) names and links the HAR recipe. Case ids and claims are specific enough to port.
5. Nit, left: "URL" is not spelled out on first use. Left because it is a term the reader's search will use; the author may decide.
6. Platform note: verified on Windows only so far; Linux and macOS results are still to come (not a prose matter).
