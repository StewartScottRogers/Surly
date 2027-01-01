<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: syslog-check-what-a-program-logs-in-csharp

Verdict: accept

Checked by its author against Book/REVIEW.md (items 1 to 14), Surl.Api 0.4.0-preview.38 and Curl.Api 0.4.0-preview.33; no separate reviewer has read it.

1. Item 4: that datagrams may overtake one another is the nature of UDP; no case shows it.

2027-01-01 (Surly Cookbook Author): item 1: reordering cannot be made to happen on loopback, so the sentence now cites RFC 5426.
2027-01-01 (independent reviewer, who did not write the cases): RFC 5426 section 4.4 does say datagrams may arrive out of order; added it to the references and See Also. Accept.
