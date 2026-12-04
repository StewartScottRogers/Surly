<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-despite-a-bad-recipient
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc and verified.yml, and a run of verify.py on 2026-12-03 with the .rel/p23 pins (surl 0.1.16, curl 8.22.0) on windows: 8 of 8 cases passed as found, 9 of 9 after the fixes; lint.py reports no findings.

## Findings
1. Fixed (rubric 4 and 5): "curl stops before DATA" had no case that showed it. nothing-for-dee only finds an empty mailbox, searched at once although delivery is asynchronous. Added the missing case `no-data-without-allowfails`: curl -v shows the two RCPT TO commands and error 55, and no DATA. The existing cases are unchanged.
2. Fixed (rubric 9): Simple Mail Transfer Protocol (SMTP) and Uniform Resource Locator (URL) were not spelled out. Both now are, in the first sentence of the Discussion.
3. Fixed (rubric 7): the Discussion did not name the option behind the refusal. It now says `--mail-domain` sets what the server serves, can be repeated, and is for your own domains. "The only domain it takes mail for" now ends "here".
4. Fixed (rubric 5): "every copy still says To: all four" went further than headers-unchanged, which reads Ann's copy only. It now says Ann's copy.
5. Left as is: the claim of headers-unchanged opens "The copies say nothing of the refusal", but the case reads only the To header of Ann's copy. A reviewer must not change an existing case. A later revision could narrow the claim to that header.
6. No other findings. The Solution answers the Problem, the options in the command are explained, and the cost of the option (exit 0 and no output with -sS) is stated and tested.
