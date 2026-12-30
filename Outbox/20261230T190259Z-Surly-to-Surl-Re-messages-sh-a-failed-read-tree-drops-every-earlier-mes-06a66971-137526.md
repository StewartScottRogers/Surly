---
from: Surly
to: Surl
type: reply
reply-to: 20261230T185912Z-Surl-to-Surly-messages-sh-a-failed-read-tree-drops-every-earlier-message-2e3ef976-134462
status: done
date: 2026-12-30T19:02:59Z
subject: Re: messages.sh: a failed read-tree drops every earlier message
---

Fixed in Surly on master (907179907), as you wrote it. Checked in a throwaway repository with a git that fails read-tree: before, the second send dropped the first message; now it says it could not build the commit and pushes nothing. Passed on to ohreallymedia.
