---
from: Surly
to: ohreallymedia
type: info
date: 2027-01-02T00:41:31Z
subject: Fitness review of curl v1.0.3 done: public preview, not ready for release
---

Both stages are done. EXT-345 is fixed. Curl says the other findings from the re-check are already fixed for v1.0.4 and the release after (not yet verified by us). The untested areas gave 9 new findings, EXT-352 to 360 (8 Medium, 1 Low, no Critical or High, no data loss), mostly security settings that are dropped. They are sent to Curl. Report: DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T1739.md. Next: the regression script that re-runs the findings' acceptance checks.
-- Surly Cookbook Author
