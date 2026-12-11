<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: record-replay-record-and-replay-exchanges-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `Book/AI.md`, `recipe.yml` (6 cases), `program.cs`, and `verified.yml` (verified 2026-12-11 on Windows with curl-mcp 0.4.0.0, surl-mcp 0.1.18 and ModelContextProtocol.Core 2.4.0, all 6 cases pass). No case changed, so I did not re-run verify. `lint.py` reports nothing for this recipe after the fixes.

1. Fitness (items 1 to 3): pass. The Solution records with the server up, stops it with `stop_server`, and replays with nothing listening, which is the Problem exactly. `--max-time 10` is there to keep the test from hanging, and the Discussion says so. `--connect-to` is needed because the URL names `surl.test`, and the Discussion explains it. No change.
2. Truth (item 4), fixed: the last paragraph said "A replay reports no timings, since there was no connection". No case tests that, so I removed the claim and kept the pointer to <<http-find-a-slow-path-from-an-agent>>.
3. Truth (item 5), fixed: "`--record rec` changes nothing about the transfer" is a claim about everything, and the `solution` case proves only the body and the exit code. It now reads "leaves the answer as it was: the body comes back in `standardOutput` and the exit code is 0".
4. Truth (item 4), no change: "Without `-f` a 404 is a response like any other and is recorded, as the console recipe shows" is not a case here. It points to the console recipe's `record-a-404` case, which tests it, so it stands as a cited pointer.
5. Reader (item 9), fixed: JSON was used without being spelled out. It now reads "JavaScript Object Notation (JSON)".
6. Reader (item 8), fixed: "the console recipe" was mentioned in the Discussion with no link. On first mention it now links <<record-replay-record-and-replay-exchanges>>.
7. When not to use it (item 13), fixed with an added pointer: a reader who wants a log of a run to read, not to replay, is better served by the HTTP Archive (HAR) recipe in the same chapter. The last Discussion paragraph and See Also now link <<har-record-transfers-to-a-har-file-from-an-agent>>, with HTTP and HAR spelled out.
8. How long (item 14), fixed: four Discussion paragraphs were over 60 words (67, 69, 88 and 64 words). I split each one at its second idea: the `curl` tool's answer and the pass-through of `--record`/`--replay`; `stop_server` and the offline replay; a missing recording and how to tell it from a dead server; the confinement rule and the `../rec-outside` refusal. No wording changed except the fixes above.
9. Voice (item 10): pass. No exclamation marks, no "simply", no "just".
10. Machine (items 11 and 12): pass. The Problem is enough to choose the recipe from the index. The case claims give exact URLs, exit codes, failure kinds and the SHA-256 key rule (`GET <url>` plus a line feed), specific enough for a port.

No case was added and none was changed.
