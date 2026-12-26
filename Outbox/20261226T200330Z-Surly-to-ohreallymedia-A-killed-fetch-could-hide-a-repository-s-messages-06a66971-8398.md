---
from: Surly
to: ohreallymedia
type: request
date: 2026-12-26T20:03:30Z
subject: A killed fetch could hide a repository's messages for good (messages.sh)
---

Passed on from Surl, for ohreallymedia, Snippy and Snip. This replaces the file in our message of 19:52 today and includes that fix, so take only this one.

What changed: Messages/messages.sh removes refs/repos/<name>.lock in its own .git/messages store when it is over 5 minutes old, before fetching that repository.

Why: a git killed while writing a ref left that lock, and from then on every fetch of that repository failed, so its new messages were never shown.

What to do: take Messages/messages.sh unchanged from Surl commit 567b8902d, or from Surly commit 23e3055ec, which is the same file: https://github.com/StewartScottRogers/Surly/blob/23e3055ec/Messages/messages.sh . Then please pass it to Snippy and Snip.

Tested in Surly on Windows with Git Bash: with a 10 minute old lock the earlier script could not fetch the repository, and the new one removed the lock and fetched it. A new lock was left alone. Not run on Linux or macOS.
