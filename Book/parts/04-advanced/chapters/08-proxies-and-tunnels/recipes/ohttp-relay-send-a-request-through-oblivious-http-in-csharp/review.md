<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-send-a-request-through-oblivious-http-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, `recipe.yml` (ten cases), `recipe.adoc`, `through-the-relay.cs` and `verified.yml` (status verified, all ten cases pass, Windows only, 2026-12-11). I did not re-run `verify.py`; the cross-referenced recipes exist in the chapter.

Minor fixes I made to `recipe.adoc` (no case changed):

1. Item 9: "Oblivious HTTP" first appears in the Problem, but "Hypertext Transfer Protocol" was spelled out only in the Discussion. Spelled it out in the Problem; removed it from the Discussion. Also spelled out URL on first use.
2. Item 14: three Discussion paragraphs ran past 60 words (the `ExtensionOptions` paragraph, the `ohttp.log` paragraph, the closing exceptions-and-setup paragraph). Split each at an idea boundary.
3. Items 4 and 5: "so the transfer itself contacts only the relay" has no case (the log is not printed for `keys-from-file`). Removed the clause.
4. Items 4 and 5: "On a real network the gateway would see the relay's address and never the sender's" was a guess. Replaced with a statement that the test does not show the addresses split. Also dropped "which only this client can open" and "round trip ... to trust", which no case proves, and reworded the last as "a hop and two servers to run".

Findings left for the author:

5. Item 1: the Problem says "so the server never learns the sender's address". The test runs on loopback, where every address is `127.0.0.1`, so no case shows that. The Discussion now says so honestly, but the Problem still promises it. Either reword the Problem to the property the test shows (the gateway sees the request and the relay does not see its headers), or add a case with a second loopback address (127.0.0.2) for the sender.
6. Item 4: Discussion says `ohttp-keys` fetches a value starting `https://`. Only `http://` and a file path have cases. Add an https keys case or say "`http://` or a file" only.
7. Item 7: the relay-refuses and bad-keys paragraphs say what is thrown but not why those are the defaults (an error from the relay is not retried or hidden). Add one sentence if a case supports it.
8. Item 8: the Solution is one long paragraph before the generated block, not one sentence. It reads alone, which is the point, so I left it.
9. Verified on Windows only; Linux and macOS statuses are missing from `verified.yml`. The recipe needs `python3` on the path, which it states.
