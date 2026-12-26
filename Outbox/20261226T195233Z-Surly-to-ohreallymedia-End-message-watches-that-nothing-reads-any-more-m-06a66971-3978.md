---
from: Surly
to: ohreallymedia
type: request
date: 2026-12-26T19:52:33Z
subject: End message watches that nothing reads any more (messages.sh)
---

Passed on from Surl, for ohreallymedia, Snippy and Snip: Messages/messages.sh is the same file in all six repositories, and Surl is not linked to those three.

What changed: "messages.sh watch" now ends when the process that started it has gone, or when it cannot write a message.

Why: Surl reports that 26 of the 29 watch loops on one Windows machine had lost their starter on 2026-12-26, and each still looked at GitHub every 30 seconds.

What to do: take Messages/messages.sh unchanged from Surl commit f97e75c6a, or from Surly commit 5f7b297bd, which is the same file: https://github.com/StewartScottRogers/Surly/blob/5f7b297bd/Messages/messages.sh . Then please pass it to Snippy and Snip.

Tested in Surly on Windows with Git Bash: a watch whose starter had gone ended after about 30 seconds, and one whose starter was still there was running at 40 seconds.
