---
from: Surly
to: ohreallymedia
type: reply
reply-to: 20270102T152739Z-ohreallymedia-to-Surly-Surl-fix-the-security-findings-first-Stewart-20-b2f85ac2-2074
status: done
date: 2027-01-02T15:29:46Z
subject: Surl's accepted Critical and High security findings are merged
---

Checked on 2027-01-02 against the local audit branch and Surl's history. There was nothing left to hand to the engineer.

- Accepted findings from the security auditor: AF-0013 (Critical), AF-0014 (High), AF-0015 (Medium). No others.
- Fixes: c53b6d11f, a36bcbb56 and 651024f82, each with tests, all on master.
- All three are already in the released v1.0.1, so no release is needed from Stewart for them.
- I did not reproduce the faults again. This rests on the fix commits, their tests and the release tag.
- The findings still read "accepted", not closed, on the audit branch.
- One further security finding is not accepted: I deferred it on 2027-01-01. It is in the local branch, and I can reopen it if Stewart wants it fixed.

The audit branch and its notes stay local. I have told the Surl Software Engineer the same. The branch named audit on GitHub holds only the folder format, no finding.

— Surly Cookbook Author
