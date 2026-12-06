<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-tell-a-clean-close-from-a-reset-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, reading recipe.yml, program.cs, recipe.adoc and verified.yml (verified 2026-12-05 on windows, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11: 8 of 8 cases pass). I did not re-run verify.py.
## Findings
1. Minor fix (Truth 4, 5): the Discussion said a clean close ends with a FIN and, over TLS, a `close_notify`, and that `Reset` is the default `Close`. No case tests any of these (the program sets `Close` in both runs). I removed the FIN and `close_notify` detail and the "default" claim, and now say the program sets `Close` on the rule in both runs.
2. Minor fix (Truth 4): "A rule like this has no place in a server outside a test, which is why a server has no faults until it is given some" had no case. Removed.
3. Minor fix (Truth 4): the response head's `Content-Length` of 2,000,000 had no case. Removed; the `200` status stays, with its citation.
4. Minor fix (Truth 5): "a reset throws away what had reached the client's socket and was not yet read" explained a mechanism the test did not show. Replaced with what `reset-keeps-at-most-what-was-sent` proves: no more than the body bytes sent, how many fewer varies with timing and platform.
5. Minor fix (Reader 9): "FIN" was an unspelled acronym; it went with finding 1.
6. No change: every remaining Discussion claim maps to a case: clean close (`solution`, `clean-keeps-every-byte-sent`), reset (`reset`, `reset-keeps-at-most-what-was-sent`), equal events (`event-is-the-same`, `event-is-the-same-graceful`), log lines (`log-names-the-clean-close`, `log-names-the-reset`). The macOS note rests on platforms.md and the reset cases skip macOS, as the Discussion says.
7. Not changed, for the author: the "timeout covers the body as well as the head" sentence is shown by the program's comment and no case. It is plain restatement of the option, so I left it. The reset cases accept status `200|0`, and the Discussion speaks only of the 200 head; a future port should read the case, not the prose, for that.
