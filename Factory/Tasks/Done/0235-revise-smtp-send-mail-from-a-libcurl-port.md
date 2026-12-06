# Revise smtp-send-mail-from-a-libcurl-port as its review asks
key: revise-smtp-send-mail-from-a-libcurl-port-2026-12-05
kind: revision
recipe: smtp-send-mail-from-a-libcurl-port
depends: []
status: done
## Why
The review in 0107-review-smtp-send-mail-from-a-libcurl-port.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/04-advanced/chapters/07-porting-c-programs-with-libcurl/recipes/smtp-send-mail-from-a-libcurl-port/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0107-review-smtp-send-mail-from-a-libcurl-port.md's send-back.
- 2026-12-05 11:54 lane-1: started as author
- 2026-12-05 lane-1 (author): all four findings answered. (1, 2) solution claim and Discussion now say a 123-byte message, five reads that return a line plus a sixth call returning 0, 126 bytes reported with the end-of-message line; expected output unchanged. (3) added cases cram-md5-only, no-login, plain-refused, allow-plaintext-auth, allow-anonymous, with servers plaintext and anonymous and fixture mail.txt; the Discussion names both loosening options from the Surl README. (4) cut the deferred-delivery sentence; the Discussion says only that the retry options bound the wait.
- default taken: most reasonable reading. The probe cases use the curl command and a mail.txt fixture sent to app@example.com, so sendmail.cs and ann's mailbox are unchanged; build.py therefore writes mail.txt at the head of the Solution block, and the Discussion says so. Nothing for the Decisions-Inbox.
- Gates on windows with .rel/p23 (surl 0.1.16, curl 0.4.0-preview.8): verify.py verified; build.py --only clean; lint.py has no finding in this recipe, but reports one in another recipe (06-scenarios .../surl-count-the-faults-that-fired/recipe.yml:48, a folded quoted string), which this lane may not change. The fresh review is the runner's.
- 2026-12-05 11:57 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 11:57 lane-1: started as author
- 2026-12-05 lane-1 (author, second run): the first run's edits were still in place. Fixed a fault in them that no gate caught: the mail.txt fixture was a quoted string over several lines, which YAML folded, so the file had no blank line after the Subject header and ended in a space. It is now written with escaped newlines; verify.py with .rel/p23 on windows: verified; build.py --only clean. No further finding from review.md was reopened.
- lint.py is NOT clean: 1 finding, in another recipe (surl-count-the-faults-that-fired/recipe.yml:48), none in this one. It comes from the uncommitted edit of review task 0195. Waited about 9 minutes for it to clear; it did not. Default taken: left unchanged, since an author lane may not change another recipe; question appended to Factory/Decisions-Inbox.md (decision-pending). The runner's lint gate will fail until that file is fixed.
- 2026-12-05 12:08 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes/surl-count-the-faults-that-fired/recipe.yml:48: a quoted string runs onto the next line, where YAML folds the line break into a space; write \n or use | 1 finding(s) 
- 2026-12-05 12:08 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-06 01:19 lane-2: started as author
- 2026-12-06 lane-2 (author): the earlier runs' edits answer all four findings (123-byte message, 126 bytes reported, five line-returning reads plus a sixth returning 0; cases cram-md5-only, no-login, plain-refused, allow-plaintext-auth, allow-anonymous; deferred-delivery sentence cut). Re-checked: lint.py smtp-send-mail-from-a-libcurl-port clean; verify.py with .rel/p26 on windows: verified; build.py --only clean. No further change needed. No new default taken. The fresh review is the runner's.
- 2026-12-06 01:21 lane-2: verify smtp-send-mail-from-a-libcurl-port: exit 0: smtp-send-mail-from-a-libcurl-port: verified
- 2026-12-06 01:21 lane-2: review of smtp-send-mail-from-a-libcurl-port: a separate reviewer run started
- 2026-12-06 01:22 lane-2: review of smtp-send-mail-from-a-libcurl-port: the reviewer run ended after 1 min, exit 0
- 2026-12-06 01:22 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:22 lane-2: verify smtp-send-mail-from-a-libcurl-port: exit 0: smtp-send-mail-from-a-libcurl-port: verified
- 2026-12-06 01:22 lane-2: gates passed; done
