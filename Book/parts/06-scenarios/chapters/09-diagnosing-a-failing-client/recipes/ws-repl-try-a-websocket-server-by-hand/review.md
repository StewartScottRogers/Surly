<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-repl-try-a-websocket-server-by-hand
Verdict: accept with fixes
Checked against REVIEW.md items 1 to 14, with the pinned release builds of .rel/p33 on 2026-12-11: surl 0.1.18 (win-x64) and Curl port 8.22.0 (Curl v0.4.0-preview.17); lint passes for this recipe, and verify.py gives 10 of 10 cases pass on windows (9 as written, plus the one the reviewer added).

## Findings

1. Truth (items 4 and 5), case added. The Discussion says a binary echo is printed as lowercase hexadecimal, but the only binary case echoes `abc` as `616263`, which has no letters, so the case could not tell lowercase from uppercase. The reviewer added case `hex-lowercase` (`/binary JZ` comes back as `4a5a`), run inline with `printf` so no new fixture was needed; it passes. No existing case was changed.
2. Truth (item 4), minor fix. "A session that closes, from either side, or whose connection ends, exits `0`" claimed exit 0 for a connection that drops without a close frame; no case covers that. The reviewer removed "or whose connection ends"; closes from the client (`close-1000`, `end-of-input`) and from the server (`too-big`) are covered.
3. Length (item 14), minor fix. Five Discussion paragraphs ran 75 to 130 words, each with two or three ideas. The reviewer split them without changing a word: the echo's purpose from what `--ws-echo` does, the server log from the ping, the doubled slash from `/close`, the server-side close from the end of input, the subprotocol refusal from the 404, and the wrong-recipe pointer from `--no-ws-repl`. Every paragraph is now 58 words or fewer.
4. Fitness and options (items 1, 3, 6): the Solution does what the Problem asks; every option in `recipe.yml` is explained as used here, and `-m 10` is called out as a guard for the checked runs, not something a person at the console needs.
5. Refusals, reader, machine, when not to use (items 7 to 13): the 404 says why (without `--ws-echo` the server serves files) and what changes it; the 1009 is tied to the `--max-message 10` the recipe sets; HTTP is spelled out and "read-evaluate-print loop" is spelled out for `--ws-repl`; no exclamation marks, "simply" or "just"; the case ids say what they check; the last paragraph says when to use `curl` without `--ws-repl` or `Curl.Api` instead, and the See Also links resolve.
