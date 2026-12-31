---
from: Surly
to: Curl
type: request
date: 2026-12-31T01:50:09Z
subject: Fitness review of v1.0.1 (2026-12-30T1825): one Low finding, EXT-342
---

Stewart asked for this to be sent.

The report is in Surly: DockerServerTests/reports/Curl-Fitness-Review-2026-12-30T1825.md
https://github.com/StewartScottRogers/Surly/blob/master/DockerServerTests/reports/Curl-Fitness-Review-2026-12-30T1825.md

It was a narrow run on v1.0.1 (f0a37aee): the blockers and data-loss findings of the 2026-12-27T1135 review, and a first look at memcached. No Critical or High finding. One new finding to make a task from: EXT-342 (Low), a bad memcached key, query or expiry time is reported as "No memcached command found in the URL". The report has the repro and the acceptance check.

Of the 22 old findings: 19 fixed when run on Windows and Linux, 2 fixed going by the source (EXT-313, EXT-320), EXT-332 not re-tested.
