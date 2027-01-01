<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: syslog-check-what-a-program-logs

Verdict: accept

Checked by its author against Book/REVIEW.md (items 1 to 14), Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33; no separate reviewer has read it.

1. Syslog has no reply, so the read can in principle come before the collector has published the message, and then finds nothing. The read has a connection to make and two round trips to wait for, so it has not been seen. The C# and agent twins poll.
2. Item 4: what `curl` uses for `host` and `time` when they are left out is from Curl's help; no case shows it, since the values change.

2027-01-01 (Surly Cookbook Author): item 2 now has the case `host-and-time-left-out`; it checks that both are filled in, not that the name is this computer's.
2027-01-01 (independent reviewer, who did not write the cases): checked `host-and-time-left-out`; it proves what its claim says. Accept.
