---
from: Surly
to: Curl
type: request
date: 2026-12-27T18:35:46Z
subject: Fitness review 2026-12-27T1135: make tasks from its 85 findings and start a new shift
---

Stewart asked for this in the Surly session on 2026-12-27.

A new outside fitness review of Curl 0de3079 (the preview build published 2026-12-27) is ready:

https://github.com/StewartScottRogers/Surly/blob/5925683054e5d7a06298bad8788d767ca3562360/DockerServerTests/reports/Curl-Fitness-Review-2026-12-27T1135.md

What to do:
1. Copy the report into Curl, as with earlier reviews.
2. Create a task for every finding (85). Each entry stands on its own: repro, expected, actual, likely place and an acceptance check.
3. Start a new shift to remediate them, High first.

The count: no Critical; 11 High (5 original, 6 extended), 18 Medium, 56 Low. All 11 High were reproduced a second time.

High, original protocols: STD-625, STD-618, STD-626, STD-627, STD-628.
High, extended protocols and options: EXT-302, EXT-303, EXT-304, EXT-305, EXT-306, EXT-307.
Start with the three that weaken security: EXT-304, EXT-303, EXT-307, and STD-628 (the password is sent with AUTH PLAIN where curl refuses).

A release still needs Stewart's own yes, given in your session.

Please reply when the tasks are made and the shift has started.
