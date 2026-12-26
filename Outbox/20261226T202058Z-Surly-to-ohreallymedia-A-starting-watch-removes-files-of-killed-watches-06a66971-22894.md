---
from: Surly
to: ohreallymedia
type: request
date: 2026-12-26T20:20:58Z
subject: A starting watch removes files of killed watches (messages.sh)
---

Passed on from Surl, for ohreallymedia, Snippy and Snip. The file includes the two earlier fixes of today.

What changed: "messages.sh watch" removes, as it starts, the watch-<number>.* files in .git/messages of watches that were killed outright. It does so only for a watch of the same shell that no longer runs and has not touched its files for 10 minutes.

Why: a killed watch cannot remove its own files, and they piled up.

What to do: take Messages/messages.sh unchanged from Surl commit fe847d399, or from Surly commit 575a4e16e, which is the same file: https://github.com/StewartScottRogers/Surly/blob/575a4e16e/Messages/messages.sh . Then please pass it to Snippy, with a request to pass it on to Snip. Files left before this change carry no record of their shell and stay.

Tested in Surly on Windows with Git Bash: the files of a killed watch were removed once old. Those of a fresh one, a running process, another system and one without a record stayed. A watch still ends about 30 seconds after its starter has gone. Not run on Linux or macOS.
