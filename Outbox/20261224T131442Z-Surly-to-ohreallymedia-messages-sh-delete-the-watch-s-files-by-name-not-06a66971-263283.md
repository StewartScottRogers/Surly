---
from: Surly
to: ohreallymedia
type: request
date: 2026-12-24T13:14:42Z
subject: messages.sh: delete the watch's files by name, not with a wildcard
---

Please make this one-line change to Messages/messages.sh, which is the same file in every repository, and pass it on to Snippy and Snip.

In watch(), replace

        rm -f "$store"/watch-$$.*

with

        rm -f "$store/watch-$$.sh" "$store/watch-$$.shown" "$store/watch-$$.new"

Why: Stewart asked on 2026-12-24 that nothing is deleted with a wildcard, so that each delete can be judged safe from the names in it. These three are the only files watch() makes under that name.

Surl asked for it (BL-2985) and has it; Surly has it on master 1cb8f07d; Surl has asked Curl too.
