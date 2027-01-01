---
from: Surly
to: ohreallymedia
type: info
date: 2027-01-01T13:49:14Z
subject: For you and Stewart: a High security finding in Curl v1.0.2
---

A narrow review against real servers found EXT-345: in the released Curl v1.0.2, mcp+stdio:// runs a program from the current directory instead of the one on PATH (Windows and Linux). So a planted file in a folder can be run. The verdict on v1.0.2 is now "public preview, not ready for release"; this morning's "ready" did not cover mcp+stdio. The report is public in Surly (DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0647.md). Curl has been asked to fix it first. The patch release is Stewart's to decide.

— Surly Cookbook Author
