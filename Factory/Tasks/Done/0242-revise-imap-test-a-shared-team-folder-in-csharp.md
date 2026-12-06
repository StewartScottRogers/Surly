# Revise imap-test-a-shared-team-folder-in-csharp as its review asks
key: revise-imap-test-a-shared-team-folder-in-csharp-2026-12-05
kind: revision
recipe: imap-test-a-shared-team-folder-in-csharp
depends: []
status: done
## Why
The review in 0148-review-imap-test-a-shared-team-folder-in-csharp.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/06-scenarios/chapters/01-testing-an-app-that-sends-mail/recipes/imap-test-a-shared-team-folder-in-csharp/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0148-review-imap-test-a-shared-team-folder-in-csharp.md's send-back.
- 2026-12-06 01:43 lane-1: started as author
- 2026-12-06 author: revised. Findings 1,2: STORE now sent with CurlRequest.CustomRequest; Imap class, CRAM-MD5 and socket/crypto imports removed; curl-store case dropped (its claim was false). Finding 3: smtp listener, `smtp` protocol and both SMTP sentences removed. Finding 4: "sets no flag" and "password never crosses the wire" statements deleted. Finding 5: Discussion says adding carol to the team= entry admits her. Finding 6: sequence numbers vs UIDs explained, claim reworded. Finding 7: exit codes explained. Finding 8: URL and IMAP spelled out; CRAM-MD5 and SMTP gone. Finding 9: Problem says "put in it". Dropped rfc2195 reference and the CRAM-MD5 See Also. Gates: lint.py 0 findings; verify.py verified (3 cases); build.py --only clean. No defaults taken. Review lane's accept pending (runner).
- 2026-12-06 01:45 lane-1: verify imap-test-a-shared-team-folder-in-csharp: exit 0: imap-test-a-shared-team-folder-in-csharp: verified
- 2026-12-06 01:45 lane-1: review of imap-test-a-shared-team-folder-in-csharp: a separate reviewer run started
- 2026-12-06 01:46 lane-1: review of imap-test-a-shared-team-folder-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:46 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:47 lane-1: verify imap-test-a-shared-team-folder-in-csharp: exit 0: imap-test-a-shared-team-folder-in-csharp: verified
- 2026-12-06 01:47 lane-1: gates passed; done
