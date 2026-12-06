<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-give-up-within-a-time-budget-in-csharp

Verdict: accept with fixes

Checked against REVIEW.md, with `verify.py` re-run on 2026-12-05 against Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11 and dotnet 11.0.100: verified, 8 of 8 cases pass on Windows. I read recipe.yml, recipe.adoc, budget.cs and verified.yml.

Fixes I made (all in recipe.adoc, no case changed):

1. Item 9: "ID" was not spelled out. Now "identifier (ID)".
2. Item 4: "a one-time set-up of a few seconds" had no case behind "a few seconds". Dropped the duration.
3. Item 5: "A client that wants bounded time needs both limits" was stronger than the test. No case runs the hang scenario without a `Timeout`. Replaced with what the cases show: the budget is checked only between tries, and the one-second `Timeout` ends each try here.

Findings left for the author (none blocks acceptance):

4. Item 4: "`SurlFault.Delay` at its default stage holds each new connection 1.5 seconds before the server reads from it, as `surl --fault delay;ms=1500` does" has no case of its own. The `loop-bounded` and `no-budget-takes-longer` timings are consistent with it; the console equivalence is not tested. A case or a citation would settle it.
5. Item 4: "a try would wait the five seconds" (hang scenario without a `Timeout`) is a prediction, not a checked claim. A fourth hang scenario with no `Timeout` would prove it: the try would last five seconds and then succeed, ending the loop with exit 0.
6. Item 4: "A retry already decided on still runs, so the loop can end after the budget by one wait and one try" restates the loop's code, and the `[1-3]` and `<10 s` bounds allow it, but no case pins it.
7. Items 1 to 3, 8, 10 and 11: no problems. The Problem is in the reader's words, the Solution is the simplest the two APIs allow (Curl.Api has no retry option, which the Discussion says), and every option used is explained as used here. The recipe reads alone; the See Also links are pointers only. No exclamation marks, "simply" or "just". Item 7 does not apply: the server refuses nothing.
8. Item 12: case ids are specific, and the regex ranges (`[1-3]`, 5 to 10 s, 3 to 8 s) give a port enough to implement from.
