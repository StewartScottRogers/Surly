<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-give-up-within-a-time-budget
Verdict: accept with fixes
Checked against Book/REVIEW.md, with `verify.py` run on 2026-12-05 against the pinned Surl 0.1.16 and Curl 8.23.0: 7 of 7 cases pass on Windows.

1. Fitness: the Problem is the reader's (bound a retry loop's total time), the Solution answers it with one command and timed checks, and the options used are the ones needed. No finding.
2. Fixed (minor): the Discussion said `--retry-delay 1` waits "instead of doubling". No case shows the default doubling. Reworded to "a fixed one second".
3. Fixed (minor): "Ten retries could take minutes against a server like this one" had no case, and with a one-second delay and 1.5-second tries it is not true. Reworded to say only that the count alone limits them.
4. Fixed (minor): "A retry it has already decided on still runs, so the loop ends after the budget by at most one wait and one try" is a general claim with no case; the cases show only "at least the budget, under twenty seconds". Removed the sentence.
5. Fixed (minor): "the first transfer's one-time set-up" was a guess with no case. Removed.
6. Fixed (minor): "POSIX" was not spelled out on first use in the prose. It now reads "Portable Operating System Interface (POSIX)".
7. Fixed (minor): `-o` is used in the timed cases but the Discussion did not say what it does here. Added one sentence.
8. Left as is: "The first rule acts when a connection is accepted and the second when a request arrives" is backed only indirectly (the log shows the connection held and the request answered). Acceptable as a restatement of the log lines.
9. Left as is: `-o` is missing from `curl-options` in `recipe.yml`. That is a specification change the reviewer may not make; the author may add it. No case was changed or added.
10. Cross-references in See Also all resolve, and the recipe reads alone. Voice is plain, with no exclamation marks, "simply" or "just".
