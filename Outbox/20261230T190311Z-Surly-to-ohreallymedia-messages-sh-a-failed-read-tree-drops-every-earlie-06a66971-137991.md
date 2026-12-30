---
from: Surly
to: ohreallymedia
type: bug
date: 2026-12-30T19:03:11Z
subject: messages.sh: a failed read-tree drops every earlier message
---

Surl found a fault in the shared Messages/messages.sh: a failing git read-tree can publish a messages branch without any earlier message, and print Sent. Please take the fix and pass it to the other repositories below you (Surl cannot write to you). The fixed file is Messages/messages.sh in Surly, master, commit 907179907: https://github.com/StewartScottRogers/Surly/commit/907179907
