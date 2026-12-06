<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5-share-a-subscription
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml (six cases), recipe.adoc and verified.yml (status verified, surl 0.1.16, curl 8.23.0, windows, 2026-12-06, all six cases pass), on 2026-12-06. I did not re-run verify.py; verified.yml is from today. This is a fresh review after task 0245, which removed the racy `second-run-retained-first` case and reworded the Discussion to what is certain.

## Findings

1. Fixed (minor): MQTT was never spelled out, and the Problem uses it first. It now reads "Message Queuing Telemetry Transport (MQTT) 5". The Discussion's "MQTT 5 is version 5.0 of the publish and subscribe protocol MQTT" now follows an expansion rather than standing in for one.
2. Open, for the author (not blocking): the Discussion says each `ping` replaces the retained `job-6`, so the monitor's first message on a second run is "`job-6` or a `ping`". No case shows this; it is the race hypothesis from task 0245, offered as a reason for not claiming anything. It is hedged ("depending on which `curl` the broker serves first") and is not a claim the recipe depends on. If the author wants rubric item 4 met strictly, reword it to "the script does not claim what the monitor is sent first on a second run against the same broker; start a fresh broker for each run" and drop the cause.
3. Open, for the author (not blocking): verified on windows only. The recipe stays in `new-protocols`; the Linux and macOS runs are what show the 0245 race is gone, and the Discussion no longer depends on it.
4. The `share.sh` comment says "after 20 s more"; the loop is 40 waits of 0.5 s, so at least 20 s. Left alone: it is a fixture and the cases are unchanged.

## Checked and fine

* Fitness: the Problem is the reader's and a search for "mqtt shared subscription workers" finds it; the Solution is the simplest two-program form (`$share/workers/jobs`, `%24` in the URL). `--topic "jobs;retain"` is there for the late-joiner cases and the Discussion says so; `--allow-anonymous` is explained as a loosening and the refusal case (exit 67, `0x87`) gives the default and why.
* Truth: every Discussion claim maps to a case: split (`solution`), exactly once (`each-once`), no retained for the group (`late-member-no-retained`), retained for a plain subscriber (`late-plain-retained`), invalid filter, exit 3 (`no-share-name-topic`), refusal, exit 67 (`no-anonymous`). Exit codes 0, 3, 28 and 67 are all exercised. The recipe claims only "at least one, at most five" per worker, which is what a broker free to choose can be held to.
* Reader and voice: no exclamation marks, no "simply" or "just"; URL and POSIX are spelled out; the See Also links to the C#, agent and plain-subscription recipes are pointers, not prerequisites, and all four folders exist.
* Machine: case ids are specific and `solution`'s regex pins the output shape, so a port can implement from the claims.
