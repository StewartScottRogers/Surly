<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-serve-a-mail-domain-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `serve-domain.cs`, `verified.yml`, a fresh `verify.py` run on windows (verified) with the `.rel/p23` pins (Surl v0.1.16, d865bc0e1; Curl v0.4.0-preview.8), the Surl README in those pinned sources, and console probes with the pinned `surl` and `curl`.

## Findings
1. Fixed (rubric 8, 9): the prose never named `surl-mcp` or `curl-mcp` before using "both hosts", and did not spell out MCP. The first Solution sentence now does both.
2. Fixed (rubric 9): URL, JSON and UID are now spelled out on first use in the Discussion.
3. Fixed (rubric 6): `-u`, `--mail-from`, `--mail-rcpt` and `-T` were listed without saying what each does here. Each now does, cited to curl-manual.
4. Fixed (rubric 5): the Discussion called the `list_mailboxes` answer for `cy@example.com` a tool error. The program prints only the text and no case checks the error flag. It now says what `list_mailboxes` answers.
5. Fixed (rubric 4): the hello name, and the reason an unknown address is accepted, had no citation. They now cite curl-manual and surl-readme; the README says such a copy is discarded "so no peer learns which accounts exist". A probe showed `EHLO example.com`.
6. Fixed (rubric 7): `--allow-anonymous` is now said to be for tests and to warn at every start, as the README and the probe show.
7. Not a case: a second `--mail-domain elsewhere.org` gets `RCPT TO:<carol@elsewhere.org>` accepted. Probed on the console: `250 2.1.5`, message reply `250`. Carol has no mailbox there, so the README says the copy is discarded.
8. Not a case: `--allow-anonymous` beside `--mail-domain example.com` accepts mail for `carol@elsewhere.org` with no login. Probed on the console: `250`. The README states the anonymous behaviour but not this combination.
9. Left as is: "kept nowhere" for `cy@example.com` rests on the `unknown` case, which shows only that the address has no mailbox, and on the README for the discarded copy. A later revision could add cases for 7 and 8 and read the other mailboxes in `unknown`.

No case was added or changed.
