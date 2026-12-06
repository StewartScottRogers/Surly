<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-measure-timings-under-a-delay
Verdict: accept with fixes
Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md; `verify.py http-measure-timings-under-a-delay` run on windows with the newest pinned programs: verified, 6 of 6 cases pass (surl 0.1.16, curl 8.23.0).
1. Fitness: the Problem is the reader's (find where the time went under a latency budget); the Solution is one command and nothing in it is only there to pass. The warm-up is needed for the `time_connect 0` claim. No change.
2. Minor fix: the Discussion said the first transfer of a `curl` process "carries a one-time set-up cost". No case measures that. Reworded to say what the case does show: the warm-up leaves an open connection, so the timed request has no connection set-up.
3. Minor fix: "so the claims hold on a loaded machine" was untested. Replaced with "not exact values".
4. Minor fix: "a slow network would show in `time_connect`, a slow body in the gap..." has no case. Prefixed "By those definitions" so it reads as a restatement of the cited curl manual, not a result of the test.
5. Left for the author: the reason for `stage=command` ("there is no path to match before then") is a claim about how the server works with no case of its own. It is supported only indirectly by the solution case, where the path rule holds. Cite `surl-readme` there if the readme says so, or add a case with another stage.
6. Truth: the refusal-style claims (whole segments, `/slowness.txt` not held), exit 28 with status `000`, and the two log lines are each covered by a case. The fast-path timings are ranges, as the Discussion says.
7. Reader: acronym HTTP is spelled out; no exclamation marks, "simply" or "just". The See Also links are pointers, not prerequisites. Only windows is verified so far; the other platforms are the factory's to run.
8. Machine: case ids and regexes are specific enough to port from.
No cases were changed or added.
