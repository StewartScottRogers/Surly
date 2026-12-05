<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5-share-a-subscription
Verdict: accept with fixes
Checked against Book/REVIEW.md, the MQTT Version 5.0 OASIS Standard (sections 3.3.1.3, 3.8.4 and 4.8.2), and the pins in .rel/p23 (release surl 0.1.16, curl package 0.4.0-preview.8, which reports 8.22.0) on 2026-12-05: lint 0 findings, verify 7 of 7 cases pass on windows.

## Findings

All are fixed. The six cases that were there are unchanged.

1. Missing case, added: `second-run-retained-first`. Running share.sh again against the same broker delivers the retained `job-6` to the monitor before the new run's messages, and the recipe did not say so. The case checks the first line of `monitor.txt`, not the count: the script's wait can be satisfied by the retained message plus five jobs before the sixth reaches the monitor, so a second run printed `monitor: 7 jobs` by hand and `monitor: 6 jobs` under verify. The Discussion now says the monitor's file starts with the old `job-6`, that the count includes it, and to start a fresh broker for each run.
2. Wrong section cited. That retained messages are not sent for a shared subscription is stated in section 4.8.2 (and 3.8.4) of the standard; the recipe cited 3.3.1.3. Changed to 4.8.2.
3. "Each curl takes a second or more to start and connect, so the script as a whole can take a minute" had no case, and two runs by hand with these pins took under 3 s each. Sentence removed. The `-m 120` and `timeout: 150` ceilings stay.
4. The refusal of a client with no login did not say why it is the default. Added the reason beside `--allow-anonymous`.
5. `-m 5` was used in two cases and not explained. Added.
6. "A worker that joins the group after the run" now says the first two workers are gone by then, which is the situation the case tests.
7. URL and POSIX were not spelled out. Done.
8. "`curl` without `-d`" named an option the recipe does not use. Now "with no data to send".

## Left as it is

* Verified on windows only. The recipe stays in `new-protocols` until it has been verified on all three platforms.
* The comment in share.sh says it waits "20 s more" for the jobs; that is 40 waits of 0.5 s, so at least 20 s. Not worth a change to the fixture.
