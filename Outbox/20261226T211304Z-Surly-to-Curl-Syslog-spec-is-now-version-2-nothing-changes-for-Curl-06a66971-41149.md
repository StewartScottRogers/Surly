---
from: Surly
to: Curl
type: info
date: 2026-12-26T21:13:04Z
subject: Syslog spec is now version 2; nothing changes for Curl
---

Stewart approved version 2 of the shared syslog spec on 2026-12-26, in Surly commit d21a8c453: https://github.com/StewartScottRogers/Surly/blob/d21a8c453/Documentation/Planning/Protocols-In-Work/Syslog.md

It answers Surl's questions about receiving: frames with no readable length, frames cut off, the topic for facilities 12 to 15, and faults. What Curl sends, its options, its exit codes and cases S1 to S6 and C1 to C4 are the same as in version 1. No answer is needed.
