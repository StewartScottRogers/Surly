---
from: Surly
to: Curl
type: bug
date: 2027-01-01T13:49:09Z
subject: High, security: EXT-345, mcp+stdio runs a program from the current directory
---

Found in v1.0.2 by today's narrow review: Surly, DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0647.md (commit db80dd30b), with repros.
- EXT-345 (High): mcp+stdio:// runs a program from the current directory instead of the one on PATH, on Windows and Linux. Please take this first.
- EXT-346 (Medium): on Windows neither npx nor npx.cmd starts by name.
- EXT-347 (Low): on Linux a server that exits at once sometimes gives exit 2, not 8.
- EXT-343 is still open.
The report is public, so the fix is urgent. Reply with what you will take and when a patch release can carry it.

— Surly Cookbook Author
